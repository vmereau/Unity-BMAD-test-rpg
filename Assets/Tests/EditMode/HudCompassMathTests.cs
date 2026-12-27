using System.Linq;
using Game.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>HUD compass: north is +Z, straight ahead is the top of the dial (spec-hud-compass).</summary>
public class HudCompassMathTests
{
    [TestCase(0f, 0f, 1f, 0f)]
    [TestCase(1f, 0f, 0f, 90f)]
    [TestCase(0f, 0f, -1f, 180f)]
    [TestCase(-1f, 0f, 0f, 270f)]
    [TestCase(1f, -3f, 1f, 45f)]
    public void Bearing_IsClockwiseFromNorth_WhateverThePitch(float x, float y, float z, float expected) =>
        Assert.AreEqual(expected, HudCompassMath.Bearing(new Vector3(x, y, z).normalized), 0.01f);

    [Test]
    public void LookingEast_EastIsOnTop_AndNorthOnTheLeft()
    {
        Assert.Less(Vector2.Distance(new Vector2(0f, 30f), HudCompassMath.MarkPosition(90f, 90f, 30f)), 0.01f);
        Assert.Less(Vector2.Distance(new Vector2(-30f, 0f), HudCompassMath.MarkPosition(0f, 90f, 30f)), 0.01f);
    }

    [Test]
    public void TheCanvas_HasACompassBesideTheClock_WithItsOwnSwitch()
    {
        var canvas = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/UI/UICanvas.prefab");
        var compass = canvas.GetComponentInChildren<HudCompassUI>(true);
        Assert.IsNotNull(compass, "run Tools/UI/Build Slate HUD");
        Assert.AreEqual(HudElement.Compass, compass.GetComponent<HudElementToggle>().Element);
        Assert.IsNotNull(compass.GetComponent<HudScaleUI>());
        SerializedProperty marks = new SerializedObject(compass).FindProperty("_marks");
        Assert.AreEqual(8, marks.arraySize);
        Assert.IsTrue(Enumerable.Range(0, 8).All(i => marks.GetArrayElementAtIndex(i).objectReferenceValue != null));
    }
}
