using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>Pins the Slate &amp; Bone state colours lightened for 4.5:1 contrast (UX decision 36A).</summary>
    public class UiSlateTests
    {
        [Test]
        public void Danger_IsLightenedValue()
        {
            Assert.That(ColorUtility.ToHtmlStringRGB(UiSlate.Danger), Is.EqualTo("D4887E"));
        }

        [Test]
        public void Moss_IsLightenedValue()
        {
            Assert.That(ColorUtility.ToHtmlStringRGB(UiSlate.Moss), Is.EqualTo("91A26D"));
        }
    }
}
