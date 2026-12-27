using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Game.NPC;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Game.Editor.Characters
{
    /// <summary>
    /// Builds the moves of an NPC who stands with nothing to do (spec-npc-standing-idles) from the Mixamo clips in <see cref="FOLDER"/>: the
    /// gestures' import settings and one UpperBody state <c>Idle_&lt;clip&gt;</c> each, like the crowd's clips. Which ones play, and how
    /// often, is data (<see cref="NpcActivityCatalogSO.idleClips"/>). Idempotent: only the <c>Idle_</c> states are rebuilt.
    /// </summary>
    public static class IdleClipBuilder
    {
        private const string TAG = "[IdleClipBuilder]";
        public const string FOLDER = "Assets/_Game/Art/Characters/Humanoids/Animations/Idles";

        [MenuItem("Tools/Characters/Build Idle Clips")]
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
            var clips = new List<AnimationClip>();
            foreach (string path in Directory.GetFiles(FOLDER, "*.fbx").Select(p => p.Replace('\\', '/')).OrderBy(p => p))
            {
                DialogueGestureBuilder.ConfigureImport(path, Path.GetFileNameWithoutExtension(path), avatar);
                clips.Add(DialogueGestureBuilder.LoadClip(path));
            }
            CrowdClipBuilder.BuildStates(controller, clips, NpcActivityCatalogSO.IDLE_PREFIX, -1000f);
            AssetDatabase.SaveAssets();
            ActivityClipBuilder.RefreshOverrides(controller);
            return "built " + string.Join(", ", clips.Select(c => $"{c.name} ({c.length:F1} s)"));
        }
    }
}
