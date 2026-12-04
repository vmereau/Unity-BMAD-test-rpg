using System.Collections.Generic;
using System.Reflection;
using Game.AI;
using Game.Combat;
using Game.Factions;
using Game.Stealth;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// Edit Mode tests for TargetRegistry.FindClosestHostile filtering logic.
    /// FactionMember.OnEnable/OnDisable are thin passthroughs to TargetRegistry.Register/Unregister;
    /// MonoBehaviour lifecycle callbacks are not reliably invoked in Edit Mode, so registration is
    /// driven explicitly via the public API here (project rule: do not test MonoBehaviour lifecycle
    /// in Edit Mode). The private _faction/_damageable fields are injected via reflection to build a
    /// fully-resolved member without relying on Awake (mirrors WorldStateManagerFactsTests).
    /// </summary>
    public class TargetRegistryTests
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;

        private static readonly FieldInfo s_faction = typeof(FactionMember).GetField("_faction", Instance);
        private static readonly FieldInfo s_resolvedFaction = typeof(FactionMember).GetField("_resolvedFaction", Instance);
        private static readonly FieldInfo s_damageable = typeof(FactionMember).GetField("_damageable", Instance);
        private static readonly FieldInfo s_members =
            typeof(TargetRegistry).GetField("_members", BindingFlags.Static | BindingFlags.NonPublic);
        private static readonly PropertyInfo s_player = typeof(TargetRegistry).GetProperty("Player");

        private static void ResetRegistry()
        {
            ((HashSet<FactionMember>)s_members.GetValue(null)).Clear();
            s_player.SetValue(null, null);
        }

        private readonly List<Object> _cleanup = new();

        private class StubDamageable : MonoBehaviour, IDamageable
        {
            public bool IsDead { get; set; }
            public void TakeDamage(float amount) { }
            public void TakeDamage(float amount, GameObject attacker, DamageType type) { }
            public bool IsUnconscious => false;
            public HitResult TryReceiveHit(GameObject attacker) => HitResult.NotBlocked;
        }

        private class StubStealthTarget : MonoBehaviour, IStealthTarget
        {
            public bool IsSneaking => false;
            public Vector3 VisibilityPoint => transform.position;
            public MovementNoise Noise => MovementNoise.Silent;
        }

        private static readonly PropertyInfo s_stealthTarget = typeof(FactionMember).GetProperty("StealthTarget");

        // Marks a member as a stealth target (the player) — FactionMember.Awake would resolve it from the sibling.
        private static void MakeStealthTarget(FactionMember m)
        {
            var stub = m.gameObject.AddComponent<StubStealthTarget>();
            s_stealthTarget.SetValue(m, stub);
        }

        private FactionMember MakeMember(string name, FactionSO faction, Vector3 position, bool dead = false)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            var dmg = go.AddComponent<StubDamageable>();
            dmg.IsDead = dead;
            var m = go.AddComponent<FactionMember>();
            // Build a fully-resolved member without depending on Awake/OnEnable firing in Edit Mode.
            s_faction.SetValue(m, faction);
            s_resolvedFaction.SetValue(m, faction);
            s_damageable.SetValue(m, dmg);
            TargetRegistry.Register(m);
            _cleanup.Add(go);
            return m;
        }

        private FactionSO MakeFaction(string name, List<FactionSO> hostile = null)
        {
            var f = ScriptableObject.CreateInstance<FactionSO>();
            f.factionName = name;
            f.InitForTest(hostile ?? new List<FactionSO>());
            _cleanup.Add(f);
            return f;
        }

        [SetUp]
        public void SetUp()
        {
            // Guarantee isolation — the registry is static and survives between Edit Mode tests.
            ResetRegistry();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _cleanup) if (o != null) Object.DestroyImmediate(o);
            _cleanup.Clear();
            ResetRegistry();
        }

        [Test]
        public void FindClosestHostile_ReturnsRegisteredHostileMember()
        {
            var fA = MakeFaction("A");
            var fB = MakeFaction("B");
            fA.InitForTest(new List<FactionSO> { fB });
            MakeMember("B1", fB, new Vector3(2, 0, 0));
            var result = TargetRegistry.FindClosestHostile(fA, Vector3.zero, 10f);
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Faction, Is.EqualTo(fB));
        }

        [Test]
        public void FindClosestHostile_SkipsNonHostileFactions()
        {
            var fA = MakeFaction("A");
            var fNeutral = MakeFaction("Neutral");
            MakeMember("N1", fNeutral, new Vector3(2, 0, 0));
            Assert.That(TargetRegistry.FindClosestHostile(fA, Vector3.zero, 10f), Is.Null);
        }

        [Test]
        public void FindClosestHostile_ReturnsNearestWhenMultipleHostiles()
        {
            var fA = MakeFaction("A");
            var fB = MakeFaction("B");
            fA.InitForTest(new List<FactionSO> { fB });
            var far = MakeMember("Far", fB, new Vector3(8, 0, 0));
            var near = MakeMember("Near", fB, new Vector3(2, 0, 0));
            var result = TargetRegistry.FindClosestHostile(fA, Vector3.zero, 10f);
            Assert.That(result, Is.EqualTo(near));
        }

        [Test]
        public void FindClosestHostile_SkipsDeadMembers()
        {
            var fA = MakeFaction("A");
            var fB = MakeFaction("B");
            fA.InitForTest(new List<FactionSO> { fB });
            MakeMember("Dead", fB, new Vector3(2, 0, 0), dead: true);
            Assert.That(TargetRegistry.FindClosestHostile(fA, Vector3.zero, 10f), Is.Null);
        }

        [Test]
        public void FindClosestHostile_SkipsOutOfRange()
        {
            var fA = MakeFaction("A");
            var fB = MakeFaction("B");
            fA.InitForTest(new List<FactionSO> { fB });
            MakeMember("Far", fB, new Vector3(20, 0, 0));
            Assert.That(TargetRegistry.FindClosestHostile(fA, Vector3.zero, 10f), Is.Null);
        }

        [Test]
        public void FindClosestHostile_ReturnsNull_WhenMyFactionIsNull()
        {
            Assert.That(TargetRegistry.FindClosestHostile(null, Vector3.zero, 10f), Is.Null);
        }

        [Test]
        public void Unregister_RemovesMemberFromRegistry()
        {
            var fA = MakeFaction("A");
            var fB = MakeFaction("B");
            fA.InitForTest(new List<FactionSO> { fB });
            var m = MakeMember("B1", fB, new Vector3(2, 0, 0));
            Assert.That(TargetRegistry.FindClosestHostile(fA, Vector3.zero, 10f), Is.Not.Null); // registered
            TargetRegistry.Unregister(m);
            Assert.That(TargetRegistry.FindClosestHostile(fA, Vector3.zero, 10f), Is.Null);
        }

        [Test]
        public void FindClosestHostile_SkipStealthTargets_IgnoresStealthMembers()
        {
            var fA = MakeFaction("A");
            var fB = MakeFaction("B");
            fA.InitForTest(new List<FactionSO> { fB });
            var player = MakeMember("Player", fB, new Vector3(1, 0, 0));
            MakeStealthTarget(player);
            var npc = MakeMember("Npc", fB, new Vector3(5, 0, 0));

            Assert.That(TargetRegistry.FindClosestHostile(fA, Vector3.zero, 10f), Is.EqualTo(player));
            Assert.That(TargetRegistry.FindClosestHostile(fA, Vector3.zero, 10f, skipStealthTargets: true), Is.EqualTo(npc));
        }

        [Test]
        public void FindClosestHostileStealthTarget_ReturnsOnlyStealthMembers()
        {
            var fA = MakeFaction("A");
            var fB = MakeFaction("B");
            fA.InitForTest(new List<FactionSO> { fB });
            MakeMember("Npc", fB, new Vector3(1, 0, 0));
            var player = MakeMember("Player", fB, new Vector3(5, 0, 0));
            MakeStealthTarget(player);

            Assert.That(TargetRegistry.FindClosestHostileStealthTarget(fA, Vector3.zero, 10f), Is.EqualTo(player));
            Assert.That(TargetRegistry.FindClosestHostileStealthTarget(fA, Vector3.zero, 4f), Is.Null);
        }

        [Test]
        public void FindClosestHostileStealthTarget_SkipsDeadAndNonHostile()
        {
            var fA = MakeFaction("A");
            var fB = MakeFaction("B");
            var fC = MakeFaction("C");
            fA.InitForTest(new List<FactionSO> { fB });
            var dead = MakeMember("DeadPlayer", fB, new Vector3(1, 0, 0), dead: true);
            MakeStealthTarget(dead);
            var friendly = MakeMember("FriendlyPlayer", fC, new Vector3(2, 0, 0));
            MakeStealthTarget(friendly);

            Assert.That(TargetRegistry.FindClosestHostileStealthTarget(fA, Vector3.zero, 10f), Is.Null);
        }

        // Builds a resolved player member (stealth target) and registers it — Register reads IsPlayer.
        private FactionMember MakePlayer(string name, FactionSO faction)
        {
            var go = new GameObject(name);
            var dmg = go.AddComponent<StubDamageable>();
            var m = go.AddComponent<FactionMember>();
            s_faction.SetValue(m, faction);
            s_resolvedFaction.SetValue(m, faction);
            s_damageable.SetValue(m, dmg);
            MakeStealthTarget(m);
            TargetRegistry.Register(m);
            _cleanup.Add(go);
            return m;
        }

        [Test]
        public void Player_SetOnRegister_ClearedOnUnregister()
        {
            var player = MakePlayer("Player", MakeFaction("P"));
            Assert.That(TargetRegistry.Player, Is.EqualTo(player));

            TargetRegistry.Unregister(player);
            Assert.That(TargetRegistry.Player, Is.Null);
        }

        [Test]
        public void Player_NotSetByNonPlayerMember()
        {
            MakeMember("Npc", MakeFaction("A"), Vector3.zero);
            Assert.That(TargetRegistry.Player, Is.Null);
        }

        [Test]
        public void Player_SecondPlayerMember_KeepsFirst()
        {
            var first = MakePlayer("Player1", MakeFaction("P"));
            MakePlayer("Player2", MakeFaction("P2"));
            Assert.That(TargetRegistry.Player, Is.EqualTo(first));
        }

        [Test]
        public void Player_FirstUnregisters_SecondPromoted()
        {
            var first = MakePlayer("Player1", MakeFaction("P"));
            var second = MakePlayer("Player2", MakeFaction("P2"));
            TargetRegistry.Unregister(first);
            Assert.That(TargetRegistry.Player, Is.EqualTo(second));
        }

        [Test]
        public void Player_DisabledStealthComponent_StillPlayer()
        {
            var player = MakePlayer("Player", MakeFaction("P"));
            ((Behaviour)player.GetComponent<IStealthTarget>()).enabled = false;
            Assert.That(player.StealthTarget, Is.Null);
            Assert.That(player.IsPlayer, Is.True);
        }
    }
}
