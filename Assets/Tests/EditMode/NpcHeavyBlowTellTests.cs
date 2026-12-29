using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using _Game.ScriptableObjects.Entities;
using Game.AI;
using Game.Animations;
using Game.Audio;
using Game.Combat;
using Game.Core;
using Game.Inventory;
using Game.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Warnings of human NPCs' heavy blows (spec-npc-heavy-blow-tells): the finisher of a combo and the kick each play their own
/// sound once, on the first frame of the wind-up; a finisher winds up at its style's speed until its hit window opens. Light
/// hits, monsters and missing data change nothing, and the next attack always starts at normal speed.
/// </summary>
public class NpcHeavyBlowTellTests
{
    private const string STYLES = "Assets/_Game/Data/Entities/CombatStyles/CombatStyle_";
    private const string AUDIO = "Assets/_Game/Data/Audio/CombatAudio.asset";
    private const string CONTROLLER = "Assets/_Game/Art/Characters/Humanoids/Controllers/Humanoid_Template.controller";
    private const string NPC_PREFAB = "Assets/_Game/Prefabs/Entities/Humanoids/NPC_base Variant.prefab";
    private const string SWORD_CLIPS =
        "Assets/_Game/Art/Characters/Humanoids/Animations/Combat/one handed/sword and shield/";
    private const string CONFIG = "Assets/_Game/Data/Config/CombatConfig.asset";
    private const float SLOW = 0.6f;
    private const float EPS = 1e-4f;

    private readonly List<Object> _created = new();
    private readonly List<SfxRequest> _played = new();
    private CombatAudioSO _audio;

    /// <summary>Records the attack speeds asked of the animator; four combo steps like the humanoid driver.</summary>
    private class FakeDriver : AIAnimationDriver
    {
        public readonly List<float> Speeds = new();
        public override int MaxComboSteps => 4;
        public bool hasAttackSpeed = true;
        public override bool SetAttackSpeed(float speed)
        {
            Speeds.Add(speed);
            return hasAttackSpeed;
        }
    }

