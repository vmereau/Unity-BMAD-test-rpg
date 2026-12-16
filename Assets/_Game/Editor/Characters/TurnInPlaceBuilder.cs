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
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Game.Editor.Characters
{
    /// <summary>
    /// Builds the turns in place (spec-dialogue-turn-in-place) from the Mixamo clips in <see cref="FOLDER"/>: import settings
    /// (root rotation <b>not</b> baked into the pose, so the feet step relative to the root), a copy of each clip that steps on
    /// the spot, one Base state per clip in Humanoid_Template (1D tree on the spot → clip on
    /// <see cref="HumanoidAnimationBridge.TURN_AMOUNT_PARAM"/>, for the angles between), and the
    /// <see cref="TurnInPlaceSetSO"/> with each clip's measured angle and progress. Idempotent: only the <c>Turn_</c> states are
    /// rebuilt, the set's tuning is kept.
    /// </summary>
    public static class TurnInPlaceBuilder
    {
        private const string TAG = "[TurnInPlaceBuilder]";
        public const string FOLDER = "Assets/_Game/Art/Characters/Humanoids/Animations/Turning";
        public const string SET_PATH = "Assets/_Game/Data/Config/TurnInPlaceSet.asset";
        private const string STEP_FOLDER = FOLDER + "/Steps";
        public const string NPC_PREFAB_PATH = "Assets/_Game/Prefabs/Entities/Humanoids/NPC_base Variant.prefab";
        private const string REST_STATE = "LockOn Locomotion";
        private const float COMBAT_EXIT_SECONDS = 0.15f;
        private const float MEASURE_STEP = 1f / 60f;
        private const float MIN_CLIP_ANGLE = 20f; // less = not a turn, or the root rotation is baked

        [MenuItem("Tools/Characters/Build Turn In Place")]
        private static void BuildFromMenu()
        {
            try { GameLog.Info(TAG, Build()); }
            catch (Exception exception) { GameLog.Error(TAG, exception.ToString()); }
        }

        /// <summary>Returns a summary; throws on a missing asset or a clip that doesn't turn.</summary>
        public static string Build()
        {
            var controller = Load<AnimatorController>(HandPoseBuilder.CONTROLLER_PATH);
            var body = Load<GameObject>(DialogueGestureBuilder.AVATAR_PATH);
            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(DialogueGestureBuilder.AVATAR_PATH).OfType<Avatar>().FirstOrDefault();
            if (avatar == null) throw new InvalidOperationException($"no avatar in {DialogueGestureBuilder.AVATAR_PATH}");

            var set = AssetDatabase.LoadAssetAtPath<TurnInPlaceSetSO>(SET_PATH);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<TurnInPlaceSetSO>();
                AssetDatabase.CreateAsset(set, SET_PATH);
            }

            var turns = new List<TurnInPlaceSetSO.Turn>();
            foreach (string path in Directory.GetFiles(FOLDER, "*.fbx").Select(p => p.Replace('\\', '/')).OrderBy(p => p))
            {
                ConfigureImport(path, Path.GetFileNameWithoutExtension(path), avatar);
                AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
                (float angle, AnimationCurve progress) = Measure(body, avatar, clip);
                turns.Add(new TurnInPlaceSetSO.Turn { clip = clip, angle = angle, progress = progress });
            }
            if (turns.Count == 0) throw new InvalidOperationException($"no clip in {FOLDER}");
            set.turns = turns.ToArray();
            EditorUtility.SetDirty(set);
            BuildStates(controller, set);
            AssetDatabase.SaveAssets();
            AssignSet(set);
            return "built " + string.Join(", ", turns.Select(t => $"{t.clip.name} ({t.angle:F0}°, {t.clip.length:F2} s)"));
        }

        /// <summary>Gives the set to the driver every NPC inherits (<see cref="NPC_PREFAB_PATH"/>).</summary>
        public static void AssignSet(TurnInPlaceSetSO set)
        {
            var driver = Load<GameObject>(NPC_PREFAB_PATH).GetComponent<HumanoidAIAnimationDriver>();
            if (driver == null) throw new InvalidOperationException($"no HumanoidAIAnimationDriver on {NPC_PREFAB_PATH}");
            var serialized = new SerializedObject(driver);
            SerializedProperty field = serialized.FindProperty("_turnSet");
            if (field.objectReferenceValue == set) return;
            field.objectReferenceValue = set;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SavePrefabAsset(driver.gameObject);
        }

        private static void ConfigureImport(string path, string name, Avatar avatar)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            ModelImporterClipAnimation[] clips = importer.clipAnimations;
            bool done = importer.animationType == ModelImporterAnimationType.Human
                        && importer.avatarSetup == ModelImporterAvatarSetup.CopyFromOther && importer.sourceAvatar == avatar
                        && clips.Length == 1 && clips[0].name == name && !clips[0].loopTime && !clips[0].lockRootRotation
                        && clips[0].lockRootHeightY && clips[0].lockRootPositionXZ && clips[0].keepOriginalPositionY
                        && !clips[0].keepOriginalOrientation && !clips[0].keepOriginalPositionXZ;
            if (done) return;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = avatar;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            if (clips.Length == 0) clips = importer.defaultClipAnimations; // else a trim set by hand is kept
            if (clips.Length != 1) throw new InvalidOperationException($"{path}: {clips.Length} clips, expected 1");
            clips[0].name = name;
            clips[0].loopTime = false;
            clips[0].lockRootRotation = false;
            clips[0].lockRootHeightY = clips[0].lockRootPositionXZ = true;
            clips[0].keepOriginalPositionY = true;
            // Based upon the body, like Idle: "Original" leaves the stance up to 7° off the idle's, and the feet creep in each blend.
            clips[0].keepOriginalOrientation = clips[0].keepOriginalPositionXZ = false;
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        // Plays the clip on a dummy with root motion on: the angle it turns and how the turn spreads over its time.
        private static (float angle, AnimationCurve progress) Measure(GameObject body, Avatar avatar, AnimationClip clip)
        {
            GameObject dummy = UnityEngine.Object.Instantiate(body);
            dummy.hideFlags = HideFlags.HideAndDontSave;
            PlayableGraph graph = PlayableGraph.Create(TAG);
            try
            {
                if (!dummy.TryGetComponent(out Animator animator)) animator = dummy.AddComponent<Animator>();
                animator.avatar = avatar;
                animator.applyRootMotion = true;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                AnimationPlayableOutput.Create(graph, "pose", animator).SetSourcePlayable(AnimationClipPlayable.Create(graph, clip));
                graph.Play();
                graph.Evaluate(0f);

                int steps = Mathf.CeilToInt(clip.length / MEASURE_STEP);
                var yaws = new float[steps + 1];
                float last = dummy.transform.eulerAngles.y;
                for (int i = 1; i <= steps; i++)
                {
                    graph.Evaluate(clip.length / steps);
                    float yaw = dummy.transform.eulerAngles.y;
                    yaws[i] = yaws[i - 1] + Mathf.DeltaAngle(last, yaw);
                    last = yaw;
                }
                float angle = yaws[steps];
                if (Mathf.Abs(angle) < MIN_CLIP_ANGLE) throw new InvalidOperationException($"'{clip.name}' turns {angle:F0}° only");
                var progress = new AnimationCurve(yaws.Select((yaw, i) => new Keyframe((float)i / steps, yaw / angle)).ToArray());
                for (int i = 0; i <= steps; i++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(progress, i, AnimationUtility.TangentMode.Linear);
                    AnimationUtility.SetKeyRightTangentMode(progress, i, AnimationUtility.TangentMode.Linear);
                }
                return (Mathf.Round(angle * 10f) / 10f, progress);
            }
            finally
            {
                graph.Destroy();
                UnityEngine.Object.DestroyImmediate(dummy);
            }
        }

        // The clip's first frame held for its whole length, with the feet still lifted when the clip lifts them: blended with the
        // clip it gives a smaller turn with the same steps (held alone, the feet of a small turn skim the ground). Same length as
        // the clip, so the tree plays both in step. The feet follow their IK goals (Foot IK on the state).
        private static AnimationClip BuildStepOnTheSpot(AnimationClip source, float lift)
        {
            AnimationClip step = UnityEngine.Object.Instantiate(source);
            step.name = source.name + " step";
            Dictionary<string, AnimationCurve> curves = AnimationUtility.GetCurveBindings(source)
                .ToDictionary(b => b.propertyName, b => AnimationUtility.GetEditorCurve(source, b));
            foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(step))
                AnimationUtility.SetEditorCurve(step, binding,
                    AnimationCurve.Constant(0f, source.length, curves[binding.propertyName].Evaluate(0f)));
            LiftFoot(step, curves, "LeftFootT", source.length, lift);
            LiftFoot(step, curves, "RightFootT", source.length, lift);

            if (!AssetDatabase.IsValidFolder(STEP_FOLDER)) AssetDatabase.CreateFolder(FOLDER, Path.GetFileName(STEP_FOLDER));
            string path = $"{STEP_FOLDER}/{step.name}.anim";
            var asset = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (asset == null)
            {
                AssetDatabase.CreateAsset(step, path);
                return step;
            }
            EditorUtility.CopySerialized(step, asset); // same asset, same GUID
            UnityEngine.Object.DestroyImmediate(step);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        // A foot goal is stored relative to the body (RootT / RootQ): its height is read in the clip's own space, then added to the
        // held goal along the held body's "up".
        private static void LiftFoot(AnimationClip step, Dictionary<string, AnimationCurve> curves, string goal, float length, float lift)
        {
            string[] axes = { ".x", ".y", ".z" };
            Vector3 Vector(string name, float t) => new(curves[name + ".x"].Evaluate(t), curves[name + ".y"].Evaluate(t), curves[name + ".z"].Evaluate(t));
            Quaternion Body(float t) => new Quaternion(curves["RootQ.x"].Evaluate(t), curves["RootQ.y"].Evaluate(t),
                curves["RootQ.z"].Evaluate(t), curves["RootQ.w"].Evaluate(t)).normalized;
            float Height(float t) => (Vector("RootT", t) + Body(t) * Vector(goal, t)).y;

            Vector3 held = Vector(goal, 0f), up = Quaternion.Inverse(Body(0f)) * Vector3.up;
            float ground = Height(0f);
            int steps = Mathf.CeilToInt(length / MEASURE_STEP);
            var keys = new Keyframe[3][];
            for (int axis = 0; axis < 3; axis++) keys[axis] = new Keyframe[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float t = length * i / steps;
                Vector3 position = held + up * (Mathf.Max(0f, Height(t) - ground) * lift);
                for (int axis = 0; axis < 3; axis++) keys[axis][i] = new Keyframe(t, position[axis]);
            }
            for (int axis = 0; axis < 3; axis++)
            {
                var curve = new AnimationCurve(keys[axis]);
                for (int i = 0; i <= steps; i++) curve.SmoothTangents(i, 0f);
                AnimationUtility.SetEditorCurve(step, EditorCurveBinding.FloatCurve("", typeof(Animator), goal + axes[axis]), curve);
            }
        }

        private static void BuildStates(AnimatorController controller, TurnInPlaceSetSO set)
        {
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState rest = machine.states.Select(c => c.state).FirstOrDefault(s => s.name == REST_STATE)
                                 ?? throw new InvalidOperationException($"no '{REST_STATE}' state on the Base layer");
            // Before anything is removed: a clip that can't be built leaves the controller as it was.
            AnimationClip[] steps = set.turns.Select(t => BuildStepOnTheSpot(t.clip, set.smallTurnLift)).ToArray();
            EnsureFloat(controller, HumanoidAnimationBridge.TURN_AMOUNT_PARAM, 0f);
            EnsureFloat(controller, HumanoidAnimationBridge.TURN_SPEED_PARAM, 1f);
            foreach (ChildAnimatorState child in machine.states)
            {
                if (!child.state.name.StartsWith(TurnInPlaceSetSO.STATE_PREFIX)) continue;
                Motion old = child.state.motion;
                machine.RemoveState(child.state);
                if (old is BlendTree) UnityEngine.Object.DestroyImmediate(old, true); // no-op if the state took it along
            }

            for (int i = 0; i < set.turns.Length; i++)
            {
                AnimationClip clip = set.turns[i].clip;
                var tree = new BlendTree
                {
                    name = TurnInPlaceSetSO.STATE_PREFIX + clip.name,
                    hideFlags = HideFlags.HideInHierarchy,
                    blendType = BlendTreeType.Simple1D,
                    blendParameter = HumanoidAnimationBridge.TURN_AMOUNT_PARAM,
                    useAutomaticThresholds = false,
                };
                AssetDatabase.AddObjectToAsset(tree, controller);
                tree.AddChild(steps[i], 0f);
                tree.AddChild(clip, 1f);

                AnimatorState state = machine.AddState(tree.name, new Vector3(-420f, -280f + 60f * i, 0f));
                state.motion = tree;
                state.speedParameterActive = true;
                state.speedParameter = HumanoidAnimationBridge.TURN_SPEED_PARAM;
                state.iKOnFeet = true; // as LockOn Locomotion: the planted foot stays where the clip has it
                state.writeDefaultValues = rest.writeDefaultValues;

                AnimatorStateTransition fight = state.AddTransition(rest);
                fight.AddCondition(AnimatorConditionMode.If, 0f, "IsInCombat");
                fight.hasExitTime = false;
                fight.hasFixedDuration = true;
                fight.duration = COMBAT_EXIT_SECONDS;

                // Played once: it ends by itself, even on an NPC nothing updates any more. At the very end: the root turns
                // with the clip up to there, and blending out earlier would slide the feet.
                AnimatorStateTransition end = state.AddTransition(rest);
                end.hasExitTime = true;
                end.exitTime = 1f;
                end.hasFixedDuration = true;
                end.duration = set.blendOutTime;
                fight.interruptionSource = end.interruptionSource = TransitionInterruptionSource.Destination;
            }
            EditorUtility.SetDirty(controller);
        }

        private static void EnsureFloat(AnimatorController controller, string name, float value)
        {
            if (controller.parameters.Any(p => p.name == name)) return;
            controller.AddParameter(new AnimatorControllerParameter { name = name, type = AnimatorControllerParameterType.Float, defaultFloat = value });
        }

        private static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) is { } asset ? asset : throw new InvalidOperationException($"nothing at {path}");
    }
}
