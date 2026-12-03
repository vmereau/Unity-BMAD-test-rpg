using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Game.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Game.Editor.Characters
{
    /// <summary>
    /// Bakes the leg steps played under the sword's draw / sheathe when standing still (spec-sword-drawn-animation-polish):
    /// <c>Sword Draw Step.anim</c> (standing <c>Idle</c> → the sword idle's stance) and <c>Sword Sheathe Step.anim</c> (back).
    /// The two stances differ by ~0.4 m and ~55° on <b>both</b> feet with no root travel, so each clip is two steps: one foot
    /// lifts, moves and lands while the other stays planted, then the other. Built in the humanoid curves' own space, from
    /// frame 0 of the two idles: muscles and the body eased from one pose to the other, the foot goals (<c>LeftFootT/Q</c>,
    /// <c>RightFootT/Q</c>, stored relative to the body) rebuilt every frame from a path in the character's space. The states
    /// that play the clips have Foot IK on, so the feet follow the goals. Idempotent (GUIDs kept).
    /// </summary>
    public static class WeaponSwitchStepBaker
    {
        private const string TAG = "[WeaponSwitchStepBaker]";
        public const string STAND_SOURCE = "Assets/_Game/Art/Characters/Humanoids/Animations/Idle.fbx";
        public const string FOLDER = "Assets/_Game/Art/Characters/Humanoids/Animations/Combat/one handed/sword and shield/";
        public const string STANCE_SOURCE = FOLDER + "sword and shield idle (4).fbx";
        public const string DRAW_CLIP = FOLDER + "Sword Draw Step.anim";
        public const string SHEATHE_CLIP = FOLDER + "Sword Sheathe Step.anim";

        // Lengths at Animator speed 1, whole frames; the states run at WeaponSwitchSpeed (1.5): 0.44 s under the 0.51 s
        // draw, 0.49 s at the start of the 0.85 s sheathe.
        private const int DRAW_FRAMES = 20, SHEATHE_FRAMES = 22;
        public const float DRAW_LENGTH = DRAW_FRAMES / FRAME_RATE;       // 0.667 s
        public const float SHEATHE_LENGTH = SHEATHE_FRAMES / FRAME_RATE; // 0.733 s
        public const float LIFT_M = 0.08f;
        private const float FRAME_RATE = 30f;
        // Share of the clip each foot is in the air: first foot, then second; planted outside its window.
        private static readonly Vector2 FirstWindow = new Vector2(0.04f, 0.48f);
        private static readonly Vector2 SecondWindow = new Vector2(0.52f, 0.96f);

        private static readonly string[] QuaternionGroups = { "RootQ", "LeftFootQ", "RightFootQ", "LeftHandQ", "RightHandQ" };

        [MenuItem("Tools/Characters/Bake Weapon Switch Steps")]
        private static void BakeFromMenu()
        {
            try { GameLog.Info(TAG, Bake()); }
            catch (Exception exception) { GameLog.Error(TAG, exception.ToString()); }
        }

        /// <summary>Writes both clips. Returns a summary; throws on a missing source clip or curve.</summary>
        public static string Bake()
        {
            Pose stand = Pose.Read(LoadClip(STAND_SOURCE)), stance = Pose.Read(LoadClip(STANCE_SOURCE));
            foreach (string property in stand.Values.Keys) // before any clip is cleared
                if (!stance.Values.ContainsKey(property))
                    throw new InvalidOperationException($"WeaponSwitchStepBaker: '{property}' is keyed in {STAND_SOURCE} only");
            if (stand.Values.Count != stance.Values.Count)
                throw new InvalidOperationException("WeaponSwitchStepBaker: the two source clips key different curves");
            // Draw: the left foot goes forward first, then the right goes back. Sheathe: the same path in reverse.
            Write(DRAW_CLIP, stand, stance, DRAW_LENGTH, leftFirst: true);
            Write(SHEATHE_CLIP, stance, stand, SHEATHE_LENGTH, leftFirst: false);
            AssetDatabase.SaveAssets();
            return $"baked {DRAW_CLIP} ({DRAW_LENGTH:F2} s) and {SHEATHE_CLIP} ({SHEATHE_LENGTH:F2} s)";
        }

        public const string DRAW_STATE = "DrawStep_State";
        public const string SHEATHE_STATE = "SheatheStep_State";
        public const string LOCOMOTION_STATE = "LockOn Locomotion";
        private const string SPEED_PARAM = "WeaponSwitchSpeed";
        private const float ENTER_SECONDS = 0.08f, EXIT_SECONDS = 0.12f, MOVE_EXIT_SECONDS = 0.15f, MOVE_THRESHOLD = 0.05f;
        private const float EXIT_TIME = 0.9f;
        private const string SNEAK_STATE = "Stand To Sneak", SNEAK_PARAM = "IsSneaking";
        private const float SNEAK_EXIT_SECONDS = 0.16f; // as LockOn Locomotion → Stand To Sneak

        [MenuItem("Tools/Characters/Build Weapon Switch Step States")]
        private static void BuildStatesFromMenu()
        {
            try { GameLog.Info(TAG, BuildStates()); }
            catch (Exception exception) { GameLog.Error(TAG, exception.ToString()); }
        }

        /// <summary>
        /// Adds (or rebuilds) the Base Layer states that play the two clips in Humanoid_Template: entered from
        /// <c>LockOn Locomotion</c> on their own trigger, Foot IK on, speed × <c>WeaponSwitchSpeed</c>, back to
        /// <c>LockOn Locomotion</c> at the end or as soon as the character moves (as the sneak transition clips), to
        /// <c>Stand To Sneak</c> on <c>IsSneaking</c>. No tag:
        /// the UpperBody draw / sheathe arm must keep showing, and Any State (dodge, attack, stagger...) still interrupts.
        /// </summary>
        public static string BuildStates()
        {
            var controller = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(HandPoseBuilder.CONTROLLER_PATH);
            if (controller == null) throw new InvalidOperationException($"WeaponSwitchStepBaker: no controller at {HandPoseBuilder.CONTROLLER_PATH}");
            var machine = controller.layers[0].stateMachine;
            UnityEditor.Animations.AnimatorState locomotion = null;
            foreach (var child in machine.states) if (child.state.name == LOCOMOTION_STATE) locomotion = child.state;
            if (locomotion == null) throw new InvalidOperationException($"WeaponSwitchStepBaker: no '{LOCOMOTION_STATE}' state on the Base Layer");

            foreach (string trigger in new[] { Game.Animations.HumanoidAnimationBridge.DRAW_STEP_PARAM, Game.Animations.HumanoidAnimationBridge.SHEATHE_STEP_PARAM })
            {
                bool has = false;
                foreach (var p in controller.parameters) has |= p.name == trigger;
                if (!has) controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);
            }
            UnityEditor.Animations.AnimatorState sneak = null;
            foreach (var child in machine.states) if (child.state.name == SNEAK_STATE) sneak = child.state;
            if (sneak == null) throw new InvalidOperationException($"WeaponSwitchStepBaker: no '{SNEAK_STATE}' state on the Base Layer");
            BuildState(machine, locomotion, sneak, DRAW_STATE, DRAW_CLIP, Game.Animations.HumanoidAnimationBridge.DRAW_STEP_PARAM, new Vector3(520f, -160f, 0f));
            BuildState(machine, locomotion, sneak, SHEATHE_STATE, SHEATHE_CLIP, Game.Animations.HumanoidAnimationBridge.SHEATHE_STEP_PARAM, new Vector3(520f, -100f, 0f));
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return $"built {DRAW_STATE} and {SHEATHE_STATE}";
        }

        private static void BuildState(UnityEditor.Animations.AnimatorStateMachine machine, UnityEditor.Animations.AnimatorState locomotion,
            UnityEditor.Animations.AnimatorState sneak, string stateName, string clipPath, string trigger, Vector3 position)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null) throw new InvalidOperationException($"WeaponSwitchStepBaker: no clip at {clipPath} (bake first)");
            foreach (var child in machine.states)
                if (child.state.name == stateName) machine.RemoveState(child.state); // also drops the transitions into it

            var state = machine.AddState(stateName, position);
            state.motion = clip;
            state.iKOnFeet = true;
            state.writeDefaultValues = locomotion.writeDefaultValues;
            state.speedParameter = SPEED_PARAM;
            state.speedParameterActive = true;

            var enter = locomotion.AddTransition(state);
            enter.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0f, trigger);
            enter.hasExitTime = false;
            enter.hasFixedDuration = true;
            enter.duration = ENTER_SECONDS;

            // Sneak pressed during the step: crouch at once, as from locomotion.
            var crouch = state.AddTransition(sneak);
            crouch.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0f, SNEAK_PARAM);
            crouch.hasExitTime = false;
            crouch.hasFixedDuration = true;
            crouch.duration = SNEAK_EXIT_SECONDS;

            var done = state.AddTransition(locomotion);
            done.hasExitTime = true;
            done.exitTime = EXIT_TIME;
            done.hasFixedDuration = true;
            done.duration = EXIT_SECONDS;
            foreach (var (parameter, mode, threshold) in new[]
                     {
                         ("VelocityZ", UnityEditor.Animations.AnimatorConditionMode.Greater, MOVE_THRESHOLD),
                         ("VelocityZ", UnityEditor.Animations.AnimatorConditionMode.Less, -MOVE_THRESHOLD),
                         ("VelocityX", UnityEditor.Animations.AnimatorConditionMode.Greater, MOVE_THRESHOLD),
                         ("VelocityX", UnityEditor.Animations.AnimatorConditionMode.Less, -MOVE_THRESHOLD),
                     })
            {
                var moved = state.AddTransition(locomotion);
                moved.AddCondition(mode, threshold, parameter);
                moved.hasExitTime = false;
                moved.hasFixedDuration = true;
                moved.duration = MOVE_EXIT_SECONDS;
            }
        }

        /// <summary>
        /// Plays a clip on the Player rig with Foot IK on and returns, per foot: lift, the slide of the other foot while it is
        /// in the air, and how far it ends from the stance of <paramref name="endClipPath"/> (frame 0). Metres.
        /// </summary>
        public static string Measure(string clipPath, string startClipPath, string endClipPath)
        {
            var report = new StringBuilder();
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Player/Player.prefab"));
            go.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                foreach (var behaviour in go.GetComponentsInChildren<MonoBehaviour>(true)) behaviour.enabled = false;
                var controller = go.GetComponent<CharacterController>();
                if (controller != null) controller.enabled = false;
                var animator = go.GetComponentInChildren<Animator>();
                animator.applyRootMotion = false;
                animator.fireEvents = false;
                var feet = new[] { animator.GetBoneTransform(HumanBodyBones.LeftFoot), animator.GetBoneTransform(HumanBodyBones.RightFoot) };
                Func<AnimationClip, float, Vector3[]> sample = (clip, time) =>
                {
                    go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    var graph = PlayableGraph.Create("WeaponSwitchStepBaker");
                    try
                    {
                        var output = AnimationPlayableOutput.Create(graph, "out", animator);
                        var playable = AnimationClipPlayable.Create(graph, clip);
                        playable.SetApplyFootIK(true);
                        playable.SetTime(time);
                        output.SetSourcePlayable(playable);
                        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                        graph.Evaluate(0f);
                        return new[] { feet[0].position, feet[1].position, feet[0].forward, feet[1].forward };
                    }
                    finally { graph.Destroy(); }
                };
                AnimationClip step = LoadClip(clipPath);
                Vector3[] start = sample(LoadClip(startClipPath), 0f), end = sample(LoadClip(endClipPath), 0f);
                int frames = Mathf.RoundToInt(step.length * 60f);
                var path = new Vector3[frames + 1][];
                for (int f = 0; f <= frames; f++) path[f] = sample(step, step.length * f / frames);
                for (int foot = 0; foot < 2; foot++)
                {
                    int other = 1 - foot;
                    float lift = 0f, otherSlide = 0f;
                    int first = -1, last = -1;
                    float ground = Mathf.Min(path[0][foot].y, path[frames][foot].y);
                    for (int f = 0; f <= frames; f++)
                    {
                        float height = path[f][foot].y - Mathf.Lerp(path[0][foot].y, path[frames][foot].y, f / (float)frames);
                        lift = Mathf.Max(lift, path[f][foot].y - ground);
                        if (height > 0.02f) { if (first < 0) first = f; last = f; }
                    }
                    if (first >= 0)
                        for (int f = first; f <= last; f++)
                            otherSlide = Mathf.Max(otherSlide, Horizontal(path[f][other] - path[first][other]));
                    report.AppendLine(string.Format(CultureInfo.InvariantCulture,
                        "{0} foot: lift {1:F3}, in the air {2:F2}..{3:F2} s, other foot slides {4:F3} meanwhile, starts {5:F3} from the start stance, ends {6:F3} from the end stance (moved {7:F3})",
                        foot == 0 ? "left" : "right", lift, first < 0 ? 0f : step.length * first / frames, last < 0 ? 0f : step.length * last / frames,
                        otherSlide, (path[0][foot] - start[foot]).magnitude, (path[frames][foot] - end[foot]).magnitude,
                        Horizontal(path[frames][foot] - path[0][foot])));
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
            return report.ToString();
        }

        private static float Horizontal(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        private static AnimationClip LoadClip(string path)
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview")) return clip;
            throw new InvalidOperationException($"WeaponSwitchStepBaker: no clip in {path}");
        }

        private static void Write(string path, Pose from, Pose to, float length, bool leftFirst)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }
            clip.ClearCurves();
            clip.frameRate = FRAME_RATE;

            int frames = Mathf.RoundToInt(length * FRAME_RATE);
            var keys = new Dictionary<string, Keyframe[]>();
            foreach (string property in from.Values.Keys) keys[property] = new Keyframe[frames + 1];
            float liftNormalized = LIFT_M / from.HumanScale;
            Vector2 leftWindow = leftFirst ? FirstWindow : SecondWindow, rightWindow = leftFirst ? SecondWindow : FirstWindow;

            for (int f = 0; f <= frames; f++)
            {
                float time = f / FRAME_RATE, u = f / (float)frames, body = Mathf.SmoothStep(0f, 1f, u);
                Action<string, float> set = (property, value) => keys[property][f] = new Keyframe(time, value);

                foreach (var pair in from.Values)
                    if (!IsGrouped(pair.Key)) set(pair.Key, Mathf.Lerp(pair.Value, to.Values[pair.Key], body));
                Vector3 rootT = Vector3.Lerp(from.Vector("RootT"), to.Vector("RootT"), body);
                Quaternion rootQ = Quaternion.Slerp(from.Rotation("RootQ"), to.Rotation("RootQ"), body);
                SetVector(set, "RootT", rootT);
                SetRotation(set, "RootQ", rootQ);
                foreach (string hand in new[] { "LeftHand", "RightHand" })
                {
                    SetVector(set, hand + "T", Vector3.Lerp(from.Vector(hand + "T"), to.Vector(hand + "T"), body));
                    SetRotation(set, hand + "Q", Quaternion.Slerp(from.Rotation(hand + "Q"), to.Rotation(hand + "Q"), body));
                }
                // Feet: a path in the character's space, written back relative to this frame's body.
                foreach (bool left in new[] { true, false })
                {
                    string foot = left ? "LeftFoot" : "RightFoot";
                    Vector2 window = left ? leftWindow : rightWindow;
                    float air = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(window.x, window.y, u));
                    Vector3 world = Vector3.Lerp(from.FootPosition(foot), to.FootPosition(foot), air)
                                    + Vector3.up * (liftNormalized * Mathf.Sin(Mathf.PI * air));
                    Quaternion worldRotation = Quaternion.Slerp(from.FootRotation(foot), to.FootRotation(foot), air);
                    Quaternion inverse = Quaternion.Inverse(rootQ);
                    SetVector(set, foot + "T", inverse * (world - rootT));
                    SetRotation(set, foot + "Q", inverse * worldRotation);
                }
            }

            foreach (var pair in keys)
            {
                Keyframe[] k = pair.Value;
                if (IsQuaternion(pair.Key)) continue; // written below, with the sign kept continuous
                clip.SetCurve(string.Empty, typeof(Animator), pair.Key, Smooth(k));
            }
            foreach (string group in QuaternionGroups)
            {
                Keyframe[] x = keys[group + ".x"], y = keys[group + ".y"], z = keys[group + ".z"], w = keys[group + ".w"];
                for (int f = 1; f <= frames; f++)
                {
                    float dot = x[f].value * x[f - 1].value + y[f].value * y[f - 1].value + z[f].value * z[f - 1].value + w[f].value * w[f - 1].value;
                    if (dot >= 0f) continue;
                    x[f].value = -x[f].value; y[f].value = -y[f].value; z[f].value = -z[f].value; w[f].value = -w[f].value;
                }
                clip.SetCurve(string.Empty, typeof(Animator), group + ".x", Smooth(x));
                clip.SetCurve(string.Empty, typeof(Animator), group + ".y", Smooth(y));
                clip.SetCurve(string.Empty, typeof(Animator), group + ".z", Smooth(z));
                clip.SetCurve(string.Empty, typeof(Animator), group + ".w", Smooth(w));
            }

            // Root curves are the pose itself (as the sword idle: everything baked into the pose, on Original).
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = false;
            settings.loopBlendOrientation = true;
            settings.keepOriginalOrientation = true;
            settings.loopBlendPositionY = true;
            settings.keepOriginalPositionY = true;
            settings.loopBlendPositionXZ = true;
            settings.keepOriginalPositionXZ = true;
            settings.stopTime = length;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
        }

        private static AnimationCurve Smooth(Keyframe[] keys)
        {
            var curve = new AnimationCurve(keys);
            for (int i = 0; i < keys.Length; i++) curve.SmoothTangents(i, 0f);
            return curve;
        }

        private static bool IsQuaternion(string property)
        {
            foreach (string group in QuaternionGroups) if (property.StartsWith(group + ".")) return true;
            return false;
        }

        private static bool IsGrouped(string property) =>
            IsQuaternion(property) || property.StartsWith("RootT.") || property.StartsWith("LeftFootT.") || property.StartsWith("RightFootT.")
            || property.StartsWith("LeftHandT.") || property.StartsWith("RightHandT.");

        private static void SetVector(Action<string, float> set, string group, Vector3 v)
        {
            set(group + ".x", v.x); set(group + ".y", v.y); set(group + ".z", v.z);
        }

        private static void SetRotation(Action<string, float> set, string group, Quaternion q)
        {
            set(group + ".x", q.x); set(group + ".y", q.y); set(group + ".z", q.z); set(group + ".w", q.w);
        }

        /// <summary>Frame 0 of a humanoid clip as curve values, its root brought to what the clip's import settings play.</summary>
        private sealed class Pose
        {
            public readonly Dictionary<string, float> Values = new Dictionary<string, float>();
            public float HumanScale = 1f;

            public static Pose Read(AnimationClip clip)
            {
                var pose = new Pose();
                foreach (var binding in AnimationUtility.GetCurveBindings(clip))
                {
                    if (binding.type != typeof(Animator) || binding.path.Length > 0) continue;
                    pose.Values[binding.propertyName] = AnimationUtility.GetEditorCurve(clip, binding).Evaluate(0f);
                }
                foreach (string required in new[] { "RootT.x", "RootQ.w", "LeftFootT.x", "LeftFootQ.w", "RightFootT.x", "RightFootQ.w" })
                    if (!pose.Values.ContainsKey(required))
                        throw new InvalidOperationException($"WeaponSwitchStepBaker: {clip.name} has no {required} curve (not a humanoid clip?)");

                // Root rotation on Body Orientation / position on Center of Mass: the clip plays with its first frame's
                // yaw and XZ removed. Apply the same here so the baked clip can keep everything on Original.
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                Vector3 t = pose.Vector("RootT");
                Quaternion q = pose.Rotation("RootQ");
                if (!settings.keepOriginalPositionXZ) t = new Vector3(0f, t.y, 0f);
                if (!settings.keepOriginalOrientation)
                {
                    Vector3 forward = q * Vector3.forward;
                    Quaternion unturn = Quaternion.Euler(0f, -Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg, 0f);
                    q = unturn * q;
                    t = unturn * t;
                }
                SetVector((p, v) => pose.Values[p] = v, "RootT", t);
                SetRotation((p, v) => pose.Values[p] = v, "RootQ", q);

                var avatar = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Player/Player.prefab");
                var animator = avatar != null ? avatar.GetComponentInChildren<Animator>() : null;
                if (animator != null && animator.avatar != null) pose.HumanScale = animator.humanScale;
                return pose;
            }

            public Vector3 Vector(string group) => new Vector3(Values[group + ".x"], Values[group + ".y"], Values[group + ".z"]);

            public Quaternion Rotation(string group) =>
                new Quaternion(Values[group + ".x"], Values[group + ".y"], Values[group + ".z"], Values[group + ".w"]);

            /// <summary>Foot goal in the character's space (normalised units): the curves store it relative to the body.</summary>
            public Vector3 FootPosition(string foot) => Vector("RootT") + Rotation("RootQ") * Vector(foot + "T");

            public Quaternion FootRotation(string foot) => Rotation("RootQ") * Rotation(foot + "Q");
        }
    }
}
