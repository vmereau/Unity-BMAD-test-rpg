using System.Collections.Generic;
using Game.AI;
using Game.Audio;
using Game.Combat;
using Game.Core;
using Game.Inventory;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// NPC swing whooshes (spec-npc-swing-whooshes): <see cref="EntityMeleeAttacker"/> raises one swing cue when each attack
/// state's swing commits — weapon archetype swing, unarmed for fists and kicks, nothing for monsters (flag off) — and
/// the prefab wiring (on for humanoid NPCs, off for the spider).
/// </summary>
public class NpcSwingSoundTests
{
    private const string NPC_PREFAB = "Assets/_Game/Prefabs/Entities/Humanoids/NPC_base Variant.prefab";
    private const string SPIDER_PREFAB = "Assets/_Game/Prefabs/Entities/Monsters/Monster_DarknessSpider Variant.prefab";

    private GameObject _go;
    private EntityMeleeAttacker _attacker;
    private WeaponHitbox _bite;
    private WeaponHitbox _tail;
    private GameEventSO_SfxRequest _channel;
    private CombatAudioSO _audio;
    private SoundCueSO _unarmed;
    private SoundCueSO _swordSwing;
    private readonly List<SfxRequest> _played = new();
    private readonly List<Object> _created = new();

    [SetUp]
    public void SetUp()
    {
        LogAssert.ignoreFailingMessages = true; // AddComponent in EditMode can warn

        _go = new GameObject("Npc");
        _created.Add(_go);
        _attacker = _go.AddComponent<EntityMeleeAttacker>();
        _bite = AddHitbox("Hitbox_Bite");
        _tail = AddHitbox("Hitbox_Tail");
        _attacker.RegisterHitbox("Bite", _bite);
        _attacker.RegisterHitbox("Tail", _tail);

        _channel = Make<GameEventSO_SfxRequest>();
        _channel.AddListener(r => _played.Add(r));
        _unarmed = Make<SoundCueSO>();
        _swordSwing = Make<SoundCueSO>();
        _audio = Make<CombatAudioSO>();
        _audio.unarmedSwing = _unarmed;

        Wire(swingSounds: true);
    }

    [TearDown]
    public void TearDown()
    {
        foreach (Object o in _created)
            if (o != null) Object.DestroyImmediate(o);
        _created.Clear();
        _played.Clear();
        LogAssert.ignoreFailingMessages = false;
    }

    private T Make<T>() where T : ScriptableObject
    {
        var so = ScriptableObject.CreateInstance<T>();
        _created.Add(so);
        return so;
    }

    private WeaponHitbox AddHitbox(string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(_go.transform, false);
        go.AddComponent<SphereCollider>();
        return go.AddComponent<WeaponHitbox>();
    }

