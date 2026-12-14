using System.Collections.Generic;
using Game.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// TMP finds no "…" for an italic / bold text (it searches only the empty font weight table), warns and truncates:
    /// such texts are built with Truncate (spec-styled-text-ellipsis-warning).
    /// </summary>
    public class UiSlateTextTests
    {
        private GameObject _go;

        [TearDown]
        public void TearDown()
        {
            if (_go != null) Object.DestroyImmediate(_go);
        }

        [TestCase(FontStyles.Normal, FontWeight.Regular, TextOverflowModes.Ellipsis)]
        [TestCase(FontStyles.UpperCase, FontWeight.Regular, TextOverflowModes.Ellipsis)]
        [TestCase(FontStyles.Italic, FontWeight.Regular, TextOverflowModes.Truncate)]
        [TestCase(FontStyles.Bold, FontWeight.Regular, TextOverflowModes.Truncate)]
        [TestCase(FontStyles.Normal, FontWeight.SemiBold, TextOverflowModes.Truncate)]
        public void EllipsisCut_TruncatesStyledTexts(FontStyles style, FontWeight weight, TextOverflowModes expected)
        {
            _go = new GameObject("Text", typeof(RectTransform));
            var text = _go.AddComponent<TextMeshProUGUI>();
            text.fontStyle = style;
            text.fontWeight = weight;
            Assert.AreEqual(expected, UiSlate.EllipsisCut(text));
        }

        [Test]
        public void NoUiPrefabText_IsStyledAndCutWithEllipsis()
        {
            var styled = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Game/Prefabs/UI" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (TMP_Text text in prefab.GetComponentsInChildren<TMP_Text>(true))
                    if (text.overflowMode == TextOverflowModes.Ellipsis && UiSlate.EllipsisCut(text) != TextOverflowModes.Ellipsis)
                        styled.Add($"{path}: {text.name} ({text.fontStyle})");
            }
            Assert.IsEmpty(styled, "an italic / bold text never uses Ellipsis: B.Style in the layout builder");
        }
    }
}
