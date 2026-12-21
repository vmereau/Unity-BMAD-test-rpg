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
    /// <see cref="LadderRules.TopStep"/> curve. The states run on motion time (<c>ClimbPhase</c>, <c>ClimbTop</c>), have no way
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
            Quaternion turn = Quaternion.Euler(0f, 180f, 0f);
            AnimationClip loop = Write(LOOP_CLIP, LoadClip(LOOP_SOURCE), 0, LOOP_FRAMES, true, scale, turn,
                t => LoopRoot + Vector3.up * (LOOP_HEIGHT * t));
            AnimationClip top = Write(TOP_CLIP, LoadClip(TOP_SOURCE), TOP_FIRST, TOP_LAST, false, scale, Quaternion.identity, t =>
            {
                LadderRules.TopStep(t, out float rise, out float forward);
                return TopRoot + new Vector3(0f, TOP_RISE * rise, TOP_FORWARD * forward);
            });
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
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            return $"built {LOOP_CLIP} ({loop.length:F2} s) and {TOP_CLIP} ({top.length:F2} s), human scale {scale:F3}";
        }

        private static AnimationClip LoadClip(string path) =>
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

        /// <summary>
        /// Frames <paramref name="first"/>..<paramref name="last"/> of <paramref name="source"/>, seen from a root that stands at
        /// <paramref name="root"/>(0..1) in the source's space, turned by <paramref name="turn"/>.
        /// </summary>
        private static AnimationClip Write(string path, AnimationClip source, int first, int last, bool loops, float scale,
            Quaternion turn, Func<float, Vector3> root)
        {
            int count = last - first + 1;
            var values = new Dictionary<EditorCurveBinding, float[]>();
            foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(source))
            {
                AnimationCurve curve = AnimationUtility.GetEditorCurve(source, binding);
                var samples = new float[count];
                for (int i = 0; i < count; i++) samples[i] = curve.Evaluate((first + i) / FRAME_RATE);
                values[binding] = samples;
            }
            float[] Root(string property) => values.FirstOrDefault(v => v.Key.propertyName == property).Value
                                             ?? throw new InvalidOperationException($"{source.name}: no {property} curve");
            float[] tx = Root("RootT.x"), ty = Root("RootT.y"), tz = Root("RootT.z");
            float[] qx = Root("RootQ.x"), qy = Root("RootQ.y"), qz = Root("RootQ.z"), qw = Root("RootQ.w");
            Quaternion unturn = Quaternion.Inverse(turn);
            for (int i = 0; i < count; i++)
            {
                Vector3 position = unturn * (new Vector3(tx[i], ty[i], tz[i]) * scale - root(i / (float)(count - 1))) / scale;
                Quaternion rotation = unturn * new Quaternion(qx[i], qy[i], qz[i], qw[i]);
                (tx[i], ty[i], tz[i]) = (position.x, position.y, position.z);
                (qx[i], qy[i], qz[i], qw[i]) = (rotation.x, rotation.y, rotation.z, rotation.w);
            }

            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            bool isNew = clip == null;
            if (isNew) clip = new AnimationClip();
            clip.ClearCurves();
            clip.frameRate = FRAME_RATE;
            foreach (KeyValuePair<EditorCurveBinding, float[]> entry in values)
            {
                var curve = new AnimationCurve();
                for (int i = 0; i < count; i++) curve.AddKey(new Keyframe(i / FRAME_RATE, entry.Value[i]));
                for (int i = 0; i < count; i++) curve.SmoothTangents(i, 0f);
                AnimationUtility.SetEditorCurve(clip, entry.Key, curve);
            }
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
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