    [SetUp]
    public void SetUp()
    {
        LogAssert.ignoreFailingMessages = true; // AddComponent in EditMode can warn
        _audio = Make<CombatAudioSO>();
        _audio.npcFinisherTell = Make<SoundCueSO>();
        _audio.npcKickTell = Make<SoundCueSO>();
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

    // ── Which blows are announced ─────────────────

    [TestCase(1, new[] { false })]
    [TestCase(2, new[] { false, true })]
    [TestCase(3, new[] { false, false, true })]
    [TestCase(4, new[] { false, false, false, true })]
    public void OnlyTheLastHitOfACombo_IsAFinisher(int hits, bool[] finisher)
    {
        var plan = new AttackComboPlan();
        Assert.IsFalse(plan.IsFinisher, "idle");
        plan.Begin(hits, 4);
        for (int i = 0; i < finisher.Length; i++)
        {
            Assert.That(plan.IsFinisher, Is.EqualTo(finisher[i]), $"hit {i + 1} of {hits}");
            plan.TryAdvance(out _);
        }
        plan.Reset();
        Assert.IsFalse(plan.IsFinisher, "after the combo");
    }

    [Test]
    public void Finisher_WarnsOnceAndWindsUpSlowly_UntilTheWindowOpens()
    {
        EntityMeleeAttacker attacker = Attacker();
        attacker.BeginAttack(5f, 2);
        attacker.NotifyAttackStateEntered(1);
        attacker.OpenWindow("");
        Assert.That(attacker.WindUpSpeed, Is.EqualTo(1f), "opening hit");
        Assert.That(_played, Is.Empty, "opening hit");

        attacker.OnComboWindowOpen();
        Assert.That(_played, Is.Empty, "asked for, not on screen yet");
        attacker.NotifyAttackStateEntered(2);
        Assert.That(_played.Count, Is.EqualTo(1));
        Assert.That(_played[0].cue, Is.SameAs(_audio.npcFinisherTell));
        Assert.That(_played[0].emitter, Is.SameAs(attacker), "its own emitter: two fighters are both heard");
        Assert.That(attacker.WindUpSpeed, Is.EqualTo(SLOW).Within(EPS));

        attacker.NotifyAttackStateExited(); // the opening hit's state ends after the blend
        Assert.That(attacker.WindUpSpeed, Is.EqualTo(SLOW).Within(EPS), "the end of the previous hit changes nothing");

        attacker.OpenWindow("");
        Assert.That(attacker.WindUpSpeed, Is.EqualTo(1f), "the strike is as fast as ever");
        Assert.That(_played.Count, Is.EqualTo(1));
        Assert.That(Driver(attacker).Speeds, Is.EqualTo(new[] { SLOW, 1f }));
    }

    [Test]
    public void SingleHit_IsNeitherAnnouncedNorSlowed()
    {
        EntityMeleeAttacker attacker = Attacker();
        attacker.BeginAttack(5f);
        attacker.NotifyAttackStateEntered(1);
        Assert.That(attacker.WindUpSpeed, Is.EqualTo(1f));
        Assert.That(Driver(attacker).Speeds, Is.Empty);
        Assert.That(_played, Is.Empty);
    }

    [Test]
    public void Kick_WarnsWithItsOwnSound_AtNormalSpeed()
    {
        EntityMeleeAttacker attacker = Attacker();
        Assert.IsTrue(attacker.BeginKick(5f, null));
        Assert.That(_played, Is.Empty, "not on screen yet");
        attacker.NotifyAttackStateEntered(CombatConfigSO.KICK_ATTACK_INDEX);
        attacker.OpenWindow(EntityMeleeAttacker.KICK_HITBOX_ID);

        Assert.That(_played.Count, Is.EqualTo(1));
        Assert.That(_played[0].cue, Is.SameAs(_audio.npcKickTell));
        Assert.That(Driver(attacker).Speeds, Is.Empty);
    }

    [Test]
    public void TwoFighters_AreBothHeard()
    {
        EntityMeleeAttacker first = StartFinisher(Attacker());
        EntityMeleeAttacker second = StartFinisher(Attacker());
        Assert.That(_played.Select(p => p.emitter), Is.EquivalentTo(new Object[] { first, second }));
    }

    // ── Whatever ends it, the next attack is at normal speed ─────────────────

    [Test]
    public void EndedDuringTheSlowWindUp_BackToNormalSpeed_AndNoHit()
    {
        EntityMeleeAttacker attacker = StartFinisher(Attacker());
        attacker.EndAttack(); // stagger, knockdown, death
        Assert.That(attacker.WindUpSpeed, Is.EqualTo(1f));
        Assert.That(Driver(attacker).Speeds.Last(), Is.EqualTo(1f));
        attacker.OpenWindow("");
        Assert.IsFalse(attacker.IsAttackCommitted);
    }

    [Test]
    public void WeaponSwappedDuringTheSlowWindUp_BackToNormalSpeed()
    {
        EntityMeleeAttacker attacker = StartFinisher(Attacker());
        attacker.ResetAttackStates();
        Assert.That(attacker.WindUpSpeed, Is.EqualTo(1f));
        Assert.That(Driver(attacker).Speeds.Last(), Is.EqualTo(1f));
    }

    [Test]
    public void NewAttackOverASlowWindUp_StartsAtNormalSpeed()
    {
        EntityMeleeAttacker attacker = StartFinisher(Attacker());
        attacker.BeginAttack(5f, 2);
        Assert.That(attacker.WindUpSpeed, Is.EqualTo(1f));
        attacker.NotifyAttackStateEntered(1);
        Assert.That(attacker.WindUpSpeed, Is.EqualTo(1f));
    }

    // ── Missing data ─────────────────

    [Test]
    public void NoStyle_StillWarns_AtNormalSpeed()
    {
        EntityMeleeAttacker attacker = StartFinisher(Attacker(withStyle: false));
        Assert.That(attacker.WindUpSpeed, Is.EqualTo(1f));
        Assert.That(_played.Count, Is.EqualTo(1));
    }

    [Test]
    public void NoCue_IsSilent_ButStillSlow()
    {
        _audio.npcFinisherTell = null;
        EntityMeleeAttacker attacker = StartFinisher(Attacker());
        Assert.That(attacker.WindUpSpeed, Is.EqualTo(SLOW).Within(EPS));
        Assert.That(_played, Is.Empty);
    }

    [Test]
    public void Monster_IsSilent_AtNormalSpeed()
    {
        EntityMeleeAttacker attacker = Attacker(swingSounds: false);
        Driver(attacker).hasAttackSpeed = false; // the base AIAnimationDriver
        StartFinisher(attacker);
        Assert.That(attacker.WindUpSpeed, Is.EqualTo(1f), "its clip can't slow down, so neither may its step");
        Assert.That(_played, Is.Empty);
    }

    // ── The real animator and forward step ─────────────────

    [Test]
    public void HumanoidDriver_SlowsTheAnimator()
    {
        var go = new GameObject("Humanoid");
        _created.Add(go);
        var animator = go.AddComponent<Animator>();
        animator.runtimeAnimatorController = Load<AnimatorController>(CONTROLLER);
        var bridge = go.AddComponent<HumanoidAnimationBridge>();
        SetField(bridge, typeof(HumanoidAnimationBridge), "_animator", animator);
        var driver = go.AddComponent<HumanoidAIAnimationDriver>();
        SetField(driver, typeof(HumanoidAIAnimationDriver), "_bridge", bridge);

        Assert.IsTrue(((AIAnimationDriver)driver).SetAttackSpeed(SLOW));
        Assert.That(animator.GetFloat("AttackSpeed"), Is.EqualTo(SLOW).Within(EPS));
    }

    [Test]
    public void ForwardStep_RunsAtTheSpeedOfTheWindUp()
    {
        EntityMeleeAttacker attacker = Attacker();
        var step = attacker.gameObject.AddComponent<EntityAttackStep>();
        SetField(step, typeof(EntityAttackStep), "_attacker", attacker);
        Assert.That(step.StepTime(1f), Is.EqualTo(1f).Within(EPS), "before");
        StartFinisher(attacker);
        Assert.That(step.StepTime(1f), Is.EqualTo(SLOW).Within(EPS), "slow wind-up");
        attacker.OpenWindow("");
        Assert.That(step.StepTime(1f), Is.EqualTo(1f).Within(EPS), "strike");
    }

    [Test]
    public void StaleStateEnter_WithoutAnAttack_DoesNothing()
    {
        EntityMeleeAttacker attacker = Attacker();
        attacker.NotifyAttackStateEntered(2);
        Assert.That(attacker.WindUpSpeed, Is.EqualTo(1f));
        Assert.That(_played, Is.Empty);
    }

    // ── Shipped data ─────────────────

    [TestCase("Untrained", 0.6f)]
    [TestCase("Trained", 0.7f)]
    [TestCase("Expert", 0.85f)]
    public void Tier_HasItsWindUpSpeed(string tier, float speed) =>
        Assert.That(Load<CombatStyleSO>($"{STYLES}{tier}.asset").finisherWindUpSpeed, Is.EqualTo(speed).Within(EPS));

    [Test]
    public void BetterFighters_AreHarderToRead()
    {
        float[] speeds = new[] { "Untrained", "Trained", "Expert" }
            .Select(t => Load<CombatStyleSO>($"{STYLES}{t}.asset").finisherWindUpSpeed).ToArray();
        Assert.That(speeds, Is.Ordered.Ascending);
        Assert.That(speeds, Is.Unique);
        Assert.That(speeds.Last(), Is.LessThan(1f));
    }

    // State start → hit window, at the tier's speed: the table of the spec.
    [TestCase("Attack_2_State", 0.6f, 0.78f)]
    [TestCase("Attack_3_State", 0.7f, 0.57f)]
    [TestCase("Attack_3_State", 0.85f, 0.47f)]
    [TestCase("Attack_4_State", 0.85f, 0.59f)]
    public void FistFinisher_LandsWhenTheSpecSays(string state, float speed, float seconds) =>
        Assert.That(HitTime((AnimationClip)State(state).motion) / speed, Is.EqualTo(seconds).Within(0.02f));

    [TestCase("sword cut 2 fit", 0.6f, 0.70f)]
    [TestCase("sword finisher fit", 0.7f, 0.74f)]
    public void SwordFinisher_LandsWhenTheSpecSays(string clipFile, float speed, float seconds)
    {
        AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath($"{SWORD_CLIPS}{clipFile}.fbx").OfType<AnimationClip>()
            .First(c => !c.name.StartsWith("__preview"));
        Assert.That(HitTime(clip) / speed, Is.EqualTo(seconds).Within(0.02f));
    }

    // The forward step runs on the clip's time (EntityAttackStep): slowed until the hit window, then at normal speed, a finisher
    // covers the same ground and has covered the same part of it when the blow lands.
    [Test]
    public void SlowWindUp_StepsAsFarAsAFastOne([Values(2, 3, 4)] int attackIndex, [Values(0.6f, 0.7f, 0.85f)] float speed)
    {
        AttackStep step = Load<CombatConfigSO>(CONFIG).ResolveAttackStep(null, attackIndex);
        float hit = HitTime((AnimationClip)State($"Attack_{attackIndex}_State").motion);
        const float dt = 1f / 120f;
        float elapsed = 0f, total = 0f, atHit = 0f;
        for (int frame = 0; frame < 480; frame++)
        {
            bool windUp = elapsed < hit;
            float next = elapsed + dt * (windUp ? speed : 1f);
            float metres = step.DisplacementBetween(elapsed, next);
            total += metres;
            if (windUp) atHit += metres;
            elapsed = next;
        }
        Assert.That(total, Is.EqualTo(step.distance).Within(1e-3f));
        Assert.That(atHit, Is.EqualTo(step.DisplacementBetween(0f, hit)).Within(0.02f));
    }

    [Test]
    public void ShippedSounds_AreSet_Different_AndNotPainGrunts()
    {
        var audio = Load<CombatAudioSO>(AUDIO);
        var pain = new HashSet<AudioClip>(audio.playerHurt.clips);
        foreach (SoundCueSO cue in new[] { audio.npcFinisherTell, audio.npcKickTell })
        {
            Assert.IsNotNull(cue);
            Assert.That(cue.clips, Is.Not.Empty, cue.name);
            Assert.That(cue.clips, Has.None.Null, cue.name);
            Assert.That(cue.clips.Any(pain.Contains), Is.False, $"{cue.name} plays a pain grunt");
            Assert.That(cue.spatialBlend, Is.EqualTo(1f), cue.name);
            // Over before the earliest blow it announces lands (Expert uppercut 0.47 s, kick 0.80 s), at the cue's lowest pitch.
            float earliestHit = cue == audio.npcKickTell ? 0.8f : 0.47f;
            foreach (AudioClip clip in cue.clips)
            {
                Assert.That(clip.length, Is.LessThanOrEqualTo(0.601f), clip.name);
                Assert.That(clip.length / cue.pitchMin, Is.LessThan(earliestHit), clip.name);
            }
        }
        Assert.That(audio.npcFinisherTell.clips.Intersect(audio.npcKickTell.clips), Is.Empty);
    }

    [Test]
    public void NpcPrefab_IsWiredToWarn()
    {
        var so = new SerializedObject(Load<GameObject>(NPC_PREFAB).GetComponent<EntityMeleeAttacker>());
        Assert.IsTrue(so.FindProperty("_swingSounds").boolValue);
        Assert.That(so.FindProperty("_combatAudio").objectReferenceValue, Is.SameAs(Load<CombatAudioSO>(AUDIO)));
        Assert.IsNotNull(so.FindProperty("_onSfxRequested").objectReferenceValue);
    }

    // ── Helpers ─────────────────

    private T Make<T>() where T : ScriptableObject
    {
        var so = ScriptableObject.CreateInstance<T>();
        _created.Add(so);
        return so;
    }

    private static T Load<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        Assert.IsNotNull(asset, path);
        return asset;
    }

