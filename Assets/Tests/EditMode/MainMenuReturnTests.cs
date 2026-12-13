using Game.AI;
using Game.Core;
using Game.Inventory;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// <see cref="MainMenuReturn.ResetSession"/>: going back to the main menu clears every play-session static, as a fresh
    /// Play would (spec-death-main-menu-origin-sleep-loading-slate-and-bone).
    /// </summary>
    public class MainMenuReturnTests
    {
        private ItemSO _item;
        private readonly object _owner = new();
        private readonly object _target = new();

        [SetUp]
        public void SetUp() => _item = ScriptableObject.CreateInstance<ItemSO>();

        [TearDown]
        public void TearDown()
        {
            MainMenuReturn.ResetSession();
            Object.DestroyImmediate(_item);
        }

        [Test]
        public void ResetSession_ClearsEveryPlaySessionStatic()
        {
            const int theftId = 910_001;
            SaveSystem.BlockSaving(_owner);
            GameSession.RequestLoad("slot_1");
            GameSession.SetOrigin("origin_test");
            StolenGoodsLedger.Record(theftId, _item);
            Assert.IsTrue(AttackTokenRegistry.TryTake(_target, _owner, 1), "setup: token taken");
            Assert.IsTrue(TheftPursuitRegistry.TryClaim(theftId), "setup: theft claimed");
            Assert.IsTrue(SaveSystem.HasSaveBlockers, "setup: saving blocked");
            Assert.IsTrue(GameSession.HasPendingLoad, "setup: load pending");
            Assert.IsTrue(StolenGoodsLedger.HasGoods(new[] { theftId }), "setup: goods recorded");

            MainMenuReturn.ResetSession();

            Assert.IsFalse(SaveSystem.HasSaveBlockers, "save blockers");
            Assert.IsFalse(GameSession.HasPendingLoad, "pending load");
            Assert.IsNull(GameSession.TakeOriginId(), "picked origin");
            Assert.IsFalse(StolenGoodsLedger.HasGoods(new[] { theftId }), "stolen goods ledger");
            Assert.AreEqual(0, AttackTokenRegistry.CountOn(_target), "attack tokens");
            Assert.IsFalse(TheftPursuitRegistry.IsClaimed(theftId), "theft pursuit claims");
        }
    }
}
