using System.Linq;
using Game.Animations;
using Game.Core;
using Game.Dialogue;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>Dialogue gestures (spec-dialogue-talking-gestures): mood of a line, line state, decision, pick, built states.</summary>
    public class DialogueGestureTests
    {
        private const string CONTROLLER_PATH = "Assets/_Game/Art/Characters/Humanoids/Controllers/Humanoid_Template.controller";
        private const string STAGING_PATH = "Assets/_Game/Data/Config/DialogueStagingConfig.asset";

        [TearDown]
        public void TearDown() => DialogueStage.End();

        // ── Mood of a line ────────────────────────────────────────────────────

        [TestCase(DialogueMood.Neutral, BarkDelivery.Plain, DialogueMood.Neutral)]
        [TestCase(DialogueMood.Neutral, BarkDelivery.Whisper, DialogueMood.Neutral)]
        [TestCase(DialogueMood.Neutral, BarkDelivery.Shout, DialogueMood.Angry)]
        [TestCase(DialogueMood.Neutral, BarkDelivery.Threat, DialogueMood.Angry)]
        [TestCase(DialogueMood.Sad, BarkDelivery.Threat, DialogueMood.Sad)] // a mood somebody set wins
        public void Resolve_TakesTheDeliveryOnlyForANeutralLine(DialogueMood mood, BarkDelivery delivery, DialogueMood expected)
            => Assert.That(DialogueMoodRules.Resolve(mood, delivery), Is.EqualTo(expected));

        [Test]
        public void NodeWithoutAMood_IsNeutral_AndUnvoiced()
        {
            var node = ScriptableObject.CreateInstance<TextDialogueNode>();
            node.text = "Morning.";
            Assert.That(node.Spoken.Mood, Is.EqualTo(DialogueMood.Neutral));
            Assert.That(node.Spoken.IsVoiced, Is.False);
            Object.DestroyImmediate(node);
        }

        [Test]
        public void Spoken_CarriesMoodAndDelivery_OfAnUnvoicedNode()
        {
            var node = ScriptableObject.CreateInstance<TextDialogueNode>();
            node.text = "Get out.";
            var data = new SerializedObject(node);
            data.FindProperty("_mood").intValue = (int)DialogueMood.Afraid;
            data.FindProperty("_delivery").intValue = (int)BarkDelivery.Shout;
            data.ApplyModifiedPropertiesWithoutUndo();
            Assert.That(node.Spoken.Mood, Is.EqualTo(DialogueMood.Afraid));
            Assert.That(node.Spoken.Delivery, Is.EqualTo(BarkDelivery.Shout), "a Neutral shout must gesture without a voice");
            Object.DestroyImmediate(node);
        }

        // ── Line on screen ────────────────────────────────────────────────────

        [Test]
        public void Line_EndsWithItself_TheNextStage_AndTheSpeaker()
        {
            var speaker = new GameObject("speaker");
            DialogueStage.Begin(speaker.transform, null);
            Assert.That(DialogueStage.HasLine, Is.False, "topic list");

            DialogueStage.SayLine(DialogueMood.Sad);
            uint first = DialogueStage.LineSerial;
            Assert.That(DialogueStage.HasLine, Is.True);
            Assert.That(DialogueStage.LineMood, Is.EqualTo(DialogueMood.Sad));
            DialogueStage.SayLine(DialogueMood.Sad);
            Assert.That(DialogueStage.LineSerial, Is.Not.EqualTo(first), "the same mood twice is two lines");

            DialogueStage.ClearLine();
            Assert.That(DialogueStage.HasLine, Is.False);
            Assert.That(DialogueStage.IsStaged, Is.True);

            DialogueStage.SayLine(DialogueMood.Warm);
            DialogueStage.Begin(speaker.transform, null); // the trade window opened from the talk
            Assert.That(DialogueStage.HasLine, Is.False);

            DialogueStage.SayLine(DialogueMood.Warm);
            Object.DestroyImmediate(speaker);
            Assert.That(DialogueStage.HasLine, Is.False, "unloaded speaker");
        }

        // ── Decision ──────────────────────────────────────────────────────────

        private static GestureStep Next(bool hasLine = true, bool interrupted = false, bool newLine = true, bool playing = false,
            bool sameMood = false, bool nearlyOver = false, bool hasGesture = true, bool settled = true, bool facing = true, float waited = 0f)
            => DialogueGestureRules.Next(hasLine, interrupted, newLine, playing, sameMood, nearlyOver, hasGesture, settled, facing, waited, 0.5f);

        [Test] public void NewLine_Starts() => Assert.That(Next(), Is.EqualTo(GestureStep.Start));
        [Test] public void ServedLine_IsLeftAlone() => Assert.That(Next(newLine: false), Is.EqualTo(GestureStep.Idle));
        [Test] public void SkippedLine_SameMood_KeepsTheRunningGesture()
            => Assert.That(Next(playing: true, sameMood: true), Is.EqualTo(GestureStep.Keep));
        [Test] public void SameMood_AsTheGestureEnds_WaitsForItsOwn()
            => Assert.That(Next(playing: true, sameMood: true, nearlyOver: true), Is.EqualTo(GestureStep.Wait));
        [Test] public void OtherMood_StartsOverTheRunningGesture_EvenWhileTurning()
            => Assert.That(Next(playing: true, facing: false), Is.EqualTo(GestureStep.Start));
        [Test] public void OtherMood_WithoutAGesture_LetsGo()
            => Assert.That(Next(playing: true, hasGesture: false), Is.EqualTo(GestureStep.Release));
        [Test] public void MoodWithoutAGesture_IsServedByTheIdle()
            => Assert.That(Next(hasGesture: false), Is.EqualTo(GestureStep.Keep));
        [Test] public void NoLine_Releases()
        {
            Assert.That(Next(hasLine: false, playing: true), Is.EqualTo(GestureStep.Release));
            Assert.That(Next(hasLine: false), Is.EqualTo(GestureStep.Idle));
        }
        [Test] public void Interrupted_Releases_ThenWaitsOnlyForALineNotServed()
        {
            Assert.That(Next(interrupted: true, playing: true, newLine: false), Is.EqualTo(GestureStep.Release));
            Assert.That(Next(interrupted: true), Is.EqualTo(GestureStep.Wait));
            Assert.That(Next(interrupted: true, newLine: false), Is.EqualTo(GestureStep.Idle));
        }
        [Test] public void Turning_WaitsAtMostTheGivenTime()
        {
            Assert.That(Next(facing: false, waited: 0.4f), Is.EqualTo(GestureStep.WaitForTurn));
            Assert.That(Next(facing: false, waited: 0.5f), Is.EqualTo(GestureStep.Start));
        }
        [Test] public void BlendingBase_Waits_HoweverLong()
            => Assert.That(Next(settled: false, waited: 10f), Is.EqualTo(GestureStep.Wait));

        // ── Pick ──────────────────────────────────────────────────────────────

        private static DialogueGestureSetSO Set(params (DialogueMood mood, float reach)[] gestures)
        {
            var set = ScriptableObject.CreateInstance<DialogueGestureSetSO>();
            set.gestures = gestures.Select(g => new DialogueGestureSetSO.Gesture
                { mood = g.mood, reach = g.reach, clip = new AnimationClip() }).ToArray();
            return set;
        }

        [Test]
        public void Pick_NeverRepeats()
        {
            DialogueGestureSetSO set = Set((DialogueMood.Sad, 0.3f), (DialogueMood.Angry, 0.3f), (DialogueMood.Sad, 0.3f), (DialogueMood.Sad, 0.3f));
            for (int last = 0; last < 4; last++)
                for (float roll = 0f; roll <= 1f; roll += 0.1f)
                {
                    int pick = set.Pick(DialogueMood.Sad, 1f, 1f, last, roll);
                    Assert.That(pick, Is.Not.EqualTo(last).And.Not.EqualTo(1).And.GreaterThanOrEqualTo(0));
                }
            Assert.That(set.Pick(DialogueMood.Angry, 1f, 1f, 1, 0f), Is.EqualTo(-1), "the only one that fits doesn't repeat either");
            Assert.That(set.Pick(DialogueMood.Angry, 1f, 1f, 2, 0f), Is.EqualTo(1));
        }

        [Test]
        public void Pick_SkipsWhatReachesTooFar()
        {
            DialogueGestureSetSO set = Set((DialogueMood.Explain, 0.7f), (DialogueMood.Explain, 0.4f));
            Assert.That(set.Pick(DialogueMood.Explain, 1f, 0.5f, -1, 0f), Is.EqualTo(1), "wall");
            Assert.That(set.Pick(DialogueMood.Explain, 1f, 0.2f, -1, 0f), Is.EqualTo(-1), "wall too close");
            set.gestures[1].lowReach = 0.3f;
            Assert.That(set.Pick(DialogueMood.Explain, 0.35f, 1f, 1, 0f), Is.EqualTo(0), "hands pass over a counter");
            set.gestures[0].lowReach = 0.4f;
            Assert.That(set.Pick(DialogueMood.Explain, 0.35f, 1f, -1, 0f), Is.EqualTo(1), "they would go through it");
        }

        [Test]
        public void Effective_FallsBackToNeutral()
        {
            DialogueGestureSetSO set = Set((DialogueMood.Neutral, 0.3f), (DialogueMood.Sad, 0.3f));
            Assert.That(set.Effective(DialogueMood.Sad), Is.EqualTo(DialogueMood.Sad));
            Assert.That(set.Effective(DialogueMood.Warm), Is.EqualTo(DialogueMood.Neutral));
        }

        // ── Layer weight and built assets ─────────────────────────────────────

        [Test]
        public void UpperBodyWeight_GestureShows_UnlessTheBaseIsFullBody()
        {
            Assert.That(UpperBodyWeight.Target(false, false, false, upperIsGesture: true), Is.EqualTo(1f));
            Assert.That(UpperBodyWeight.Target(true, false, false, upperIsGesture: true), Is.EqualTo(0f));
        }

        [Test]
        public void EveryGesture_HasItsState_ThatEndsByItself_AndLeavesForAFight()
        {
            DialogueGestureSetSO set = AssetDatabase.LoadAssetAtPath<DialogueStagingConfigSO>(STAGING_PATH).gestures;
            Assert.That(set, Is.Not.Null, "DialogueStagingConfig.gestures");
            AnimatorControllerLayer layer = AssetDatabase.LoadAssetAtPath<AnimatorController>(CONTROLLER_PATH).layers[1];
            var states = layer.stateMachine.states.Select(c => c.state)
                .Where(s => s.name.StartsWith(DialogueGestureSetSO.STATE_PREFIX)).ToDictionary(s => s.name);
            Assert.That(states.Count, Is.EqualTo(set.gestures.Length));
            foreach (DialogueGestureSetSO.Gesture gesture in set.gestures)
            {
                AnimatorState state = states[DialogueGestureSetSO.STATE_PREFIX + gesture.clip.name];
                Assert.That(state.motion, Is.SameAs(gesture.clip));
                Assert.That(state.tag, Is.EqualTo(UpperBodyWeight.GESTURE_TAG));
                Assert.That(gesture.clip.isHumanMotion, Is.True);
                Assert.That(gesture.clip.isLooping, Is.False);
                Assert.That(gesture.reach, Is.GreaterThan(0.05f));
                Assert.That(gesture.lowReach, Is.InRange(0.05f, gesture.reach));
                Assert.That(state.transitions.Any(t => t.hasExitTime && t.conditions.Length == 0), Is.True, "ends by itself");
                Assert.That(state.transitions.Any(t => t.conditions.Any(c => c.parameter == "IsInCombat")), Is.True, "leaves for a fight");
            }
        }
    }
}
