using System.Collections.Generic;
using Game.AI;
using Game.Core;
using Game.Factions;
using Game.NPC;
using NUnit.Framework;
using UnityEngine;

public class PlayerRelationshipTests
{
    [TestCase(true, false, PlayerRelationshipOverride.Friendly, true, RelationshipTier.Hostile)]   // hostile beats an override
    [TestCase(true, true, PlayerRelationshipOverride.Faction, false, RelationshipTier.Hostile)]
    [TestCase(true, false, PlayerRelationshipOverride.Neutral, true, RelationshipTier.Hostile)]    // can't calm a hostile faction
    [TestCase(false, false, PlayerRelationshipOverride.Faction, false, RelationshipTier.Neutral)]
    [TestCase(false, true, PlayerRelationshipOverride.Faction, false, RelationshipTier.Friendly)]  // allied faction
    [TestCase(false, false, PlayerRelationshipOverride.Friendly, true, RelationshipTier.Friendly)] // Fabien fed
    [TestCase(false, false, PlayerRelationshipOverride.Friendly, false, RelationshipTier.Neutral)] // Fabien not fed yet
    [TestCase(false, true, PlayerRelationshipOverride.Friendly, false, RelationshipTier.Friendly)] // falls back to faction
    [TestCase(false, true, PlayerRelationshipOverride.Neutral, true, RelationshipTier.Neutral)]    // override beats alliance
    [TestCase(false, true, PlayerRelationshipOverride.Neutral, false, RelationshipTier.Friendly)]
    public void Resolve_Matrix(bool hostile, bool allied, PlayerRelationshipOverride ov, bool conditionMet,
        RelationshipTier expected)
    {
        Assert.AreEqual(expected, PlayerRelationship.Resolve(hostile, allied, ov, conditionMet));
    }

    // spec-faction-7-join-the-company: only a personal (override) friend lets a pickpocket go, never standing alone.
    [TestCase(false, PlayerRelationshipOverride.Friendly, true, true)]   // Fabien fed
    [TestCase(false, PlayerRelationshipOverride.Friendly, false, false)] // Fabien not fed yet
    [TestCase(false, PlayerRelationshipOverride.Faction, false, false)]  // a fellow member: Friendly from standing only
    [TestCase(false, PlayerRelationshipOverride.Neutral, true, false)]
    [TestCase(true, PlayerRelationshipOverride.Friendly, true, false)]   // hostile beats the override
    public void IsFriendlyByOverride_Matrix(bool hostile, PlayerRelationshipOverride ov, bool conditionMet, bool expected)
    {
        Assert.AreEqual(expected, PlayerRelationship.IsFriendlyByOverride(hostile, ov, conditionMet));
    }

    [Test]
    public void IsFriendlyByOverride_NullMember_False()
    {
        Assert.IsFalse(PlayerRelationship.IsFriendlyByOverride(null));
    }

    [Test]
    public void Of_NullMember_IsNeutral()
    {
        Assert.AreEqual(RelationshipTier.Neutral, PlayerRelationship.Of(null));
    }
}

/// <summary>Tiers and hostility derived from standing (spec-faction-2-relationship-tiers-from-standing).</summary>
public class PlayerRelationshipStandingTests
{
    private readonly List<Object> _created = new();
    private FactionSO _player, _a, _b, _c, _bornHostile, _monsters, _workers, _guards;
    private PlayerFactionState _state;

    private T Make<T>() where T : ScriptableObject
    {
        var so = ScriptableObject.CreateInstance<T>();
        _created.Add(so);
        return so;
    }

    private static List<FactionRank> OneRank() => new() { new FactionRank { rankId = "r1", title = "r1" } };

