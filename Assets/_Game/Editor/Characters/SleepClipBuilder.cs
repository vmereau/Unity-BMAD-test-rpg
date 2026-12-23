using System;
using Game.Core;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Game.Editor.Characters
{
    /// <summary>
    /// Bakes the Mixamo <c>sleeping.fbx</c> into <c>Sleeping Level.anim</c>, the clip of the <c>Sleeping</c> state. The source
    /// lies on a slope, head down: heels 20 cm over a flat mattress and the head sunk in the pillow. The bake turns the whole
    /// body about its lying line, so every bed and <c>NpcSleepAnchor</c> stays a flat, upright pose.
    /// Idempotent: rewrites the <c>.anim</c> in place (GUID kept).
    /// </summary>
    public static class SleepClipBuilder
    {
        private const string TAG = "[SleepClipBuilder]";
        private const string ANIM = "Assets/_Game/Art/Characters/Humanoids/Animations/";
        public const string SOURCE = ANIM + "sleeping.fbx";
        public const string BAKED = ANIM + "Sleeping Level.anim";
        public const string STATE = "Sleeping";
        /// <summary>Feet down, head up, in degrees about the body's left-right axis (the head points along the root's −Z).</summary>
        public const float TILT = 9f;
        /// <summary>Height over the root of the axis it turns about, in body units: 0.94 m (the lie height) on the base hero.</summary>
        public const float PIVOT_HEIGHT = 0.894f;

        private static readonly string[] Axes = { "x", "y", "z", "w" };

        [MenuItem("Tools/Characters/Build Sleep Clip")]
        private static void BuildFromMenu()
        {
            try { GameLog.Info(TAG, Build()); }
            catch (Exception exception) { GameLog.Error(TAG, exception.ToString()); }
        }

        /// <summary>Bakes the clip and gives it to the state. Returns a summary; throws (nothing written) on a missing clip, curve or state.</summary>
        public static string Build()
        {
            AnimationClip source = BowClipWristBaker.LoadSource(SOURCE);
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(HandPoseBuilder.CONTROLLER_PATH);
            if (controller == null) throw new InvalidOperationException($"SleepClipBuilder: no controller at {HandPoseBuilder.CONTROLLER_PATH}");
            AnimatorState state = FindState(controller);
            AnimationCurve[] position = RootCurves(source, "RootT.", 3), rotation = RootCurves(source, "RootQ.", 4);

            AnimationClip baked = BowClipWristBaker.BakeAsset(source, BAKED, Array.Empty<(string, float)>(), out _);
            var newPosition = new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve() };
            var newRotation = new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve(), new AnimationCurve() };
            int frames = Mathf.RoundToInt(source.length * source.frameRate);
            for (int i = 0; i <= frames; i++)
            {
                float time = Mathf.Min(i / source.frameRate, source.length);
                var p = new Vector3(position[0].Evaluate(time), position[1].Evaluate(time), position[2].Evaluate(time));
                var q = new Quaternion(rotation[0].Evaluate(time), rotation[1].Evaluate(time), rotation[2].Evaluate(time), rotation[3].Evaluate(time));
                (p, q) = Level(p, q.normalized);
                for (int k = 0; k < 3; k++) newPosition[k].AddKey(time, p[k]);
                for (int k = 0; k < 4; k++) newRotation[k].AddKey(time, q[k]);
            }
            Write(baked, "RootT.", newPosition);
            Write(baked, "RootQ.", newRotation);
            EditorUtility.SetDirty(baked);
            if (state.motion != baked)
            {
                state.motion = baked;
                EditorUtility.SetDirty(state);
            }
            AssetDatabase.SaveAssets();
            return $"baked {baked.name}, state {STATE} plays it";
        }

        /// <summary>The body's pose (centre in body units, rotation) turned by <see cref="TILT"/> about the lying line.</summary>
        public static (Vector3 position, Quaternion rotation) Level(Vector3 position, Quaternion rotation)
        {
            var pivot = new Vector3(0f, PIVOT_HEIGHT, 0f);
            Quaternion tilt = Quaternion.Euler(TILT, 0f, 0f);
            return (pivot + tilt * (position - pivot), tilt * rotation);
        }

        private static AnimationCurve[] RootCurves(AnimationClip clip, string name, int count)
        {
            var curves = new AnimationCurve[count];
            for (int k = 0; k < count; k++)
            {
                curves[k] = AnimationUtility.GetEditorCurve(clip, BowClipWristBaker.MuscleBinding(name + Axes[k]));
                if (curves[k] == null) throw new InvalidOperationException($"SleepClipBuilder: {SOURCE} has no '{name}{Axes[k]}' curve");
            }
            return curves;
        }

        private static void Write(AnimationClip clip, string name, AnimationCurve[] curves)
        {
            for (int k = 0; k < curves.Length; k++)
                AnimationUtility.SetEditorCurve(clip, BowClipWristBaker.MuscleBinding(name + Axes[k]), curves[k]);
        }

        private static AnimatorState FindState(AnimatorController controller)
        {
            foreach (ChildAnimatorState child in controller.layers[0].stateMachine.states)
                if (child.state.name == STATE) return child.state;
            throw new InvalidOperationException($"SleepClipBuilder: no state {STATE} in the base layer");
        }
    }
}
