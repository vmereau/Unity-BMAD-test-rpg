using System.Collections.Generic;
using System.Linq;
using _Game.ScriptableObjects.Entities;
using Game.AI;
using Game.Audio;
using Game.Core;
using Game.Stealth;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Visible and audible monster warning (spec-monster-visible-warning, bestiary rule R5): the <c>Warning</c> state has a
/// clip slot of its own, every override controller maps it, and the three placed creatures have a pose and a sound
/// for it.
/// </summary>
public class MonsterWarningTests
{
    private const string CONTROLLER = "Assets/_Game/Art/Characters/Monsters/EntityBase.controller";
    private const string OVERRIDES = "Assets/_Game/Art/Characters/Monsters/Enemies";
    private const string GAME = "Assets/_Game";
    private const string CHANNEL = "Assets/_Game/Data/Events/OnSfxRequested.asset";

    private static readonly string[] Creatures = { "FantasyWolf", "GiantRat", "DarknessSpider", "Goblin" };

    private static AnimationClip StateClip(string state)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(CONTROLLER);
        Assert.IsNotNull(controller, CONTROLLER);
        AnimatorState found = controller.layers
            .SelectMany(l => l.stateMachine.states).Select(s => s.state).FirstOrDefault(s => s.name == state);
        Assert.IsNotNull(found, $"{state} state");
        var clip = found.motion as AnimationClip;
        Assert.IsNotNull(clip, $"{state} clip");
        return clip;
    }

    private static AnimationClip Mapped(AnimatorOverrideController controller, AnimationClip original)
    {
        var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        controller.GetOverrides(pairs);
        return pairs.FirstOrDefault(p => p.Key == original).Value;
    }

    private static T Load<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        Assert.IsNotNull(asset, path);
        return asset;
    }

    private static Entity EntityOf(string creature) => Load<Entity>($"Assets/_Game/Data/Enemies/EnemyType_{creature}.asset");

    [Test]
    public void WarningState_HasItsOwnClipSlot()
    {
        Assert.That(StateClip("Warning"), Is.Not.SameAs(StateClip("Idle")),
            "Two states with the same original clip always share the override");
    }

    [Test]
    public void EveryOverrideController_MapsTheWarningSlot()
    {
        AnimationClip slot = StateClip("Warning");
        string[] paths = AssetDatabase.FindAssets("t:AnimatorOverrideController", new[] { GAME })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => Load<AnimatorOverrideController>(p).runtimeAnimatorController == Load<AnimatorController>(CONTROLLER)).ToArray();
        Assert.That(paths, Is.Not.Empty);

        foreach (string path in paths)
        {
            AnimationClip clip = Mapped(Load<AnimatorOverrideController>(path), slot);
            Assert.IsNotNull(clip, $"{path}: the Warning slot is not mapped, it would play the wolf's snarl");
            if (!path.EndsWith("/FantasyWolf.overrideController"))
                Assert.That(clip, Is.Not.SameAs(slot), $"{path}: plays the wolf's snarl");
        }
    }

    [TestCaseSource(nameof(Creatures))]
    public void Creature_WarnsWithAPoseThatIsNotItsIdle(string creature)
    {
        var controller = Load<AnimatorOverrideController>($"{OVERRIDES}/{creature}.overrideController");
        AnimationClip idle = Mapped(controller, StateClip("Idle"));
        Assert.IsNotNull(idle, "Idle slot mapped");
        Assert.That(Mapped(controller, StateClip("Warning")), Is.Not.SameAs(idle));
    }

    [TestCaseSource(nameof(Creatures))]
    public void Creature_HasAWarningCueOfItsOwn(string creature)
    {
        SoundCueSO cue = EntityOf(creature).WarningCue;
        Assert.IsNotNull(cue, "warning cue");
        Assert.That(cue.clips, Is.Not.Empty);
        Assert.That(cue.clips, Has.None.Null);
        Assert.That(cue.spatialBlend, Is.EqualTo(1f), "heard from where the creature is");
        Assert.That(Creatures.Count(c => EntityOf(c).WarningCue == cue), Is.EqualTo(1), "shared with another creature");
    }

    [TestCaseSource(nameof(Creatures))]
    public void Creature_WarningIsHeardAsFarAsItNotices(string creature)
    {
        Entity entity = EntityOf(creature);
        Assert.That(entity.WarningCue.maxDistance, Is.GreaterThan(entity.DetectionRange));
    }

    [TestCaseSource(nameof(Creatures))]
    public void Prefab_RaisesTheCueOnTheSfxChannel(string creature)
    {
        var brain = Load<GameObject>($"Assets/_Game/Prefabs/Entities/Monsters/Monster_{creature} Variant.prefab")
            .GetComponentInChildren<EntityBrain>(true);
        Assert.IsNotNull(brain);
        Assert.That(new SerializedObject(brain).FindProperty("_onSfxRequested").objectReferenceValue,
            Is.SameAs(Load<GameEventSO_SfxRequest>(CHANNEL)));
    }

    // Awareness takes time to fill, so what counts is where it is full, not DetectionRange: a rat with 7 m noticed at 1.5 m.
    [TestCaseSource(nameof(Creatures))]
    public void Creature_NoticesAPlayerWalkingUp_BeforeItsWarningRange(string creature)
    {
        const float WALK = 3f, STEP = 0.01f;
        Entity entity = EntityOf(creature);
        var config = Load<StealthConfigSO>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:StealthConfigSO", new[] { GAME })[0]));
        float distance = entity.DetectionRange, awareness = 0f;
        while (awareness < 1f && distance > 0f)
        {
            float visibility = StealthDetection.ComputeVisibility(distance, 0f, entity.DetectionRange, entity.ViewAngle,
                entity.ProximityRadius, config.edgeDistanceFactor, config.peripheralAngleFactor);
            awareness = StealthDetection.StepAwareness(awareness,
                StealthDetection.FillPerSecond(visibility, entity.AwarenessFillTime, false, 1f), 0f, true, STEP);
            distance -= WALK * STEP;
        }
        Assert.That(distance, Is.GreaterThan(entity.WarningRange + 1f), $"noticed at {distance:0.0} m");
    }

    [TestCaseSource(nameof(Creatures))]
    public void Creature_WarnsForASecond_EvenUpClose(string creature)
    {
        Entity entity = EntityOf(creature);
        Assert.That(entity.CloseWarningTime, Is.GreaterThanOrEqualTo(1f));
        Assert.That(entity.CloseWarningTime, Is.LessThan(entity.WarningEngageTime));
    }

    [Test]
    public void HumanoidNpcs_HaveNoCloseWarning()
    {
        string[] withTime = AssetDatabase.FindAssets("t:NPCEntity")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => AssetDatabase.LoadAssetAtPath<Entity>(p) is { } e && e.CloseWarningTime > 0f).ToArray();
        Assert.That(withTime, Is.Empty);
    }

    [Test]
    public void HumanoidNpcs_HaveNoWarningCue()
    {
        string[] withCue = AssetDatabase.FindAssets("t:NPCEntity")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => AssetDatabase.LoadAssetAtPath<Entity>(p) is { } e && e.WarningCue != null).ToArray();
        Assert.That(withCue, Is.Empty);
    }
}
