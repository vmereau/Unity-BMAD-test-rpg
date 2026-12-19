using System;
using System.Collections.Generic;
using Game.Core;
using NUnit.Framework;
using UnityEngine.TestTools;
using System.Text.RegularExpressions;

namespace Tests.EditMode
{
    /// <summary>spec-save-in-combat: the fight record's participant registry (capture, restore, older saves, a failing participant).</summary>
    public class FightRecordTests
    {
        private sealed class FakeParticipant : IFightRecordParticipant
        {
            public string Key;
            public bool Throws;
            public FightSaveData Restored;
            public int RestoreCalls;

            public void CaptureFight(FightSaveData record)
            {
                if (Throws) throw new InvalidOperationException("capture boom");
                record.fighters.Add(new FighterSaveData { key = Key, health = 10f });
            }

            public void RestoreFight(FightSaveData record)
            {
                RestoreCalls++;
                if (Throws) throw new InvalidOperationException("restore boom");
                Restored = record;
            }
        }

        [SetUp]
        public void SetUp() => FightRecord.Clear();

        [TearDown]
        public void TearDown() => FightRecord.Clear();

        [Test]
        public void Capture_CollectsEveryParticipant_AlwaysReturnsARecord()
        {
            Assert.IsNotNull(FightRecord.Capture(), "empty: still a record");
            Assert.AreEqual(0, FightRecord.Capture().fighters.Count);

            FightRecord.Register(new FakeParticipant { Key = "a" });
            FightRecord.Register(new FakeParticipant { Key = "b" });
            var record = FightRecord.Capture();

            CollectionAssert.AreEquivalent(new[] { "a", "b" }, record.fighters.ConvertAll(f => f.key));
            Assert.IsNull(record.arena);
        }

        [Test]
        public void Register_Twice_CountsOnce_UnregisterRemoves()
        {
            var p = new FakeParticipant { Key = "a" };
            FightRecord.Register(p);
            FightRecord.Register(p);
            FightRecord.Register(null);
            Assert.AreEqual(1, FightRecord.Count);

            FightRecord.Unregister(p);
            FightRecord.Unregister(null);
            Assert.AreEqual(0, FightRecord.Count);
            Assert.AreEqual(0, FightRecord.Capture().fighters.Count);
        }

        [Test]
        public void Restore_NullRecord_HandsAnEmptyOne()
        {
            var p = new FakeParticipant { Key = "a" };
            FightRecord.Register(p);

            FightRecord.Restore(null);

            Assert.AreEqual(1, p.RestoreCalls);
            Assert.IsNotNull(p.Restored);
            Assert.IsNotNull(p.Restored.fighters);
            Assert.IsNull(p.Restored.arena);
        }

        [Test]
        public void Restore_HandsTheSameRecordToEveryParticipant()
        {
            var a = new FakeParticipant { Key = "a" };
            var b = new FakeParticipant { Key = "b" };
            FightRecord.Register(a);
            FightRecord.Register(b);
            var record = new FightSaveData { fighters = null, arena = new ArenaMatchSaveData { fight = "f", phase = "SignedUp" } };

            FightRecord.Restore(record);

            Assert.AreSame(record, a.Restored);
            Assert.AreSame(record, b.Restored);
            Assert.IsNotNull(record.fighters, "a null list from an odd file is replaced by an empty one");
        }

        [Test]
        public void AThrowingParticipant_IsLogged_TheOthersStillRun()
        {
            var bad = new FakeParticipant { Key = "bad", Throws = true };
            var good = new FakeParticipant { Key = "good" };
            FightRecord.Register(bad);
            FightRecord.Register(good);

            LogAssert.Expect(UnityEngine.LogType.Error, new Regex("Fight record capture failed"));
            var record = FightRecord.Capture();
            Assert.AreEqual(new List<string> { "good" }, record.fighters.ConvertAll(f => f.key));

            LogAssert.Expect(UnityEngine.LogType.Error, new Regex("Fight record restore failed"));
            Assert.DoesNotThrow(() => FightRecord.Restore(record));
            Assert.AreEqual(1, good.RestoreCalls);
        }
    }
}
