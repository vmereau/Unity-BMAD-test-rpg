using System.Collections.Generic;
using System.Reflection;
using Game.Core;
using Game.Dialogue;
using Game.Factions;
using Game.Quest;
using Game.World;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// Faction authoring surface (spec-faction-3-authoring-surface): computed faction facts, all-or-nothing act lists,
    /// join-chain closing, quest failure through the tag, and the dialogue gate.
    /// </summary>
    public class FactionAuthoringTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        private readonly List<Object> _created = new();
        private readonly HashSet<Fact> _trueFacts = new();
        private readonly List<FactionSO> _changes = new();

        private FactionSO _a, _b, _sub;
        private WorldFact _flipFact;
        private FactionPairRelation _ab;
        private FactionCatalogSO _catalog;
        private PlayerFactionState _state;

        private bool Read(Fact f) => _trueFacts.Contains(f);

        private T Make<T>() where T : ScriptableObject
        {
            var so = ScriptableObject.CreateInstance<T>();
            _created.Add(so);
            return so;
        }

        private static FactionRank Rank(string id, string previous = null) =>
            new FactionRank { rankId = id, title = id, previousRankId = previous };

        // Branched ladder: r1 → r2 → (r3a | r3b).
        private static List<FactionRank> Ladder() => new()
        {
            Rank("r1"), Rank("r2", "r1"), Rank("r3a", "r2"), Rank("r3b", "r2")
        };

        [SetUp]
        public void SetUp()
        {
            _trueFacts.Clear();
            _changes.Clear();
            _flipFact = Make<WorldFact>().Init("FactionAuthoringFlip");
            _a = Make<FactionSO>().InitPlayerFactionForTest("a", Ladder());
            _b = Make<FactionSO>().InitPlayerFactionForTest("b", Ladder());
            _sub = Make<FactionSO>().InitPlayerFactionForTest("sub", new List<FactionRank> { Rank("s1") }, parent: _a);
            _a.name = "A"; _b.name = "B"; _sub.name = "Sub";
            _ab = new FactionPairRelation { factionA = _a, factionB = _b };
            _catalog = Make<FactionCatalogSO>().Init(new List<FactionSO> { _a, _b, _sub }, new List<FactionPairRelation> { _ab });
            _state = new PlayerFactionState(_catalog, Read, f => _changes.Add(f));
        }

        [TearDown]
        public void TearDown()
        {
            SetWsmInstance(null);
            foreach (var o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private static List<FactionAct> Acts(params FactionAct[] acts) => new(acts);
        private FactionAct Join(FactionSO f, string rank = null) => new(FactionActKind.Join, f, rank);
        private FactionAct Leave(FactionSO f) => new(FactionActKind.Leave, f);

        // ── Facts ──────────────────────────────────────────────────────────────

        [Test]
        public void MemberFact_TrueWhileMember_AtAnyRank()
        {
            var fact = Make<FactionMemberFact>().Init(_a);
            Assert.IsFalse(fact.Evaluate(_state));
            Assert.IsTrue(_state.TryJoin(_a, "r2", out _));
            Assert.IsTrue(fact.Evaluate(_state));
            _state.Leave(_a);
            Assert.IsFalse(fact.Evaluate(_state), "Former member is not a member");
        }

        [Test]
        public void RankFact_MinimumTier_CountsEveryBranch_FalseWhenFormer()
        {
            var fact = Make<FactionRankFact>().Init(_a, 2);
            _state.TryJoin(_a, null, out _);
            Assert.IsFalse(fact.Evaluate(_state), "tier 1 < 2");
            _state.TrySetRank(_a, "r2", out _);
            Assert.IsTrue(fact.Evaluate(_state));
            _state.TrySetRank(_a, "r3b", out _);
            Assert.IsTrue(fact.Evaluate(_state), "a branch rank 3 is ≥ 2");
            _state.Leave(_a);
            Assert.IsFalse(fact.Evaluate(_state));
        }

        [Test]
        public void StandingFact_ReadsEffective_DerivedShunningCounts()
        {
            _ab.bShunsAMembers = new FactSwitch(true);
            var shunned = Make<FactionStandingFact>().Init(_b, FactionStanding.Shunned);
            var friendlyOrMember = Make<FactionStandingFact>().Init(_a, FactionStanding.Friendly, FactionStanding.Member);
            Assert.IsFalse(shunned.Evaluate(_state));
            Assert.IsFalse(friendlyOrMember.Evaluate(_state));
            _state.TryJoin(_a, null, out _);
            Assert.AreEqual(FactionStanding.Neutral, _state.GetEarned(_b), "earned stays Neutral");
            Assert.IsTrue(shunned.Evaluate(_state), "effective = derived Shunned");
            Assert.IsTrue(friendlyOrMember.Evaluate(_state));
        }

        [Test]
        public void FactProblems_ReportFactsThatCanNeverBeTrue()
        {
            Assert.IsNotNull(Make<FactionMemberFact>().Init(null).Problem());
            Assert.IsNotNull(Make<FactionRankFact>().Init(_a, 4).Problem(), "ladder goes to 3");
            Assert.IsNull(Make<FactionRankFact>().Init(_a, 3).Problem());
            Assert.IsNotNull(Make<FactionStandingFact>().Init(_a).Problem(), "empty standing set");
        }

        // ── Act lists ─────────────────────────────────────────────────────────

        [Test]
        public void TryApply_Join_AppliesAndRaisesOnce()
        {
            Assert.IsTrue(_state.TryApply(Acts(Join(_a)), out _));
            Assert.IsTrue(_state.IsMember(_a));
            CollectionAssert.AreEqual(new[] { _a }, _changes);
        }

        [Test]
        public void TryApply_JoinAtRank_UnknownRankRefusesTheBatch()
        {
            Assert.IsTrue(_state.TryApply(Acts(Join(_a, "r2")), out _));
            Assert.AreEqual(2, _state.GetRankTier(_a));
            Assert.IsFalse(_state.TryApply(Acts(Join(_b, "nope")), out var reason));
            StringAssert.Contains("nope", reason);
            Assert.IsFalse(_state.IsMember(_b));
        }

        [Test]
        public void TryApply_LaterActRefused_RollsBackEverything_NoEvent()
        {
            _state.TryJoin(_a, null, out _);
            _changes.Clear();
            // Leave A then join its sub-faction: the parent is no longer held → refused, A must stay a member.
            Assert.IsFalse(_state.TryApply(Acts(Leave(_a), Join(_sub)), out var reason));
            StringAssert.Contains("act 2", reason);
            Assert.IsTrue(_state.IsMember(_a));
            Assert.AreEqual(FactionStanding.Member, _state.GetEarned(_a));
            Assert.IsEmpty(_changes);
        }

        [Test]
        public void TryApply_LeaveWhenNotMember_IsRefused()
        {
            Assert.IsFalse(_state.TryApply(Acts(Leave(_a)), out var reason));
            StringAssert.Contains("not a member", reason);
            Assert.IsEmpty(_changes);
        }

        [Test]
        public void TryApply_SeveralActs_EachFactionRaisedOnce_AfterAll()
        {
            Assert.IsTrue(_state.TryApply(Acts(Join(_a), new FactionAct(FactionActKind.SetRank, _a, "r2"), Join(_sub)), out _));
            CollectionAssert.AreEqual(new[] { _a, _sub }, _changes);
            Assert.AreEqual(2, _state.GetRankTier(_a));
        }

        [Test]
        public void CanApply_ChangesNothing_RaisesNothing()
        {
            Assert.IsTrue(_state.CanApply(Acts(Join(_a))));
            Assert.IsFalse(_state.IsMember(_a));
            Assert.IsFalse(_state.CanApply(Acts(Join(_sub))), "sub-faction without parent");
            Assert.IsEmpty(_changes);
        }

        [Test]
        public void CanApply_ExclusiveRival_IsFalse()
        {
            _ab.exclusive = new FactSwitch(true);
            _state.TryJoin(_a, null, out _);
            Assert.IsFalse(_state.CanApply(Acts(Join(_b))));
            Assert.IsTrue(_state.CanApply(Acts(Leave(_a), Join(_b))), "leaving first makes the join possible");
            Assert.IsTrue(_state.IsMember(_a));
        }

        [Test]
        public void TryApply_SetStanding_ZeroFilledIsNeutral_RefusedOnMember()
        {
            Assert.AreEqual(FactionStanding.Neutral, new FactionAct().Standing, "an act added in the Inspector is never Hostile");
            Assert.IsTrue(_state.TryApply(Acts(new FactionAct(FactionActKind.SetStanding, _b, null, FactionActStanding.Friendly)), out _));
            Assert.AreEqual(FactionStanding.Friendly, _state.GetEarned(_b));
            _state.TryJoin(_a, null, out _);
            Assert.IsFalse(_state.TryApply(Acts(new FactionAct(FactionActKind.SetStanding, _a, null, FactionActStanding.Hostile)), out _));
            Assert.IsNotNull(FactionAct.Problem(new FactionAct(FactionActKind.SetStanding, _b, null, (FactionActStanding)7), _catalog));
        }

        [Test]
        public void TryApply_LeaveParentThenItsSubFaction_Succeeds()
        {
            _state.TryJoin(_a, null, out _);
            _state.TryJoin(_sub, null, out _);
            _changes.Clear();
            Assert.IsTrue(_state.TryApply(Acts(Leave(_a), Leave(_sub)), out var reason), reason);
            Assert.AreEqual(FactionStanding.FormerMember, _state.GetEarned(_sub));
            CollectionAssert.AreEqual(new[] { _a, _sub }, _changes);
        }

        [Test]
        public void FactKeys_FactionFactMatchesItsFactionChangeKey()
        {
            var member = Make<FactionMemberFact>().Init(_a);
            Assert.IsTrue(FactKeys.Matches(member, FactionFact.KeyFor(_a)));
            Assert.IsFalse(FactKeys.Matches(member, FactionFact.KeyFor(_b)));
            Assert.IsTrue(FactKeys.Matches(_flipFact, _flipFact.ToString()));
        }

        // ── Join chains ───────────────────────────────────────────────────────

        [Test]
        public void ExclusiveJoin_ClosesRivalChain_AndRaisesForIt()
        {
            _ab.exclusive = new FactSwitch(false, _flipFact, true);
            _trueFacts.Add(_flipFact);
            Assert.IsTrue(_state.TryApply(Acts(Join(_a)), out _));
            Assert.IsTrue(_state.IsJoinChainClosed(_b));
            Assert.IsFalse(_state.IsJoinChainClosed(_a));
            Assert.IsFalse(_state.IsJoinChainClosed(_sub), "parent chain is never exclusive");
            CollectionAssert.AreEqual(new[] { _a, _b }, _changes);
        }

        [Test]
        public void ClosedChain_NeverReopens_OnLeaveOrSwitchOff()
        {
            _ab.exclusive = new FactSwitch(false, _flipFact, true);
            _trueFacts.Add(_flipFact);
            _state.TryJoin(_a, null, out _);
            _state.Leave(_a);
            _trueFacts.Remove(_flipFact);
            Assert.IsTrue(_state.IsJoinChainClosed(_b));
        }

        [Test]
        public void NonExclusiveJoin_ClosesNothing()
        {
            _state.TryJoin(_a, null, out _);
            Assert.IsFalse(_state.IsJoinChainClosed(_b));
        }

        [Test]
        public void RefusedBatch_DoesNotCloseChains()
        {
            _ab.exclusive = new FactSwitch(true);
            Assert.IsFalse(_state.TryApply(Acts(Join(_a), Join(_b, "nope")), out _));
            Assert.IsFalse(_state.IsJoinChainClosed(_b));
        }

        [Test]
        public void ClosedChain_SurvivesCaptureRestore_OldSavesHaveNone()
        {
            _ab.exclusive = new FactSwitch(true);
            _state.TryJoin(_a, null, out _);
            var data = _state.Capture();
            var restored = new PlayerFactionState(_catalog, Read, f => _changes.Add(f));
            _changes.Clear();
            restored.Restore(data);
            Assert.IsTrue(restored.IsJoinChainClosed(_b));
            Assert.IsEmpty(_changes);

            foreach (var r in data.records) r.joinChainClosed = false; // a save from before this story
            restored.Restore(data);
            Assert.IsFalse(restored.IsJoinChainClosed(_b));
        }

        // ── Through WorldStateManager (facts, events, quests, dialogue) ─────────

        private static void SetWsmInstance(WorldStateManager wsm) =>
            typeof(WorldStateManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, wsm);

        private (WorldStateManager wsm, List<string> keys) BuildWsm()
        {
            var go = new GameObject("FactionAuthoringWsm");
            go.SetActive(false);
            _created.Add(go);
            var wsm = go.AddComponent<WorldStateManager>();
            typeof(WorldStateManager).GetField("_factionCatalog", Private).SetValue(wsm, _catalog);
            var factEvent = Make<GameEventSO_Fact>();
            typeof(WorldStateManager).GetField("_onFactChanged", Private).SetValue(wsm, factEvent);
            var keys = new List<string>();
            factEvent.AddListener(d => keys.Add(d.key));
            SetWsmInstance(wsm);
            return (wsm, keys);
        }

        [Test]
        public void Wsm_GetFact_EvaluatesFactionFacts_SetFactRefused()
        {
            var (wsm, _) = BuildWsm();
            var member = Make<FactionMemberFact>().Init(_a);
            Assert.IsFalse(wsm.GetFact(member));
            wsm.SetFact(member, true);
            Assert.IsFalse(wsm.GetFact(member), "computed: not writable");
            wsm.Factions.TryApply(Acts(Join(_a)), out _);
            Assert.IsTrue(wsm.GetFact(member));
        }

        [Test]
        public void Wsm_FactionChange_RaisesOnFactChanged_PerFaction()
        {
            _ab.exclusive = new FactSwitch(true);
            var (wsm, keys) = BuildWsm();
            wsm.Factions.TryApply(Acts(Join(_a)), out _);
            CollectionAssert.AreEqual(new[] { FactionFact.KeyFor(_a), FactionFact.KeyFor(_b) }, keys);
            keys.Clear();
            wsm.Factions.TryApply(Acts(Join(_b)), out _); // refused (exclusive)
            Assert.IsEmpty(keys);
        }

        private QuestSO TaggedQuest(WorldFact start, WorldFact done)
        {
            var quest = Make<QuestSO>();
            quest.questId = "Tagged";
            quest.startPart = new QuestPart { fact = start, entry = "start" };
            quest.completedParts.Add(new QuestPart { fact = done, entry = "done" });
            quest.joinChainOf = _b;
            quest.joinChainClosedEntry = "You joined their rivals.";
            return quest;
        }

        [Test]
        public void TaggedQuest_FailsWhenChainCloses_StartedOrNot_CompletionWins()
        {
            _ab.exclusive = new FactSwitch(true);
            var (wsm, _) = BuildWsm();
            var start = Make<WorldFact>().Init("tagged.start");
            var done = Make<WorldFact>().Init("tagged.done");
            var quest = TaggedQuest(start, done);
            var failedFact = Make<QuestFact>().Init(quest, QuestState.IsFailed);

            Assert.IsFalse(quest.IsFailed);
            wsm.Factions.TryApply(Acts(Join(_a)), out _);
            Assert.IsFalse(quest.IsStarted);
            Assert.IsTrue(quest.IsFailed, "not started: failed, so the offer's invalidation closes it");
            Assert.IsTrue(wsm.GetFact(failedFact));

            wsm.SetFact(start, true);
            Assert.IsTrue(quest.IsFailed, "in progress: failed");
            wsm.SetFact(done, true);
            Assert.IsFalse(quest.IsFailed, "completion wins");
        }

        [Test]
        public void UntaggedQuest_NeverFailsFromAJoin()
        {
            _ab.exclusive = new FactSwitch(true);
            var (wsm, _) = BuildWsm();
            var quest = TaggedQuest(Make<WorldFact>().Init("u.start"), Make<WorldFact>().Init("u.done"));
            quest.joinChainOf = null;
            wsm.Factions.TryApply(Acts(Join(_a)), out _);
            Assert.IsFalse(quest.IsFailed);
        }

        [Test]
        public void Dialogue_RefusedActs_DisableTheChoice_AndApplyNothing()
        {
            _ab.exclusive = new FactSwitch(true);
            var (wsm, _) = BuildWsm();
            wsm.Factions.TryApply(Acts(Join(_a)), out _);

            var go = new GameObject("FactionAuthoringDialogue");
            go.SetActive(false);
            _created.Add(go);
            var dialogue = go.AddComponent<DialogueSystem>();
            var fact = Make<DialogueFact>().Init("faction.joinB");
            var choice = new ChoiceOption { text = "Join B", dialogueFact = fact, factionActs = new[] { Join(_b) } };

            Assert.IsFalse(dialogue.CanApplyFactionActs(choice));
            Assert.IsFalse(dialogue.SelectChoice(choice));
            Assert.IsFalse(wsm.GetFact(fact), "the choice's fact is not recorded");
            Assert.IsFalse(wsm.Factions.IsMember(_b));

            Assert.IsTrue(dialogue.CanApplyFactionActs(new ChoiceOption { text = "plain" }), "no acts = always allowed");
        }

        [Test]
        public void QuestLog_FailedTab_HidesUnstartedClosedChain_ShowsStartedOne()
        {
            _ab.exclusive = new FactSwitch(true);
            var (wsm, _) = BuildWsm();
            var start = Make<WorldFact>().Init("log.start");
            var quest = TaggedQuest(start, Make<WorldFact>().Init("log.done"));
            wsm.Factions.TryApply(Acts(Join(_a)), out _);
            Assert.IsFalse(Game.UI.QuestListPanelUI.IsInTab(quest, Game.UI.QuestTab.Failed), "never started: not in the log");
            wsm.SetFact(start, true);
            Assert.IsTrue(Game.UI.QuestListPanelUI.IsInTab(quest, Game.UI.QuestTab.Failed));
            Assert.IsFalse(Game.UI.QuestListPanelUI.IsInTab(quest, Game.UI.QuestTab.Started));
        }

        [Test]
        public void QuestLog_FailedTab_HidesAnyQuestFailedBeforeItStarted()
        {
            var (wsm, _) = BuildWsm();
            var start = Make<WorldFact>().Init("plain.start");
            var fail = Make<WorldFact>().Init("plain.fail");
            var quest = Make<QuestSO>();
            quest.questId = "Plain";
            quest.startPart = new QuestPart { fact = start, entry = "start" };
            quest.failedParts.Add(new QuestPart { fact = fail, entry = "giver dead" });
            wsm.SetFact(fail, true);
            Assert.IsTrue(quest.IsFailed);
            Assert.IsFalse(Game.UI.QuestListPanelUI.IsInTab(quest, Game.UI.QuestTab.Failed), "never offered: not in the log");
            wsm.SetFact(start, true);
            Assert.IsTrue(Game.UI.QuestListPanelUI.IsInTab(quest, Game.UI.QuestTab.Failed));
        }

        [Test]
        public void Dialogue_AllowedActs_JoinThenRecordTheChoiceFact()
        {
            var (wsm, _) = BuildWsm();
            var go = new GameObject("FactionAuthoringDialogueOk");
            go.SetActive(false);
            _created.Add(go);
            var dialogue = go.AddComponent<DialogueSystem>();
            var fact = Make<DialogueFact>().Init("faction.joinA");
            var choice = new ChoiceOption { text = "Join A", dialogueFact = fact, factionActs = new[] { Join(_a) } };

            Assert.IsTrue(dialogue.SelectChoice(choice));
            Assert.IsTrue(wsm.Factions.IsMember(_a));
            Assert.IsTrue(wsm.GetFact(fact));
        }

        [Test]
        public void RewardActs_ApplyAllOrNothing()
        {
            var (wsm, _) = BuildWsm();
            var apply = typeof(Game.Progression.PlayerRewards).GetMethod("ApplyFactionActs", BindingFlags.Static | BindingFlags.NonPublic);
            var actsField = typeof(Game.Progression.PlayerRewardSO).GetField("_factionActs", Private);

            var refused = Make<Game.Progression.PlayerRewardSO>();
            actsField.SetValue(refused, Acts(Join(_a), Join(_sub, "nope")));
            apply.Invoke(null, new object[] { refused });
            Assert.IsFalse(wsm.Factions.IsMember(_a), "refused list: nothing applied");

            var ok = Make<Game.Progression.PlayerRewardSO>();
            actsField.SetValue(ok, Acts(Join(_a), Join(_sub)));
            apply.Invoke(null, new object[] { ok });
            Assert.IsTrue(wsm.Factions.IsMember(_a));
            Assert.IsTrue(wsm.Factions.IsMember(_sub));
        }

        [Test]
        public void TryApply_ThrowingAct_RollsBack()
        {
            var throwingState = new PlayerFactionState(_catalog, f => throw new System.InvalidOperationException("boom"),
                f => _changes.Add(f));
            _ab.exclusive = new FactSwitch(false, _flipFact, true); // the join reads the fact → throws after the record changed
            Assert.Throws<System.InvalidOperationException>(() => throwingState.TryApply(Acts(Join(_a)), out _));
            Assert.IsFalse(throwingState.IsMember(_a));
            Assert.IsEmpty(_changes);
        }

        [Test]
        public void RelationSwitchDrivenByStandingFact_DoesNotRecurseForever()
        {
            var (wsm, _) = BuildWsm();
            var loop = Make<FactionStandingFact>().Init(_b, FactionStanding.Neutral);
            _ab.bShunsAMembers = new FactSwitch(false, loop, true);
            wsm.Factions.TryApply(Acts(Join(_a)), out _);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("read in a loop"));
            Assert.DoesNotThrow(() => wsm.Factions.GetEffective(_b));
        }
    }
}