    private void Wire(bool swingSounds, CombatConfigSO config = null)
    {
        var so = new SerializedObject(_attacker);
        so.FindProperty("_swingSounds").boolValue = swingSounds;
        so.FindProperty("_onSfxRequested").objectReferenceValue = _channel;
        so.FindProperty("_combatAudio").objectReferenceValue = _audio;
        if (config != null) so.FindProperty("_combatConfig").objectReferenceValue = config;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private SwordSO Sword(bool withArchetype = true)
    {
        var sword = Make<SwordSO>();
        if (withArchetype)
        {
            var archetype = Make<WeaponArchetypeSO>();
            archetype.swingSound = _swordSwing;
            sword.archetype = archetype;
        }
        return sword;
    }

    [Test]
    public void Fists_PlayUnarmedSwing_FromTheNpc()
    {
        _attacker.BeginAttack(10f);
        _attacker.OpenWindow("");

        Assert.That(_played.Count, Is.EqualTo(1));
        Assert.That(_played[0].cue, Is.SameAs(_unarmed));
        Assert.That(_played[0].emitter, Is.SameAs(_attacker));
        Assert.That(_played[0].position, Is.EqualTo(_go.transform.position));
    }

    [Test]
    public void ArmedSwing_PlaysTheArchetypeSwing()
    {
        _attacker.SetWieldedWeapon(Sword());
        _attacker.BeginAttack(10f);
        _attacker.OpenWindow("");

        Assert.That(_played.Count, Is.EqualTo(1));
        Assert.That(_played[0].cue, Is.SameAs(_swordSwing));
    }

    [Test]
    public void WeaponWithoutArchetype_IsSilent()
    {
        _attacker.SetWieldedWeapon(Sword(withArchetype: false));
        _attacker.BeginAttack(10f);
        _attacker.OpenWindow("");

        Assert.That(_played, Is.Empty);
    }

    [Test]
    public void Kick_PlaysUnarmedSwing_EvenWithAWeapon()
    {
        Wire(swingSounds: true, config: Make<CombatConfigSO>());
        _attacker.RegisterHitbox(EntityMeleeAttacker.KICK_HITBOX_ID, AddHitbox("Hitbox_Kick"));
        _attacker.SetWieldedWeapon(Sword());

        Assert.IsTrue(_attacker.BeginKick(10f, null));
        _attacker.OpenWindow(EntityMeleeAttacker.KICK_HITBOX_ID);

        Assert.That(_played.Count, Is.EqualTo(1));
        Assert.That(_played[0].cue, Is.SameAs(_unarmed));
    }

    [Test]
    public void SeveralIdsInOneState_WhooshOnce()
    {
        _attacker.BeginAttack(10f);
        _attacker.OpenWindow("Bite");
        _attacker.OpenWindow("Tail");

        Assert.That(_played.Count, Is.EqualTo(1));
    }

    [Test]
    public void ComboSteps_WhooshOncePerAttackState()
    {
        _attacker.BeginAttack(10f, 3);
        for (int step = 1; step <= 3; step++)
        {
            _attacker.NotifyAttackStateEntered(step);
            _attacker.OpenWindow("");
        }

        Assert.That(_played.Count, Is.EqualTo(3));
    }

    [Test]
    public void BackToBackAttacks_AndAKickAfterThem_EachWhoosh()
    {
        Wire(swingSounds: true, config: Make<CombatConfigSO>());
        _attacker.RegisterHitbox(EntityMeleeAttacker.KICK_HITBOX_ID, AddHitbox("Hitbox_Kick"));

        _attacker.BeginAttack(10f);
        _attacker.OpenWindow("");
        _attacker.BeginAttack(10f); // no state enter between them: BeginAttack itself re-opens the commit
        _attacker.OpenWindow("");
        Assert.IsTrue(_attacker.BeginKick(10f, null));
        _attacker.OpenWindow(EntityMeleeAttacker.KICK_HITBOX_ID);

        Assert.That(_played.Count, Is.EqualTo(3));
    }

    [Test]
    public void SwingSoundsOff_IsSilent_ButTheSwingStillCommits()
    {
        Wire(swingSounds: false);
        _attacker.BeginAttack(10f);
        _attacker.OpenWindow("Bite");

        Assert.That(_played, Is.Empty);
        Assert.IsTrue(_attacker.IsAttackCommitted);
        Assert.IsTrue(_bite.IsWindowOpen);
    }

    [Test]
    public void NotAttacking_IsSilent()
    {
        _attacker.OpenWindow("");

        Assert.That(_played, Is.Empty);
    }

    [Test]
    public void NoCombatAudio_FistsAreSilent()
    {
        var so = new SerializedObject(_attacker);
        so.FindProperty("_combatAudio").objectReferenceValue = null;
        so.ApplyModifiedPropertiesWithoutUndo();

        _attacker.BeginAttack(10f);
        Assert.DoesNotThrow(() => _attacker.OpenWindow(""));
        Assert.That(_played, Is.Empty);
    }

    [Test]
    public void Prefabs_SwingSoundsOnForHumanoids_OffForTheSpider()
    {
        Assert.IsTrue(SwingSoundsOn(NPC_PREFAB), "NPC_base Variant: humanoid NPCs whoosh");
        Assert.IsFalse(SwingSoundsOn(SPIDER_PREFAB), "Spider: no sword whoosh on a creature");
    }

    private static bool SwingSoundsOn(string path)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Assert.IsNotNull(prefab, path);
        var attacker = prefab.GetComponentInChildren<EntityMeleeAttacker>(true);
        Assert.IsNotNull(attacker, path);
        return new SerializedObject(attacker).FindProperty("_swingSounds").boolValue;
    }
}
