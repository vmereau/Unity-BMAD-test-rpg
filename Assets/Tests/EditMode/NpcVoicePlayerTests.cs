using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Audio;
using Game.Core;
using Game.Dialogue;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// Edit Mode tests for <see cref="NpcVoicePlayer"/>: who is heard when several lines meet. Everything happens at one
    /// instant, so a line planned for later stays in the waiting list.
    /// </summary>
    public class NpcVoicePlayerTests
    {
        private const BindingFlags PRIVATE = BindingFlags.NonPublic | BindingFlags.Instance;
        private readonly List<Object> _created = new();
        private readonly List<SpeechBubbleRequest> _shown = new();
        private NpcVoicePlayer _player;
        private NpcVoiceConfigSO _config;
        private GameEventSO_SpeechRequest _speech;
        private GameEventSO_SpeechCut _cut;

        [SetUp]
        public void SetUp()
        {
            _config = Make<NpcVoiceConfigSO>();
            _config.gapMin = _config.gapMax = 0.5f;
            _speech = Make<GameEventSO_SpeechRequest>();
            _cut = Make<GameEventSO_SpeechCut>();
            var subtitles = Make<GameEventSO_SpeechBubbleRequest>();
            subtitles.AddListener(_shown.Add);

            var go = new GameObject("VoicePlayer");
            _created.Add(go);
            go.SetActive(false);
            _player = go.AddComponent<NpcVoicePlayer>();
            Set("_config", _config);
            Set("_onSpeechRequested", _speech);
            Set("_onSpeechCut", _cut);
            Set("_onSpeechBubbleRequested", subtitles);
            var ears = new GameObject("Listener");
            _created.Add(ears);
            Set("_listener", ears.AddComponent<AudioListener>()); // at the origin, whatever scene is open
            Call("Awake");
            Call("OnEnable");
        }

        [TearDown]
        public void TearDown()
        {
            Call("OnDisable");
            for (int i = _created.Count - 1; i >= 0; i--) Object.DestroyImmediate(_created[i]);
            _created.Clear();
            _shown.Clear();
        }

        private T Make<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            return asset;
        }

        private void Set(string field, object value) => typeof(NpcVoicePlayer).GetField(field, PRIVATE).SetValue(_player, value);
        private void Call(string method) => typeof(NpcVoicePlayer).GetMethod(method, PRIVATE).Invoke(_player, null);
        private int Waiting => ((ICollection)typeof(NpcVoicePlayer).GetField("_waiting", PRIVATE).GetValue(_player)).Count;
        private string[] Shown => _shown.Select(s => $"{s.speaker.name}:{s.text}").ToArray();

        // At this distance from the listener.
        private Transform Npc(string name, float distance)
        {
            var go = new GameObject(name);
            _created.Add(go);
            go.transform.position = Vector3.forward * distance;
            return go.transform;
        }

        private BarkSetSO Barks(params string[] lines)
        {
            var set = Make<BarkSetSO>();
            typeof(BarkSetSO).GetField("_entries", PRIVATE).SetValue(set,
                lines.Select((text, i) => new BarkLine { id = i + 1, text = text }).ToArray());
            return set;
        }

        private void Say(Transform npc, BarkSetSO barks, int priority = 0, bool story = false) =>
            _speech.Raise(new SpeechRequest { speaker = npc, barks = barks, priority = priority, story = story });

        [Test]
        public void Group_NearestSpeaksNow_TwoWait_TheRestAreSilent()
        {
            BarkSetSO set = Barks("A", "B", "C", "D", "E");
            foreach (float distance in new[] { 9f, 3f, 12f, 6f, 15f }) Say(Npc($"At{distance}", distance), set);
            Call("LateUpdate");
            Assert.AreEqual(1, _shown.Count);
            Assert.AreEqual("At3", _shown[0].speaker.name);
            Assert.AreEqual(2, Waiting);
        }

        [Test]
        public void SpeakersAlreadyTalking_AreSpacedLikeTheOthers()
        {
            Transform a = Npc("A", 1f), b = Npc("B", 2f), c = Npc("C", 3f);
            _config.gapMin = _config.gapMax = 0f; // all three talk
            BarkSetSO sneak = Barks("1", "2", "3"), thief = Barks("T1", "T2", "T3");
            foreach (Transform npc in new[] { a, b, c }) Say(npc, sneak);
            Call("LateUpdate");
            Assert.AreEqual(3, _shown.Count);

            _shown.Clear();
            _config.gapMin = _config.gapMax = 0.5f;
            foreach (Transform npc in new[] { a, b, c }) Say(npc, thief, 1);
            Call("LateUpdate");
            Assert.AreEqual(1, _shown.Count, "only one shout on this frame");
            Assert.AreEqual(2, Waiting);
        }

        [Test]
        public void MoreImportantBark_OpensANewGroup_AndDropsWaitingLines()
        {
            BarkSetSO sneak = Barks("1", "2", "3");
            for (int i = 0; i < 3; i++) Say(Npc($"Sneak{i}", 1f + i), sneak);
            Call("LateUpdate");
            Say(Npc("Witness", 10f), Barks("Thief!"), 1);
            Call("LateUpdate");
            Assert.AreEqual("Witness:Thief!", Shown.Last());
            Assert.AreEqual(0, Waiting);
        }

        [Test]
        public void LessImportantBark_NeverReplacesTheSpeakersLine()
        {
            Transform npc = Npc("A", 1f);
            Say(npc, Barks("Thief!"), 1);
            Call("LateUpdate");
            Say(npc, Barks("Hm."));
            Call("LateUpdate");
            CollectionAssert.AreEqual(new[] { "A:Thief!" }, Shown);
            Assert.AreEqual(0, Waiting);
        }

        [Test]
        public void StoryLine_CancelsItsSpeakersBarks_AndIsNotReplaced()
        {
            Transform first = Npc("A", 1f), guard = Npc("Guard", 1f);
            BarkSetSO sneak = Barks("1", "2", "3");
            Say(first, sneak, 1);
            Say(guard, sneak);
            Call("LateUpdate");
            Assert.AreEqual(1, Waiting);

            Say(guard, sneak); // this frame, before the story line
            Say(guard, Barks("Move."), story: true);
            Assert.AreEqual("Guard:Move.", Shown.Last());
            Say(guard, Barks("Thief!"), 9); // and after it
            Call("LateUpdate");
            Assert.AreEqual(0, Waiting);
            Assert.AreEqual("Guard:Move.", Shown.Last());
        }

        [Test]
        public void StoryLine_ReplacesAMoreImportantBark()
        {
            Transform guard = Npc("Guard", 1f);
            Say(guard, Barks("Thief!"), 9);
            Call("LateUpdate");
            Say(guard, Barks("Move."), story: true);
            Assert.AreEqual("Guard:Move.", Shown.Last());
        }

        [Test]
        public void TooFar_SaysNothing_AndTakesNoPlace()
        {
            BarkSetSO set = Barks("A", "B", "C", "D");
            for (int i = 0; i < 3; i++) Say(Npc($"Far{i}", 500f + i), set);
            Call("LateUpdate");
            Assert.IsEmpty(_shown);
            Assert.AreEqual(0, Waiting);
        }

        [Test]
        public void KnockedOut_LosesItsWaitingLine()
        {
            BarkSetSO set = Barks("A", "B");
            Say(Npc("A", 1f), set, 0);
            Transform second = Npc("B", 2f);
            Say(second, set, 0);
            Call("LateUpdate");
            Assert.AreEqual(1, Waiting);
            string waiting = _shown[0].speaker.name == "A" ? "B" : "A";
            _cut.Raise(new SpeechCut(SpeechCutKind.Everything, _created.OfType<GameObject>().First(g => g.name == waiting).transform));
            Assert.AreEqual(0, Waiting);
        }

        [Test]
        public void Dialogue_SilencesBarks_UntilItCloses()
        {
            Transform npc = Npc("A", 1f);
            _cut.Raise(new SpeechCut(SpeechCutKind.DialogueOpened));
            Say(npc, Barks("Hey."));
            Call("LateUpdate");
            Assert.IsEmpty(_shown);
            _cut.Raise(new SpeechCut(SpeechCutKind.DialogueClosed));
            Say(npc, Barks("Hey."));
            Call("LateUpdate");
            Assert.AreEqual(1, _shown.Count);
        }
    }
}
