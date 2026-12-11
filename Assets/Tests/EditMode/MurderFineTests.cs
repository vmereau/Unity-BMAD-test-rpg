using System.Collections.Generic;
using System.Reflection;
using Game.Core;
using Game.Dialogue;
using Game.Factions;
using Game.NPC;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// Witnessed murder and fine (spec-faction-5-witnessed-murder-and-fine): which factions a murder offends, earned
    /// Shunned and expulsion, the growing fine, the PayFine act, the fine topic's visibility and the saved unpaid count.
    /// The witness sight / state checks need a scene (play-mode check in the spec).
    /// </summary>
    public class MurderFineTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        private readonly List<Object> _created = new();
        private readonly List<FactionSO> _changes = new();

        private FactionSO _a, _b, _sub, _outside;
        private FactionPairRelation _ab;
        private FactionCatalogSO _catalog;
        private PlayerFactionState _state;
        private NPCEntity _voss;

        private T Make<T>(string name = null) where T : ScriptableObject
        {
            var so = ScriptableObject.CreateInstance<T>();
            so.name = name ?? typeof(T).Name;
            _created.Add(so);
            return so;
        }

        private static void Set(object target, System.Type type, string field, object value) =>
            type.GetField(field, Private).SetValue(target, value);

        private static List<FactionRank> OneRank() => new() { new FactionRank { rankId = "r1", title = "r1" } };

        private NPCEntity Npc(FactionSO combat, FactionSO service = null, string name = "NPC_Test")
        {
            var npc = Make<NPCEntity>(name);
            Set(npc, typeof(_Game.ScriptableObjects.Entities.Entity), "_faction", combat);
            Set(npc, typeof(NPCEntity), "_serviceFaction", service);
            return npc;
        }

        private StartDialogueNode Topic(ShunnedAccess access, string name = "Start_Test")
        {
            var node = Make<StartDialogueNode>(name);
            node.shunnedAccess = access;
            return node;
        }

        private static List<FactionAct> PayFine(FactionSO f) => new() { new FactionAct(FactionActKind.PayFine, f) };

        [SetUp]
        public void SetUp()
        {
            _changes.Clear();
            _a = Make<FactionSO>("A").InitPlayerFactionForTest("a", OneRank());
            _b = Make<FactionSO>("B").InitPlayerFactionForTest("b", OneRank());
            _sub = Make<FactionSO>("A_Sub").InitPlayerFactionForTest("a_sub", OneRank(), parent: _a);
            _outside = Make<FactionSO>("Outside").InitPlayerFactionForTest("outside", OneRank());
            _ab = new FactionPairRelation { factionA = _a, factionB = _b };
            _catalog = Make<FactionCatalogSO>().Init(new List<FactionSO> { _a, _b, _sub }, new List<FactionPairRelation> { _ab });
            _state = new PlayerFactionState(_catalog, _ => false, f => _changes.Add(f));
            _voss = Npc(_a, name: "NPC_Voss");
            _a.InitFineForTest(_voss, 50, 25);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
        }

        // ── Which factions a murder offends ─────────────────────────────────────

        [Test]
        public void WitnessedFactions_VictimFactionsAWitnessBelongsTo()
        {
            var victim = new List<FactionSO> { _a, _b };
            CollectionAssert.AreEqual(new[] { _a }, MurderRules.WitnessedFactions(victim, new HashSet<FactionSO> { _a, _outside }));
            CollectionAssert.AreEqual(new[] { _a, _b }, MurderRules.WitnessedFactions(victim, new HashSet<FactionSO> { _b, _a }));
        }

        [Test]
        public void WitnessedFactions_NoWitnessOrNoneOfTheVictims_Empty()
        {
            var victim = new List<FactionSO> { _a };
            Assert.IsEmpty(MurderRules.WitnessedFactions(victim, new HashSet<FactionSO>()));
            Assert.IsEmpty(MurderRules.WitnessedFactions(victim, new HashSet<FactionSO> { _b }));
            Assert.IsEmpty(MurderRules.WitnessedFactions(null, new HashSet<FactionSO> { _a }));
        }

        [Test]
        public void WitnessedFactions_ServiceFactionOfTheVictimCounts()
        {
            // Victim: a Neutral-combat worker who serves A; the witness is an A guard.
            var victimFactions = new List<FactionSO>();
            ShunnedRules.AddNpcFactions(Npc(_outside, _a), victimFactions);
            var witness = new List<FactionSO>();
            ShunnedRules.AddNpcFactions(Npc(_a), witness);
            CollectionAssert.AreEqual(new[] { _a }, MurderRules.WitnessedFactions(victimFactions, new HashSet<FactionSO>(witness)));
        }

        // ── Earned Shunned, expulsion ──────────────────────────────────────────

        [Test]
        public void RecordWitnessedMurder_EarnedShunnedAndOneUnpaid()
        {
            var shunning = _state.RecordWitnessedMurder(new[] { _a });
            CollectionAssert.AreEqual(new[] { _a }, shunning);
            Assert.AreEqual(FactionStanding.Shunned, _state.GetEffective(_a));
            Assert.IsTrue(_state.IsEarnedShunned(_a));
            Assert.AreEqual(1, _state.GetUnpaidMurders(_a));
            CollectionAssert.AreEqual(new[] { _a }, _changes);
        }

        [Test]
        public void RecordWitnessedMurder_OutsideCatalogAndDuplicates_Skipped()
        {
            var shunning = _state.RecordWitnessedMurder(new[] { _outside, _a, _a, null });
            CollectionAssert.AreEqual(new[] { _a }, shunning);
            Assert.AreEqual(1, _state.GetUnpaidMurders(_a));
            Assert.AreEqual(0, _state.GetUnpaidMurders(_outside));
        }

        [Test]
        public void RecordWitnessedMurder_AfterTheWitnessDies_StillShunned()
        {
            _state.RecordWitnessedMurder(new[] { _a });
            // The witness is then murdered unseen: nothing is recorded, nothing is undone.
            _state.RecordWitnessedMurder(new FactionSO[0]);
            Assert.AreEqual(FactionStanding.Shunned, _state.GetEffective(_a));
            Assert.AreEqual(1, _state.GetUnpaidMurders(_a));
        }

        [Test]
        public void FellowMember_ExpelledWithSubFaction_ThenShunned()
        {
            Assert.IsTrue(_state.TryJoin(_a, null, out _));
            Assert.IsTrue(_state.TryJoin(_sub, null, out _));
            _changes.Clear();

            _state.RecordWitnessedMurder(new[] { _a });

            Assert.IsFalse(_state.IsMember(_a));
            Assert.IsFalse(_state.IsMember(_sub));
            Assert.AreEqual(FactionStanding.Shunned, _state.GetEarned(_a));
            Assert.AreEqual(FactionStanding.FormerMember, _state.GetEarned(_sub), "the sub-faction didn't witness it");
            CollectionAssert.AreEquivalent(new[] { _a, _sub }, _changes);
            Assert.AreEqual(_changes.Count, new HashSet<FactionSO>(_changes).Count, "one change per faction");
        }

        [Test]
        public void ExpelledMember_EventsSeeTheWholeChange()
        {
            // A listener reading the state when it is told: it must see the expulsion and the Shunned together.
            FactionStanding seen = FactionStanding.Neutral;
            PlayerFactionState live = null;
            live = new PlayerFactionState(_catalog, _ => false, f => { if (f == _a) seen = live.GetEarned(_a); });
            Assert.IsTrue(live.TryJoin(_a, null, out _));
            live.RecordWitnessedMurder(new[] { _a });
            Assert.AreEqual(FactionStanding.Shunned, seen, "not a half-done leave (Former member without the Shunned)");
            Assert.IsFalse(live.IsMember(_a));
        }

        // ── Fine ────────────────────────────────────────────────────────────────

        [Test]
        public void Fine_GrowsPerExtraUnpaidMurder()
        {
            Assert.AreEqual(50, _a.FineFor(0), "preview: the base");
            Assert.AreEqual(50, _a.FineFor(1));
            Assert.AreEqual(100, _a.FineFor(3));
            for (int i = 0; i < 3; i++) _state.RecordWitnessedMurder(new[] { _a });
            Assert.AreEqual(3, _state.GetUnpaidMurders(_a));
            Assert.AreEqual(100, _state.GetFine(_a));
        }

        [Test]
        public void PayFine_ClearsEarnedShunnedAndUnpaid()
        {
            _state.RecordWitnessedMurder(new[] { _a });
            _state.RecordWitnessedMurder(new[] { _a });
            _changes.Clear();
            Assert.IsTrue(_state.TryApply(PayFine(_a), out _));
            Assert.AreEqual(FactionStanding.Neutral, _state.GetEffective(_a));
            Assert.AreEqual(0, _state.GetUnpaidMurders(_a));
            Assert.AreEqual(50, _state.GetFine(_a), "next murder starts from the base again");
            CollectionAssert.AreEqual(new[] { _a }, _changes);
        }

        [Test]
        public void PayFine_ExpelledMember_StaysFormerMember()
        {
            Assert.IsTrue(_state.TryJoin(_a, null, out _));
            _state.RecordWitnessedMurder(new[] { _a });
            Assert.IsTrue(_state.TryApply(PayFine(_a), out _));
            Assert.AreEqual(FactionStanding.FormerMember, _state.GetEffective(_a));
            Assert.IsFalse(_state.IsMember(_a));
        }

        [Test]
        public void PayFine_NotOwed_Refused()
        {
            Assert.IsFalse(_state.CanApply(PayFine(_a), out var reason));
            StringAssert.Contains("no fine owed", reason);
            Assert.IsFalse(_state.TryApply(PayFine(_a), out _));
            Assert.IsEmpty(_changes);
        }

        [Test]
        public void PayFine_DerivedShunnedOnly_RefusedAndStillShunned()
        {
            _ab.bShunsAMembers = new FactSwitch(true);
            Assert.IsTrue(_state.TryJoin(_a, null, out _));
            Assert.AreEqual(FactionStanding.Shunned, _state.GetEffective(_b));
            Assert.IsFalse(_state.TryApply(PayFine(_b), out _));
            Assert.AreEqual(FactionStanding.Shunned, _state.GetEffective(_b));
        }

        [Test]
        public void PayFine_EarnedAndDerived_ClearsOnlyTheEarned()
        {
            _ab.bShunsAMembers = new FactSwitch(true);
            Assert.IsTrue(_state.TryJoin(_a, null, out _));
            _state.RecordWitnessedMurder(new[] { _b });
            Assert.IsTrue(_state.TryApply(PayFine(_b), out _));
            Assert.IsFalse(_state.IsEarnedShunned(_b));
            Assert.AreEqual(FactionStanding.Shunned, _state.GetEffective(_b), "derived shunning isn't cleared by the fine");
        }

        [Test]
        public void FineCost_SumsOwedFinesOncePerFaction()
        {
            _b.InitFineForTest(null, 30);
            _state.RecordWitnessedMurder(new[] { _a, _b });
            _state.RecordWitnessedMurder(new[] { _a });
            var acts = new List<FactionAct>
            {
                new(FactionActKind.PayFine, _a), new(FactionActKind.PayFine, _a), new(FactionActKind.PayFine, _b),
                new(FactionActKind.Leave, _a), null
            };
            Assert.AreEqual(75 + 30, MurderRules.FineCost(acts, _state));
        }

        [Test]
        public void FineCost_NotOwedOrNoState_Zero()
        {
            Assert.AreEqual(0, MurderRules.FineCost(PayFine(_a), _state));
            Assert.AreEqual(0, MurderRules.FineCost(PayFine(_a), null));
            Assert.AreEqual(0, MurderRules.FineCost(null, _state));
        }

        [Test]
        public void SetEarnedShunnedFalse_AlsoClearsUnpaid()
        {
            _state.RecordWitnessedMurder(new[] { _a });
            _state.SetEarnedShunned(_a, false);
            Assert.AreEqual(0, _state.GetUnpaidMurders(_a));
        }

        // ── Fine topic visibility ───────────────────────────────────────────────

        [Test]
        public void FineTopic_ShownOnlyOnTheAuthorityWhileAFineIsOwed()
        {
            var fine = Topic(ShunnedAccess.FineTopic);
            var guard = Npc(_a, name: "NPC_Guard");
            Assert.IsFalse(ShunnedRules.OwesFineTo(_voss, _state));
            Assert.IsFalse(ShunnedRules.ShowsWhenNotShunned(fine, _voss, _state), "nothing owed: hidden even unshunned");

            _state.RecordWitnessedMurder(new[] { _a });
            Assert.IsTrue(ShunnedRules.KeepsTopic(fine, _voss, _state));
            Assert.IsFalse(ShunnedRules.KeepsTopic(fine, guard, _state));

            Assert.IsTrue(_state.TryApply(PayFine(_a), out _));
            Assert.IsFalse(ShunnedRules.ShowsWhenNotShunned(fine, _voss, _state));
        }

        [Test]
        public void FineTopic_DerivedShunOnly_Hidden()
        {
            _ab.bShunsAMembers = new FactSwitch(true);
            var clerk = Npc(_b, name: "NPC_Clerk");
            _b.InitFineForTest(clerk, 30);
            Assert.IsTrue(_state.TryJoin(_a, null, out _));
            Assert.IsNotNull(ShunnedRules.ShunningFaction(clerk, _state), "the clerk shuns the player");
            Assert.IsFalse(ShunnedRules.KeepsTopic(Topic(ShunnedAccess.FineTopic), clerk, _state), "no fine to pay");
        }

        [Test]
        public void TopicsWhenNotShunned_DropsUnowedFineTopics_SameArrayOtherwise()
        {
            var greet = Topic(ShunnedAccess.Hidden, "Start_Greet");
            var critical = Topic(ShunnedAccess.StoryCritical, "Start_Story");
            var fine = Topic(ShunnedAccess.FineTopic, "Start_Fine");
            var plain = new[] { greet, critical };
            Assert.AreSame(plain, ShunnedRules.TopicsWhenNotShunned(plain, _voss, _state));
            CollectionAssert.AreEqual(new[] { greet, critical },
                ShunnedRules.TopicsWhenNotShunned(new[] { greet, fine, critical }, _voss, _state));
            _state.SetEarnedShunned(_a, true); // a quest outcome: a fine is owed too
            CollectionAssert.AreEqual(new[] { greet, fine, critical },
                ShunnedRules.TopicsWhenNotShunned(new[] { greet, fine, critical }, _voss, _state));
        }

        // ── Save ────────────────────────────────────────────────────────────────

        [Test]
        public void Save_UnpaidMurdersRoundTrip()
        {
            _state.RecordWitnessedMurder(new[] { _a });
            _state.RecordWitnessedMurder(new[] { _a });
            var data = _state.Capture();
            var loaded = new PlayerFactionState(_catalog, _ => false);
            loaded.Restore(data);
            Assert.AreEqual(2, loaded.GetUnpaidMurders(_a));
            Assert.AreEqual(75, loaded.GetFine(_a));
            Assert.AreEqual(FactionStanding.Shunned, loaded.GetEffective(_a));
        }

        [Test]
        public void Save_OlderSaveWithoutCount_ReadsZero_AndCountWithoutShunnedDropped()
        {
            var data = new FactionStateSaveData();
            data.records.Add(new FactionRecordSaveData { factionId = "a", baseStanding = "Neutral", earnedShunned = true });
            data.records.Add(new FactionRecordSaveData { factionId = "b", baseStanding = "Neutral", unpaidMurders = 3 });
            _state.Restore(data);
            Assert.AreEqual(0, _state.GetUnpaidMurders(_a));
            Assert.AreEqual(50, _state.GetFine(_a), "earned Shunned from an older save: the base fine");
            Assert.AreEqual(0, _state.GetUnpaidMurders(_b), "no earned Shunned: nothing to pay for");
        }
    }
}
