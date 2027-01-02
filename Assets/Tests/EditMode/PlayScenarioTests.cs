using Game.Core;
using NUnit.Framework;

namespace Tests.EditMode
{
    public class PlayScenarioTests
    {
        [TestCase(PlayScenario.OpenScenes, ArrivalStartOverride.None)]
        [TestCase(PlayScenario.MainMenu, ArrivalStartOverride.Play)]
        [TestCase(PlayScenario.Arrival, ArrivalStartOverride.Play)]
        [TestCase(PlayScenario.AfterArrival, ArrivalStartOverride.SkipAll)]
        [TestCase(PlayScenario.Sandbox, ArrivalStartOverride.None)]
        [TestCase(PlayScenario.MountainPass, ArrivalStartOverride.Play)]
        public void ArrivalOverrideFor_MapsEachScenario(PlayScenario scenario, ArrivalStartOverride expected) =>
            Assert.AreEqual(expected, PlayScenarios.ArrivalOverrideFor(scenario));

        [TestCase(PlayScenario.OpenScenes, null)]
        [TestCase(PlayScenario.MainMenu, null)]
        [TestCase(PlayScenario.Arrival, PlayScenarios.WretchOriginId)]
        [TestCase(PlayScenario.AfterArrival, PlayScenarios.WretchOriginId)]
        [TestCase(PlayScenario.Sandbox, null)]
        [TestCase(PlayScenario.MountainPass, PlayScenarios.WretchOriginId)]
        public void OriginFor_ForcesWretchOnlyForStoryScenarios(PlayScenario scenario, string expected) =>
            Assert.AreEqual(expected, PlayScenarios.OriginFor(scenario));

        [TestCase(PlayScenario.OpenScenes, null)]
        [TestCase(PlayScenario.MainMenu, null)]
        [TestCase(PlayScenario.Arrival, null)]
        [TestCase(PlayScenario.AfterArrival, null)]
        [TestCase(PlayScenario.Sandbox, PlayScenarios.SandboxSceneName)]
        [TestCase(PlayScenario.MountainPass, null)]
        public void StartupSceneFor_OverridesOnlyForSandbox(PlayScenario scenario, string expected) =>
            Assert.AreEqual(expected, PlayScenarios.StartupSceneFor(scenario));

        [TestCase(PlayScenario.OpenScenes, true)]
        [TestCase(PlayScenario.MainMenu, true)]
        [TestCase(PlayScenario.Arrival, false)]
        [TestCase(PlayScenario.AfterArrival, false)]
        [TestCase(PlayScenario.Sandbox, false)]
        [TestCase(PlayScenario.MountainPass, true)]
        public void PlaysMountainPass_OnlyWhereTheGameStartsFromTheBeginning(PlayScenario scenario, bool expected) =>
            Assert.AreEqual(expected, PlayScenarios.PlaysMountainPass(scenario));

        [Test]
        public void ActiveStartupScene_OutsidePlayMode_IsNull() =>
            Assert.IsNull(PlayScenarios.ActiveStartupScene);

        [Test]
        public void Active_OutsidePlayMode_IsOpenScenes() =>
            Assert.AreEqual(PlayScenario.OpenScenes, PlayScenarios.Active);
    }
}
