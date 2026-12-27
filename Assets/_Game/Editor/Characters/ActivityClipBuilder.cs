using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Animations;
using Game.Core;
using Game.NPC;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Game.Editor.Characters
{
    /// <summary>
    /// Builds the routine activity clips (spec-npc-activities-seats) from <see cref="FOLDER"/> (the loops at the top level;
    /// <c>Transitions/</c> holds the one-shots in <see cref="OneShots"/>): every <c>.fbx</c> (Mixamo, imported like the talking gestures but
    /// looping, cut into takes by <see cref="Takes"/>) and every <c>.anim</c> (stand-ins; one named like an FBX clip is
    /// skipped) becomes one Base-layer state <c>Activity_&lt;clip name&gt;</c> in
    /// Humanoid_Template, tagged <see cref="UpperBodyWeight.FULL_BODY_TAG"/>, looping, with no way in (the bridge crossfades
    /// in from code) and one way out: <c>InActivity</c> false → <c>LockOn Locomotion</c>. Which clip each activity plays is
    /// data (<see cref="NpcActivityCatalogSO"/>, <c>Seat._sitState</c>). Idempotent: only the <c>Activity_</c> states are rebuilt.
    /// </summary>
    public static class ActivityClipBuilder
    {
        private const string TAG = "[ActivityClipBuilder]";
        public const string FOLDER = "Assets/_Game/Art/Characters/Humanoids/Animations/Activities";
        public const string REST_STATE = "LockOn Locomotion";
        /// <summary>Seconds of the way back to locomotion once <c>InActivity</c> goes false.</summary>
        public const float EXIT_SECONDS = 0.4f;

        /// <summary>One looping state cut from a source FBX: frames at 30 fps, both included.</summary>
        public readonly struct Take
        {
            public readonly string name;
            public readonly int firstFrame, lastFrame;
            public Take(string name, int firstFrame, int lastFrame)
            {
                this.name = name;
                this.firstFrame = firstFrame;
                this.lastFrame = lastFrame;
            }
        }

        // Cuts measured on the hero avatar (hand / hip / feet positions, 2026-12-20). A file not listed = one take, whole clip.
        private static readonly Dictionary<string, Take[]> Takes = new Dictionary<string, Take[]>
        {
            // "Zombie Overhead Two-Hand Attack": one strike, back to its start pose (hands 3–5 cm off) — the second half idles.
            ["work pickaxe mining"] = new[] { new Take("work pickaxe mining", 0, 98) },
            // "Pick Fruit From Ground": the squatting part only (45 frames that meet within 20 cm over six bones).
            ["work harvest pick ground"] = new[] { new Take("work harvest pick ground", 110, 155) },
            // 44 s of sitting and talking: rest (hands on the knees) → talk → rest stretches.
            ["sit talking"] = new[]
            {
                new Take("sit talking 1", 60, 300),
                new Take("sit talking 2", 500, 710),
                new Take("sit talking 3", 702, 900),
            },
        };

        // State playback speed per take (labour pace); unlisted = 1.
        private static readonly Dictionary<string, float> Speeds = new Dictionary<string, float>
        {
            ["work chop wood"] = 0.65f, // "Great Sword Slash", 1.3 s: too fast for an axe
        };

        internal readonly struct OneShot
        {
            public readonly string file, state;
            public readonly int firstFrame, lastFrame; // 0, 0 = the whole take
            public readonly float speed;
            public readonly bool mirror;
            public readonly bool travels; // the body's travel is dropped from the pose: the game moves the root instead
            public OneShot(string file, string state, int firstFrame, int lastFrame, float speed, bool mirror, bool travels = false)
            {
                this.file = file;
                this.state = state;
                this.firstFrame = firstFrame;
                this.lastFrame = lastFrame;
                this.speed = speed;
                this.mirror = mirror;
                this.travels = travels;
            }
        }

        // Played once and held on their last frame until InActivity goes false (spec-door-and-seat-walk-up). Their timing on the
        // game side is WalkUpConfigSO's: change a cut or a speed here and that asset has to follow.
        internal static readonly OneShot[] OneShots =
        {
            // "Opening Door Inwards": the feet stand still over 45–93; the hand is at the handle at 57 and pushes from 79.
            new OneShot("open door inwards", "open door", 45, 93, 1.35f, false),
            new OneShot("open door inwards", "open door left", 45, 93, 1.35f, true),
            // The hips go 0.48 m back between 0.4 and 1.6 s while the feet stay: PlayerSeating slides the root on that curve.
            new OneShot("sit stand to sit", "stand to sit", 0, 0, 1f, false, travels: true),
        };

        [MenuItem("Tools/Characters/Build Activity Clips")]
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
            var avatar = AssetDatabase.LoadAllAssetsAtPath(DialogueGestureBuilder.AVATAR_PATH).OfType<Avatar>().FirstOrDefault()
                         ?? throw new InvalidOperationException($"no avatar in {DialogueGestureBuilder.AVATAR_PATH}");
            if (!AssetDatabase.IsValidFolder(FOLDER)) throw new InvalidOperationException($"no folder {FOLDER}");

            var clips = new List<AnimationClip>();
            var names = new HashSet<string>();
            foreach (string path in Directory.GetFiles(FOLDER, "*.fbx").Select(p => p.Replace('\\', '/')).OrderBy(p => p))
            {
                string name = Path.GetFileNameWithoutExtension(path);
                Take[] takes = Takes.TryGetValue(name, out Take[] cut) ? cut : null;
                ConfigureImport(path, name, takes, avatar);
                foreach (AnimationClip clip in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                             .Where(c => !c.name.StartsWith("__preview__")).OrderBy(c => c.name))
                {
                    clips.Add(clip);
                    names.Add(clip.name);
                }
            }
            // Stand-ins (.anim) until a real clip of that name lands.
            foreach (string path in Directory.GetFiles(FOLDER, "*.anim").Select(p => p.Replace('\\', '/')).OrderBy(p => p))
            {
                string name = Path.GetFileNameWithoutExtension(path);
                if (names.Contains(name))
                {
                    GameLog.Warn(TAG, $"'{name}': an FBX clip of that name exists — stand-in {path} skipped (delete it)");
                    continue;
                }
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path)
                           ?? throw new InvalidOperationException($"no clip in {path}");
                AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
                if (!settings.loopTime)
                {
                    settings.loopTime = true;
                    AnimationUtility.SetAnimationClipSettings(clip, settings);
                    EditorUtility.SetDirty(clip);
                }
                clips.Add(clip);
            }
            BuildStates(controller, clips, Speeds);
            BuildOneShots(controller, avatar);
            AssetDatabase.SaveAssets();
            RefreshOverrides(controller);
            return clips.Count == 0
                ? $"no clip in {FOLDER}: every Activity_ state removed"
                : "built " + string.Join(", ", clips.Select(c => $"{NpcActivityCatalogSO.STATE_PREFIX}{c.name} ({c.length:F1} s)"));
        }

        // One non-looping clip per source file, shared by a state and its mirror.
        private static void BuildOneShots(AnimatorController controller, Avatar avatar)
        {
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState rest = machine.states.Select(c => c.state).First(s => s.name == REST_STATE);
            for (int i = 0; i < OneShots.Length; i++)
            {
                OneShot shot = OneShots[i];
                string path = $"{FOLDER}/Transitions/{shot.file}.fbx";
                Take[] cut = shot.lastFrame > 0 ? new[] { new Take(shot.file, shot.firstFrame, shot.lastFrame) } : null;
                ConfigureImport(path, shot.file, cut, avatar, false, shot.travels);
                AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                                         .FirstOrDefault(c => !c.name.StartsWith("__preview__"))
                                     ?? throw new InvalidOperationException($"no clip in {path}");
                AddState(machine, rest, shot.state, clip, shot.speed, new Vector3(1300f, -200f + 60f * i, 0f)).mirror = shot.mirror;
            }
            EditorUtility.SetDirty(controller);
        }

        // An override controller keeps the old state machine in memory: without this the first Play after a build can't reach the
        // new states (NPCs with a meal in hand stood in a broken half pose on their benches).
        internal static void RefreshOverrides(AnimatorController controller)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AnimatorOverrideController", new[] { "Assets/_Game" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var over = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
                if (over != null && over.runtimeAnimatorController == controller) AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
        }

        // Humanoid through the hero avatar (as the talking gestures), root locked in place, looping; one clip per take.
        private static void ConfigureImport(string path, string name, Take[] takes, Avatar avatar, bool loop = true, bool travels = false)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter
                           ?? throw new InvalidOperationException($"nothing at {path}");
            ModelImporterClipAnimation template = importer.defaultClipAnimations.FirstOrDefault()
                                                  ?? throw new InvalidOperationException($"{path}: no animation");
            takes ??= new[] { new Take(name, Mathf.RoundToInt(template.firstFrame), Mathf.RoundToInt(template.lastFrame)) };
            var clips = new ModelImporterClipAnimation[takes.Length];
            for (int i = 0; i < takes.Length; i++)
            {
                var clip = new ModelImporterClipAnimation
                {
                    takeName = template.takeName,
                    name = takes[i].name,
                    firstFrame = takes[i].firstFrame,
                    lastFrame = takes[i].lastFrame,
                    loopTime = loop,
                    loopPose = loop,
                    lockRootRotation = true,
                    lockRootHeightY = true,
                    lockRootPositionXZ = !travels,
                    keepOriginalOrientation = true,
                    keepOriginalPositionY = true,
                    keepOriginalPositionXZ = loop, // a one-shot is cut out of a walk: centred on the body instead
                };
                clips[i] = clip;
            }
            bool done = importer.animationType == ModelImporterAnimationType.Human
                        && importer.avatarSetup == ModelImporterAvatarSetup.CopyFromOther && importer.sourceAvatar == avatar
                        && importer.clipAnimations.Length == clips.Length
                        && importer.clipAnimations.Zip(clips, Same).All(same => same);
            if (done) return;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = avatar;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        private static bool Same(ModelImporterClipAnimation a, ModelImporterClipAnimation b) =>
            a.name == b.name && Mathf.Approximately(a.firstFrame, b.firstFrame) && Mathf.Approximately(a.lastFrame, b.lastFrame)
            && a.loopTime == b.loopTime && a.loopPose == b.loopPose && a.lockRootRotation == b.lockRootRotation
            && a.lockRootHeightY == b.lockRootHeightY && a.lockRootPositionXZ == b.lockRootPositionXZ
            && a.keepOriginalOrientation == b.keepOriginalOrientation && a.keepOriginalPositionY == b.keepOriginalPositionY
            && a.keepOriginalPositionXZ == b.keepOriginalPositionXZ;

        /// <summary>
        /// Replaces the Base layer's <c>Activity_</c> states with one per clip (state name = prefix + clip name). Adds the
        /// <c>InActivity</c> bool when missing. Leaves every other state alone.
        /// </summary>
        public static void BuildStates(AnimatorController controller, IList<AnimationClip> clips,
            IReadOnlyDictionary<string, float> speeds = null)
        {
            if (!controller.parameters.Any(p => p.name == HumanoidAnimationBridge.IN_ACTIVITY_PARAM))
                controller.AddParameter(HumanoidAnimationBridge.IN_ACTIVITY_PARAM, AnimatorControllerParameterType.Bool);

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState rest = machine.states.Select(c => c.state).FirstOrDefault(s => s.name == REST_STATE)
                                 ?? throw new InvalidOperationException($"no '{REST_STATE}' state on Base");
            foreach (ChildAnimatorState child in machine.states)
                if (child.state.name.StartsWith(NpcActivityCatalogSO.STATE_PREFIX)) machine.RemoveState(child.state);

            for (int i = 0; i < clips.Count; i++)
            {
                AnimationClip clip = clips[i];
                if (clip == null || clip.length <= 0f) throw new InvalidOperationException($"clip {i} has no length: check its import");
                AddState(machine, rest, clip.name, clip, speeds != null && speeds.TryGetValue(clip.name, out float speed) ? speed : 1f,
                    new Vector3(1000f, -200f + 60f * i, 0f));
            }
            EditorUtility.SetDirty(controller);
        }

        private static AnimatorState AddState(AnimatorStateMachine machine, AnimatorState rest, string name, AnimationClip clip,
            float speed, Vector3 position)
        {
            AnimatorState state = machine.AddState(NpcActivityCatalogSO.STATE_PREFIX + name, position);
            state.motion = clip;
            state.tag = UpperBodyWeight.FULL_BODY_TAG;
            state.writeDefaultValues = false;
            state.iKOnFeet = false;
            state.speed = speed;

            AnimatorStateTransition end = state.AddTransition(rest);
            end.AddCondition(AnimatorConditionMode.IfNot, 0f, HumanoidAnimationBridge.IN_ACTIVITY_PARAM);
            end.hasExitTime = false;
            end.hasFixedDuration = true;
            end.duration = EXIT_SECONDS;
            return state;
        }
    }
}
