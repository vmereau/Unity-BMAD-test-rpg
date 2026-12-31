using System.Collections.Generic;
using Game.Core;
using NUnit.Framework;
using UnityEditor;

namespace Tests.EditMode
{
    /// <summary>What <see cref="SaveMigrations"/> adds to an older save's facts.</summary>
    public class SaveMigrationsTests
    {
        [Test]
        public void ASaveMadeAtTheCampBeforeThePass_HasTheRoadBehindIt()
        {
            var saved = new Dictionary<string, bool> { [SaveMigrations.ARRIVAL_DONE] = true };
            Dictionary<string, bool> facts = SaveMigrations.Facts(saved);
            Assert.IsTrue(facts[SaveMigrations.PASS_DONE]);
            Assert.IsTrue(facts[SaveMigrations.ARRIVAL_DONE]);
            Assert.AreEqual(1, saved.Count, "the loaded data isn't changed");
        }

        [Test]
        public void ASaveMadeOnThePass_StaysAsItIs()
        {
            var saved = new Dictionary<string, bool> { ["World.Pass_Begun"] = true };
            Assert.AreSame(saved, SaveMigrations.Facts(saved));
        }

        [Test]
        public void ASaveWithBothFacts_StaysAsItIs()
        {
            var saved = new Dictionary<string, bool> { [SaveMigrations.ARRIVAL_DONE] = true, [SaveMigrations.PASS_DONE] = true };
            Assert.AreSame(saved, SaveMigrations.Facts(saved));
        }

        [Test]
        public void NoFacts_GiveNone() => Assert.IsNull(SaveMigrations.Facts(null));

        [Test]
        public void TheKeys_AreTheFactAssets()
        {
            Assert.AreEqual(SaveMigrations.ARRIVAL_DONE, Load("WorldFact_Arrival_Done").ToString());
            Assert.AreEqual(SaveMigrations.PASS_DONE, Load("WorldFact_Pass_Done").ToString());
        }

        private static Fact Load(string name) => AssetDatabase.LoadAssetAtPath<Fact>($"Assets/_Game/Data/Facts/{name}.asset");
    }
}
