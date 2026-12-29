using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using _Game.ScriptableObjects.Entities;
using Game.AI;
using Game.Animations;
using Game.Audio;
using Game.Combat;
using Game.Core;
using Game.Editor.Characters;
using Game.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Readable monster bites (spec-monster-bite-tells, bestiary rule R6): the shipped bite clips hold their wind-up long enough
/// before the hit, each creature's attack sound plays once, on the first frame of the wind-up, and a hit taken during it stops the bite.
/// </summary>
public class MonsterBiteTests
{
    private const float FRAME = 1f / 30f;
    private const string MONSTERS = "Assets/_Game/Art/Characters/Monsters";
    private const string CHANNEL = "Assets/_Game/Data/Events/OnSfxRequested.asset";

    private static readonly string[] Creatures = { "FantasyWolf", "GiantRat", "DarknessSpider" };

    // Creature, frame the hit window opens, frames it stays open (as long as in the pack's bite).
    private static readonly object[] Timings =
    {
        new object[] { "GiantRat", 11, 6 },
        new object[] { "DarknessSpider", 14, 6 },
        new object[] { "FantasyWolf", 16, 5 }
    };

    private readonly List<Object> _created = new();
    private readonly List<SfxRequest> _played = new();

    [TearDown]
    public void TearDown()
    {
        foreach (Object o in _created)
            if (o != null) Object.DestroyImmediate(o);
        _created.Clear();
        _played.Clear();
        LogAssert.ignoreFailingMessages = false;
    }

