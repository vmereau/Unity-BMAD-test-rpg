using System;
using System.Collections.Generic;
using System.IO;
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
    /// Builds the arena crowd's clips (spec-arena-fights-7-crowd) from the Mixamo clips in <see cref="FOLDER"/>, named
    /// <c>&lt;reaction&gt; &lt;what it does&gt;</c> (<c>watch</c>, <c>cheer</c>, <c>groan</c>): the gestures' import
    /// settings, and one UpperBody state <c>Crowd_&lt;clip&gt;</c> per clip in Humanoid_Template, tagged
    /// <see cref="UpperBodyWeight.GESTURE_TAG"/> so it plays like a talking gesture (arms only, the idle below). Which clip
    /// plays when is data (<see cref="CrowdSO"/>). Idempotent: only the <c>Crowd_</c> states are rebuilt.
    /// </summary>
    public static class CrowdClipBuilder
    {
        private const string TAG = "[CrowdClipBuilder]";
        public const string FOLDER = "Assets/_Game/Art/Characters/Humanoids/Animations/Crowd";
        private const string UPPER_BODY_LAYER = "UpperBody";
        private const string REST_STATE = "LockOn Locomotion";
        private const string CARRY_STATE = "CombatIdle";
        private const float COMBAT_EXIT_SECONDS = 0.25f;
        /// <summary>Seconds each state takes to leave at its end; matches <c>CrowdSO.clipBlendTime</c>'s default.</summary>
        public const float BLEND_SECONDS = 0.3f;
        private static readonly string[] Reactions = { "watch", "cheer", "groan" };

        [MenuItem("Tools/Characters/Build Crowd Clips")]
        private static void BuildFromMenu()
        {
            try { GameLog.Info(TAG, Build()); }
            catch (Exception exception) { GameLog.Error(TAG, exception.ToString()); }
        }

        /// <summary>Returns a summary; throws on a missing asset or a file name without a reaction word.</summary>
        public static string Build()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(HandPoseBuilder.CONTROLLER_PATH)
                             ?? throw new InvalidOperationException($"nothing at {HandPoseBuilder.CONTROLLER_PATH}");
            var avatar = AssetDatabase.LoadAllAssetsAtPath(DialogueGestureBuilder.AVATAR_PATH).OfType<Avatar>().FirstOrDefault()
                         ?? throw new InvalidOperationException($"no avatar in {DialogueGestureBuilder.AVATAR_PATH}");

            var clips = new List<AnimationClip>();
            foreach (string path in Directory.GetFiles(FOLDER, "*.fbx").Select(p => p.Replace('\\', '/')).OrderBy(p => p))
            {
                string name = Path.GetFileNameWithoutExtension(path);
                if (!Reactions.Contains(name.Split(' ')[0]))
                    throw new InvalidOperationException($"'{name}': the first word must be a reaction ({string.Join(", ", Reactions)})");
                DialogueGestureBuilder.ConfigureImport(path, name, avatar);
                clips.Add(DialogueGestureBuilder.LoadClip(path));
            }
            BuildStates(controller, clips, CrowdSO.STATE_PREFIX, -700f);
            AssetDatabase.SaveAssets();
            return "built " + string.Join(", ", clips.Select(c => $"{c.name} ({c.length:F1} s)"));
        }

        /// <summary>One UpperBody state per clip, played once over the idle; replaces the states of that prefix only.</summary>
        internal static void BuildStates(AnimatorController controller, List<AnimationClip> clips, string prefix, float column)
        {
            AnimatorStateMachine machine = controller.layers.First(l => l.name == UPPER_BODY_LAYER).stateMachine;
            AnimatorState rest = DialogueGestureBuilder.FindState(machine, REST_STATE);
            AnimatorState carry = DialogueGestureBuilder.FindState(machine, CARRY_STATE);
            foreach (ChildAnimatorState child in machine.states)
                if (child.state.name.StartsWith(prefix)) machine.RemoveState(child.state);

            for (int i = 0; i < clips.Count; i++)
            {
                AnimationClip clip = clips[i];
                if (clip.length <= 0f) throw new InvalidOperationException($"'{clip.name}' has no length: check its import");
                AnimatorState state = machine.AddState(prefix + clip.name, new Vector3(column, -280f + 60f * i, 0f));
                state.motion = clip;
                state.tag = UpperBodyWeight.GESTURE_TAG;
                state.writeDefaultValues = false;

                // A fight takes the arms over at once.
                AnimatorStateTransition fight = state.AddTransition(carry);
                fight.AddCondition(AnimatorConditionMode.If, 0f, "IsInCombat");
                fight.hasExitTime = false;
                fight.hasFixedDuration = true;
                fight.duration = COMBAT_EXIT_SECONDS;

                // Played once: it ends by itself.
                float blend = Mathf.Min(BLEND_SECONDS, clip.length * 0.5f);
                AnimatorStateTransition end = state.AddTransition(rest);
                end.hasExitTime = true;
                end.exitTime = 1f - blend / clip.length;
                end.hasFixedDuration = true;
                end.duration = blend;
            }
            EditorUtility.SetDirty(controller);
        }
    }
}
