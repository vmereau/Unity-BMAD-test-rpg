using System;
using System.Collections.Generic;
using System.Linq;
using Game.Animations;
using Game.Core;
using Game.World;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Game.Editor.Characters
{
    /// <summary>
    /// Builds the ladder climb clips (spec-climbable-ladders-arrival-towers) from two Mixamo FBX and the two Base states of
    /// Humanoid_Template that play them. The FBX move the body up the ladder; code moves the player and NPCs instead
    /// (<see cref="LadderClimb"/>), so each clip is rewritten around a root standing <c>bodyDistance</c> behind the rungs,
    /// with exactly the travel the code applies taken out: the loop's steady climb, and the step-off's
    /// <see cref="LadderRules.TopStep"/> curve. Then <see cref="ClimbContactBaker"/> puts hands and feet on the rungs
    /// (spec-ladder-climb-contacts). The step-off clip starts <c>approachHeight</c> below the top: the last loops, where the
    /// hands leave the rungs for the stringers above the deck, then the step itself, in one go. The states run on motion time (<c>ClimbPhase</c>, <c>ClimbTop</c>), have no way
    /// in (the bridge crossfades) and one way out (<c>IsClimbing</c> false). Also writes the clip block of the ladder config.
    /// Idempotent (GUIDs kept).
    /// </summary>
    public static class ClimbClipBuilder
    {
        private const string TAG = "[ClimbClipBuilder]";
        public const string FOLDER = "Assets/_Game/Art/Characters/Humanoids/Animations/Climbing/";
        private const string LOOP_SOURCE = FOLDER + "climb ladder.fbx", TOP_SOURCE = FOLDER + "climb to top.fbx";
        public const string LOOP_CLIP = FOLDER + "Climb Ladder.anim", TOP_CLIP = FOLDER + "Climb Top.anim";
        public const string CONFIG_PATH = "Assets/_Game/Data/Config/LadderConfig.asset";
        private const float FRAME_RATE = 30f;
        private const float EXIT_SECONDS = 0.2f;

        // Measured on the hero avatar, in the clips' own space (2026-12-20). Loop: one cycle climbs 0.49 m, two rungs, facing
        // -Z with the rungs at z 0. Step-off: facing +Z with the rungs at z 0.45, from the last rung hold to standing.
        private const int LOOP_FRAMES = 23, TOP_FIRST = 45, TOP_LAST = 95;
        private const int CLOSE_FROM = 12;     // the loop's end is eased onto its start from this frame
        private const int APPROACH_LOOPS = 3;  // the first is the plain loop, for the crossfade between the two states
        private const int LEAD_LOOPS = 1;      // baked before a clip's first frame, so its limbs in mid-move know where from
        private const int RIGHT_STANDS = 42, LEFT_STANDS = 48; // frames into the step where each foot is down on the deck
        private const int STEP_BLEND = 10;     // frames from the loop's last pose into the step's own
        private const int APPROACH_FRAMES = APPROACH_LOOPS * LOOP_FRAMES, STEP_FRAMES = TOP_LAST - TOP_FIRST;
        private const int STEP_START = (LEAD_LOOPS + APPROACH_LOOPS) * LOOP_FRAMES;
        private const float LOOP_HEIGHT = 0.49f, BODY_DISTANCE = 0.42f, TOP_RISE = 0.66f, TOP_FORWARD = 1.25f;
        private static readonly Vector3 LoopRoot = new Vector3(-1.055f, 0.77f, BODY_DISTANCE); // root at the loop's first frame
        private static readonly Vector3 TopRoot = new Vector3(0.05f, 0.90f, 0.03f);            // root at TOP_FIRST

        [MenuItem("Tools/Characters/Build Climb Clips")]
        private static void BuildFromMenu()
        {
            try { GameLog.Info(TAG, Build()); }
            catch (Exception exception) { GameLog.Error(TAG, exception.ToString()); }
        }

        /// <summary>Returns a summary; throws on a missing asset.</summary>
        public static string Build()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(HandPoseBuilder.CONTROLLER_PATH)
                             ?? throw new InvalidOperationException($"nothing at {HandPoseBuilder.CONTROLLER_PATH}");
            float scale = HumanScale();
            (AnimationClip loop, AnimationClip top) = BakeClips(scale);
            BuildStates(controller, loop, top);

            var config = AssetDatabase.LoadAssetAtPath<LadderConfigSO>(CONFIG_PATH);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<LadderConfigSO>();
                AssetDatabase.CreateAsset(config, CONFIG_PATH);
            }
            config.loopHeight = LOOP_HEIGHT;
            config.bodyDistance = BODY_DISTANCE;
            config.topStepRise = TOP_RISE;
            config.topStepForward = TOP_FORWARD;
            config.approachHeight = APPROACH_LOOPS * LOOP_HEIGHT;
            config.approachShare = APPROACH_FRAMES / (float)(APPROACH_FRAMES + STEP_FRAMES);
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            return $"built {LOOP_CLIP} ({loop.length:F2} s) and {TOP_CLIP} ({top.length:F2} s), human scale {scale:F3}";
        }

        /// <summary>Solves the two clips again on the current avatar and writes them only: states and config are not touched.</summary>
        public static string WriteClips()
        {
            (AnimationClip loop, AnimationClip top) = BakeClips(HumanScale());
            AssetDatabase.SaveAssetIfDirty(loop);
            AssetDatabase.SaveAssetIfDirty(top);
            return $"wrote {loop.name}, {top.name}";
        }

        private static (AnimationClip loop, AnimationClip top) BakeClips(float scale)
        {
            AnimationClip loop, top;
            using (var baker = new ClimbContactBaker(BODY_DISTANCE))
            {
                Dictionary<string, float[]> cycle = ReadLoop(scale), step = ReadStep(scale);

                // Three loops, of which the middle one is kept: its limbs come from holds and go to holds.
                Dictionary<string, float[]> loops = Repeat(cycle, 3);
                baker.Bake(loops, f => LoopTravel(f), LoopHolds(3, float.MaxValue));

                Dictionary<string, float[]> last = Join(Repeat(cycle, LEAD_LOOPS + APPROACH_LOOPS), step, STEP_BLEND);
                baker.Bake(last, f => TopTravel(f), TopHolds());

                // Both solved before either is written: they have to come from the same avatar.
                loop = Save(LOOP_CLIP, Slice(loops, LOOP_FRAMES, LOOP_FRAMES + 1), true);
                top = Save(TOP_CLIP, Slice(last, LEAD_LOOPS * LOOP_FRAMES, APPROACH_FRAMES + STEP_FRAMES + 1), false);
            }
            return (loop, top);
        }

        internal static AnimationClip LoadClip(string path) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"))
            ?? throw new InvalidOperationException($"no clip in {path}");

        // Root curves of a humanoid clip are in units of the avatar's human scale.
        private static float HumanScale()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(DialogueGestureBuilder.AVATAR_PATH);
            GameObject instance = UnityEngine.Object.Instantiate(model);
            try
            {
                var animator = instance.GetComponentInChildren<Animator>();
                if (animator == null || !animator.isHuman) throw new InvalidOperationException($"{DialogueGestureBuilder.AVATAR_PATH} is not a humanoid model");
                return animator.humanScale;
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }

        // ---------------------------------------------------------------------------------- travel and holds

        // Both in metres from the root's place at frame 0 of a baked run; the rungs then lie at these heights, by the rule the
        // ladders are built with (counted down from the deck, TOP_RISE above the root where the step starts).
        private static Vector3 LoopTravel(float frame) => Vector3.up * (LOOP_HEIGHT * frame / LOOP_FRAMES);

        private static Vector3 TopTravel(float frame)
        {
            if (frame <= STEP_START) return LoopTravel(frame);
            LadderRules.TopStep((frame - STEP_START) / STEP_FRAMES, out float rise, out float forward);
            return LoopTravel(STEP_START) + new Vector3(0f, TOP_RISE * rise, TOP_FORWARD * forward);
        }

        /// <summary>
        /// The holds of <paramref name="loops"/> loops in a row, read from the source clip: left hand and right foot, then right
        /// hand and left foot, each a rung further and two rungs a loop. Hands above the last rung under
        /// <paramref name="deck"/> go to the stringers.
        /// </summary>
        private static List<ClimbContactBaker.Hold> LoopHolds(int loops, float deck)
        {
            const float RUNG = LadderRules.RUNG_SPACING;
            float first = TOP_RISE - 2f * RUNG;   // lowest rung above the root's height at a loop's start
            var holds = new List<ClimbContactBaker.Hold>();
            for (int n = 0; n <= loops; n++)
            {
                int f = n * LOOP_FRAMES;
                float y = n * LOOP_HEIGHT + first;
                void Hand(ClimbContactBaker.Limb limb, int from, int to, float height) => holds.Add(new ClimbContactBaker.Hold(limb, from, to, height,
                    height > deck - RUNG * 0.5f ? ClimbContactBaker.Grip.Pole : ClimbContactBaker.Grip.Rung));
                void Foot(ClimbContactBaker.Limb limb, int from, int to, float height) =>
                    holds.Add(new ClimbContactBaker.Hold(limb, from, to, height + LadderRules.RUNG_TOP, ClimbContactBaker.Grip.Rung));
                Hand(ClimbContactBaker.Limb.LeftHand, f - 1, f + 12, y + 6f * RUNG);
                Hand(ClimbContactBaker.Limb.RightHand, f - 9, f + 1, y + 5f * RUNG);
                Foot(ClimbContactBaker.Limb.LeftFoot, f - 5, f + 4, y); // the leg is straight from there on: it pushes off
                Foot(ClimbContactBaker.Limb.RightFoot, f + 6, f + 17, y + RUNG);
            }
            return holds;
        }

        /// <summary>The last loops, then the step: both hands stay on the stringers while the body passes, the right foot on the
        /// last rung but one until the left stands on the deck.</summary>
        private static List<ClimbContactBaker.Hold> TopHolds()
        {
            const int s = STEP_START;
            float at = LoopTravel(s).y, deck = at + TOP_RISE;
            List<ClimbContactBaker.Hold> holds = LoopHolds(LEAD_LOOPS + APPROACH_LOOPS, deck);
            holds.RemoveAll(h => h.To >= s); // those that run into the step, below
            const float RUNG = LadderRules.RUNG_SPACING;
            float rung = deck - 2f * RUNG;
            void Add(ClimbContactBaker.Limb limb, int from, int to, float height, ClimbContactBaker.Grip grip) =>
                holds.Add(new ClimbContactBaker.Hold(limb, from, to, height, grip));
            Add(ClimbContactBaker.Limb.LeftHand, s - 1, s + 20, rung + 6f * RUNG, ClimbContactBaker.Grip.Pole);
            Add(ClimbContactBaker.Limb.RightHand, s - 9, s + 20, rung + 5f * RUNG, ClimbContactBaker.Grip.Pole);
            Add(ClimbContactBaker.Limb.LeftFoot, s - 5, s + 1, rung + LadderRules.RUNG_TOP, ClimbContactBaker.Grip.Rung);
            Add(ClimbContactBaker.Limb.RightFoot, s - 1, s + 15, rung + LadderRules.RUNG_TOP, ClimbContactBaker.Grip.Rung);
            Add(ClimbContactBaker.Limb.LeftFoot, s + 18, s + 27, deck, ClimbContactBaker.Grip.Deck);
            foreach (ClimbContactBaker.Limb hand in new[] { ClimbContactBaker.Limb.LeftHand, ClimbContactBaker.Limb.RightHand })
                Add(hand, s + 38, s + STEP_FRAMES, 0f, ClimbContactBaker.Grip.Free);
            // Standing: the source's own stand floats a few centimetres over the floor.
            Add(ClimbContactBaker.Limb.RightFoot, s + RIGHT_STANDS, s + STEP_FRAMES, deck, ClimbContactBaker.Grip.Deck);
            Add(ClimbContactBaker.Limb.LeftFoot, s + LEFT_STANDS, s + STEP_FRAMES, deck, ClimbContactBaker.Grip.Deck);
            return holds;
        }

        /// <summary>How far hands and feet are from the ladder in the clips as saved: worst error and slide per limb, and the two
        /// joints (loop to its start, loop to the step-off clip). For the test and for a before / after table.</summary>
        public static (float contact, float slide, float seam, float handOver) Measure(System.Text.StringBuilder report = null)
        {
            var loop = AssetDatabase.LoadAssetAtPath<AnimationClip>(LOOP_CLIP) ?? throw new InvalidOperationException($"nothing at {LOOP_CLIP}");
            var top = AssetDatabase.LoadAssetAtPath<AnimationClip>(TOP_CLIP) ?? throw new InvalidOperationException($"nothing at {TOP_CLIP}");
            using var baker = new ClimbContactBaker(BODY_DISTANCE);
            float contact = 0f, slide = 0f;
            void Add(string name, Dictionary<ClimbContactBaker.Limb, ClimbContactBaker.Error> errors)
            {
                foreach (KeyValuePair<ClimbContactBaker.Limb, ClimbContactBaker.Error> e in errors)
                {
                    contact = Mathf.Max(contact, e.Value.Contact);
                    slide = Mathf.Max(slide, e.Value.Slide);
                    report?.AppendLine(FormattableString.Invariant($"{name} {e.Key}: off {e.Value.Contact:F3} ({e.Value.Where}), slides {e.Value.Slide:F3}"));
                }
            }
            Add("loop", baker.Measure(loop, LOOP_FRAMES, LoopTravel, LoopHolds(3, float.MaxValue), report));
            Add("top", baker.Measure(top, LEAD_LOOPS * LOOP_FRAMES, TopTravel, TopHolds(), report));
            float seam = baker.Jump(loop, 0f, loop, loop.length - 0.0001f, Vector3.zero);
            float handOver = baker.Jump(loop, 0f, top, 0f, Vector3.zero);
            report?.AppendLine(FormattableString.Invariant($"seam {seam:F3}, loop to step-off clip {handOver:F3}"));
            return (contact, slide, seam, handOver);
        }

        // ---------------------------------------------------------------------------------- curves

        /// <summary>One climb cycle, its end eased onto its start.</summary>
        private static Dictionary<string, float[]> ReadLoop(float scale)
        {
            Dictionary<string, float[]> cycle = Read(LoadClip(LOOP_SOURCE), 0, LOOP_FRAMES, scale, Quaternion.Euler(0f, 180f, 0f),
                t => LoopRoot + Vector3.up * (LOOP_HEIGHT * t));
            foreach (float[] values in cycle.Values)
            {
                float gap = values[LOOP_FRAMES] - values[0];
                for (int f = CLOSE_FROM; f <= LOOP_FRAMES; f++)
                    values[f] -= gap * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(CLOSE_FROM, LOOP_FRAMES, f));
            }
            return cycle;
        }

        private static Dictionary<string, float[]> ReadStep(float scale) =>
            Read(LoadClip(TOP_SOURCE), TOP_FIRST, TOP_LAST, scale, Quaternion.identity, t =>
            {
                LadderRules.TopStep(t, out float rise, out float forward);
                return TopRoot + new Vector3(0f, TOP_RISE * rise, TOP_FORWARD * forward);
            });

        /// <summary>
        /// Frames <paramref name="first"/>..<paramref name="last"/> of <paramref name="source"/>, seen from a root that stands at
        /// <paramref name="root"/>(0..1) in the source's space, turned by <paramref name="turn"/>. By property: the pose only,
        /// the IK goals of hands and feet are left out (they would name the old places).
        /// </summary>
        private static Dictionary<string, float[]> Read(AnimationClip source, int first, int last, float scale, Quaternion turn, Func<float, Vector3> root)
        {
            int count = last - first + 1;
            var values = new Dictionary<string, float[]>();
            foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(source))
            {
                if (binding.type != typeof(Animator) || IsGoal(binding.propertyName)) continue;
                AnimationCurve curve = AnimationUtility.GetEditorCurve(source, binding);
                var samples = new float[count];
                for (int i = 0; i < count; i++) samples[i] = curve.Evaluate((first + i) / FRAME_RATE);
                values[binding.propertyName] = samples;
            }
            float[] Root(string property) => values.TryGetValue(property, out float[] v) ? v
                : throw new InvalidOperationException($"{source.name}: no {property} curve");
            float[] tx = Root("RootT.x"), ty = Root("RootT.y"), tz = Root("RootT.z");
            float[] qx = Root("RootQ.x"), qy = Root("RootQ.y"), qz = Root("RootQ.z"), qw = Root("RootQ.w");
            Quaternion unturn = Quaternion.Inverse(turn), previous = Quaternion.identity;
            for (int i = 0; i < count; i++)
            {
                Vector3 position = unturn * (new Vector3(tx[i], ty[i], tz[i]) * scale - root(i / (float)(count - 1))) / scale;
                Quaternion rotation = unturn * new Quaternion(qx[i], qy[i], qz[i], qw[i]);
                if (Quaternion.Dot(rotation, previous) < 0f) rotation = new Quaternion(-rotation.x, -rotation.y, -rotation.z, -rotation.w);
                previous = rotation; // both clips start on the same side, so they can be blended value by value
                (tx[i], ty[i], tz[i]) = (position.x, position.y, position.z);
                (qx[i], qy[i], qz[i], qw[i]) = (rotation.x, rotation.y, rotation.z, rotation.w);
            }
            return values;
        }

        private static bool IsGoal(string property) =>
            new[] { "LeftFoot", "RightFoot", "LeftHand", "RightHand" }.Any(l => property.StartsWith(l + "T.") || property.StartsWith(l + "Q."));

        private static Dictionary<string, float[]> Repeat(Dictionary<string, float[]> cycle, int times) => cycle.ToDictionary(e => e.Key, e =>
        {
            var values = new float[times * LOOP_FRAMES + 1];
            for (int f = 0; f < values.Length; f++) values[f] = e.Value[f == values.Length - 1 ? LOOP_FRAMES : f % LOOP_FRAMES];
            return values;
        });

        private static Dictionary<string, float[]> Slice(Dictionary<string, float[]> run, int from, int count) =>
            run.ToDictionary(e => e.Key, e => e.Value.Skip(from).Take(count).ToArray());

        /// <summary><paramref name="b"/> after <paramref name="a"/>, which end and start on the same frame; over the first
        /// <paramref name="blend"/> frames a's last pose gives way to b.</summary>
        private static Dictionary<string, float[]> Join(Dictionary<string, float[]> a, Dictionary<string, float[]> b, int blend)
        {
            var joined = new Dictionary<string, float[]>();
            foreach (KeyValuePair<string, float[]> entry in a)
            {
                if (!b.TryGetValue(entry.Key, out float[] next)) continue; // keyed in one clip only
                float last = entry.Value[entry.Value.Length - 1];
                joined[entry.Key] = entry.Value.Concat(next.Skip(1).Select((v, i) =>
                    Mathf.Lerp(last, v, Mathf.SmoothStep(0f, 1f, (i + 1f) / blend)))).ToArray();
            }
            return joined;
        }

        private static AnimationClip Save(string path, Dictionary<string, float[]> values, bool loops)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            bool isNew = clip == null;
            if (isNew) clip = new AnimationClip();
            clip.ClearCurves();
            clip.frameRate = FRAME_RATE;
            foreach (KeyValuePair<string, float[]> entry in values)
            {
                int count = entry.Value.Length;
                var curve = new AnimationCurve();
                for (int i = 0; i < count; i++) curve.AddKey(new Keyframe(i / FRAME_RATE, entry.Value[i]));
                for (int i = 0; i < count; i++) curve.SmoothTangents(i, 0f);
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), entry.Key), curve);
            }
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.stopTime = (values.First().Value.Length - 1) / FRAME_RATE;
            settings.loopTime = loops;
            settings.loopBlendOrientation = settings.loopBlendPositionY = settings.loopBlendPositionXZ = true; // baked into the pose
            settings.keepOriginalOrientation = settings.keepOriginalPositionY = settings.keepOriginalPositionXZ = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            if (isNew) AssetDatabase.CreateAsset(clip, path);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        /// <summary>Rebuilds the two climb states on the Base layer and adds their parameters. Leaves every other state alone.</summary>
        public static void BuildStates(AnimatorController controller, AnimationClip loop, AnimationClip top)
        {
            void Parameter(string name, AnimatorControllerParameterType type)
            {
                if (controller.parameters.All(p => p.name != name)) controller.AddParameter(name, type);
            }
            Parameter(HumanoidAnimationBridge.IS_CLIMBING_PARAM, AnimatorControllerParameterType.Bool);
            Parameter(HumanoidAnimationBridge.CLIMB_PHASE_PARAM, AnimatorControllerParameterType.Float);
            Parameter(HumanoidAnimationBridge.CLIMB_TOP_PARAM, AnimatorControllerParameterType.Float);

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState rest = machine.states.Select(c => c.state).FirstOrDefault(s => s.name == ActivityClipBuilder.REST_STATE)
                                 ?? throw new InvalidOperationException($"no '{ActivityClipBuilder.REST_STATE}' state on Base");
            void State(string name, AnimationClip clip, string timeParameter, Vector3 position)
            {
                foreach (ChildAnimatorState child in machine.states)
                    if (child.state.name == name) machine.RemoveState(child.state);
                AnimatorState state = machine.AddState(name, position);
                state.motion = clip;
                state.tag = UpperBodyWeight.FULL_BODY_TAG;
                state.writeDefaultValues = false;
                state.iKOnFeet = false;
                state.timeParameter = timeParameter;
                state.timeParameterActive = true;
                AnimatorStateTransition end = state.AddTransition(rest);
                end.AddCondition(AnimatorConditionMode.IfNot, 0f, HumanoidAnimationBridge.IS_CLIMBING_PARAM);
                end.hasExitTime = false;
                end.hasFixedDuration = true;
                end.duration = EXIT_SECONDS;
            }
            State(HumanoidAnimationBridge.CLIMB_LADDER_STATE, loop, HumanoidAnimationBridge.CLIMB_PHASE_PARAM, new Vector3(760f, -200f, 0f));
            State(HumanoidAnimationBridge.CLIMB_TOP_STATE, top, HumanoidAnimationBridge.CLIMB_TOP_PARAM, new Vector3(760f, -140f, 0f));
            EditorUtility.SetDirty(controller);
        }
    }
}
