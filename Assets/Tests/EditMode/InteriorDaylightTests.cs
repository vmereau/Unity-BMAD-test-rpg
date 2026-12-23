using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Editor.World;
using Game.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>The daylight inside the camp's furnished buildings: its maths, and what the place command builds.</summary>
    public class InteriorDaylightTests
    {
        private GameObject _root;

        [SetUp]
        public void SetUp() => _root = new GameObject("InteriorDaylightTests");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        [Test]
        public void Look_OpensWithTheDay_FromItsNightWeight()
        {
            Assert.AreEqual(0.45f, InteriorDaylight.Weight(0f, 0.45f), 0.001f);
            Assert.AreEqual(1f, InteriorDaylight.Weight(1f, 0.45f), 0.001f);
            Assert.That(InteriorDaylight.Weight(0.5f, 0.45f), Is.InRange(0.46f, 0.99f));
        }

        [Test]
        public void Look_ComesInOverItsSeconds_AndGoesTheSameWay()
        {
            Assert.AreEqual(0.25f, InteriorDaylight.Adapt(0f, true, false, 0.5f, 2f), 0.001f);
            Assert.AreEqual(1f, InteriorDaylight.Adapt(0.9f, true, false, 0.5f, 2f), 0.001f);
            Assert.AreEqual(0.75f, InteriorDaylight.Adapt(1f, false, false, 0.5f, 2f), 0.001f);
        }

        [Test]
        public void Look_IsThereAtOnce_AfterAJump_OrWithoutADelay()
        {
            Assert.AreEqual(1f, InteriorDaylight.Adapt(0f, true, true, 0.01f, 2f));
            Assert.AreEqual(0f, InteriorDaylight.Adapt(1f, false, true, 0.01f, 2f));
            Assert.AreEqual(1f, InteriorDaylight.Adapt(0f, true, false, 0.01f, 0f));
        }

        [Test]
        public void Lights_AreFullNearby_AndOutPastTheirReach()
        {
            Assert.AreEqual(1f, InteriorDaylight.Nearness(0f, 20f));
            Assert.AreEqual(1f, InteriorDaylight.Nearness(17f, 20f));
            Assert.That(InteriorDaylight.Nearness(18.5f, 20f), Is.InRange(0.1f, 0.9f));
            Assert.AreEqual(0f, InteriorDaylight.Nearness(20f, 20f));
            Assert.AreEqual(0f, InteriorDaylight.Nearness(60f, 20f));
        }

        [Test]
        public void EachBuilding_HasALookBox_AndItsLightsInsideIt_OffByDefault()
        {
            var config = ScriptableObject.CreateInstance<DayNightConfigSO>();
            var names = new HashSet<string>();
            try
            {
                foreach (InteriorDaylightBuilder.Place place in InteriorDaylightBuilder.Places.Concat(InteriorDaylightBuilder.HutPlaces()))
                {
                    Assert.IsTrue(names.Add(place.Name), place.Name);
                    Assert.IsNotEmpty(place.Openings, place.Name);
                    GameObject built = InteriorDaylightBuilder.Build(_root.transform, place, config);
                    var box = built.GetComponent<BoxCollider>();
                    Assert.IsTrue(box.isTrigger, place.Name + ": a look, not a wall");
                    // The test assembly does not reference the render pipeline: the volume is read by name.
                    Assert.IsFalse(new SerializedObject(built.GetComponent("Volume")).FindProperty("m_IsGlobal").boolValue, place.Name);
                    foreach (Light light in built.GetComponentsInChildren<Light>(true))
                    {
                        string name = place.Name + "/" + light.name;
                        Assert.IsFalse(light.enabled, name + ": the clock switches it on");
                        if (place.Small) Assert.LessOrEqual(light.range, 4.5f, name + ": without shadows it must not reach past its hut");
                        Assert.AreEqual(place.Small, light.shadows == LightShadows.None, name + ": without shadows it would light the next room");
                        Vector3 at = built.transform.InverseTransformPoint(light.transform.position);
                        Assert.LessOrEqual(Mathf.Abs(at.x), place.Size.x * 0.5f + 0.7f, name);
                        Assert.LessOrEqual(Mathf.Abs(at.y), place.Size.y * 0.5f, name);
                        Assert.LessOrEqual(Mathf.Abs(at.z), place.Size.z * 0.5f + 0.7f, name);
                    }
                    var wired = new SerializedObject(built.GetComponent<InteriorDaylight>());
                    Assert.AreEqual(place.Openings.Length, wired.FindProperty("_lights").arraySize, place.Name);
                    foreach (string field in new[] { "_config", "_volume" })
                        Assert.IsNotNull(wired.FindProperty(field).objectReferenceValue, place.Name + ": " + field);
                }
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }
    }
}
