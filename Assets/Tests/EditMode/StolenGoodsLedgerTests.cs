using System.Collections.Generic;
using Game.Core;
using Game.Inventory;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    public class StolenGoodsLedgerTests
    {
        private ItemSO _bread;
        private ItemSO _potion;
        private readonly List<StolenItemCount> _items = new List<StolenItemCount>();

        [SetUp]
        public void SetUp()
        {
            StolenGoodsLedger.ClearAll();
            _bread = ScriptableObject.CreateInstance<ItemSO>();
            _potion = ScriptableObject.CreateInstance<ItemSO>();
        }

        [TearDown]
        public void TearDown()
        {
            StolenGoodsLedger.ClearAll();
            Object.DestroyImmediate(_bread);
            Object.DestroyImmediate(_potion);
        }

        [Test]
        public void Collect_SumsItemsAndGoldAcrossIncidents()
        {
            StolenGoodsLedger.Record(1, _potion);
            StolenGoodsLedger.Record(2, _bread);
            StolenGoodsLedger.Record(2, _bread);
            StolenGoodsLedger.Record(2, _potion);
            StolenGoodsLedger.RecordGold(2, 12);

            int gold = StolenGoodsLedger.Collect(new[] { 1, 2 }, _items);

            Assert.AreEqual(12, gold);
            Assert.AreEqual(2, _items.Count);
            Assert.AreEqual(_potion, _items[0].item);
            Assert.AreEqual(2, _items[0].count);
            Assert.AreEqual(_bread, _items[1].item);
            Assert.AreEqual(2, _items[1].count);
        }

        [Test]
        public void SplitByReturnTarget_OwnersGetTheirIncidents_RestIsKept()
        {
            var markA = new GameObject("MarkA");
            var markB = new GameObject("MarkB");
            try
            {
                StolenGoodsLedger.RecordGold(1, 20);          // pickpocketed from A
                StolenGoodsLedger.SetReturnTo(1, markA);
                StolenGoodsLedger.Record(2, _bread);          // a pickup: no owner to return to
                StolenGoodsLedger.Record(3, _potion);         // pickpocketed from B
                StolenGoodsLedger.SetReturnTo(3, markB);
                StolenGoodsLedger.RecordGold(4, 5);           // pickpocketed from A again
                StolenGoodsLedger.SetReturnTo(4, markA);
                var ids = new[] { 1, 2, 3, 4 };
                var owners = new List<GameObject>();
                var kept = new List<int>();

                StolenGoodsLedger.SplitByReturnTarget(ids, owners, kept);
                CollectionAssert.AreEqual(new[] { markA, markB }, owners);
                CollectionAssert.AreEqual(new[] { 2 }, kept);

                var forA = new List<int>();
                StolenGoodsLedger.IdsReturningTo(ids, markA, forA);
                CollectionAssert.AreEqual(new[] { 1, 4 }, forA);
                Assert.AreEqual(25, StolenGoodsLedger.Collect(forA, _items));
            }
            finally
            {
                Object.DestroyImmediate(markA);
                Object.DestroyImmediate(markB);
            }
        }

        [Test]
        public void SplitByReturnTarget_DestroyedOwner_GoodsAreKept()
        {
            var mark = new GameObject("Mark");
            StolenGoodsLedger.Record(1, _bread);
            StolenGoodsLedger.SetReturnTo(1, mark);
            Object.DestroyImmediate(mark);
            var owners = new List<GameObject>();
            var kept = new List<int>();

            StolenGoodsLedger.SplitByReturnTarget(new[] { 1 }, owners, kept);

            Assert.AreEqual(0, owners.Count);
            CollectionAssert.AreEqual(new[] { 1 }, kept);
        }

        [Test]
        public void Collect_SkipsUnknownAndDuplicateIds()
        {
            StolenGoodsLedger.Record(5, _bread);
            StolenGoodsLedger.RecordGold(5, 3);

            int gold = StolenGoodsLedger.Collect(new[] { 5, 5, 99 }, _items);

            Assert.AreEqual(3, gold);
            Assert.AreEqual(1, _items.Count);
            Assert.AreEqual(1, _items[0].count);
        }

        [Test]
        public void Record_IgnoresNullItemAndNonPositiveAmounts()
        {
            StolenGoodsLedger.Record(1, null);
            StolenGoodsLedger.Record(1, _bread, 0);
            StolenGoodsLedger.RecordGold(1, 0);

            Assert.IsFalse(StolenGoodsLedger.HasGoods(new[] { 1 }));
        }

        [Test]
        public void HasGoods_TrueForGoldOnlyIncident()
        {
            StolenGoodsLedger.RecordGold(7, 4);
            Assert.IsTrue(StolenGoodsLedger.HasGoods(new[] { 7 }));
            Assert.IsFalse(StolenGoodsLedger.HasGoods(new[] { 8 }));
        }

        [Test]
        public void Clear_ForgetsIncidentsAndRefusals()
        {
            StolenGoodsLedger.Record(1, _bread);
            StolenGoodsLedger.MarkRefused(new[] { 1 });

            StolenGoodsLedger.Clear(new[] { 1 });

            Assert.IsFalse(StolenGoodsLedger.HasGoods(new[] { 1 }));
            Assert.IsFalse(StolenGoodsLedger.HasRefused);
        }

        [Test]
        public void TakeRefused_ReturnsRefusedGoodsOnlyThenClearsThem()
        {
            StolenGoodsLedger.Record(1, _bread);
            StolenGoodsLedger.RecordGold(1, 10);
            StolenGoodsLedger.Record(2, _potion);
            StolenGoodsLedger.MarkRefused(new[] { 1 });

            int gold = StolenGoodsLedger.TakeRefused(_items);

            Assert.AreEqual(10, gold);
            Assert.AreEqual(1, _items.Count);
            Assert.AreEqual(_bread, _items[0].item);
            Assert.IsFalse(StolenGoodsLedger.HasRefused);
            Assert.IsFalse(StolenGoodsLedger.HasGoods(new[] { 1 }));
            Assert.IsTrue(StolenGoodsLedger.HasGoods(new[] { 2 }));
        }

        [Test]
        public void ClearRefused_ForgetsOnlyRefusedIncidents()
        {
            StolenGoodsLedger.Record(1, _bread);
            StolenGoodsLedger.Record(2, _potion);
            StolenGoodsLedger.MarkRefused(new[] { 1 });
            Assert.IsTrue(StolenGoodsLedger.IsRefused(1));

            StolenGoodsLedger.ClearRefused();

            Assert.IsFalse(StolenGoodsLedger.IsRefused(1));
            Assert.IsFalse(StolenGoodsLedger.HasGoods(new[] { 1 }));
            Assert.IsTrue(StolenGoodsLedger.HasGoods(new[] { 2 }));
        }

        [Test]
        public void MarkRefused_IgnoresIncidentsWithoutGoods()
        {
            StolenGoodsLedger.MarkRefused(new[] { 3 });
            Assert.IsFalse(StolenGoodsLedger.HasRefused);
        }

        [Test]
        public void Request_ClampsResultsToRequested()
        {
            var request = new StolenGoodsRequest(new GameObject("victim"), new[] { new StolenItemCount(_bread, 2) }, 5, take: false);
            try
            {
                Assert.IsTrue(request.TryHandleItems(new[] { 9 }));
                Assert.IsTrue(request.TryHandleGold(50));
                Assert.IsFalse(request.TryHandleGold(1));
                Assert.AreEqual(2, request.ItemResult(0));
                Assert.AreEqual(5, request.GoldResult);
                Assert.IsTrue(request.HasAny);
            }
            finally { Object.DestroyImmediate(request.Victim); }
        }

        [Test]
        public void Request_NothingAvailable_HasAnyFalse()
        {
            var request = new StolenGoodsRequest(new GameObject("victim"), new[] { new StolenItemCount(_bread, 2) }, 5, take: false);
            try
            {
                request.TryHandleItems(new[] { 0 });
                request.TryHandleGold(0);
                Assert.IsFalse(request.HasAny);
            }
            finally { Object.DestroyImmediate(request.Victim); }
        }

        // Quest items of a container theft go back into the container (spec-carried-quest-item-fact).

        private InventorySystem Container()
        {
            var go = new GameObject("Stash");
            go.SetActive(false);
            return go.AddComponent<InventorySystem>();
        }

        [Test]
        public void ContainerTheft_QuestItemTakenOut_TheRestStays()
        {
            InventorySystem stash = Container();
            try
            {
                _bread.isQuestItem = true;
                StolenGoodsLedger.SetSourceContainer(1, stash);
                StolenGoodsLedger.Record(1, _bread);
                StolenGoodsLedger.Record(1, _potion);
                StolenGoodsLedger.RecordGold(1, 12);

                Assert.IsTrue(StolenGoodsLedger.TakeOutQuestItems(1, _items, out InventorySystem container));
                Assert.AreSame(stash, container);
                Assert.AreEqual(1, _items.Count);
                Assert.AreSame(_bread, _items[0].item);

                Assert.AreEqual(12, StolenGoodsLedger.Collect(new[] { 1 }, _items));
                Assert.AreEqual(1, _items.Count, "the catcher keeps the potion only");
                Assert.AreSame(_potion, _items[0].item);
            }
            finally { Object.DestroyImmediate(stash.gameObject); }
        }

        [Test]
        public void ContainerGone_QuestItemStillTakenOut_WithoutContainer()
        {
            InventorySystem stash = Container();
            _bread.isQuestItem = true;
            StolenGoodsLedger.SetSourceContainer(1, stash);
            StolenGoodsLedger.Record(1, _bread);
            Object.DestroyImmediate(stash.gameObject);

            Assert.IsTrue(StolenGoodsLedger.TakeOutQuestItems(1, _items, out InventorySystem container));
            Assert.IsNull(container);
            StolenGoodsLedger.Collect(new[] { 1 }, _items);
            Assert.AreEqual(0, _items.Count, "the catcher doesn't get it");
        }

        [Test]
        public void LooseQuestItem_IsNotTakenOut()
        {
            _bread.isQuestItem = true;
            StolenGoodsLedger.Record(1, _bread);
            Assert.IsFalse(StolenGoodsLedger.TakeOutQuestItems(1, _items, out _));
            StolenGoodsLedger.Collect(new[] { 1 }, _items);
            Assert.AreEqual(1, _items.Count);
        }
    }
}
