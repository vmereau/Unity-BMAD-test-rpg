using System.Collections.Generic;
using Game.Core;
using Game.Factions;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>Pure faction rules (spec-faction-1-data-and-standing-core): standings, membership, pair switches, save.</summary>
    public class PlayerFactionStateTests
    {
        private readonly List<Object> _created = new();
        private readonly HashSet<Fact> _trueFacts = new();
        private readonly List<FactionSO> _changes = new();

        private FactionSO _a, _b, _c, _sub, _hostile, _unlisted;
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
            _flipFact = Make<WorldFact>().Init("FlipTest");
            _a = Make<FactionSO>().InitPlayerFactionForTest("a", Ladder());
            _b = Make<FactionSO>().InitPlayerFactionForTest("b", Ladder());
            _c = Make<FactionSO>().InitPlayerFactionForTest("c", Ladder());
            _sub = Make<FactionSO>().InitPlayerFactionForTest("sub", new List<FactionRank> { Rank("s1") }, parent: _a);
            _hostile = Make<FactionSO>().InitPlayerFactionForTest("bandits", Ladder(), initialStanding: FactionStanding.Hostile);
            _unlisted = Make<FactionSO>().InitPlayerFactionForTest("unlisted", Ladder());

            _ab = new FactionPairRelation { factionA = _a, factionB = _b };
            _catalog = Make<FactionCatalogSO>().Init(new List<FactionSO> { _a, _b, _c, _sub, _hostile },
                new List<FactionPairRelation> { _ab });
            _state = new PlayerFactionState(_catalog, Read, f => _changes.Add(f));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
        }

        // ── FactSwitch ─────────────────────────────────────────────────────────

        [Test]
        public void FactSwitch_NoFact_IsBaseValue()
        {
            Assert.IsTrue(new FactSwitch(true).Evaluate(Read));
            Assert.IsFalse(new FactSwitch(false).Evaluate(Read));
        }

        [Test]
        public void FactSwitch_FactTrue_TakesValueWhenTrue_BothDirections()
        {
            var on = new FactSwitch(false, _flipFact, true);
            var off = new FactSwitch(true, _flipFact, false);
            Assert.IsFalse(on.Evaluate(Read));
            Assert.IsTrue(off.Evaluate(Read));
            _trueFacts.Add(_flipFact);
            Assert.IsTrue(on.Evaluate(Read));
            Assert.IsFalse(off.Evaluate(Read));
        }

        [Test]
        public void FactSwitch_ZeroFilled_FactTurnsItOn()
        {
            // An entry added in the Inspector is zero-filled: assigning only a fact must make it switch on.
            var zero = new FactSwitch();
            Assert.IsFalse(zero.Evaluate(Read));
            Assert.AreEqual(true, zero.ValueWhenFactTrue);
            Assert.IsTrue(new FactSwitch(true, _flipFact, true).FactHasNoEffect);
            Assert.IsFalse(new FactSwitch(false, _flipFact, true).FactHasNoEffect);
        }

        // ── Ranks ──────────────────────────────────────────────────────────────

        [Test]
        public void Ranks_TierAndPath_FollowBranchedChain()
        {
            Assert.AreEqual(1, _a.RankTier("r1"));
            Assert.AreEqual(3, _a.RankTier("r3b"));
            CollectionAssert.AreEqual(new[] { "r1", "r2", "r3b" }, _a.RanksHeld("r3b").ConvertAll(r => r.rankId));
            Assert.AreEqual(0, _a.RankTier("nope"));
        }

        [Test]
        public void Ranks_Cycle_HasNoTier()
        {
            var looped = Make<FactionSO>().InitPlayerFactionForTest("loop", new List<FactionRank> { Rank("x", "y"), Rank("y", "x") });
            Assert.AreEqual(0, looped.RankTier("x"));
            Assert.IsNull(looped.FirstRootRank);
        }

        // ── Standings ──────────────────────────────────────────────────────────

        [Test]
        public void Default_IsInitialStanding()
        {
            Assert.AreEqual(FactionStanding.Neutral, _state.GetEffective(_a));
            Assert.AreEqual(FactionStanding.Hostile, _state.GetEffective(_hostile));
        }

        [Test]
        public void Join_MakesMemberAtFirstRank_AndRaisesChange()
        {
            Assert.IsTrue(_state.TryJoin(_a, null, out _));
            Assert.AreEqual(FactionStanding.Member, _state.GetEffective(_a));
            Assert.AreEqual("r1", _state.GetRankId(_a));
            Assert.AreEqual(1, _state.GetRankTier(_a));
            CollectionAssert.AreEqual(new[] { _a }, _changes);
        }

        [Test]
        public void Join_Refused_WhenAlreadyMember_Unlisted_UnknownRank_OrHostile()
        {
            _state.TryJoin(_a, null, out _);
            Assert.IsFalse(_state.TryJoin(_a, null, out _));
            Assert.IsFalse(_state.TryJoin(_unlisted, null, out _));
            Assert.IsFalse(_state.TryJoin(_c, "nope", out _));
            Assert.IsFalse(_state.TryJoin(_hostile, null, out var reason));
            Assert.IsNotEmpty(reason);
        }

        [Test]
        public void Exclusive_RefusesSecondMembership_StateUnchanged()
        {
            _ab.exclusive = new FactSwitch(true);
            _state.TryJoin(_a, null, out _);
            _changes.Clear();

            Assert.IsFalse(_state.TryJoin(_b, null, out var reason));
            StringAssert.Contains("exclusive", reason);
            Assert.IsFalse(_state.IsMember(_b));
            Assert.AreEqual(FactionStanding.Neutral, _state.GetEarned(_b));
            Assert.IsEmpty(_changes);
        }

        [Test]
        public void Exclusive_FlippedByFact_AtRuntime_KeepsExistingDualMembership()
        {
            _ab.exclusive = new FactSwitch(false, _flipFact, true);
            _state.TryJoin(_a, null, out _);
            Assert.IsTrue(_state.TryJoin(_b, null, out _)); // fact false → not exclusive

            _trueFacts.Add(_flipFact); // now exclusive
            Assert.IsTrue(_state.IsMember(_a) && _state.IsMember(_b));
            _state.Leave(_b);
            Assert.IsFalse(_state.TryJoin(_b, null, out _));

            _trueFacts.Remove(_flipFact); // flipped back
            Assert.IsTrue(_state.TryJoin(_b, null, out _));
        }

        [Test]
        public void DerivedShunning_WhileMember_LiftedOnLeave()
        {
            _ab.bShunsAMembers = new FactSwitch(true);
            _state.TrySetBaseStanding(_b, FactionStanding.Friendly, out _);
            _state.TryJoin(_a, null, out _);

            Assert.IsTrue(_state.IsDerivedShunned(_b));
            Assert.AreEqual(FactionStanding.Shunned, _state.GetEffective(_b));
            Assert.AreEqual(FactionStanding.Friendly, _state.GetEarned(_b)); // never stored
            Assert.IsFalse(_state.IsDerivedShunned(_a)); // one direction only

            _state.Leave(_a);
            Assert.AreEqual(FactionStanding.Friendly, _state.GetEffective(_b));
        }

        [Test]
        public void DerivedShunning_FlippedByFact_AtRuntime()
        {
            _ab.aShunsBMembers = new FactSwitch(false, _flipFact, true);
            _state.TryJoin(_b, null, out _);
            Assert.AreEqual(FactionStanding.Neutral, _state.GetEffective(_a));
            _trueFacts.Add(_flipFact);
            Assert.AreEqual(FactionStanding.Shunned, _state.GetEffective(_a));
        }

        [Test]
        public void DerivedShunning_NeverSoftensHostile()
        {
            var relation = new FactionPairRelation { factionA = _hostile, factionB = _a, aShunsBMembers = new FactSwitch(true) };
            _catalog.Init(new List<FactionSO> { _a, _b, _c, _sub, _hostile }, new List<FactionPairRelation> { _ab, relation });
            _state.TryJoin(_a, null, out _);
            Assert.AreEqual(FactionStanding.Hostile, _state.GetEffective(_hostile));
        }

        [Test]
        public void Leave_BecomesFormer_AndCascadesToSubFaction_KeepsShunnedFlag()
        {
            _state.TryJoin(_a, null, out _);
            Assert.IsTrue(_state.TryJoin(_sub, null, out _));
            Assert.IsTrue(_state.IsMember(_a)); // sub keeps parent
            _state.SetEarnedShunned(_a, true);

            Assert.IsTrue(_state.Leave(_a));
            Assert.IsFalse(_state.IsMember(_a));
            Assert.IsFalse(_state.IsMember(_sub));
            Assert.AreEqual(FactionStanding.FormerMember, _state.GetEarned(_sub));
            Assert.AreEqual(FactionStanding.Shunned, _state.GetEarned(_a));
            _state.SetEarnedShunned(_a, false);
            Assert.AreEqual(FactionStanding.FormerMember, _state.GetEarned(_a));
            Assert.IsFalse(_state.Leave(_a));
        }

        [Test]
        public void SubFaction_RefusedWithoutParent()
        {
            Assert.IsFalse(_state.TryJoin(_sub, null, out var reason));
            StringAssert.Contains("parent", reason);
        }

        [Test]
        public void SubFaction_IgnoresExclusiveWithItsParent()
        {
            var subPair = new FactionPairRelation { factionA = _a, factionB = _sub, exclusive = new FactSwitch(true) };
            _catalog.Init(new List<FactionSO> { _a, _b, _c, _sub, _hostile }, new List<FactionPairRelation> { _ab, subPair });
            _state.TryJoin(_a, null, out _);
            Assert.IsTrue(_state.TryJoin(_sub, null, out _));
        }

        [Test]
        public void BaseStanding_RefusedOnMember_AndForNonBaseValues()
        {
            _state.TryJoin(_a, null, out _);
            Assert.IsFalse(_state.TrySetBaseStanding(_a, FactionStanding.Hostile, out _));
            Assert.IsFalse(_state.TrySetBaseStanding(_b, FactionStanding.Member, out _));
            Assert.IsFalse(_state.TrySetBaseStanding(_b, FactionStanding.Shunned, out _));
            Assert.IsTrue(_state.TrySetBaseStanding(_b, FactionStanding.Hostile, out _));
            Assert.AreEqual(FactionStanding.Hostile, _state.GetEffective(_b));
        }

        [Test]
        public void EarnedShunned_OverMember_ClearsBackToMember()
        {
            _state.TryJoin(_a, null, out _);
            _state.SetEarnedShunned(_a, true);
            Assert.AreEqual(FactionStanding.Shunned, _state.GetEffective(_a));
            Assert.IsTrue(_state.IsMember(_a));
            _state.SetEarnedShunned(_a, false);
            Assert.AreEqual(FactionStanding.Member, _state.GetEffective(_a));
        }

        [Test]
        public void EarnedShunned_OnUntouchedFaction_ClearsBackToNeutral()
        {
            _state.SetEarnedShunned(_c, true);
            Assert.AreEqual(FactionStanding.Shunned, _state.GetEffective(_c));
            _state.SetEarnedShunned(_c, false);
            Assert.AreEqual(FactionStanding.Neutral, _state.GetEffective(_c));
        }

        [Test]
        public void Join_AllowedWhileEarnedShunned_FlagStays()
        {
            _state.SetEarnedShunned(_a, true);
            Assert.IsTrue(_state.TryJoin(_a, null, out _));
            Assert.AreEqual(FactionStanding.Shunned, _state.GetEffective(_a));
            _state.SetEarnedShunned(_a, false);
            Assert.AreEqual(FactionStanding.Member, _state.GetEffective(_a));
        }

        [Test]
        public void Leave_ParentLoop_DoesNotRecurse_AndRaisesAfterAllRecordsChanged()
        {
            var x = Make<FactionSO>();
            var y = Make<FactionSO>().InitPlayerFactionForTest("y", Ladder(), parent: x);
            x.InitPlayerFactionForTest("x", Ladder(), parent: y); // x ↔ y loop (data error)
            _catalog.Init(new List<FactionSO> { x, y }, null);
            var seenParentMember = new List<bool>();
            PlayerFactionState state = null;
            state = new PlayerFactionState(_catalog, Read, f => seenParentMember.Add(state.IsMember(x) || state.IsMember(y)));
            state.Restore(new FactionStateSaveData
            {
                records = new List<FactionRecordSaveData>
                {
                    new() { factionId = "x", baseStanding = "Neutral", rankId = "r1" },
                    new() { factionId = "y", baseStanding = "Neutral", rankId = "r1" }
                }
            });

            Assert.IsTrue(state.Leave(x));
            Assert.IsFalse(state.IsMember(x) || state.IsMember(y));
            CollectionAssert.AreEqual(new[] { false, false }, seenParentMember);
        }

        [Test]
        public void SetRank_OnlyForMembers_AndKnownRanks()
        {
            Assert.IsFalse(_state.TrySetRank(_a, "r2", out _));
            _state.TryJoin(_a, null, out _);
            Assert.IsTrue(_state.TrySetRank(_a, "r3a", out _));
            Assert.AreEqual(3, _state.GetRankTier(_a));
            Assert.IsFalse(_state.TrySetRank(_a, "nope", out _));
        }

        // ── Discovery ──────────────────────────────────────────────────────────

        [Test]
        public void Discovery_KnownFromStart_RevealFact_OrMembership()
        {
            var lockedLore = new FactionLoreEntry { title = "t", unlockFact = _flipFact };
            var openLore = new FactionLoreEntry { title = "o" };
            var known = Make<FactionSO>().InitPlayerFactionForTest("known", Ladder(), knownFromStart: true);
            var hidden = Make<FactionSO>().InitPlayerFactionForTest("hidden", Ladder(), revealFact: _flipFact,
                lore: new List<FactionLoreEntry> { lockedLore, openLore });

            Assert.IsTrue(_state.IsDiscovered(known));
            Assert.IsFalse(_state.IsDiscovered(hidden));
            Assert.IsFalse(_state.IsLoreUnlocked(hidden, openLore));

            _trueFacts.Add(_flipFact);
            Assert.IsTrue(_state.IsDiscovered(hidden));
            Assert.IsTrue(_state.IsLoreUnlocked(hidden, openLore));
            Assert.IsTrue(_state.IsLoreUnlocked(hidden, lockedLore));

            Assert.IsFalse(_state.IsDiscovered(_c));
            _state.TryJoin(_c, null, out _);
            Assert.IsTrue(_state.IsDiscovered(_c));
            _state.Leave(_c);
            Assert.IsTrue(_state.IsDiscovered(_c)); // a Former member stays discovered
        }

        [Test]
        public void Discovery_AnyRevealFactReveals()
        {
            var second = Make<WorldFact>().Init("RevealTwo");
            var hidden = Make<FactionSO>().InitPlayerFactionForTest("hidden", Ladder())
                .InitRevealFactsForTest(_flipFact, null, second);
            Assert.IsFalse(_state.IsDiscovered(hidden));
            _trueFacts.Add(second);
            Assert.IsTrue(_state.IsDiscovered(hidden), "the second beat reveals it; a null entry is skipped");
        }

        [Test]
        public void Discovery_EarnedShunned_Latched_SurvivesTheFine()
        {
            Assert.IsFalse(_state.IsDiscovered(_c));
            _state.RecordWitnessedMurder(new List<FactionSO> { _c });
            Assert.IsTrue(_state.IsDiscovered(_c), "a faction that shuns the player is never '? ? ?'");
            Assert.IsTrue(_state.TryPayFine(_c, out _));
            Assert.IsTrue(_state.IsDiscovered(_c), "paying the fine doesn't hide the card again");

            _state.SetEarnedShunned(_b, true);
            _state.SetEarnedShunned(_b, false);
            Assert.IsTrue(_state.IsDiscovered(_b));
        }

        [Test]
        public void Discovery_ActSetHostile_Reveals_BuiltInHostileDoesNot()
        {
            Assert.IsFalse(_state.IsDiscovered(_hostile), "enmity built into the faction reveals nothing");
            Assert.IsTrue(_state.TrySetBaseStanding(_c, FactionStanding.Hostile, out _));
            Assert.IsTrue(_state.IsDiscovered(_c));
            Assert.IsTrue(_state.TrySetBaseStanding(_c, FactionStanding.Neutral, out _));
            Assert.IsTrue(_state.IsDiscovered(_c), "latched");
            Assert.IsTrue(_state.TrySetBaseStanding(_a, FactionStanding.Friendly, out _));
            Assert.IsFalse(_state.IsDiscovered(_a), "only Hostile reveals");

            Assert.IsTrue(_state.TrySetBaseStanding(_hostile, FactionStanding.Neutral, out _));
            Assert.IsTrue(_state.TrySetBaseStanding(_hostile, FactionStanding.Hostile, out _));
            Assert.IsFalse(_state.IsDiscovered(_hostile), "back to its built-in enmity reveals nothing");
        }

        [Test]
        public void Discovery_ByStanding_SavedAndRestored()
        {
            _state.SetEarnedShunned(_c, true);
            Assert.IsTrue(_state.TryPayFine(_c, out var reason), reason);
            Assert.IsFalse(_state.IsEarnedShunned(_c));
            var restored = new PlayerFactionState(_catalog, Read);
            restored.Restore(_state.Capture());
            Assert.IsTrue(restored.IsDiscovered(_c), "the latch survives the fine and the save");

            var paid = _state.Capture();
            paid.records.ForEach(r => r.discoveredByStanding = false); // an older save, fine already paid
            var older = new PlayerFactionState(_catalog, Read);
            older.Restore(paid);
            Assert.IsFalse(older.IsDiscovered(_c), "nothing left in an older save to tell");
        }

        [Test]
        public void Discovery_OlderSave_UnpaidShunOrActHostile_StillReveals()
        {
            _state.SetEarnedShunned(_c, true);
            Assert.IsTrue(_state.TrySetBaseStanding(_b, FactionStanding.Hostile, out _));
            var data = _state.Capture();
            data.records.ForEach(r => r.discoveredByStanding = false); // saved before the flag existed
            var older = new PlayerFactionState(_catalog, Read);
            older.Restore(data);
            Assert.IsTrue(older.IsDiscovered(_c), "an unpaid fine is never '? ? ?'");
            Assert.IsTrue(older.IsDiscovered(_b), "an act-set Hostile still reveals");
            Assert.IsFalse(older.IsDiscovered(_hostile), "built-in enmity reveals nothing");
        }

        // ── Save / load ────────────────────────────────────────────────────────

        [Test]
        public void CaptureRestore_RoundTrip_RaisesNothing()
        {
            _state.TryJoin(_a, null, out _);
            _state.TrySetRank(_a, "r3b", out _);
            _state.TryJoin(_b, null, out _);
            _state.Leave(_b);
            _state.SetEarnedShunned(_c, true);
            _state.TrySetBaseStanding(_hostile, FactionStanding.Neutral, out _); // non-initial value must survive
            var data = _state.Capture();

            var restored = new PlayerFactionState(_catalog, Read, f => _changes.Add(f));
            _changes.Clear();
            restored.Restore(data);

            Assert.IsEmpty(_changes);
            Assert.AreEqual("r3b", restored.GetRankId(_a));
            Assert.AreEqual(FactionStanding.FormerMember, restored.GetEarned(_b));
            Assert.AreEqual(FactionStanding.Shunned, restored.GetEarned(_c));
            Assert.AreEqual(FactionStanding.Neutral, restored.GetEarned(_hostile));
            Assert.IsTrue(restored.IsMember(_a));
            Assert.IsFalse(restored.IsMember(_b));
        }

        [Test]
        public void Restore_UnknownFactionSkipped_UnknownRankToFirst_BadBaseToInitial_NullIsFresh()
        {
            var data = new FactionStateSaveData
            {
                records = new List<FactionRecordSaveData>
                {
                    new() { factionId = "ghost", baseStanding = "Neutral", rankId = "r1" },
                    new() { factionId = "a", baseStanding = "Neutral", rankId = "renamed" },
                    new() { factionId = "bandits", baseStanding = "Garbage" },
                    new() { factionId = "c", baseStanding = "Neutral", rankId = "" }
                }
            };
            _state.Restore(data);

            Assert.AreEqual("r1", _state.GetRankId(_a));
            Assert.AreEqual(FactionStanding.Hostile, _state.GetEarned(_hostile)); // its initial, not a fixed Neutral
            Assert.IsFalse(_state.IsMember(_c)); // empty rank id = not a member
            var ids = _state.Capture().records.ConvertAll(r => r.factionId);
            CollectionAssert.DoesNotContain(ids, "ghost");
            Assert.AreEqual(3, ids.Count);

            _state.Restore(null);
            Assert.IsFalse(_state.IsMember(_a));
        }

        [Test]
        public void Restore_DropsSubMembershipWithoutParent_AndHostileMember()
        {
            _state.Restore(new FactionStateSaveData
            {
                records = new List<FactionRecordSaveData>
                {
                    new() { factionId = "sub", baseStanding = "Neutral", rankId = "s1" },
                    new() { factionId = "b", baseStanding = "Hostile", rankId = "r1" }
                }
            });

            Assert.IsFalse(_state.IsMember(_sub));
            Assert.AreEqual(FactionStanding.FormerMember, _state.GetEarned(_sub));
            Assert.AreEqual(FactionStanding.Member, _state.GetEarned(_b));
            Assert.IsTrue(_state.TrySetBaseStanding(_c, FactionStanding.Friendly, out _));
        }
    }
}