    private static T Load<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        Assert.IsNotNull(asset, path);
        return asset;
    }

    private static Entity EntityOf(string creature) => Load<Entity>($"Assets/_Game/Data/Enemies/EnemyType_{creature}.asset");
    private static GameObject Prefab(string creature) =>
        Load<GameObject>($"Assets/_Game/Prefabs/Entities/Monsters/Monster_{creature} Variant.prefab");

    // The clip the creature really plays in the Attack state.
    private static AnimationClip BiteOf(string creature)
    {
        AnimatorState attack = Load<AnimatorController>($"{MONSTERS}/EntityBase.controller").layers
            .SelectMany(l => l.stateMachine.states).Select(s => s.state).First(s => s.name == "Attack");
        var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        Load<AnimatorOverrideController>($"{MONSTERS}/Enemies/{creature}.overrideController").GetOverrides(pairs);
        AnimationClip clip = pairs.First(p => p.Key == attack.motion).Value;
        return clip != null ? clip : (AnimationClip)attack.motion;
    }

    private static float EventTime(AnimationClip clip, string function)
    {
        AnimationEvent[] found = AnimationUtility.GetAnimationEvents(clip).Where(e => e.functionName == function).ToArray();
        Assert.That(found.Length, Is.EqualTo(1), function);
        Assert.That(found[0].stringParameter, Is.EqualTo("Bite"));
        return found[0].time;
    }

    [TestCaseSource(nameof(Timings))]
    public void Bite_HitsAfterItsWindUp_ForAsLongAsBefore(string creature, int hitFrame, int openFrames)
    {
        AnimationClip clip = BiteOf(creature);
        float open = EventTime(clip, "HitboxEnable");
        Assert.That(open, Is.EqualTo(hitFrame * FRAME).Within(0.002f));
        Assert.That(EventTime(clip, "HitboxDisable") - open, Is.EqualTo(openFrames * FRAME).Within(0.002f));
    }

    [TestCaseSource(nameof(Creatures))]
    public void Bite_PlaysOnce_AndEndsBeforeTheNextOne(string creature)
    {
        AnimationClip clip = BiteOf(creature);
        Assert.IsFalse(clip.isLooping, "a looping bite opens its window again while it blends out");
        Assert.That(clip.length, Is.LessThan(EntityOf(creature).AttackCooldown));
    }

    // The state blends in for 0.25 s: the tell has to be on screen, still, after that.
    [TestCaseSource(nameof(Creatures))]
    public void Bite_RaisesItsHead_AndHoldsItPastTheBlend(string creature)
    {
        const float BLEND = 0.25f, RAISED = 0.12f, STILL = 0.04f, AFTER = 0.05f; // the rat's strike leaves little more than that
        var model = Object.Instantiate(Prefab(creature).transform.Find("CreatureVisual").gameObject);
        _created.Add(model);
        Transform bite = model.GetComponentsInChildren<Transform>(true).First(t => t.name == "Hitbox_Bite");
        AnimationClip clip = BiteOf(creature);
        float HeightAt(float time)
        {
            clip.SampleAnimation(model, time);
            return bite.position.y;
        }

        float start = HeightAt(0f), held = HeightAt(BLEND), hit = HeightAt(EventTime(clip, "HitboxEnable"));
        Assert.That(held - start, Is.GreaterThan(RAISED), "the tell is higher than the stance");
        Assert.That(HeightAt(BLEND - 2 * FRAME), Is.EqualTo(held).Within(STILL), "held");
        Assert.That(HeightAt(BLEND + AFTER), Is.EqualTo(held).Within(STILL), "still held once the blend is over");
        Assert.That(hit, Is.LessThan(held - 0.02f), "the strike has started when the window opens");
    }

    [TestCaseSource(nameof(Creatures))]
    public void Creature_HasAnAttackCueOfItsOwn_ThatIsNotItsWarning(string creature)
    {
        Entity entity = EntityOf(creature);
        SoundCueSO cue = entity.AttackCue;
        Assert.IsNotNull(cue, "attack cue");
        Assert.That(cue.clips, Is.Not.Empty);
        Assert.That(cue.clips, Has.None.Null);
        Assert.That(cue.clips.Intersect(entity.WarningCue.clips), Is.Empty);
        Assert.That(cue.spatialBlend, Is.EqualTo(1f), "heard from where the creature is");
        Assert.That(cue.cooldown, Is.LessThan(entity.AttackCooldown), "every bite is heard");
        Assert.That(Creatures.Count(c => EntityOf(c).AttackCue == cue), Is.EqualTo(1), "shared with another creature");
        foreach (AudioClip clip in cue.clips) Assert.That(clip.length, Is.LessThanOrEqualTo(0.81f), clip.name);
    }

    [TestCaseSource(nameof(Creatures))]
    public void Prefab_AttackerRaisesTheCueOnTheSfxChannel(string creature)
    {
        var attacker = Prefab(creature).GetComponentInChildren<EntityMeleeAttacker>(true);
        Assert.That(new SerializedObject(attacker).FindProperty("_onSfxRequested").objectReferenceValue,
            Is.SameAs(Load<GameEventSO_SfxRequest>(CHANNEL)));
    }

    [Test]
    public void HumanoidNpcs_HaveNoAttackCue()
    {
        string[] npcs = AssetDatabase.FindAssets("t:NPCEntity").Select(AssetDatabase.GUIDToAssetPath).ToArray();
        Assert.That(npcs, Is.Not.Empty);
        string[] withCue = npcs
            .Where(p => AssetDatabase.LoadAssetAtPath<Entity>(p) is { } e && e.AttackCue != null).ToArray();
        Assert.That(withCue, Is.Empty);
    }

    [Test]
    public void Cue_PlaysOnceWhenTheWindUpStarts_NotWhenTheWindowOpens()
    {
        EntityMeleeAttacker attacker = Attacker(EntityOf("GiantRat"));
        attacker.BeginAttack(5f);
        Assert.That(_played, Is.Empty, "the bite is not on screen yet");
        attacker.NotifyAttackStateEntered();
        attacker.OpenWindow("Bite");
        Assert.IsTrue(attacker.IsAttackCommitted, "the window did open");

        Assert.That(_played.Count, Is.EqualTo(1));
        Assert.That(_played[0].cue, Is.SameAs(EntityOf("GiantRat").AttackCue));
        Assert.That(_played[0].emitter, Is.SameAs(attacker), "each creature is its own emitter: two biters are both heard");
    }

    [Test]
    public void Cue_IsSilent_WithoutAnAttack_AndWithoutASound()
    {
        Attacker(EntityOf("GiantRat")).NotifyAttackStateEntered();

        var mute = ScriptableObject.CreateInstance<Entity>();
        _created.Add(mute);
        EntityMeleeAttacker silent = Attacker(mute);
        silent.BeginAttack(5f);
        silent.NotifyAttackStateEntered();

        Assert.That(_played, Is.Empty);
    }

    [Test]
    public void HitDuringTheWindUp_StopsTheBite()
    {
        EntityMeleeAttacker attacker = Attacker(EntityOf("GiantRat"));
        attacker.BeginAttack(5f);
        attacker.NotifyAttackStateEntered();
        Health(attacker, monster: true).TakeDamage(1f);

        Assert.IsFalse(attacker.IsAttacking);
        attacker.OpenWindow("Bite"); // the clip plays on under the blend and still sends its event
        Assert.IsFalse(attacker.IsAttackCommitted);
    }

    [Test]
    public void HitOnceTheStrikeIsOut_DoesNotStopTheBite()
    {
        EntityMeleeAttacker attacker = Attacker(EntityOf("GiantRat"));
        attacker.BeginAttack(5f);
        attacker.NotifyAttackStateEntered();
        attacker.OpenWindow("Bite");
        Health(attacker, monster: true).TakeDamage(1f);
        Assert.IsTrue(attacker.IsAttacking);
    }

    [Test]
    public void HitDuringTheWindUp_DoesNotStopAHumanoid()
    {
        EntityMeleeAttacker attacker = Attacker(EntityOf("GiantRat"));
        attacker.BeginAttack(5f);
        attacker.NotifyAttackStateEntered();
        Health(attacker, monster: false).TakeDamage(1f);
        Assert.IsTrue(attacker.IsAttacking);
    }

    [Test]
    public void Warp_FollowsItsBeats_ThenRunsAtThePackSpeed()
    {
        var bite = new MonsterBiteBuilder.Bite
        {
            Warp = new[] { new MonsterBiteBuilder.Beat(0, 0), new MonsterBiteBuilder.Beat(4, 2), new MonsterBiteBuilder.Beat(10, 3) },
            SourceHitStart = 5, SourceHitEnd = 9
        };
        Assert.That(bite.SourceFrame(2), Is.EqualTo(1f).Within(1e-4f));
        Assert.That(bite.SourceFrame(7), Is.EqualTo(2.5f).Within(1e-4f));
        Assert.That(bite.SourceFrame(12), Is.EqualTo(5f).Within(1e-4f));
        Assert.That((bite.Delay, bite.HitStart, bite.HitEnd), Is.EqualTo((7, 12, 16)));
    }

    [TestCaseSource(nameof(Timings))]
    public void BuilderTable_HitWindow_IsTheShippedOne(string creature, int hitFrame, int openFrames)
    {
        MonsterBiteBuilder.Bite bite = MonsterBiteBuilder.Bites.First(b => b.Creature == creature);
        Assert.That(AssetDatabase.GetAssetPath(BiteOf(creature)), Is.EqualTo(bite.Clip));
        Assert.That((bite.HitStart, bite.HitEnd - bite.HitStart), Is.EqualTo((hitFrame, openFrames)));
    }

    // Awake does not run in EditMode: the fields it fills are set here.
    private EntityMeleeAttacker Attacker(Entity entity)
    {
        LogAssert.ignoreFailingMessages = true; // AddComponent in EditMode can warn
        var go = new GameObject("Monster");
        _created.Add(go);
        var id = go.AddComponent<PersistentID>();
        SetField(id, typeof(PersistentID), "entityType", entity);
        var attacker = go.AddComponent<EntityMeleeAttacker>();
        var channel = ScriptableObject.CreateInstance<GameEventSO_SfxRequest>();
        _created.Add(channel);
        channel.AddListener(r => _played.Add(r));
        SetField(attacker, typeof(EntityMeleeAttacker), "_onSfxRequested", channel);
        SetField(attacker, typeof(EntityMeleeAttacker), "_persistentID", id);
        var bite = new GameObject("Hitbox_Bite").AddComponent<WeaponHitbox>();
        bite.transform.SetParent(go.transform);
        attacker.RegisterHitbox("Bite", bite);
        return attacker;
    }

    private static EntityHealth Health(EntityMeleeAttacker attacker, bool monster)
    {
        GameObject go = attacker.gameObject;
        AIAnimationDriver driver = monster ? go.AddComponent<MonsterAnimationDriver>() : go.AddComponent<HumanoidAIAnimationDriver>();
        var health = go.AddComponent<EntityHealth>();
        SetField(health, typeof(EntityHealth), "_persistentID", go.GetComponent<PersistentID>());
        SetField(health, typeof(EntityHealth), "_animationDriver", driver);
        SetField(health, typeof(EntityHealth), "_attacker", attacker);
        health.RestoreHealth(health.MaxHealth);
        return health;
    }

    private static void SetField(object target, System.Type type, string name, object value)
    {
        FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(field, $"{type.Name}.{name}");
        field.SetValue(target, value);
    }
}
