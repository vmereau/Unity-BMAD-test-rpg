using System.Collections.Generic;
using System.Reflection;
using Game.Player;
using Game.World;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// PlayerSeating stand-up (spec-camp-population-fixes): a load reloads the region, so the seat the player sat on is
    /// destroyed before the player restore stands him up. Edit Mode: Awake doesn't run, dependencies are set by reflection.
    /// </summary>
    public class PlayerSeatingTests
    {
        private readonly List<Object> _cleanup = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _cleanup) if (o != null) Object.DestroyImmediate(o);
            _cleanup.Clear();
        }

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);

        private (PlayerSeating seating, PlayerStateManager state, Seat seat) SeatedPlayer()
        {
            var player = new GameObject("Player");
            _cleanup.Add(player);
            PlayerStateManager state = player.AddComponent<PlayerStateManager>(); // RequireComponent adds the rest
            var seating = player.AddComponent<PlayerSeating>();
            Set(seating, "_stateManager", state);
            var seatGo = new GameObject("Seat");
            _cleanup.Add(seatGo);
            var seat = seatGo.AddComponent<Seat>();
            var approach = new GameObject("Approach").transform;
            approach.SetParent(seatGo.transform);
            var anchor = new GameObject("SitAnchor").transform;
            anchor.SetParent(seatGo.transform);
            Set(seat, "_approach", approach);
            Set(seat, "_sitAnchor", anchor);
            Assert.IsTrue(seat.TryOccupy(player));
            Set(seating, "_seat", seat);
            state.SetSeated(true, 1);
            return (seating, state, seat);
        }

        [Test]
        public void StandUp_SeatAlive_ClearsSeatedAndReleasesSeat()
        {
            var (seating, state, seat) = SeatedPlayer();
            seating.StandUp(false);
            Assert.IsFalse(state.IsSeated);
            Assert.IsNull(seating.CurrentSeat);
            Assert.IsNull(seat.Occupant);
        }

        // The Space that stands him up must not jump too, nor the E use what he looks at (PlayerSeating runs before both).
        [Test]
        public void StandUp_TheKeyThatDidIt_DoesNothingElseThisFrame()
        {
            var (seating, state, _) = SeatedPlayer();
            Assert.IsFalse(state.StoodUpThisFrame);
            seating.StandUp(false);
            Assert.IsTrue(state.StoodUpThisFrame);
            Assert.IsFalse(state.CanJump());
        }

        [Test]
        public void StandUp_SeatDestroyedWithItsRegion_StillClearsSeated()
        {
            var (seating, state, seat) = SeatedPlayer();
            Object.DestroyImmediate(seat.gameObject); // region reloaded by a load before the player restore
            seating.StandUp(false);
            Assert.IsFalse(state.IsSeated, "a destroyed seat left the player seated (busy, unable to move) after a load");
            Assert.IsTrue(ReferenceEquals(seating.CurrentSeat, null));
        }
    }
}
