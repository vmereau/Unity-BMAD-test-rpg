using System.Collections.Generic;
using Game.Inventory;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>spec-shield-grip-categories: what a held shield is mounted on, and its pose there.</summary>
public class ShieldGripTests
{
    private const string SHIELDS = "Assets/_Game/Data/Items/Shields/";
    private const string HERO = "Assets/_Game/Prefabs/Characters/Humanoid_BaseHero.prefab";

    private readonly List<Object> _made = new List<Object>();

    [TearDown]
    public void TearDown()
    {
        foreach (Object o in _made) Object.DestroyImmediate(o);
        _made.Clear();
    }

    private T Make<T>() where T : ScriptableObject
    {
        var made = ScriptableObject.CreateInstance<T>();
        _made.Add(made);
        return made;
    }

    private Transform Node(string name)
    {
        var go = new GameObject(name);
        _made.Add(go);
        return go.transform;
    }

    private ShieldSO Shield(ShieldMount mount, WeaponPose pose, WeaponPose adjustment)
    {
        var shield = Make<ShieldSO>();
        shield.archetype = Make<ShieldArchetypeSO>();
        shield.archetype.mount = mount;
        shield.archetype.heldPose = pose;
        shield.heldAdjustment = adjustment;
        return shield;
    }

    private WeaponArchetypeSO Weapon(bool sideOnStance)
    {
        var weapon = Make<WeaponArchetypeSO>();
        weapon.fullBodyCombatLocomotion = sideOnStance;
        return weapon;
    }

    [TestCase(ShieldMount.Forearm, true, true, ShieldMount.Forearm)]
    [TestCase(ShieldMount.Forearm, false, true, ShieldMount.Hand)] // axe: square stance
    [TestCase(ShieldMount.Forearm, true, false, ShieldMount.Hand)] // no forearm bone on the rig
    [TestCase(ShieldMount.Hand, true, true, ShieldMount.Hand)]
    public void Mount_FollowsTheCategoryTheWeaponStanceAndTheRig(ShieldMount category, bool sideOnStance, bool hasForearm, ShieldMount expected) =>
        Assert.AreEqual(expected, EquipmentVisuals.ResolveShieldMount(Shield(category, default, default), Weapon(sideOnStance), hasForearm));

    [Test]
    public void Mount_NoWeaponArchetypeOrNoCategory_IsTheHand()
    {
        Assert.AreEqual(ShieldMount.Hand, EquipmentVisuals.ResolveShieldMount(Shield(ShieldMount.Forearm, default, default), null, true));
        Assert.AreEqual(ShieldMount.Hand, EquipmentVisuals.ResolveShieldMount(Make<ShieldSO>(), Weapon(true), true));
    }

    [Test]
    public void NoCategory_UsesTheAdjustmentAlone()
    {
        var shield = Make<ShieldSO>();
        shield.heldAdjustment = new WeaponPose { localPosition = new Vector3(0.1f, 0.2f, 0.3f), localEulerAngles = new Vector3(0f, 90f, 0f) };
        Assert.AreEqual(shield.heldAdjustment, shield.HeldPoseOn(ShieldMount.Hand));
    }

    [Test]
    public void ForearmShieldInTheHand_TakesTheHandPoseWithoutTheAdjustment()
    {
        var pose = new WeaponPose { localPosition = Vector3.one };
        var shield = Shield(ShieldMount.Forearm, pose, new WeaponPose { localPosition = Vector3.up });
        shield.archetype.handPose = new WeaponPose { localEulerAngles = new Vector3(10f, 20f, 30f) };
        Assert.AreEqual(shield.archetype.handPose, shield.HeldPoseOn(ShieldMount.Hand));
    }

    [Test]
    public void ResolvedPose_AppliesTheAdjustmentInTheShieldsOwnAxes()
    {
        var category = new WeaponPose { localPosition = new Vector3(0f, 0.2f, 0f), localEulerAngles = new Vector3(20f, 90f, 10f) };
        var adjustment = new WeaponPose { localPosition = new Vector3(0.01f, -0.3f, 0.02f), localEulerAngles = new Vector3(0f, 0f, 15f) };
        Transform mount = Node("mount"), parent = Node("category"), child = Node("shield");
        parent.SetParent(mount, false);
        category.ApplyTo(parent);
        child.SetParent(parent, false);
        adjustment.ApplyTo(child);

        WeaponPose pose = Shield(ShieldMount.Forearm, category, adjustment).HeldPoseOn(ShieldMount.Forearm);

        Assert.Less((pose.localPosition - mount.InverseTransformPoint(child.position)).magnitude, 1e-4f);
        Assert.Less(Quaternion.Angle(Quaternion.Euler(pose.localEulerAngles), child.rotation), 0.05f);
    }

    [Test]
    public void Forearm_BaseHero_IsTheLowerArmOfTheAskedSide()
    {
        var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(HERO));
        _made.Add(go);
        var animator = go.GetComponentInChildren<Animator>();
        Assert.AreEqual("mixamorig:LeftForeArm", EquipmentVisuals.Forearm(animator, left: true).name);
        Assert.AreEqual("mixamorig:RightForeArm", EquipmentVisuals.Forearm(animator, left: false).name);
        Assert.IsNull(EquipmentVisuals.Forearm(null, left: true));
    }

    [TestCase("Shield_KiteWoodShield", "ShieldArchetype_Strapped")]
    [TestCase("Shield_RoundWoodShield", "ShieldArchetype_CentreGrip")]
    public void Shields_HaveTheirCategoryOnTheForearm(string asset, string category)
    {
        var shield = AssetDatabase.LoadAssetAtPath<ShieldSO>(SHIELDS + asset + ".asset");
        Assert.IsNotNull(shield);
        Assert.IsNotNull(shield.archetype, "no category");
        Assert.AreEqual(category, shield.archetype.name);
        Assert.IsTrue(shield.MountsOnForearm);
        Assert.AreNotEqual(Vector3.zero, shield.archetype.heldPose.localPosition, "forearm pose not set");
        Assert.AreNotEqual(Vector3.zero, shield.archetype.handPose.localEulerAngles, "hand pose not set");
    }

    [TestCase("Archetype_OneHandedSword", ShieldMount.Forearm)]
    [TestCase("Archetype_OneHandedAxe", ShieldMount.Hand)]
    public void KiteShield_MountWithTheRealWeaponArchetypes(string weapon, ShieldMount expected)
    {
        var shield = AssetDatabase.LoadAssetAtPath<ShieldSO>(SHIELDS + "Shield_KiteWoodShield.asset");
        var archetype = AssetDatabase.LoadAssetAtPath<WeaponArchetypeSO>("Assets/_Game/Data/Items/Weapons/Archetypes/" + weapon + ".asset");
        Assert.IsNotNull(archetype);
        Assert.AreEqual(expected, EquipmentVisuals.ResolveShieldMount(shield, archetype, true));
    }
}
