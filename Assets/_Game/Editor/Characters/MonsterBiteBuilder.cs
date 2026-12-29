using System;
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Characters
{
    /// <summary>
    /// Builds the project bite clips of the monsters with a readable wind-up (spec-monster-bite-tells, bestiary rule R6): the pack
    /// clip's rise to its tell pose, that pose held, then the strike at the pack's own speed with the hit window moved along.
    /// Reads the pack clips (gitignored) and rewrites the project <c>.anim</c> in place, so its GUID and the override
    /// controllers stay. To retune a bite: change its row in <see cref="Bites"/>, run <c>Tools/Combat/Rebuild Monster Bites</c>,
    /// then <c>MonsterBiteTests</c>.
    /// </summary>
    public static class MonsterBiteBuilder
    {
        private const string TAG = "[MonsterBiteBuilder]";
        private const string PACK = "Assets/HEROIC FANTASY CREATURES FULL PACK VOL 1/Fantasy Animals Pack/";
        private const string MONSTERS = "Assets/_Game/Art/Characters/Monsters/";
        private const string HITBOX_ID = "Bite";
        private const float FPS = 30f;

        /// <summary>Output frame <see cref="At"/> shows value <see cref="Value"/>; straight lines in between.</summary>
        public readonly struct Beat
        {
            public readonly float At, Value;
            public Beat(float at, float value) { At = at; Value = value; }
        }

        /// <summary>One bite, in frames at 30 fps.</summary>
        public sealed class Bite
        {
            public string Creature;
            public string Source;
            public string Clip;
            /// <summary>Output frame → source frame. After the last beat the clip runs on at the pack's speed.</summary>
            public Beat[] Warp;
            /// <summary>Hit window in the source clip; it moves with the strike.</summary>
            public int SourceHitStart, SourceHitEnd;
            /// <summary>Optional pose of another pack clip laid over the wind-up: its frame and its weight per output frame.</summary>
            public string Overlay;
            public Beat[] OverlayFrame, OverlayWeight;

            /// <summary>Frames added to the source (a whole number): everything from the strike on is later by this much.</summary>
            public int Delay => Mathf.RoundToInt(Warp[Warp.Length - 1].At - Warp[Warp.Length - 1].Value);
            public int HitStart => SourceHitStart + Delay;
            public int HitEnd => SourceHitEnd + Delay;

            public float SourceFrame(float frame)
            {
                Beat last = Warp[Warp.Length - 1];
                return frame >= last.At ? last.Value + (frame - last.At) : Along(Warp, frame);
            }
        }

        public static readonly Bite[] Bites =
        {
            // Up on its hind legs. T0: the quickest bite of the three.
            new Bite
            {
                Creature = "GiantRat", Source = PACK + "Giant Rat/FBX Files/GiantRat@JumpBite.FBX",
                Clip = MONSTERS + "GiantRat/Animations/giantRat_bite.anim",
                Warp = new[] { new Beat(0, 0), new Beat(5, 4.6f), new Beat(8, 5) },
                SourceHitStart = 8, SourceHitEnd = 14
            },
            // It chases and warns with its front legs raised, and the pack's bite starts like that too: only the lifted body tells
            // the bite apart. At frame 9.5 of the jump the body is 19 cm up and the feet still touch the ground.
            new Bite
            {
                Creature = "DarknessSpider", Source = PACK + "Darkness Spider/FBX Files/DarknessSpider@CrawlBiteThreat.FBX",
                Clip = MONSTERS + "DarknessSpider/Animations/darknessSpider_bite.anim",
                Warp = new[] { new Beat(0, 0), new Beat(10, 3) },
                SourceHitStart = 7, SourceHitEnd = 13,
                Overlay = PACK + "Darkness Spider/FBX Files/DarknessSpider@JumpBiteThreat.FBX",
                OverlayFrame = new[] { new Beat(0, 9.2f), new Beat(10, 9.5f) },
                OverlayWeight = new[] { new Beat(0, 0), new Beat(5, 1), new Beat(10, 1), new Beat(14, 0) }
            },
            // Head thrown back, jaws wide open. The strongest: the longest wind-up.
            new Bite
            {
                Creature = "FantasyWolf", Source = PACK + "Fantasy Wolf/FBX Files/FantasyWolf@Bite.FBX",
                Clip = MONSTERS + "FantasyWolf/Animations/fantasyWolf_bite.anim",
                Warp = new[] { new Beat(0, 0), new Beat(6, 3.6f), new Beat(14, 4) },
                SourceHitStart = 6, SourceHitEnd = 11
            }
        };

        [MenuItem("Tools/Combat/Rebuild Monster Bites")]
        private static void BuildFromMenu()
        {
            try { GameLog.Info(TAG, BuildAll()); }
            catch (Exception exception) { GameLog.Error(TAG, exception.ToString()); }
        }

        /// <summary>Rebuilds every bite. Loads and computes all of them first: a missing clip or a bad row throws before anything is written.</summary>
        public static string BuildAll()
        {
            var jobs = new List<(Bite bite, AnimationClip source, AnimationClip overlay, AnimationClip clip)>();
            foreach (Bite bite in Bites)
                jobs.Add((bite, Load(bite.Source), bite.Overlay != null ? Load(bite.Overlay) : null, Load(bite.Clip)));

            var curves = new List<Dictionary<EditorCurveBinding, float[]>>();
            foreach ((Bite bite, AnimationClip source, AnimationClip overlay, _) in jobs) curves.Add(Compute(bite, source, overlay));

            var report = new List<string>();
            for (int i = 0; i < jobs.Count; i++)
            {
                (Bite bite, _, _, AnimationClip clip) = jobs[i];
                Write(bite, curves[i], clip);
                report.Add($"{bite.Creature}: hit at {bite.HitStart / FPS:0.00}-{bite.HitEnd / FPS:0.00} s of {clip.length:0.00} s");
            }
            AssetDatabase.SaveAssets();
            return string.Join("; ", report);
        }

        // Each curve of the bite, one value per frame.
        private static Dictionary<EditorCurveBinding, float[]> Compute(Bite bite, AnimationClip source, AnimationClip overlay)
        {
            Beat last = bite.Warp[bite.Warp.Length - 1];
            if (!Mathf.Approximately(last.At - last.Value, bite.Delay))
                throw new InvalidOperationException($"{bite.Creature}: the last beat must delay the strike by a whole number of frames");
            int frames = Mathf.RoundToInt(source.length * FPS) + bite.Delay;
            EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(source);
            var values = new Dictionary<EditorCurveBinding, float[]>(bindings.Length);
            var overlays = new Dictionary<EditorCurveBinding, AnimationCurve>();
            foreach (EditorCurveBinding binding in bindings)
            {
                AnimationCurve curve = AnimationUtility.GetEditorCurve(source, binding);
                var line = new float[frames + 1];
                for (int frame = 0; frame <= frames; frame++) line[frame] = curve.Evaluate(bite.SourceFrame(frame) / FPS);
                values[binding] = line;
                if (overlay == null) continue;
                AnimationCurve over = AnimationUtility.GetEditorCurve(overlay, binding);
                if (over != null) overlays[binding] = over;
            }

            for (int frame = 0; overlay != null && frame <= frames; frame++)
            {
                float weight = Along(bite.OverlayWeight, frame);
                if (weight > 0f) LayOver(values, overlays, frame, Along(bite.OverlayFrame, frame) / FPS, weight);
            }
            return values;
        }

        private static void Write(Bite bite, Dictionary<EditorCurveBinding, float[]> values, AnimationClip clip)
        {
            var bindings = new EditorCurveBinding[values.Count];
            values.Keys.CopyTo(bindings, 0);
            int frames = values[bindings[0]].Length - 1;
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            AnimationEvent[] events = AnimationUtility.GetAnimationEvents(clip);
            clip.ClearCurves();
            clip.frameRate = FPS;
            var curves = new AnimationCurve[bindings.Length];
            for (int i = 0; i < bindings.Length; i++) curves[i] = ToCurve(values[bindings[i]]);
            AnimationUtility.SetEditorCurves(clip, bindings, curves);
            settings.startTime = 0f;
            settings.stopTime = frames / FPS;
            settings.loopTime = false; // a looping bite opens its window again while it blends out
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AnimationUtility.SetAnimationEvents(clip,
                HitWindowEvents.ApplyWindow(events, HITBOX_ID, bite.HitStart / FPS, bite.HitEnd / FPS));

            // The editor's own copy of every curve, component by component: three quarters of the file, and not needed.
            var serialized = new SerializedObject(clip);
            serialized.FindProperty("m_EditorCurves").ClearArray();
            serialized.FindProperty("m_EulerEditorCurves").ClearArray();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(clip);
        }

        // Blends one frame toward the overlay's pose. The four components of a rotation go together: q and -q are the same
        // rotation, so the overlay's sign is matched first, and the result is normalised.
        private static void LayOver(Dictionary<EditorCurveBinding, float[]> values, Dictionary<EditorCurveBinding, AnimationCurve> overlays,
            int frame, float time, float weight)
        {
            foreach (KeyValuePair<EditorCurveBinding, AnimationCurve> pair in overlays)
            {
                string property = pair.Key.propertyName;
                bool rotation = property.StartsWith("m_LocalRotation.") || property.StartsWith("RootQ.");
                if (!rotation)
                {
                    values[pair.Key][frame] = Mathf.Lerp(values[pair.Key][frame], pair.Value.Evaluate(time), weight);
                    continue;
                }
                if (!property.EndsWith(".x")) continue; // handled with its x
                string name = property.Substring(0, property.Length - 1);
                var parts = new EditorCurveBinding[4];
                Vector4 from = Vector4.zero, to = Vector4.zero;
                for (int i = 0; i < 4; i++)
                {
                    parts[i] = pair.Key;
                    parts[i].propertyName = name + "xyzw"[i];
                    from[i] = values[parts[i]][frame];
                    to[i] = overlays[parts[i]].Evaluate(time);
                }
                if (Vector4.Dot(from, to) < 0f) to = -to;
                Vector4 blended = Vector4.Lerp(from, to, weight).normalized;
                for (int i = 0; i < 4; i++) values[parts[i]][frame] = blended[i];
            }
        }

        // One key per frame, each leaning like the line between its neighbours.
        private static AnimationCurve ToCurve(float[] values)
        {
            var keys = new Keyframe[values.Length];
            for (int i = 0; i < values.Length; i++)
            {
                int before = Mathf.Max(0, i - 1), after = Mathf.Min(values.Length - 1, i + 1);
                float slope = (values[after] - values[before]) * FPS / (after - before);
                keys[i] = new Keyframe(i / FPS, values[i], slope, slope);
            }
            return new AnimationCurve(keys);
        }

        /// <summary>The value at <paramref name="frame"/>: straight lines between the beats, held before the first and after the last.</summary>
        public static float Along(Beat[] beats, float frame)
        {
            if (frame <= beats[0].At) return beats[0].Value;
            for (int i = 1; i < beats.Length; i++)
                if (frame <= beats[i].At)
                    return Mathf.Lerp(beats[i - 1].Value, beats[i].Value, Mathf.InverseLerp(beats[i - 1].At, beats[i].At, frame));
            return beats[beats.Length - 1].Value;
        }

        private static AnimationClip Load(string path)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null) throw new InvalidOperationException($"No animation clip at '{path}'");
            return clip;
        }
    }
}
