using System.Collections.Generic;
using Game.Inventory;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>Rules of the Map tab (spec-map-tab): listed maps, the kept pick and the view math.</summary>
    public class MapScreenModelTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private T Create<T>() where T : ScriptableObject
        {
            var so = ScriptableObject.CreateInstance<T>();
            _created.Add(so);
            return so;
        }

        [Test]
        public void NoMap_HasMapFalse_RefusalLine()
        {
            var slots = new List<InventorySlot> { new InventorySlot(Create<ItemSO>(), 3) };
            Assert.IsFalse(MapScreenModel.HasMap(slots));
            Assert.IsFalse(MapScreenModel.HasMap(null));
            Assert.AreEqual("I have no map.", MapScreenModel.NoMapLine);
        }

        [Test]
        public void CarriedMaps_DistinctInInventoryOrder_OwnedOnly()
        {
            var a = Create<MapItemSO>();
            var b = Create<MapItemSO>();
            var slots = new List<InventorySlot>
            {
                new InventorySlot(Create<ItemSO>(), 1), new InventorySlot(b, 1), new InventorySlot(a, 2), new InventorySlot(b, 1),
            };
            var maps = new List<MapItemSO> { a }; // cleared first
            MapScreenModel.CarriedMaps(slots, maps);
            CollectionAssert.AreEqual(new[] { b, a }, maps);
            Assert.IsTrue(MapScreenModel.HasMap(slots));
        }

        [Test]
        public void PickAfterRefresh_KeepsCarriedPick_ElseFirst_ElseNull()
        {
            var a = Create<MapItemSO>();
            var b = Create<MapItemSO>();
            Assert.AreEqual(b, MapScreenModel.PickAfterRefresh(b, new[] { a, b }));
            Assert.AreEqual(a, MapScreenModel.PickAfterRefresh(b, new[] { a }));   // B sold / dropped
            Assert.AreEqual(a, MapScreenModel.PickAfterRefresh(null, new[] { a, b }));
            Assert.IsNull(MapScreenModel.PickAfterRefresh(a, new MapItemSO[0]));
        }

        [Test]
        public void FitScale_WholeMapInsideTheView()
        {
            Assert.AreEqual(0.3125f, MapScreenModel.FitScale(new Vector2(880, 690), new Vector2(2816, 2208)), 1e-4f);
            Assert.AreEqual(0.5f, MapScreenModel.FitScale(new Vector2(500, 1000), new Vector2(1000, 1000)), 1e-4f);
            Assert.AreEqual(0f, MapScreenModel.FitScale(new Vector2(880, 690), Vector2.zero));
        }

        [Test]
        public void ClampZoom_BetweenWholeMapAndMax()
        {
            Assert.AreEqual(1f, MapScreenModel.ClampZoom(0.4f));
            Assert.AreEqual(MapScreenModel.MAX_ZOOM, MapScreenModel.ClampZoom(10f));
            Assert.AreEqual(2f, MapScreenModel.ClampZoom(2f));
            Assert.AreEqual(1f, MapScreenModel.ClampZoom(float.NaN));
        }

        [Test]
        public void ClampOffset_EdgesStayOutsideTheFrame_NarrowAxisCentred()
        {
            var view = new Vector2(800, 600);
            // 1600 x 1200 map: up to 400 / 300 either way.
            Assert.AreEqual(new Vector2(400, -300), MapScreenModel.ClampOffset(new Vector2(900, -900), view, new Vector2(1600, 1200)));
            Assert.AreEqual(new Vector2(-120, 50), MapScreenModel.ClampOffset(new Vector2(-120, 50), view, new Vector2(1600, 1200)));
            // Narrower than the view on x: centred there.
            Assert.AreEqual(new Vector2(0, 100), MapScreenModel.ClampOffset(new Vector2(50, 100), view, new Vector2(700, 1200)));
        }

        [Test]
        public void ZoomAround_KeepsThePointUnderTheCursor()
        {
            Vector2 offset = new Vector2(10, -20), cursor = new Vector2(100, 50);
            Vector2 artPoint = (cursor - offset) / 0.5f;
            Vector2 next = MapScreenModel.ZoomAround(offset, 0.5f, 1.2f, cursor);
            Assert.That(Vector2.Distance(cursor, next + artPoint * 1.2f), Is.LessThan(1e-3f));
            Assert.AreEqual(offset, MapScreenModel.ZoomAround(offset, 0f, 1f, cursor));
        }
    }
}
