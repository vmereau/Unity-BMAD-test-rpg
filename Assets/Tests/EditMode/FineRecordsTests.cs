using System.Collections.Generic;
using Game.Core;
using Game.Factions;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// Fine records (spec-fine-records): one record per death, owned by the victim's catalog factions and the area law,
    /// each owner paid separately, the per-owner extra step, the cast-out flag beside the records, act-list rollback, and the
    /// save round trip with the migration of older per-faction counts. Which law owns a death in a scene is play-checked.
    /// </summary>
    public class FineRecordsTests
    {
        private readonly List<Object> _created = new();
        private readonly List<FactionSO> _changes = new();

        // _law: the area law (a Company); _gang: a victim faction; _outside: not in the catalog.
        private FactionSO _law, _gang, _outside;
        private FactionCatalogSO _catalog;
        private PlayerFactionState _state;

        private T Make<T>(string name = null) where T : ScriptableObject
        {
            var so = ScriptableObject.CreateInstance<T>();
            so.name = name ?? typeof(T).Name;
            _created.Add(so);
            return so;
        }

        private static List<FactionRank> OneRank() => new() { new FactionRank { rankId = "r1", title = "r1" } };

        private static List<FactionAct> Acts(params FactionAct[] acts) => new(acts);

        [SetUp]
        public void SetUp()
        {
            _changes.Clear();
            _law = Make<FactionSO>("Law").InitPlayerFactionForTest("law", OneRank()).InitFineForTest(null, 50, 25);
            _gang = Make<FactionSO>("Gang").InitPlayerFactionForTest("gang", OneRank()).InitFineForTest(null, 40, 20);
            _outside = Make<FactionSO>("Outside").InitPlayerFactionForTest("outside", OneRank());
            _catalog = Make<FactionCatalogSO>().Init(new List<FactionSO> { _law, _gang }, new List<FactionPairRelation>());
            _state = new PlayerFactionState(_catalog, _ => false, f => _changes.Add(f));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
        }

        // ── Owners ──────────────────────────────────────────────────────────────

        [Test]
        public void FineOwners_VictimFactionsThenLaw_ListedOnly_NoDuplicates()
        {
            System.Func<FactionSO, bool> listed = _state.IsListed;
            CollectionAssert.AreEqual(new[] { _gang, _law },
                MurderRules.FineOwners(new[] { _outside, _gang, null, _gang }, _law, listed));
            CollectionAssert.AreEqual(new[] { _law }, MurderRules.FineOwners(new[] { _law }, _law, listed), "law = victim faction: once");
            CollectionAssert.AreEqual(new[] { _law }, MurderRules.FineOwners(null, _law, listed), "a plain worker: the law alone");
            Assert.IsEmpty(MurderRules.FineOwners(new[] { _outside }, null, listed));
            Assert.IsEmpty(MurderRules.FineOwners(new[] { _outside }, _outside, listed));
        }

        [Test]
        public void LawEnemyOfVictim_CombatListsEitherWayOrCatalogPair()
        {
            var bandits = Make<FactionSO>("Bandits");
            var workers = Make<FactionSO>("Workers");
            Assert.IsFalse(MurderRules.IsLawEnemyOfVictim(_law, new[] { workers, _gang }, null), "nobody hostile");

            _law.InitForTest(new List<FactionSO> { bandits });
            Assert.IsTrue(MurderRules.IsLawEnemyOfVictim(_law, new[] { workers, bandits }, null), "the law lists them");
            _law.InitForTest(null);
            bandits.InitForTest(new List<FactionSO> { _law });
            Assert.IsTrue(MurderRules.IsLawEnemyOfVictim(_law, new[] { bandits }, null), "they list the law");

            Assert.IsTrue(MurderRules.IsLawEnemyOfVictim(_law, new[] { _gang }, (a, b) => a == _law && b == _gang), "catalog pair");
            Assert.IsFalse(MurderRules.IsLawEnemyOfVictim(_law, new[] { _law }, (a, b) => true), "its own man");
            Assert.IsFalse(MurderRules.IsLawEnemyOfVictim(null, new[] { bandits }, null));
        }

        [Test]
        public void GangDeathInCamp_OneRecord_BothOwnersShun()
        {
            var owners = _state.RecordWitnessedMurder(new[] { _gang }, _law, "Ketch");

            CollectionAssert.AreEqual(new[] { _gang, _law }, owners);
            Assert.AreEqual(1, _state.FineRecords.Count);
            Assert.AreEqual("Ketch", _state.FineRecords[0].VictimName);
            Assert.AreEqual(FactionStanding.Shunned, _state.GetEffective(_gang));
            Assert.AreEqual(FactionStanding.Shunned, _state.GetEffective(_law));
            Assert.AreEqual(40, _state.GetFine(_gang));
            Assert.AreEqual(50, _state.GetFine(_law));
            Assert.IsFalse(_state.IsCastOut(_law), "a murder never sets the cast-out flag");
            CollectionAssert.AreEquivalent(new[] { _gang, _law }, _changes);
        }

        [Test]
        public void PlainWorker_NoCatalogFaction_TheLawOwnsIt()
        {
            var owners = _state.RecordWitnessedMurder(new[] { _outside }, _law, "Worker");
            CollectionAssert.AreEqual(new[] { _law }, owners);
            Assert.AreEqual(1, _state.GetUnpaidMurders(_law));
        }

        [Test]
        public void NoOwner_NoRecord()
        {
            Assert.IsEmpty(_state.RecordWitnessedMurder(new[] { _outside }, null, "Bandit"));
            Assert.IsEmpty(_state.FineRecords);
            Assert.IsEmpty(_changes);
        }

        [Test]
        public void LawAlone_NeverExpels_AVictimFactionDoes()
        {
            Assert.IsTrue(_state.TryJoin(_law, null, out _));
            _state.RecordWitnessedMurder(new[] { _gang }, _law, "Ketch");
            Assert.IsTrue(_state.IsMember(_law), "a gang death in camp keeps the runner a runner");
            Assert.AreEqual(FactionStanding.Shunned, _state.GetEffective(_law));

            _state.RecordWitnessedMurder(new[] { _law }, _law, "Guard");
            Assert.IsFalse(_state.IsMember(_law), "a Company man's death expels him");
            Assert.AreEqual(FactionStanding.Shunned, _state.GetEarned(_law));
        }

        // ── Fine and paying ─────────────────────────────────────────────────────

        [Test]
        public void ExtraStep_CountsEachOwnersOwnRecords()
        {
            _state.RecordWitnessedMurder(new[] { _gang }, _law, "Ketch");
            _state.RecordWitnessedMurder(null, _law, "Worker");
            Assert.AreEqual(2, _state.GetUnpaidMurders(_law));
            Assert.AreEqual(75, _state.GetFine(_law));
            Assert.AreEqual(1, _state.GetUnpaidMurders(_gang));
            Assert.AreEqual(40, _state.GetFine(_gang));
        }

        [Test]
        public void PayingOneOwner_LeavesTheRecordToTheOthers_LastOneDropsIt()
        {
            _state.RecordWitnessedMurder(new[] { _gang }, _law, "Ketch");
            _changes.Clear();

            Assert.IsTrue(_state.TryApply(Acts(new FactionAct(FactionActKind.PayFine, _gang)), out _));
            Assert.AreEqual(FactionStanding.Neutral, _state.GetEffective(_gang));
            Assert.AreEqual(FactionStanding.Shunned, _state.GetEffective(_law), "the Company still asks its fine");
            CollectionAssert.AreEqual(new[] { _law }, _state.FineRecords[0].Owners);
            CollectionAssert.AreEqual(new[] { _gang }, _changes);

            Assert.IsTrue(_state.TryApply(Acts(new FactionAct(FactionActKind.PayFine, _law)), out _));
            Assert.IsEmpty(_state.FineRecords, "no owner left: the record is gone");
            Assert.AreEqual(FactionStanding.Neutral, _state.GetEffective(_law));
        }

        [Test]
        public void PayFine_CastOutAndRecords_ClearsBoth()
        {
            _state.SetEarnedShunned(_law, true);
            _state.RecordWitnessedMurder(null, _law, "Worker");
            Assert.IsTrue(_state.TryPayFine(_law, out _));
            Assert.IsFalse(_state.IsEarnedShunned(_law));
            Assert.IsFalse(_state.IsCastOut(_law));
            Assert.IsEmpty(_state.FineRecords);
        }

        [Test]
        public void CastOutOnly_BaseFine_PaidClears()
        {
            _state.SetEarnedShunned(_law, true);
            Assert.AreEqual(0, _state.GetUnpaidMurders(_law));
            Assert.AreEqual(50, _state.GetFine(_law));
            Assert.IsTrue(_state.TryPayFine(_law, out _));
            Assert.AreEqual(FactionStanding.Neutral, _state.GetEffective(_law));
        }

        [Test]
        public void SetEarnedShunnedFalse_Pardons_RemovesTheOwnerOnly()
        {
            _state.RecordWitnessedMurder(new[] { _gang }, _law, "Ketch");
            _state.SetEarnedShunned(_law, false);
            Assert.IsFalse(_state.IsEarnedShunned(_law));
            Assert.IsTrue(_state.IsEarnedShunned(_gang));
            CollectionAssert.AreEqual(new[] { _gang }, _state.FineRecords[0].Owners);
        }

        [Test]
        public void RefusedActList_RollsTheRecordsBack()
        {
            _state.RecordWitnessedMurder(new[] { _gang }, _law, "Ketch");
            // PayFine applies, then the Join of a faction outside the catalog refuses the whole list.
            var acts = Acts(new FactionAct(FactionActKind.PayFine, _gang), new FactionAct(FactionActKind.Join, _outside));
            Assert.IsFalse(_state.CanApply(acts));
            _changes.Clear();
            Assert.IsFalse(_state.TryApply(acts, out _));
            CollectionAssert.AreEqual(new[] { _gang, _law }, _state.FineRecords[0].Owners);
            Assert.IsTrue(_state.IsEarnedShunned(_gang));
            Assert.IsEmpty(_changes, "a refused list raises nothing");
        }

        [Test]
        public void DryRun_LeavesTheLiveListAndRecordsUntouched()
        {
            _state.RecordWitnessedMurder(new[] { _gang }, _law, "Ketch");
            var list = _state.FineRecords;
            var record = list[0];
            Assert.IsTrue(_state.CanApply(Acts(new FactionAct(FactionActKind.PayFine, _gang), new FactionAct(FactionActKind.PayFine, _law))));
            Assert.AreSame(list, _state.FineRecords);
            Assert.AreSame(record, _state.FineRecords[0]);
            CollectionAssert.AreEqual(new[] { _gang, _law }, record.Owners);

            Assert.IsTrue(_state.TryApply(Acts(new FactionAct(FactionActKind.PayFine, _gang)), out _));
            Assert.AreSame(list, _state.FineRecords, "a success keeps the same list object");
            CollectionAssert.AreEqual(new[] { _law }, _state.FineRecords[0].Owners);
        }

        // ── Save ────────────────────────────────────────────────────────────────

        [Test]
        public void Save_RoundTrip_NamesOwnersAndOrder()
        {
            _state.RecordWitnessedMurder(new[] { _gang }, _law, "Ketch");
            _state.RecordWitnessedMurder(null, _law, null);
            var loaded = new PlayerFactionState(_catalog, _ => false);
            loaded.Restore(_state.Capture());

            Assert.AreEqual(2, loaded.FineRecords.Count);
            Assert.AreEqual("Ketch", loaded.FineRecords[0].VictimName);
            CollectionAssert.AreEqual(new[] { _gang, _law }, loaded.FineRecords[0].Owners);
            Assert.IsNull(loaded.FineRecords[1].VictimName);
            Assert.AreEqual(75, loaded.GetFine(_law));
            Assert.AreEqual(FactionStanding.Shunned, loaded.GetEffective(_gang));
        }

        [Test]
        public void Save_UnknownOwnerDropped_OwnerlessRecordSkipped()
        {
            var data = new FactionStateSaveData { fineRecords = new List<FineRecordSaveData>
            {
                new FineRecordSaveData { victimName = "Ketch", ownerIds = new List<string> { "gone", "law" } },
                new FineRecordSaveData { victimName = "Ghost", ownerIds = new List<string> { "gone" } }
            } };
            _state.Restore(data);
            Assert.AreEqual(1, _state.FineRecords.Count);
            CollectionAssert.AreEqual(new[] { _law }, _state.FineRecords[0].Owners);
            Assert.IsTrue(_state.IsDiscovered(_law));
        }

        [Test]
        public void Save_OlderSave_UnpaidCountBecomesUnnamedRecords()
        {
            var data = new FactionStateSaveData(); // no fineRecords list: an older save
            data.records.Add(new FactionRecordSaveData { factionId = "law", baseStanding = "Neutral", earnedShunned = true, unpaidMurders = 2 });
            data.records.Add(new FactionRecordSaveData { factionId = "gang", baseStanding = "Neutral", earnedShunned = true });
            _state.Restore(data);

            Assert.AreEqual(2, _state.GetUnpaidMurders(_law));
            Assert.AreEqual(75, _state.GetFine(_law));
            Assert.IsFalse(_state.IsCastOut(_law), "the murder shun now comes from the records");
            Assert.IsNull(_state.FineRecords[0].VictimName);
            Assert.IsTrue(_state.IsCastOut(_gang), "earned Shunned without a count stays cast out");
            Assert.AreEqual(40, _state.GetFine(_gang));
        }

        [Test]
        public void Save_OlderSave_DuplicateFactionEntry_MigratesOnce()
        {
            var data = new FactionStateSaveData();
            data.records.Add(new FactionRecordSaveData { factionId = "law", baseStanding = "Neutral", earnedShunned = true, unpaidMurders = 2 });
            data.records.Add(new FactionRecordSaveData { factionId = "law", baseStanding = "Neutral", earnedShunned = true, unpaidMurders = 2 });
            _state.Restore(data);
            Assert.AreEqual(2, _state.GetUnpaidMurders(_law));
            Assert.AreEqual(75, _state.GetFine(_law));
        }

        [Test]
        public void Save_NewSave_IgnoresTheLegacyCount()
        {
            var data = new FactionStateSaveData { fineRecords = new List<FineRecordSaveData>() };
            data.records.Add(new FactionRecordSaveData { factionId = "law", baseStanding = "Neutral", earnedShunned = true, unpaidMurders = 2 });
            _state.Restore(data);
            Assert.IsEmpty(_state.FineRecords);
            Assert.IsTrue(_state.IsCastOut(_law));
        }
    }
}
