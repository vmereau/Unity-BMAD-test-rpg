using System.Collections.Generic;
using System.Reflection;
using Game.AI;
using Game.Core;
using Game.Dialogue;
using Game.Factions;
using Game.NPC;
using Game.Quest;
using Game.World;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// Shunned behaviour (spec-faction-4-shunned-behavior): which NPCs shun the player, which topics stay, the brush-off
    /// line, restricted areas that stop granting permission, and the toll exemption.
    /// </summary>
    public class ShunnedBehaviorTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        private readonly List<Object> _created = new();
        private readonly HashSet<Fact> _trueFacts = new();

        private FactionSO _a, _b, _outside;
        private FactionPairRelation _ab;
        private FactionCatalogSO _catalog;
        private PlayerFactionState _state;

        private bool Read(Fact f) => _trueFacts.Contains(f);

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

        [SetUp]
        public void SetUp()
        {
            _trueFacts.Clear();
            _a = Make<FactionSO>("A").InitPlayerFactionForTest("a", OneRank());
            _b = Make<FactionSO>("B").InitPlayerFactionForTest("b", OneRank());
            _outside = Make<FactionSO>("Outside").InitPlayerFactionForTest("outside", OneRank());
            _ab = new FactionPairRelation { factionA = _a, factionB = _b };
            _catalog = Make<FactionCatalogSO>().Init(new List<FactionSO> { _a, _b }, new List<FactionPairRelation> { _ab });
            _state = new PlayerFactionState(_catalog, Read);
        }

        [TearDown]
        public void TearDown()
        {
            SetWsmInstance(null);
            foreach (var o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private NPCEntity Npc(FactionSO combat, FactionSO service = null, string name = "NPC_Test")
        {
            var npc = Make<NPCEntity>(name);
            Set(npc, typeof(_Game.ScriptableObjects.Entities.Entity), "_faction", combat);
            Set(npc, typeof(NPCEntity), "_serviceFaction", service);
            return npc;
        }

        private BarkSetSO Barks(params string[] lines)
        {
            var barks = Make<BarkSetSO>();
            var entries = new BarkLine[lines.Length];
            for (int i = 0; i < lines.Length; i++) entries[i] = new BarkLine { id = i + 1, text = lines[i] };
            Set(barks, typeof(BarkSetSO), "_entries", entries);
            return barks;
        }

        private StartDialogueNode Topic(ShunnedAccess access, QuestSO quest = null, string name = "Start_Test")
        {
            var node = Make<StartDialogueNode>(name);
            node.shunnedAccess = access;
            node.shunnedQuest = quest;
            return node;
        }

        // ── Who shuns ─────────────────────────────────────────────────────────

        [Test]
        public void NoState_NobodyShuns()
        {
            _state.SetEarnedShunned(_a, true);
            Assert.IsNull(ShunnedRules.ShunningFaction(Npc(_a), null));
            Assert.IsFalse(ShunnedRules.AnyShuns(new List<FactionSO> { _a }, null));
        }

        [Test]
        public void EarnedShunned_CombatFaction_Shuns_ClearedFlagLifts()
        {
            var guard = Npc(_a);
            Assert.IsNull(ShunnedRules.ShunningFaction(guard, _state), "Neutral: normal service");
            _state.SetEarnedShunned(_a, true);
            Assert.AreSame(_a, ShunnedRules.ShunningFaction(guard, _state));
            _state.SetEarnedShunned(_a, false);
            Assert.IsNull(ShunnedRules.ShunningFaction(guard, _state), "lifted with no cleanup");
        }

        [Test]
        public void DerivedShunned_BehavesLikeEarned_LeavingLiftsIt()
        {
            _ab.bShunsAMembers = new FactSwitch(true);
            var bNpc = Npc(_b);
            Assert.IsTrue(_state.TryJoin(_a, null, out _));
            Assert.AreSame(_b, ShunnedRules.ShunningFaction(bNpc, _state), "a member of A is derived-Shunned by B");
            _state.Leave(_a);
            Assert.IsNull(ShunnedRules.ShunningFaction(bNpc, _state));
        }

        [Test]
        public void ServiceFaction_Counts_AndIsCheckedFirst()
        {
            var storekeeper = Npc(_outside, _a);
            _state.SetEarnedShunned(_a, true);
            Assert.AreSame(_a, ShunnedRules.ShunningFaction(storekeeper, _state), "combat Neutral, service A");
            _state.SetEarnedShunned(_b, true);
            Assert.AreSame(_a, ShunnedRules.ShunningFaction(Npc(_b, _a), _state), "service faction first");
        }

        [Test]
        public void FactionOutsideCatalog_NeverShuns()
        {
            _state.SetEarnedShunned(_outside, true); // refused: not listed
            Assert.IsNull(ShunnedRules.ShunningFaction(Npc(_outside), _state));
        }

        [Test]
        public void HostileStanding_IsNotShunned()
        {
            Assert.IsTrue(_state.TrySetBaseStanding(_a, FactionStanding.Hostile, out _));
            _state.SetEarnedShunned(_a, true);
            Assert.IsNull(ShunnedRules.ShunningFaction(Npc(_a), _state), "Hostile wins over Shunned");
        }

        // ── Kept topics ───────────────────────────────────────────────────────

        [Test]
        public void Topics_HiddenByDefault_StoryCriticalKept()
        {
            var npc = Npc(_a);
            _state.SetEarnedShunned(_a, true);
            Assert.IsFalse(ShunnedRules.KeepsTopic(Topic(ShunnedAccess.Hidden), npc, _state), "trade, quest offers, small talk");
            Assert.IsTrue(ShunnedRules.KeepsTopic(Topic(ShunnedAccess.StoryCritical), npc, _state));
            Assert.IsFalse(ShunnedRules.KeepsTopic(null, npc, _state));
        }

        [Test]
        public void QuestInProgress_KeptOnlyWhileInProgress()
        {
            var npc = Npc(_a);
            var quest = Make<QuestSO>();
            var topic = Topic(ShunnedAccess.QuestInProgress, quest);
            Assert.IsTrue(ShunnedRules.KeepsTopic(topic, npc, _state, q => true));
            Assert.IsFalse(ShunnedRules.KeepsTopic(topic, npc, _state, q => false), "not started / completed / failed");
            Assert.IsFalse(ShunnedRules.KeepsTopic(Topic(ShunnedAccess.QuestInProgress), npc, _state, q => true), "no quest");
        }

        [Test]
        public void QuestInProgress_RivalJoinChainHidden_OwnChainKept()
        {
            var quest = Make<QuestSO>();
            var topic = Topic(ShunnedAccess.QuestInProgress, quest);
            quest.joinChainOf = _b;
            Assert.IsFalse(ShunnedRules.KeepsTopic(topic, Npc(_a), _state, q => true), "a rival's join chain");
            Assert.IsTrue(ShunnedRules.KeepsTopic(topic, Npc(_b), _state, q => true), "its own faction's chain");
            Assert.IsTrue(ShunnedRules.KeepsTopic(topic, Npc(_outside, _b), _state, q => true), "its service faction's chain");
        }

        [Test]
        public void FineTopic_KeptOnlyOnTheShunningFactionsAuthority()
        {
            var voss = Npc(_a, name: "NPC_Voss");
            var guard = Npc(_a, name: "NPC_Guard");
            Set(_a, typeof(FactionSO), "_authorityNpc", voss);
            var fine = Topic(ShunnedAccess.FineTopic);
            Assert.IsFalse(ShunnedRules.KeepsTopic(fine, voss, _state), "A doesn't shun the player");
            _state.SetEarnedShunned(_a, true);
            Assert.IsTrue(ShunnedRules.KeepsTopic(fine, voss, _state));
            Assert.IsFalse(ShunnedRules.KeepsTopic(fine, guard, _state));
        }

        [Test]
        public void FineTopic_AuthorityOfAShunningFaction_ItDoesNotBelongTo()
        {
            var clerk = Npc(_b, name: "NPC_Clerk"); // fights for B, collects A's fines
            Set(_a, typeof(FactionSO), "_authorityNpc", clerk);
            _state.SetEarnedShunned(_a, true);
            Assert.IsTrue(ShunnedRules.KeepsTopic(Topic(ShunnedAccess.FineTopic), clerk, _state));
        }

        [Test]
        public void IsListed_FactionOutsideCatalogOrNull_False()
        {
            Assert.IsTrue(_state.IsListed(_a));
            Assert.IsFalse(_state.IsListed(_outside));
            Assert.IsFalse(_state.IsListed(null));
            Assert.IsFalse(new PlayerFactionState(null, Read).IsListed(_a));
        }

        [Test]
        public void KeptTopics_FiltersAndKeepsOrder()
        {
            var npc = Npc(_a);
            var critical1 = Topic(ShunnedAccess.StoryCritical, name: "c1");
            var critical2 = Topic(ShunnedAccess.StoryCritical, name: "c2");
            var shop = Topic(ShunnedAccess.Hidden, name: "shop");
            CollectionAssert.AreEqual(new[] { critical1, critical2 },
                ShunnedRules.KeptTopics(new[] { critical1, shop, critical2 }, npc, _state));
            Assert.IsEmpty(ShunnedRules.KeptTopics(new[] { shop }, npc, _state));
        }

        [Test]
        public void IsInProgress_ReadsTheLiveQuest()
        {
            BuildWsm(out var wsm);
            var start = Make<WorldFact>().Init("shunned.start");
            var done = Make<WorldFact>().Init("shunned.done");
            var failed = Make<WorldFact>().Init("shunned.failed");
            var quest = Make<QuestSO>();
            quest.questId = "ShunnedQuest";
            quest.startPart = new QuestPart { fact = start, entry = "start" };
            quest.completedParts.Add(new QuestPart { fact = done, entry = "done" });
            quest.failedParts.Add(new QuestPart { fact = failed, entry = "failed" });

            Assert.IsFalse(ShunnedRules.IsInProgress(quest), "not started");
            wsm.SetFact(start, true);
            Assert.IsTrue(ShunnedRules.IsInProgress(quest));
            wsm.SetFact(failed, true);
            Assert.IsFalse(ShunnedRules.IsInProgress(quest), "failed");
            wsm.SetFact(failed, false);
            wsm.SetFact(done, true);
            Assert.IsFalse(ShunnedRules.IsInProgress(quest), "completed");
        }

        // ── Brush-off line ────────────────────────────────────────────────────

        [Test]
        public void BrushOff_NpcOverrideWins_ThenFaction_ThenFallback()
        {
            var npc = Npc(_a);
            int last = -1;
            Assert.AreEqual(ShunnedRules.FALLBACK_BRUSH_OFF, ShunnedRules.BrushOffLine(npc, _a, ref last).Text);
            Set(_a, typeof(FactionSO), "_brushOffBarks", Barks("Faction line"));
            Assert.AreEqual("Faction line", ShunnedRules.BrushOffLine(npc, _a, ref last).Text);
            Set(npc, typeof(NPCEntity), "_brushOffBarks", Barks("Own line"));
            Assert.AreEqual("Own line", ShunnedRules.BrushOffLine(npc, _a, ref last).Text);
        }

        // ── Restricted areas ──────────────────────────────────────────────────

        private RestrictedArea Area(WorldFact legalWhile)
        {
            var go = new GameObject("RA_Shunned");
            go.SetActive(false);
            _created.Add(go);
            var area = go.AddComponent<RestrictedArea>();
            Set(area, typeof(RestrictedArea), "_legalWhile", new Fact[] { legalWhile });
            return area;
        }

        [Test]
        public void Area_OwnedByShunningFaction_IgnoresItsLegalWindow()
        {
            BuildWsm(out var wsm);
            var legal = Make<WorldFact>().Init("shunned.area.legal");
            var area = Area(legal);
            Set(area, typeof(RestrictedArea), "_ownerFactions", new List<FactionSO> { _a });
            wsm.SetFact(legal, true);
            Assert.IsFalse(area.IsRestrictedNow, "legal window open");
            wsm.Factions.SetEarnedShunned(_a, true);
            Assert.IsTrue(area.IsRestrictedNow, "shunned: no permission");
            wsm.Factions.SetEarnedShunned(_a, false);
            Assert.IsFalse(area.IsRestrictedNow, "lifted");
        }

        [Test]
        public void Area_OwnerNpcFaction_CombatOrService_Counts()
        {
            BuildWsm(out var wsm);
            var legal = Make<WorldFact>().Init("shunned.area.legal2");
            var area = Area(legal);
            Set(area, typeof(RestrictedArea), "_ownerEntities", new List<NPCEntity> { Npc(_outside, _a) });
            wsm.SetFact(legal, true);
            wsm.Factions.SetEarnedShunned(_a, true);
            Assert.IsTrue(area.IsRestrictedNow, "owner's service faction shuns the player");
            CollectionAssert.AreEquivalent(new[] { _outside, _a },
                RestrictedArea.AreaFactions(new List<NPCEntity> { Npc(_outside, _a) }, new List<FactionSO> { _a }));
        }

        [Test]
        public void Area_OtherFactionShunned_KeepsItsWindow()
        {
            BuildWsm(out var wsm);
            var legal = Make<WorldFact>().Init("shunned.area.legal3");
            var area = Area(legal);
            Set(area, typeof(RestrictedArea), "_ownerFactions", new List<FactionSO> { _a });
            wsm.SetFact(legal, true);
            wsm.Factions.SetEarnedShunned(_b, true);
            Assert.IsFalse(area.IsRestrictedNow);
        }

        // ── Owned objects (spec-faction-9-close-slice-1) ──────────────────────

        [Test]
        public void Ownership_OwnerFactionShuns_IgnoresItsLegalWindow()
        {
            BuildWsm(out var wsm);
            var legal = Make<WorldFact>().Init("shunned.owned.legal");
            var go = new GameObject("Owned_Shunned");
            go.SetActive(false);
            _created.Add(go);
            var owned = go.AddComponent<Ownership>();
            Set(owned, typeof(Ownership), "_owner", Npc(_outside, _a));
            Set(owned, typeof(Ownership), "_legalWhile", new Fact[] { legal });
            Assert.IsTrue(owned.IsIllegal, "window closed: theft");
            wsm.SetFact(legal, true);
            Assert.IsFalse(owned.IsIllegal, "window open");
            wsm.Factions.SetEarnedShunned(_b, true);
            Assert.IsFalse(owned.IsIllegal, "another faction's shun changes nothing");
            wsm.Factions.SetEarnedShunned(_a, true);
            Assert.IsTrue(owned.IsIllegal, "the owner's service faction shuns the player: no permission");
            wsm.Factions.SetEarnedShunned(_a, false);
            Assert.IsFalse(owned.IsIllegal, "lifted");

            // Brann's case: the owner fights for the shunning faction (combat faction, no service faction).
            Set(owned, typeof(Ownership), "_owner", Npc(_a));
            Assert.IsFalse(owned.IsIllegal, "combat-faction owner, window open");
            wsm.Factions.SetEarnedShunned(_a, true);
            Assert.IsTrue(owned.IsIllegal, "the owner's combat faction shuns the player: no permission");
        }

        // ── Toll exemption ────────────────────────────────────────────────────

        [Test]
        public void TollExemption_AnyTrueFact_EmptySlotNeverExempts()
        {
            var member = Make<WorldFact>().Init("shunned.toll.member");
            var other = Make<WorldFact>().Init("shunned.toll.other");
            Assert.IsFalse(TollGateRules.IsExempt(new Fact[] { member, null, other }, Read));
            _trueFacts.Add(other);
            Assert.IsTrue(TollGateRules.IsExempt(new Fact[] { member, null, other }, Read));
            Assert.IsFalse(TollGateRules.IsExempt(new Fact[] { null }, f => true), "empty slot");
            Assert.IsFalse(TollGateRules.IsExempt(null, Read));
            Assert.IsFalse(TollGateRules.CanCollect(true, false, false, true, true, exempt: true));
            Assert.IsTrue(TollGateRules.CanCollect(true, false, false, true, true, exempt: false));
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private static void SetWsmInstance(WorldStateManager wsm) =>
            typeof(WorldStateManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, wsm);

        private void BuildWsm(out WorldStateManager wsm)
        {
            var go = new GameObject("ShunnedWsm");
            go.SetActive(false);
            _created.Add(go);
            wsm = go.AddComponent<WorldStateManager>();
            typeof(WorldStateManager).GetField("_factionCatalog", Private).SetValue(wsm, _catalog);
            typeof(WorldStateManager).GetField("_onFactChanged", Private).SetValue(wsm, Make<GameEventSO_Fact>());
            SetWsmInstance(wsm);
        }
    }
}