    [SetUp]
    public void SetUp()
    {
        _player = Make<FactionSO>();
        _a = Make<FactionSO>().InitPlayerFactionForTest("a", OneRank());
        _b = Make<FactionSO>().InitPlayerFactionForTest("b", OneRank());
        _c = Make<FactionSO>().InitPlayerFactionForTest("c", OneRank());
        _bornHostile = Make<FactionSO>().InitPlayerFactionForTest("born-hostile", OneRank(),
            initialStanding: FactionStanding.Hostile);
        _monsters = Make<FactionSO>();
        _workers = Make<FactionSO>();
        _guards = Make<FactionSO>();

        // Stale lists: catalog faction A names the player hostile (and the player names A), C names the player allied.
        _a.InitForTest(new List<FactionSO> { _player, _monsters });
        _player.InitForTest(new List<FactionSO> { _a, _monsters });
        _c.InitForTest(null, new List<FactionSO> { _player });
        _monsters.InitForTest(new List<FactionSO> { _player });
        _workers.InitForTest(null, new List<FactionSO> { _player });
        _guards.InitForTest(new List<FactionSO> { _workers });

        var ab = new FactionPairRelation { factionA = _a, factionB = _b, bShunsAMembers = new FactSwitch(true) };
        var catalog = Make<FactionCatalogSO>().Init(new List<FactionSO> { _a, _b, _c, _bornHostile },
            new List<FactionPairRelation> { ab });
        _state = new PlayerFactionState(catalog, _ => false);
    }

    [TearDown]
    public void TearDown()
    {
        foreach (var o in _created) if (o != null) Object.DestroyImmediate(o);
        _created.Clear();
    }

    private RelationshipTier Tier(FactionSO npc, PlayerRelationshipOverride ov = PlayerRelationshipOverride.Faction,
        bool conditionMet = false, bool withState = true) =>
        PlayerRelationship.TierFor(npc, _player, withState ? _state : null, ov, conditionMet);

    private bool HostileEitherWay(FactionSO npc) => PlayerRelationship.AreHostile(npc, _player, _player, _state);

    [TestCase(FactionStanding.Hostile, RelationshipTier.Hostile)]
    [TestCase(FactionStanding.Shunned, RelationshipTier.Neutral)]
    [TestCase(FactionStanding.Neutral, RelationshipTier.Neutral)]
    [TestCase(FactionStanding.FormerMember, RelationshipTier.Neutral)]
    [TestCase(FactionStanding.Friendly, RelationshipTier.Friendly)]
    [TestCase(FactionStanding.Member, RelationshipTier.Friendly)]
    public void TierOf_MapsEveryStanding(FactionStanding standing, RelationshipTier expected)
    {
        Assert.AreEqual(expected, PlayerRelationship.TierOf(standing));
    }

    [Test]
    public void Member_IsFriendly_AndNotHostile_DespiteStaleHostileLists()
    {
        Assert.IsTrue(_state.TryJoin(_a, null, out _));
        Assert.AreEqual(RelationshipTier.Friendly, Tier(_a));
        Assert.IsFalse(HostileEitherWay(_a));
    }

    [Test]
    public void FriendlyStanding_IsFriendly()
    {
        Assert.IsTrue(_state.TrySetBaseStanding(_b, FactionStanding.Friendly, out _));
        Assert.AreEqual(RelationshipTier.Friendly, Tier(_b));
    }

    [Test]
    public void StaleLists_NeutralStanding_IsNeutralAndNotHostile()
    {
        Assert.AreEqual(RelationshipTier.Neutral, Tier(_a));
        Assert.IsFalse(PlayerRelationship.IsHostileTo(_a, _player, _player, _state));
        Assert.IsFalse(PlayerRelationship.IsHostileTo(_player, _a, _player, _state));
        Assert.AreEqual(RelationshipTier.Neutral, Tier(_c), "a catalog faction's allied list is ignored too");
    }

    [Test]
    public void EarnedShunned_IsNeutral()
    {
        _state.SetEarnedShunned(_c, true);
        Assert.AreEqual(RelationshipTier.Neutral, Tier(_c));
        Assert.IsFalse(HostileEitherWay(_c));
    }

    [Test]
    public void DerivedShunned_IsNeutral()
    {
        Assert.IsTrue(_state.TryJoin(_a, null, out _));
        Assert.AreEqual(FactionStanding.Shunned, _state.GetEffective(_b));
        Assert.AreEqual(RelationshipTier.Neutral, Tier(_b));
        Assert.IsFalse(HostileEitherWay(_b));
    }

    [Test]
    public void FormerMember_IsNeutral()
    {
        Assert.IsTrue(_state.TryJoin(_a, null, out _));
        Assert.IsTrue(_state.Leave(_a));
        Assert.AreEqual(RelationshipTier.Neutral, Tier(_a));
        Assert.IsFalse(HostileEitherWay(_a));
    }