    private static AnimatorState State(string name) => Load<AnimatorController>(CONTROLLER).layers[0].stateMachine.states
        .Select(s => s.state).First(s => s.name == name);

    private static float HitTime(AnimationClip clip) =>
        AnimationUtility.GetAnimationEvents(clip).First(e => e.functionName == "HitboxEnable").time;

    private static FakeDriver Driver(EntityMeleeAttacker attacker) => attacker.GetComponent<FakeDriver>();

    // A two-hit combo up to the first frame of its finisher.
    private static EntityMeleeAttacker StartFinisher(EntityMeleeAttacker attacker)
    {
        attacker.BeginAttack(5f, 2);
        attacker.NotifyAttackStateEntered(1);
        attacker.OnComboWindowOpen();
        attacker.NotifyAttackStateEntered(2);
        return attacker;
    }

    // Awake does not run in EditMode: the fields it fills are set here.
    private EntityMeleeAttacker Attacker(bool withStyle = true, bool swingSounds = true)
    {
        var entity = Make<Entity>();
        if (withStyle)
        {
            var style = Make<CombatStyleSO>();
            style.finisherWindUpSpeed = SLOW;
            SetField(entity, typeof(Entity), "_combatStyle", style);
        }
        var go = new GameObject("Npc");
        _created.Add(go);
        var id = go.AddComponent<PersistentID>();
        SetField(id, typeof(PersistentID), "entityType", entity);
        var driver = go.AddComponent<FakeDriver>();
        var attacker = go.AddComponent<EntityMeleeAttacker>();
        var channel = Make<GameEventSO_SfxRequest>();
        // Whooshes have no cue here, so only the warnings are recorded.
        channel.AddListener(r => _played.Add(r));
        SetField(attacker, typeof(EntityMeleeAttacker), "_onSfxRequested", channel);
        SetField(attacker, typeof(EntityMeleeAttacker), "_combatAudio", _audio);
        SetField(attacker, typeof(EntityMeleeAttacker), "_swingSounds", swingSounds);
        SetField(attacker, typeof(EntityMeleeAttacker), "_persistentID", id);
        SetField(attacker, typeof(EntityMeleeAttacker), "_animationDriver", driver);
        SetField(attacker, typeof(EntityMeleeAttacker), "_combatConfig", Make<CombatConfigSO>());
        foreach (string hitboxId in new[] { "Weapon", EntityMeleeAttacker.KICK_HITBOX_ID })
        {
            var hitbox = new GameObject($"Hitbox_{hitboxId}").AddComponent<WeaponHitbox>();
            hitbox.transform.SetParent(go.transform);
            attacker.RegisterHitbox(hitboxId, hitbox);
        }
        return attacker;
    }

    private static void SetField(object target, System.Type type, string name, object value)
    {
        FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(field, $"{type.Name}.{name}");
        field.SetValue(target, value);
    }
}
