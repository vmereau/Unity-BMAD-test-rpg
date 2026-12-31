using Game.AI;
using Game.Audio;
using Game.Stealth;
using Game.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>The rules behind the mountain's hares, birds and ambience (spec-area-1-nordic-mountains), and the hare's own assets.</summary>
    public class MountainLifeTests
    {
        private const string GAME = "Assets/_Game/";

        // ---- hares ---------------------------------------------------------------------------------------------------------

        [Test]
        public void Scare_DependsOnHowThePlayerComes()
        {
            var range = new ScareRange { sneaking = 1f, still = 2f, walking = 3f, running = 4f };
            Assert.AreEqual(1f, range.At(true, MovementNoise.Run), "sneaking wins over any noise");
            Assert.AreEqual(2f, range.At(false, MovementNoise.Silent));
            Assert.AreEqual(3f, range.At(false, MovementNoise.Walk));
            Assert.AreEqual(4f, range.At(false, MovementNoise.Run));
        }

        [Test]
        public void Next_AlwaysStandsBetweenTwoActivities()
        {
            foreach (SkittishPhase phase in new[] { SkittishPhase.Nibbling, SkittishPhase.Hopping, SkittishPhase.Alert, SkittishPhase.Fleeing })
                Assert.AreEqual(SkittishPhase.Standing, SkittishRules.Next(phase, 0.9f, 1f, 1f, true));
            Assert.AreEqual(SkittishPhase.Nibbling, SkittishRules.Next(SkittishPhase.Standing, 0.4f, 1f, 1f, true));
            Assert.AreEqual(SkittishPhase.Hopping, SkittishRules.Next(SkittishPhase.Standing, 0.6f, 1f, 1f, true));
            Assert.AreEqual(SkittishPhase.Nibbling, SkittishRules.Next(SkittishPhase.Standing, 0.99f, 1f, 5f, false), "nowhere to hop");
            Assert.AreEqual(SkittishPhase.Hopping, SkittishRules.Next(SkittishPhase.Standing, 0f, 0f, 1f, true), "never nibbles");
            Assert.AreEqual(SkittishPhase.Standing, SkittishRules.Next(SkittishPhase.Standing, 0.5f, 0f, 1f, false));
        }

        [Test]
        public void Score_RunsAwayFirst_AndBendsHomewardFarOut()
        {
            Vector3 away = Vector3.forward, home = Vector3.right;
            Assert.Greater(SkittishRules.Score(away, away, home, 5f, 40f), SkittishRules.Score(home, away, home, 5f, 40f));
            Vector3 between = (away + home).normalized;
            Assert.Greater(SkittishRules.Score(between, away, home, 40f, 40f), SkittishRules.Score(away, away, home, 40f, 40f));
            Assert.Greater(SkittishRules.Score(between, away, home, 40f, 40f), SkittishRules.Score(-away, away, -away, 40f, 40f), "never back through the player");
        }

        [Test]
        public void Walkable_StopsAtTheSlope()
        {
            Assert.IsTrue(SkittishRules.Walkable(0.5f, 1f, 40f));
            Assert.IsTrue(SkittishRules.Walkable(-0.5f, 1f, 40f));
            Assert.IsFalse(SkittishRules.Walkable(1.2f, 1f, 40f));
            Assert.IsFalse(SkittishRules.Walkable(-1.2f, 1f, 40f));
        }

        [Test]
        public void HareAssets_AreWired()
        {
            var config = AssetDatabase.LoadAssetAtPath<SkittishConfigSO>(GAME + "Data/Enemies/Skittish_Hare.asset");
            Assert.IsNotNull(config);
            foreach (ScareRange range in new[] { config.notice, config.flee })
                Assert.IsTrue(range.sneaking < range.still && range.still < range.walking && range.walking < range.running);
            Assert.Less(config.flee.running, config.notice.running);
            Assert.Greater(config.safeDistance, config.flee.running, "it would bolt again the moment it stops");
            Assert.Greater(config.runSpeed, 6f, "the player's run catches it");
            Assert.IsNotNull(config.boltCue);
            Assert.IsNotNull(config.deathCue);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GAME + "Prefabs/Entities/Monsters/Monster_Hare Variant.prefab");
            Assert.IsNotNull(prefab);
            Assert.AreSame(config, prefab.GetComponent<SkittishAnimal>().Config);
            Assert.IsNull(prefab.GetComponent<Livestock>());
            Assert.IsNull(prefab.GetComponent<EntityBrain>());
            var skin = prefab.GetComponentInChildren<SkinnedMeshRenderer>();
            Assert.AreEqual("Hare", skin.sharedMesh.name);
            Assert.AreEqual("M_Hare", skin.sharedMaterial.name);
            Assert.AreEqual(0, prefab.GetComponent<PersistentID>().Entity.XpOnKill, "hares give food, not experience");
        }

        // ---- birds ---------------------------------------------------------------------------------------------------------

        [Test]
        public void Glide_StartsAndEndsWhereItShould()
        {
            Vector3 from = new Vector3(0f, 10f, 0f), to = new Vector3(20f, 1f, 5f), v0 = Vector3.right * 9f, v1 = new Vector3(1f, -1f, 0f);
            Assert.AreEqual(0f, Vector3.Distance(from, BirdFlightRules.Glide(from, v0, to, v1, 4f, 0f, out Vector3 start)), 1e-4f);
            Assert.AreEqual(0f, Vector3.Distance(v0, start), 1e-4f);
            Assert.AreEqual(0f, Vector3.Distance(to, BirdFlightRules.Glide(from, v0, to, v1, 4f, 1f, out Vector3 end)), 1e-4f);
            Assert.AreEqual(0f, Vector3.Distance(v1, end), 1e-4f);
            Vector3 a = BirdFlightRules.Glide(from, v0, to, v1, 4f, 0.5f, out Vector3 middle), b = BirdFlightRules.Glide(from, v0, to, v1, 4f, 0.5025f, out _);
            Assert.AreEqual(0f, Vector3.Distance((b - a) / 0.01f, middle), 0.1f, "the velocity given is the curve's own");
        }

        [Test]
        public void Steer_TurnsNoFasterThanAllowed()
        {
            Vector3 turned = BirdFlightRules.Steer(Vector3.forward * 9f, Vector3.right * 9f, 10f, 1f);
            Assert.AreEqual(10f, Vector3.Angle(Vector3.forward, turned), 0.05f);
            Assert.AreEqual(9f, turned.magnitude, 1e-3f);
            Assert.AreEqual(2f, BirdFlightRules.Steer(Vector3.zero, Vector3.up * 9f, 10f, 2f).magnitude, 1e-4f, "a standing bird starts slowly");
            Assert.AreEqual(Vector3.up, BirdFlightRules.Steer(Vector3.up, Vector3.zero, 10f, 1f));
        }

        [Test]
        public void RingPoint_LiesOnTheRing_AheadOfTheBird()
        {
            Vector3 centre = new Vector3(5f, 50f, 5f);
            Vector3 at = BirdFlightRules.RingPoint(centre, centre + Vector3.forward * 3f, 20f, 8f, 90f);
            Assert.AreEqual(0f, Vector3.Distance(centre + Vector3.right * 20f + Vector3.up * 8f, at), 1e-3f);
            Assert.IsFalse(float.IsNaN(BirdFlightRules.RingPoint(centre, centre, 20f, 8f, 90f).x));
        }

        // ---- ambience ------------------------------------------------------------------------------------------------------

        [Test]
        public void Nearest_FindsThePointOfThePath()
        {
            var path = new[] { Vector3.zero, new Vector3(10f, 0f, 0f), new Vector3(10f, 0f, 10f) };
            Assert.AreEqual(new Vector3(4f, 0f, 0f), AmbienceRules.Nearest(path, new Vector3(4f, 3f, -2f)));
            Assert.AreEqual(new Vector3(10f, 0f, 10f), AmbienceRules.Nearest(path, new Vector3(20f, 0f, 30f)));
            Assert.AreEqual(Vector3.one, AmbienceRules.Nearest(new[] { Vector3.one }, Vector3.zero));
            Assert.AreEqual(Vector3.up, AmbienceRules.Nearest(null, Vector3.up));
        }

        [Test]
        public void Inside_FadesOutsideTheBox()
        {
            var box = new Bounds(Vector3.zero, Vector3.one * 20f);
            Assert.AreEqual(1f, AmbienceRules.Inside(box, Vector3.right * 9f, 40f));
            Assert.AreEqual(0.5f, AmbienceRules.Inside(box, Vector3.right * 30f, 40f), 1e-4f);
            Assert.AreEqual(0f, AmbienceRules.Inside(box, Vector3.right * 60f, 40f));
            Assert.AreEqual(0f, AmbienceRules.Inside(box, Vector3.right * 11f, 0f));
            Assert.AreEqual(1f, AmbienceRules.Inside(default, Vector3.right * 999f, 0f), "no box: everywhere");
        }

        [Test]
        public void InHours_PassesMidnight()
        {
            Assert.IsTrue(AmbienceRules.InHours(12f, 6f, 19f));
            Assert.IsFalse(AmbienceRules.InHours(19f, 6f, 19f));
            Assert.IsTrue(AmbienceRules.InHours(23f, 21f, 5f));
            Assert.IsTrue(AmbienceRules.InHours(3f, 21f, 5f));
            Assert.IsFalse(AmbienceRules.InHours(12f, 21f, 5f));
            Assert.IsTrue(AmbienceRules.InHours(12f, 0f, 0f), "equal: always");
        }
    }
}
