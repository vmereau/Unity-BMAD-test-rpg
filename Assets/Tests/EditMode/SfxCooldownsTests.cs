using System.Collections.Generic;
using Game.Audio;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// <see cref="SfxCooldowns"/> (spec-npc-swing-whooshes): a cue's cooldown counts per emitter, requests without an emitter
/// share one cooldown with each other, and the two never throttle one another.
/// </summary>
public class SfxCooldownsTests
{
    private SoundCueSO _cue;
    private GameObject _player;
    private GameObject _npc;
    private readonly List<Object> _created = new();

    [SetUp]
    public void SetUp()
    {
        _cue = ScriptableObject.CreateInstance<SoundCueSO>();
        _cue.cooldown = 0.2f;
        _player = new GameObject("Player");
        _npc = new GameObject("Npc");
        _created.AddRange(new Object[] { _cue, _player, _npc });
    }

    [TearDown]
    public void TearDown()
    {
        foreach (Object o in _created)
            if (o != null) Object.DestroyImmediate(o);
        _created.Clear();
    }

    [Test]
    public void TwoEmitters_WithinTheCooldown_BothPlay()
    {
        var cooldowns = new SfxCooldowns();
        cooldowns.Record(_cue, _player, 1f);

        Assert.IsFalse(cooldowns.IsOnCooldown(_cue, _npc, 1.1f));
    }

    [Test]
    public void SameEmitter_WithinTheCooldown_IsHeld_ThenPlaysAfter()
    {
        var cooldowns = new SfxCooldowns();
        cooldowns.Record(_cue, _npc, 1f);

        Assert.IsTrue(cooldowns.IsOnCooldown(_cue, _npc, 1.1f));
        Assert.IsFalse(cooldowns.IsOnCooldown(_cue, _npc, 1.25f));
    }

    [Test]
    public void NoEmitter_SharesOneCooldown()
    {
        var cooldowns = new SfxCooldowns();
        cooldowns.Record(_cue, null, 1f);

        Assert.IsTrue(cooldowns.IsOnCooldown(_cue, null, 1.1f));
    }

    [Test]
    public void NoEmitter_AndAnEmitter_DoNotThrottleEachOther()
    {
        var cooldowns = new SfxCooldowns();
        cooldowns.Record(_cue, null, 1f);
        cooldowns.Record(_cue, _npc, 1f);

        Assert.IsFalse(cooldowns.IsOnCooldown(_cue, _player, 1.1f));
        Assert.IsTrue(cooldowns.IsOnCooldown(_cue, null, 1.1f));
    }

    [Test]
    public void OtherCue_SameEmitter_IsIndependent()
    {
        var other = ScriptableObject.CreateInstance<SoundCueSO>();
        _created.Add(other);
        other.cooldown = 0.2f;
        var cooldowns = new SfxCooldowns();
        cooldowns.Record(_cue, _npc, 1f);

        Assert.IsFalse(cooldowns.IsOnCooldown(other, _npc, 1.1f));
    }

    [Test]
    public void ManyEmitters_PastTheThreshold_ExpiredEntriesArePruned_LiveOnesKept()
    {
        var cooldowns = new SfxCooldowns();
        var emitters = new List<GameObject>();
        for (int i = 0; i < SfxCooldowns.PRUNE_THRESHOLD; i++)
        {
            var go = new GameObject($"Emitter_{i}");
            _created.Add(go);
            emitters.Add(go);
            cooldowns.Record(_cue, go, 1f);
        }
        cooldowns.Record(_cue, _npc, 1.1f); // at the threshold: the 1 s entries are still on cooldown, nothing pruned
        Assert.That(cooldowns.Count, Is.EqualTo(SfxCooldowns.PRUNE_THRESHOLD + 1));

        cooldowns.Record(_cue, _player, 1.25f); // the 1 s entries have expired, _npc (1.1) has not

        Assert.That(cooldowns.Count, Is.EqualTo(2));
        Assert.IsTrue(cooldowns.IsOnCooldown(_cue, _npc, 1.25f));
        Assert.IsTrue(cooldowns.IsOnCooldown(_cue, _player, 1.3f));
        Assert.IsFalse(cooldowns.IsOnCooldown(_cue, emitters[0], 1.25f));
    }

    [Test]
    public void NeverPlayed_OrNullCue_IsNotOnCooldown()
    {
        var cooldowns = new SfxCooldowns();

        Assert.IsFalse(cooldowns.IsOnCooldown(_cue, _npc, 0f));
        Assert.IsFalse(cooldowns.IsOnCooldown(null, _npc, 0f));
        cooldowns.Record(null, _npc, 0f);
        Assert.That(cooldowns.Count, Is.EqualTo(0));
    }
}
