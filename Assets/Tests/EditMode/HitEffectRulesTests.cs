using Game.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    public class HitEffectRulesTests
    {
        private const float TOLERANCE = 1e-5f;
        private static readonly Color DefaultRed = new(0.4f, 0.1f, 0.1f, 1f);

        // --- Kind ---

        [TestCase(DamageType.Slash, HitEffectKind.SlashFlesh)]
        [TestCase(DamageType.Blunt, HitEffectKind.BluntFlesh)]
        [TestCase(DamageType.Pierce, HitEffectKind.PierceFlesh)]
        public void KindFor_NotBlocked_FleshByDamageType(DamageType type, HitEffectKind expected)
        {
            Assert.AreEqual(expected, HitEffectRules.KindFor(HitResult.NotBlocked, type, blockerHasGear: false));
            Assert.AreEqual(expected, HitEffectRules.KindFor(HitResult.NotBlocked, type, blockerHasGear: true));
        }

        [Test]
        public void KindFor_BlockWithGear_Sparks()
        {
            Assert.AreEqual(HitEffectKind.Sparks, HitEffectRules.KindFor(HitResult.Blocked, DamageType.Slash, true));
        }

        [Test]
        public void KindFor_PerfectBlockWithGear_PerfectSparks()
        {
            Assert.AreEqual(HitEffectKind.PerfectSparks,
                HitEffectRules.KindFor(HitResult.PerfectBlock, DamageType.Blunt, true));
        }

        [TestCase(HitResult.Blocked)]
        [TestCase(HitResult.PerfectBlock)]
        public void KindFor_BlockWithoutGear_Thud(HitResult result)
        {
            Assert.AreEqual(HitEffectKind.Thud, HitEffectRules.KindFor(result, DamageType.Pierce, false));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void KindFor_Dodged_None(bool gear)
        {
            Assert.AreEqual(HitEffectKind.None, HitEffectRules.KindFor(HitResult.Dodged, DamageType.Slash, gear));
        }

        [Test]
        public void NeedsBlockGear_OnlyForBlocks()
        {
            Assert.IsTrue(HitEffectRules.NeedsBlockGear(HitResult.Blocked));
            Assert.IsTrue(HitEffectRules.NeedsBlockGear(HitResult.PerfectBlock));
            Assert.IsFalse(HitEffectRules.NeedsBlockGear(HitResult.NotBlocked));
            Assert.IsFalse(HitEffectRules.NeedsBlockGear(HitResult.Dodged));
        }

        // --- Direction ---

        private static readonly Vector3 Attacker = new(0f, 0f, 0f);
        private static readonly Vector3 Point = new(0f, 1.2f, 1f); // in front of the attacker, chest height

        [Test]
        public void Spray_Slash_FollowsBladeVelocity()
        {
            Vector3 velocity = new(3f, -1f, 0f);
            AssertDirection(velocity.normalized,
                HitEffectRules.SprayDirection(HitEffectKind.SlashFlesh, Point, Attacker, velocity));
        }

        [Test]
        public void Spray_Slash_ZeroVelocity_FallsBackAwayFromAttacker()
        {
            AssertDirection(Vector3.forward,
                HitEffectRules.SprayDirection(HitEffectKind.SlashFlesh, Point, Attacker, Vector3.zero));
        }

        [Test]
        public void Spray_Slash_BelowMinSpeed_FallsBackAwayFromAttacker()
        {
            Vector3 slow = new(HitEffectRules.MIN_SLASH_SPEED * 0.5f, 0f, 0f);
            AssertDirection(Vector3.forward, HitEffectRules.SprayDirection(HitEffectKind.SlashFlesh, Point, Attacker, slow));
        }

        [Test]
        public void Spray_Pierce_BackAlongStrike()
        {
            Vector3 flight = new(0f, -4f, 30f); // arrow coming down onto the target
            AssertDirection(-flight.normalized,
                HitEffectRules.SprayDirection(HitEffectKind.PierceFlesh, Point, Attacker, flight));
        }

        [Test]
        public void Spray_Sparks_IgnoreVelocity()
        {
            AssertDirection(Vector3.back,
                HitEffectRules.SprayDirection(HitEffectKind.Sparks, Point, Attacker, new Vector3(5f, 0f, 0f)));
        }

        [Test]
        public void ArrowFlightVelocity_LaunchToHitAtSpeed()
        {
            Vector3 v = PlayerCombat.ArrowFlightVelocity(new Vector3(0f, 1f, 0f), new Vector3(0f, 1f, 10f), 40f);
            AssertDirection(new Vector3(0f, 0f, 40f), v);
            AssertDirection(Vector3.zero, PlayerCombat.ArrowFlightVelocity(Vector3.one, Vector3.one, 40f));
        }

        // --- Block gear ---

        [TestCase(true, false, false, true)]   // shield, no weapon (fists drawn never hold it, but the rule allows it)
        [TestCase(false, true, false, true)]   // melee weapon
        [TestCase(false, true, true, false)]   // bow only
        [TestCase(true, true, true, true)]     // shield + bow
        [TestCase(false, false, false, false)] // fists / creature
        public void HasBlockGear_ShieldOrMeleeWeapon(bool shield, bool weapon, bool bow, bool expected)
        {
            Assert.AreEqual(expected, HitEffectRules.HasBlockGear(shield, weapon, bow));
        }

        [Test]
        public void Spray_Blunt_AwayFromAttacker_Horizontal()
        {
            AssertDirection(Vector3.forward,
                HitEffectRules.SprayDirection(HitEffectKind.BluntFlesh, Point, Attacker, new Vector3(1f, 0f, 0f)));
        }

        [TestCase(HitEffectKind.PierceFlesh)]
        [TestCase(HitEffectKind.Sparks)]
        [TestCase(HitEffectKind.PerfectSparks)]
        [TestCase(HitEffectKind.Thud)]
        public void Spray_TowardAttacker(HitEffectKind kind)
        {
            AssertDirection(Vector3.back, HitEffectRules.SprayDirection(kind, Point, Attacker, Vector3.zero));
        }

        [Test]
        public void Spray_AttackerDirectlyBelow_GoesUp()
        {
            Vector3 above = new(0f, 2f, 0f);
            AssertDirection(Vector3.up, HitEffectRules.SprayDirection(HitEffectKind.PierceFlesh, above, Attacker, Vector3.zero));
            AssertDirection(Vector3.up, HitEffectRules.SprayDirection(HitEffectKind.BluntFlesh, above, Attacker, Vector3.zero));
        }

        // --- Tint ---

        [Test]
        public void Tint_Flesh_UsesVictimBlood()
        {
            BloodSO ichor = ScriptableObject.CreateInstance<BloodSO>();
            ichor.color = new Color(0.1f, 0.12f, 0.2f, 1f);
            Assert.AreEqual(ichor.color, HitEffectRules.TintFor(HitEffectKind.PierceFlesh, ichor, DefaultRed));
            Object.DestroyImmediate(ichor);
        }

        [Test]
        public void Tint_Flesh_NoBlood_DefaultRed()
        {
            Assert.AreEqual(DefaultRed, HitEffectRules.TintFor(HitEffectKind.SlashFlesh, null, DefaultRed));
        }

        [TestCase(HitEffectKind.Sparks)]
        [TestCase(HitEffectKind.PerfectSparks)]
        [TestCase(HitEffectKind.Thud)]
        public void Tint_NonFlesh_White(HitEffectKind kind)
        {
            BloodSO blood = ScriptableObject.CreateInstance<BloodSO>();
            Assert.AreEqual(Color.white, HitEffectRules.TintFor(kind, blood, DefaultRed));
            Object.DestroyImmediate(blood);
        }

        private static void AssertDirection(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(expected.x, actual.x, TOLERANCE, $"x of {actual}");
            Assert.AreEqual(expected.y, actual.y, TOLERANCE, $"y of {actual}");
            Assert.AreEqual(expected.z, actual.z, TOLERANCE, $"z of {actual}");
        }
    }
}
