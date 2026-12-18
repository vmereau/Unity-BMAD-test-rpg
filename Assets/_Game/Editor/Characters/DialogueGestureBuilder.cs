using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Animations;
using Game.Core;
using Game.Dialogue;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Game.Editor.Characters
{
    /// <summary>
    /// Builds the dialogue gestures (spec-dialogue-talking-gestures) from the Mixamo clips in <see cref="FOLDER"/>, whose file
    /// names start with their <see cref="DialogueMood"/> ("explain two hands"): import settings, one UpperBody state per clip
    /// in Humanoid_Template (tag <see cref="UpperBodyWeight.GESTURE_TAG"/>), and the <see cref="DialogueGestureSetSO"/> with the
    /// measured reaches of each clip. A clip listed in <see cref="Fixes"/> is replaced by a corrected copy. Idempotent: only the
    /// <c>Gesture_</c> states are rebuilt, the set's tuning is kept.
    /// </summary>
    public static class DialogueGestureBuilder
    {
        private const string TAG = "[DialogueGestureBuilder]";
        public const string FOLDER = "Assets/_Game/Art/Characters/Humanoids/Animations/Gestures";
        public const string SET_PATH = "Assets/_Game/Data/Config/DialogueGestureSet.asset";
        private const string STAGING_PATH = "Assets/_Game/Data/Config/DialogueStagingConfig.asset";
        /// <summary>X Bot with skin: its avatar is the only right one for clips exported "Without Skin".</summary>
        public const string AVATAR_PATH = "Assets/_Game/Art/Characters/Humanoids/Animations/Idle.fbx";
        private const string UPPER_BODY_LAYER = "UpperBody";
        private const string REST_STATE = "LockOn Locomotion";
        private const string CARRY_STATE = "CombatIdle";
        private const float COMBAT_EXIT_SECONDS = 0.25f;
        private const float FINGERTIP = 0.025f; // m past the last finger joint
        private const float CLEARANCE = 0.02f;
        private const float MEASURE_STEP = 1f / 30f;
        private const string FIXED_FOLDER = FOLDER + "/Fixed";

        /// <summary>
        /// Clips that look wrong on our characters: the muscles whose name starts with the key keep this share of their
        /// movement away from the clip's first frame (1 = untouched). The corrected copy goes to <see cref="FIXED_FOLDER"/>.
        /// </summary>
        private static readonly Dictionary<string, (string muscle, float share)[]> Fixes = new()
        {
            // Folds in half sideways, and the dialogue camera follows the head down.
            ["sad rejected"] = new[]
            {
                ("Spine", 0.3f), ("Chest", 0.3f), ("UpperChest", 0.3f), ("Neck", 0.6f), ("Head Nod", 0.6f),
                ("Head Tilt", 0.25f), ("Head Turn", 0.3f),
            },
            // The hand on the heart goes into the chest.
            ["warm thankful"] = new[] { ("Right Forearm Stretch", 0.8f) },
        };

        [MenuItem("Tools/Characters/Build Dialogue Gestures")]
        private static void BuildFromMenu()
        {
            try { GameLog.Info(TAG, Build()); }
            catch (Exception exception) { GameLog.Error(TAG, exception.ToString()); }
        }

        /// <summary>Returns a summary; throws on a missing asset or a file name without a mood.</summary>
        public static string Build()
        {
            var controller = Load<AnimatorController>(HandPoseBuilder.CONTROLLER_PATH);
            var staging = Load<DialogueStagingConfigSO>(STAGING_PATH);
            var body = Load<GameObject>(AVATAR_PATH);
            var avatar = AssetDatabase.LoadAllAssetsAtPath(AVATAR_PATH).OfType<Avatar>().FirstOrDefault();
            if (avatar == null) throw new InvalidOperationException($"no avatar in {AVATAR_PATH}");

            var set = AssetDatabase.LoadAssetAtPath<DialogueGestureSetSO>(SET_PATH);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<DialogueGestureSetSO>();
                AssetDatabase.CreateAsset(set, SET_PATH);
            }

            var gestures = new List<DialogueGestureSetSO.Gesture>();
            foreach (string path in Directory.GetFiles(FOLDER, "*.fbx").Select(p => p.Replace('\\', '/')).OrderBy(p => p))
            {
                string name = Path.GetFileNameWithoutExtension(path);
                if (!char.IsLetter(name[0]) || !Enum.TryParse(name.Split(' ')[0], true, out DialogueMood mood))
                    throw new InvalidOperationException($"'{name}': the first word must be a mood ({string.Join(", ", Enum.GetNames(typeof(DialogueMood)))})");
                ConfigureImport(path, name, avatar);
                AnimationClip clip = Fix(LoadClip(path));
                (float reach, float lowReach) = MeasureReach(body, avatar, clip, set.counterHeight);
                gestures.Add(new DialogueGestureSetSO.Gesture { mood = mood, clip = clip, reach = reach, lowReach = lowReach });
            }
            string unusedFix = Fixes.Keys.FirstOrDefault(key => gestures.All(g => g.clip.name != key));
            if (unusedFix != null) throw new InvalidOperationException($"a fix is listed for '{unusedFix}', but no such clip is in {FOLDER}");
            set.gestures = gestures.ToArray();
            EditorUtility.SetDirty(set);
            if (staging.gestures == null)
            {
                staging.gestures = set;
                EditorUtility.SetDirty(staging);
            }
            BuildStates(controller, set);
            AssetDatabase.SaveAssets();
            return "built " + string.Join(", ", gestures.Select(g => $"{g.clip.name} ({g.mood}, {g.clip.length:F1} s, reach {g.reach:F2} m, low {g.lowReach:F2} m)"));
        }

        internal static void ConfigureImport(string path, string name, Avatar avatar)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            ModelImporterClipAnimation[] clips = importer.clipAnimations;
            bool done = importer.animationType == ModelImporterAnimationType.Human
                        && importer.avatarSetup == ModelImporterAvatarSetup.CopyFromOther && importer.sourceAvatar == avatar
                        && clips.Length == 1 && clips[0].name == name && !clips[0].loopTime && clips[0].lockRootRotation
                        && clips[0].lockRootHeightY && clips[0].lockRootPositionXZ;
            if (done) return;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = avatar;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            if (clips.Length == 0) clips = importer.defaultClipAnimations; // else a trim set by hand is kept
            if (clips.Length != 1) throw new InvalidOperationException($"{path}: {clips.Length} clips, expected 1");
            clips[0].name = name;
            clips[0].loopTime = false;
            clips[0].lockRootRotation = clips[0].lockRootHeightY = clips[0].lockRootPositionXZ = true;
            clips[0].keepOriginalOrientation = clips[0].keepOriginalPositionY = clips[0].keepOriginalPositionXZ = true;
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        private static AnimationClip Fix(AnimationClip source)
        {
            if (!Fixes.TryGetValue(source.name, out (string muscle, float share)[] fixes)) return source;
            AnimationClip copy = UnityEngine.Object.Instantiate(source);
            copy.name = source.name;
            foreach ((string muscle, float share) in fixes)
            {
                EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(copy).Where(b => b.propertyName.StartsWith(muscle)).ToArray();
                if (bindings.Length == 0) throw new InvalidOperationException($"'{source.name}': no muscle starts with '{muscle}'");
                foreach (EditorCurveBinding binding in bindings)
                {
                    AnimationCurve curve = AnimationUtility.GetEditorCurve(copy, binding);
                    Keyframe[] keys = curve.keys;
                    float first = keys[0].value;
                    for (int i = 0; i < keys.Length; i++)
                    {
                        keys[i].value = first + (keys[i].value - first) * share;
                        keys[i].inTangent *= share;
                        keys[i].outTangent *= share;
                    }
                    curve.keys = keys;
                    AnimationUtility.SetEditorCurve(copy, binding, curve);
                }
            }

            if (!AssetDatabase.IsValidFolder(FIXED_FOLDER)) AssetDatabase.CreateFolder(FOLDER, Path.GetFileName(FIXED_FOLDER));
            string path = $"{FIXED_FOLDER}/{source.name}.anim";
            var asset = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (asset == null)
            {
                AssetDatabase.CreateAsset(copy, path);
                return copy;
            }
            EditorUtility.CopySerialized(copy, asset); // same asset, same GUID
            UnityEngine.Object.DestroyImmediate(copy);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static (float any, float low) MeasureReach(GameObject body, Avatar avatar, AnimationClip clip, float counterHeight)
        {
            GameObject dummy = UnityEngine.Object.Instantiate(body);
            dummy.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                if (!dummy.TryGetComponent(out Animator animator)) animator = dummy.AddComponent<Animator>();
                animator.avatar = avatar;
                Transform[] joints = new[]
                {
                    HumanBodyBones.LeftHand, HumanBodyBones.LeftIndexDistal, HumanBodyBones.LeftMiddleDistal,
                    HumanBodyBones.RightHand, HumanBodyBones.RightIndexDistal, HumanBodyBones.RightMiddleDistal,
                }.Select(animator.GetBoneTransform).ToArray();
                float reach = 0f, low = 0f;
                for (float t = 0f; t <= clip.length; t += MEASURE_STEP)
                {
                    clip.SampleAnimation(dummy, t);
                    foreach (Transform joint in joints) // the dummy stands at the origin, facing +Z
                    {
                        Vector3 tip = joint.position + (joint.position - joint.parent.position).normalized * FINGERTIP;
                        reach = Mathf.Max(reach, tip.z + CLEARANCE);
                        if (tip.y < counterHeight) low = Mathf.Max(low, tip.z + CLEARANCE);
                    }
                }
                return (Mathf.Round(reach * 100f) / 100f, Mathf.Round(low * 100f) / 100f);
            }
            finally { UnityEngine.Object.DestroyImmediate(dummy); }
        }

        private static void BuildStates(AnimatorController controller, DialogueGestureSetSO set)
        {
            AnimatorStateMachine machine = controller.layers.First(l => l.name == UPPER_BODY_LAYER).stateMachine;
            AnimatorState rest = FindState(machine, REST_STATE), carry = FindState(machine, CARRY_STATE); // before removing anything
            foreach (ChildAnimatorState child in machine.states)
                if (child.state.name.StartsWith(DialogueGestureSetSO.STATE_PREFIX)) machine.RemoveState(child.state);

            for (int i = 0; i < set.gestures.Length; i++)
            {
                AnimationClip clip = set.gestures[i].clip;
                AnimatorState state = machine.AddState(DialogueGestureSetSO.STATE_PREFIX + clip.name, new Vector3(-420f, -280f + 60f * i, 0f));
                state.motion = clip;
                state.tag = UpperBodyWeight.GESTURE_TAG;
                state.writeDefaultValues = false;

                // A fight takes the arms over without waiting for the dialogue to let go.
                AnimatorStateTransition fight = state.AddTransition(carry);
                fight.AddCondition(AnimatorConditionMode.If, 0f, "IsInCombat");
                fight.hasExitTime = false;
                fight.hasFixedDuration = true;
                fight.duration = COMBAT_EXIT_SECONDS;

                // Played once: it ends by itself, even on an NPC nothing updates any more.
                float blend = Mathf.Min(set.blendTime, clip.length * 0.5f);
                AnimatorStateTransition end = state.AddTransition(rest);
                end.hasExitTime = true;
                end.exitTime = 1f - blend / clip.length;
                end.hasFixedDuration = true;
                end.duration = blend;
            }
            EditorUtility.SetDirty(controller);
        }

        internal static AnimatorState FindState(AnimatorStateMachine machine, string name) =>
            machine.states.Select(c => c.state).FirstOrDefault(s => s.name == name)
            ?? throw new InvalidOperationException($"no '{name}' state on {UPPER_BODY_LAYER}");

        internal static AnimationClip LoadClip(string path) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));

        private static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) is { } asset ? asset : throw new InvalidOperationException($"nothing at {path}");
    }
}
