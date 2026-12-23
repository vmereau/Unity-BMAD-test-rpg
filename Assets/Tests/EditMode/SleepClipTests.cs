using System.Linq;
using Game.Editor.Characters;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Tests.EditMode
{
    /// <summary>The sleep clip as saved, on the base hero: he lies flat, not head down on a slope with his feet in the air.</summary>
    public class SleepClipTests
    {
        private const string HERO = "Assets/_Game/Prefabs/Characters/Humanoid_BaseHero.prefab";

        [Test]
        public void TheSleepingState_PlaysTheLevelClip()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(HandPoseBuilder.CONTROLLER_PATH);
            Motion motion = controller.layers[0].stateMachine.states.Single(s => s.state.name == SleepClipBuilder.STATE).state.motion;
            Assert.AreEqual(SleepClipBuilder.BAKED, AssetDatabase.GetAssetPath(motion));
            Assert.IsTrue(motion.isLooping);
        }

        [Test]
        public void TheSleeper_LiesFlat_AlongTheRoot()
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(SleepClipBuilder.BAKED);
            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.NewPreviewScene();
            PlayableGraph graph = default;
            try
            {
                var hero = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(HERO), scene);
                foreach (MonoBehaviour behaviour in hero.GetComponentsInChildren<MonoBehaviour>(true)) behaviour.enabled = false;
                var animator = hero.GetComponentInChildren<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.applyRootMotion = false;
                AnimationClipPlayable playable = AnimationPlayableUtilities.PlayClip(animator, clip, out graph);
                playable.SetApplyFootIK(false);
                foreach (float time in new[] { 0.1f, 0.5f, 0.9f })
                {
                    playable.SetTime(time * clip.length);
                    graph.Evaluate(0f);
                    Vector3 At(HumanBodyBones bone) => animator.transform.InverseTransformPoint(animator.GetBoneTransform(bone).position);
                    Vector3 hips = At(HumanBodyBones.Hips), head = At(HumanBodyBones.Head);
                    Vector3 feet = (At(HumanBodyBones.LeftFoot) + At(HumanBodyBones.RightFoot)) / 2f;
                    string pose = $"at {time}: hips {hips}, head {head}, feet {feet}";
                    Assert.That(feet.y - hips.y, Is.InRange(-0.1f, -0.03f), "the heels rest on the mattress; " + pose);
                    Assert.That(head.y - hips.y, Is.InRange(-0.02f, 0.06f), "the head rests on the pillow; " + pose);
                    Assert.Less(Vector2.Angle(new Vector2(0f, -1f), new Vector2(head.x - feet.x, head.z - feet.z)), 4f, "the head points along -Z; " + pose);
                }
            }
            finally
            {
                if (graph.IsValid()) graph.Destroy();
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