    [Test]
    public void HostileStanding_IsHostile_BothDirections()
    {
        Assert.IsTrue(_state.TrySetBaseStanding(_c, FactionStanding.Hostile, out _));
        Assert.AreEqual(RelationshipTier.Hostile, Tier(_c));
        Assert.IsTrue(PlayerRelationship.IsHostileTo(_c, _player, _player, _state));
        Assert.IsTrue(PlayerRelationship.IsHostileTo(_player, _c, _player, _state));
    }

    [Test]
    public void InitialHostileStanding_IsHostile()
    {
        Assert.AreEqual(RelationshipTier.Hostile, Tier(_bornHostile));
        Assert.IsTrue(HostileEitherWay(_bornHostile));
    }

    [Test]
    public void ActiveNeutralOverride_BeatsMemberFriendly()
    {
        Assert.IsTrue(_state.TryJoin(_a, null, out _));
        Assert.AreEqual(RelationshipTier.Neutral, Tier(_a, PlayerRelationshipOverride.Neutral, conditionMet: true));
        Assert.AreEqual(RelationshipTier.Friendly, Tier(_a, PlayerRelationshipOverride.Neutral, conditionMet: false));
    }

    [Test]
    public void FriendlyOverride_NeverCalmsHostileStanding()
    {
        Assert.IsTrue(_state.TrySetBaseStanding(_c, FactionStanding.Hostile, out _));
        Assert.AreEqual(RelationshipTier.Hostile, Tier(_c, PlayerRelationshipOverride.Friendly, conditionMet: true));
    }

    [Test]
    public void OutsideCatalog_KeepsTheLists()
    {
        Assert.AreEqual(RelationshipTier.Hostile, Tier(_monsters));
        Assert.IsTrue(PlayerRelationship.IsHostileTo(_monsters, _player, _player, _state));
        Assert.IsTrue(PlayerRelationship.IsHostileTo(_player, _monsters, _player, _state));
        Assert.AreEqual(RelationshipTier.Friendly, Tier(_workers), "allied list outside the catalog");
    }

    [Test]
    public void NonPlayerPairs_KeepTheLists()
    {
        Assert.IsTrue(PlayerRelationship.IsHostileTo(_guards, _workers, _player, _state));
        Assert.IsFalse(PlayerRelationship.IsHostileTo(_workers, _guards, _player, _state), "one-way stays one-way");
        Assert.IsTrue(PlayerRelationship.IsHostileTo(_a, _monsters, _player, _state), "catalog faction vs a non-player one");
        Assert.IsFalse(PlayerRelationship.AreHostile(_a, _b, _player, _state));
    }

    [Test]
    public void NoState_KeepsTheLists()
    {
        Assert.AreEqual(RelationshipTier.Hostile, Tier(_a, withState: false));
        Assert.IsTrue(PlayerRelationship.IsHostileTo(_a, _player, _player, null));
        Assert.AreEqual(RelationshipTier.Friendly, Tier(_c, withState: false));
    }

    [Test]
    public void NoPlayerFaction_KeepsTheLists()
    {
        Assert.IsTrue(PlayerRelationship.IsHostileTo(_a, _player, null, _state));
    }

    [Test]
    public void NoCatalog_KeepsTheLists()
    {
        var noCatalog = new PlayerFactionState(null, _ => false);
        Assert.IsTrue(PlayerRelationship.AreHostile(_a, _player, _player, noCatalog));
        Assert.AreEqual(RelationshipTier.Hostile,
            PlayerRelationship.TierFor(_a, _player, noCatalog, PlayerRelationshipOverride.Faction, false));
    }

    [Test]
    public void PlayersOwnAlliedList_IsIgnoredForCatalogFactions()
    {
        _player.InitForTest(new List<FactionSO> { _a, _monsters }, new List<FactionSO> { _b });
        Assert.AreEqual(RelationshipTier.Neutral, Tier(_b));
        Assert.IsTrue(_state.TrySetBaseStanding(_b, FactionStanding.Friendly, out _));
        Assert.AreEqual(RelationshipTier.Friendly, Tier(_b));
    }
}
