using System;
using System.Collections.Generic;
using Game.Animations;
using Game.Core;
using Game.Inventory;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Game.Editor.Characters
{
    /// <summary>
    /// Builds the <c>LeftArm</c> layer of Humanoid_Template (spec-sword-shield-take-combo): a left-arm-only
    /// <see cref="AvatarMask"/> (shoulder to hand, no fingers — the <c>LeftHand</c> layer owns them), one constant-muscle
    /// clip per <see cref="OffhandArmPose"/> other than None, and the layer itself (Override, weight 0, after the hand
    /// layers). <c>HandPoseDriver</c> steps the weight (<see cref="OffhandArmRule"/>) and writes the pose int that picks the
    /// state. Idempotent: the clip and mask are overwritten in place (GUIDs kept), the layer rebuilt at its index.
    /// The torch's muscle values are fitted on the Player rig over <c>sword and shield idle</c> (frame 0, the same pose as
    /// frame 0 of today's <c>sword shield idle calm</c>) by coordinate descent through
    /// a PlayableGraph (BAKE_RECIPES.md → Torch hold): hand at shoulder height, 0.40 m left / 0.26 m above / 0.14 m ahead of
    /// the chest bone, elbow out to the side, forearm 45° up, fist knuckles near vertical (torch upright). Idle and
    /// locomotion only: attacks release the layer (<see cref="OffhandArmRule"/>), no fixed pose clears the sword swings.
    /// </summary>
    public static class OffhandArmLayerBuilder
    {
        private const string TAG = "[OffhandArmLayerBuilder]";
        public const string FOLDER = "Assets/_Game/Art/Characters/Humanoids/Animations/OffhandPoses";
        public const string MASK_PATH = FOLDER + "/LeftArmMask.mask";
        public const string TORCH_CLIP_PATH = FOLDER + "/Torch Hold.anim";
        public const string TORCH_STATE = "TorchHold";
        public const string SHIELD_CLIP_PATH = FOLDER + "/Shield Low Ready.anim";
        public const string SHIELD_STATE = "ShieldLowReady";
        private const float POSE_TRANSITION_SECONDS = 0.12f; // as the hand layers
        private const float CLIP_LENGTH = 1f;

        /// <summary>Torch hold: left-arm muscles (humanoid units), constant over the clip. Refitted close to the same pose after the
        /// avatar's arm T-pose fix (spec-hero-avatar-arm-t-pose); an avatar change means fitting both tables again.</summary>
        public static readonly (string muscle, float value)[] TorchHold =
        {
            ("Left Shoulder Down-Up", -0.105f),
            ("Left Shoulder Front-Back", 0.001f),
            ("Left Arm Down-Up", -0.011f),
            ("Left Arm Front-Back", 0.317f),
            ("Left Arm Twist In-Out", 0.674f),
            ("Left Forearm Stretch", -0.547f),
            ("Left Forearm Twist In-Out", 0.644f),
            ("Left Hand Down-Up", -0.074f),
            ("Left Hand In-Out", 0.705f),
        };

        /// <summary>
        /// Shield low ready (spec-shield-grip-categories): fitted with <see cref="OffhandArmPoseFit"/> over
        /// <c>sword shield idle calm</c> (frame 0) for a shield on the forearm (<c>ShieldArchetypeSO</c>): the forearm level
        /// across the front at 1.17 m, the shield upright and facing the character's front. The wrist stays straight: it does
        /// not turn a forearm-mounted shield. One pose serves both shields. Changing a category's pose means fitting again.
        /// </summary>
        public static readonly (string muscle, float value)[] ShieldLowReady =
        {
            ("Left Shoulder Down-Up", 0.000f),
            ("Left Shoulder Front-Back", 0.000f),
            ("Left Arm Down-Up", 0.002f),
            ("Left Arm Front-Back", 0.226f),
            ("Left Arm Twist In-Out", -0.072f),
            ("Left Forearm Stretch", -0.340f),
            ("Left Forearm Twist In-Out", -1.063f),
            ("Left Hand Down-Up", 0.000f),
            ("Left Hand In-Out", 0.000f),
        };

        [MenuItem("Tools/Characters/Build Offhand Arm Layer")]
        private static void BuildFromMenu()
        {
            try { GameLog.Info(TAG, Build()); }
            catch (Exception exception) { GameLog.Error(TAG, exception.ToString()); }
        }

        /// <summary>Writes the mask and clip and rebuilds the layer. Returns a summary; throws on a missing controller or muscle.</summary>
        public static string Build()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(HandPoseBuilder.CONTROLLER_PATH);
            if (controller == null) throw new InvalidOperationException($"OffhandArmLayerBuilder: no controller at {HandPoseBuilder.CONTROLLER_PATH}");
            CheckMuscles();

            EnsureFolder(FOLDER);
            var mask = WriteMask();
            var torch = WriteClip(TORCH_CLIP_PATH, TorchHold);
            var shield = WriteClip(SHIELD_CLIP_PATH, ShieldLowReady);
            bool hasParam = false;
            foreach (var p in controller.parameters) hasParam |= p.name == OffhandArmRule.POSE_PARAM;
            if (!hasParam) controller.AddParameter(OffhandArmRule.POSE_PARAM, AnimatorControllerParameterType.Int);
            BuildLayer(controller, mask, new[]
            {
                (TORCH_STATE, OffhandArmPose.TorchHold, torch),
                (SHIELD_STATE, OffhandArmPose.ShieldLowReady, shield),
            });
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return $"built {OffhandArmRule.LAYER} layer (mask, {torch.name}, {shield.name})";
        }

        private static AvatarMask WriteMask()
        {
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(MASK_PATH);
            if (mask == null)
            {
                mask = new AvatarMask();
                AssetDatabase.CreateAsset(mask, MASK_PATH);
            }
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
                mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
            mask.transformCount = 0;
            EditorUtility.SetDirty(mask);
            return mask;
        }

        private static void CheckMuscles()
        {
            foreach (var pose in new[] { TorchHold, ShieldLowReady })
                foreach (var (muscle, _) in pose)
                    if (Array.IndexOf(HumanTrait.MuscleName, muscle) < 0)
                        throw new InvalidOperationException($"OffhandArmLayerBuilder: unknown muscle '{muscle}'");
        }

        /// <summary>Writes the two pose clips from the tables, for a change of values only: the controller is not touched.</summary>
        public static string WriteClips()
        {
            CheckMuscles();
            var torch = WriteClip(TORCH_CLIP_PATH, TorchHold);
            var shield = WriteClip(SHIELD_CLIP_PATH, ShieldLowReady);
            AssetDatabase.SaveAssetIfDirty(torch);
            AssetDatabase.SaveAssetIfDirty(shield);
            return $"wrote {torch.name}, {shield.name}";
        }

        private static AnimationClip WriteClip(string path, (string muscle, float value)[] muscles)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }
            clip.ClearCurves();
            clip.frameRate = 30f;
            foreach (var (muscle, value) in muscles)
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), muscle),
                    AnimationCurve.Constant(0f, CLIP_LENGTH, value));
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        // One state per pose, picked by the POSE_PARAM int from Any State; the first is the default (parameter 0 = None).
        private static void BuildLayer(AnimatorController controller, AvatarMask mask,
            (string state, OffhandArmPose pose, AnimationClip clip)[] poses)
        {
            // Rebuilt in place: a rebuild keeps the layer's index; a first build appends it after the hand layers.
            var layers = controller.layers;
            int index = -1;
            for (int i = layers.Length - 1; i >= 0; i--)
            {
                if (layers[i].name != OffhandArmRule.LAYER) continue;
                controller.RemoveLayer(i);
                index = i;
            }

            var sm = new AnimatorStateMachine { name = OffhandArmRule.LAYER, hideFlags = HideFlags.HideInHierarchy };
            AssetDatabase.AddObjectToAsset(sm, controller);
            for (int i = 0; i < poses.Length; i++)
            {
                var state = sm.AddState(poses[i].state, new Vector3(300f, 60f * i, 0f));
                state.motion = poses[i].clip;
                state.writeDefaultValues = false;
                if (i == 0) sm.defaultState = state;
                var transition = sm.AddAnyStateTransition(state);
                transition.AddCondition(AnimatorConditionMode.Equals, (int)poses[i].pose, OffhandArmRule.POSE_PARAM);
                transition.hasExitTime = false;
                transition.hasFixedDuration = true;
                transition.duration = POSE_TRANSITION_SECONDS;
                transition.canTransitionToSelf = false;
            }

            controller.AddLayer(new AnimatorControllerLayer
            {
                name = OffhandArmRule.LAYER,
                stateMachine = sm,
                avatarMask = mask,
                blendingMode = AnimatorLayerBlendingMode.Override,
                defaultWeight = 0f,
            });
            if (index < 0) return;
            var ordered = new List<AnimatorControllerLayer>(controller.layers);
            var added = ordered[ordered.Count - 1];
            ordered.RemoveAt(ordered.Count - 1);
            ordered.Insert(Mathf.Min(index, ordered.Count), added);
            controller.layers = ordered.ToArray();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }
    }
}
