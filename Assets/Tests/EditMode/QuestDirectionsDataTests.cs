using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Game.Quest;
using NUnit.Framework;
using UnityEditor;

namespace Tests.EditMode
{
    /// <summary>
    /// spec-quest-directions: the text that tells the player where to go (a step's description, or the start entry of a quest
    /// with no steps) is not blank, and a sentence that sends the player to a fire names its place. Reads the real assets; whether a
    /// direction is good is for <c>/quests:audit</c>.
    /// </summary>
    public class QuestDirectionsDataTests
    {
        // Not "a fire": cooking works at any fire, so "cook them at a fire" sends the player nowhere.
        private static readonly Regex s_fire =
            new Regex(@"\b(by|at|near|beside|to|for|round|around) (the|his|her|their) ([\w']+ ){0,2}(camp)?fire\b", RegexOptions.IgnoreCase);

        // Not the gang house: Rocco's fire is in Pitside, and the two are easy to mix up. A new place with a fire goes here.
        private static readonly string[] s_places =
        {
            "Washing Yard", "Wretches' Corner", "Warren", "East Court", "Pitside",
            "canteen", "Short Measure", "garrison", "hunting camp", "timber yard", "sick house", "Stoneworks", "forge", "fight pit",
        };

        private static IEnumerable<QuestSO> Quests() =>
            AssetDatabase.FindAssets("t:QuestSO", new[] { "Assets/_Game/Data/Quests" })
                .Select(g => AssetDatabase.LoadAssetAtPath<QuestSO>(AssetDatabase.GUIDToAssetPath(g)));

        private static bool NamesAFireWithoutItsPlace(string text) =>
            Regex.Split(text, @"(?<=[.!?])\s+").Any(sentence =>
                s_fire.IsMatch(sentence) &&
                !s_places.Any(p => sentence.IndexOf(p, System.StringComparison.OrdinalIgnoreCase) >= 0));

        private static IEnumerable<(string where, string text)> Directions(QuestSO quest)
        {
            if (quest.steps == null || quest.steps.Count == 0)
            {
                yield return ($"{quest.questId}, start entry", quest.startPart.entry);
                yield break;
            }
            for (int i = 0; i < quest.steps.Count; i++)
                yield return ($"{quest.questId}, step {i + 1}", quest.steps[i].description);
        }

        [Test]
        public void EveryQuest_HasATextWhereTheDirectionGoes()
        {
            Assert.IsNotEmpty(Quests());
            CollectionAssert.IsEmpty(Quests().SelectMany(Directions).Where(d => string.IsNullOrWhiteSpace(d.text)).Select(d => d.where));
        }

        [Test]
        public void AFire_IsNamedWithItsPlace()
        {
            CollectionAssert.IsEmpty(Quests().SelectMany(Directions)
                .Where(d => !string.IsNullOrWhiteSpace(d.text) && NamesAFireWithoutItsPlace(d.text)).Select(d => $"{d.where}: {d.text}"));
        }

        [TestCase("Take the sack to Walter, by the fire.", true)]
        [TestCase("Rocco is at the gang's fire from six.", true)]
        [TestCase("He leaves for the gang fire at six.", true)]
        [TestCase("He sits near the big fire.", true)]
        [TestCase("Tonio is in the canteen. Walter sits by the fire.", true)]
        [TestCase("Rocco has a chest in the gang house, and he's at the gang's fire from six.", true)]
        [TestCase("Rocco is at the gang's fire in Pitside from six.", false)]
        [TestCase("He sits by the fire in the Wretches' Corner.", false)]
        [TestCase("Get onion and salt pork, then cook them at a fire.", false)]
        public void TheFireRule_CatchesOnlyAFireWithNoPlace(string text, bool caught)
        {
            Assert.AreEqual(caught, NamesAFireWithoutItsPlace(text));
        }
    }
}
