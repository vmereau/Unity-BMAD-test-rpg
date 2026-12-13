using System.Collections.Generic;
using Game.Editor;
using Game.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Tests.EditMode
{
    /// <summary>
    /// Edit Mode tests for the UI scale settings (text size, HUD scale): the settings store, the pure math, the
    /// UiTextScaleGroup / HudScaleUI behaviour and the prefab setup (spec-ui-scale-text-size-hud-scale).
    /// </summary>
    public class UiScaleTests
    {
        private const float EPS = 0.001f;
        private readonly List<GameObject> _created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _created)
                if (go != null) Object.DestroyImmediate(go);
            _created.Clear();
        }

        // ---------- Settings ----------

        [TestCase(0.5f, 1f)]
        [TestCase(1f, 1f)]
        [TestCase(1.4f, 1.4f)]
        [TestCase(2f, 2f)]
        [TestCase(3f, 2f)]
        public void ClampTextScale_ClampsInto100To200Percent(float input, float expected)
        {
            Assert.AreEqual(expected, UiScaleSettings.ClampTextScale(input), EPS);
        }

        [TestCase(0.5f, 0.75f)]
        [TestCase(0.75f, 0.75f)]
        [TestCase(1.25f, 1.25f)]
        [TestCase(2f, 1.5f)]
        public void ClampHudScale_ClampsInto75To150Percent(float input, float expected)
        {
            Assert.AreEqual(expected, UiScaleSettings.ClampHudScale(input), EPS);
        }

        [Test]
        public void Clamp_NaNOrInfinity_FallsBackToDefault()
        {
            Assert.AreEqual(UiScaleSettings.DEFAULT_TEXT_SCALE, UiScaleSettings.ClampTextScale(float.NaN), EPS);
            Assert.AreEqual(UiScaleSettings.DEFAULT_TEXT_SCALE, UiScaleSettings.ClampTextScale(float.PositiveInfinity), EPS);
            Assert.AreEqual(UiScaleSettings.DEFAULT_HUD_SCALE, UiScaleSettings.ClampHudScale(float.NaN), EPS);
            Assert.AreEqual(UiScaleSettings.DEFAULT_HUD_SCALE, UiScaleSettings.ClampHudScale(float.NegativeInfinity), EPS);
        }

        [Test]
        public void Defaults_Are100Percent()
        {
            Assert.AreEqual(1f, UiScaleSettings.DEFAULT_TEXT_SCALE, EPS);
            Assert.AreEqual(1f, UiScaleSettings.DEFAULT_HUD_SCALE, EPS);
        }

        [Test]
        public void SetThenGet_RoundTripsClampedValues_AndRaisesEvents()
        {
            bool hadText = PlayerPrefs.HasKey(UiScaleSettings.TEXT_SCALE_KEY);
            bool hadHud = PlayerPrefs.HasKey(UiScaleSettings.HUD_SCALE_KEY);
            float previousText = PlayerPrefs.GetFloat(UiScaleSettings.TEXT_SCALE_KEY);
            float previousHud = PlayerPrefs.GetFloat(UiScaleSettings.HUD_SCALE_KEY);
            float text = -1f, hud = -1f;
            void OnText(float v) => text = v;
            void OnHud(float v) => hud = v;
            UiScaleSettings.TextScaleChanged += OnText;
            UiScaleSettings.HudScaleChanged += OnHud;
            try
            {
                UiScaleSettings.SetTextScale(5f);
                UiScaleSettings.SetHudScale(0.1f);
                Assert.AreEqual(2f, text, EPS);
                Assert.AreEqual(0.75f, hud, EPS);
                Assert.AreEqual(2f, UiScaleSettings.GetTextScale(), EPS);
                Assert.AreEqual(0.75f, UiScaleSettings.GetHudScale(), EPS);
            }
            finally
            {
                UiScaleSettings.TextScaleChanged -= OnText;
                UiScaleSettings.HudScaleChanged -= OnHud;
                if (hadText) PlayerPrefs.SetFloat(UiScaleSettings.TEXT_SCALE_KEY, previousText);
                else PlayerPrefs.DeleteKey(UiScaleSettings.TEXT_SCALE_KEY);
                if (hadHud) PlayerPrefs.SetFloat(UiScaleSettings.HUD_SCALE_KEY, previousHud);
                else PlayerPrefs.DeleteKey(UiScaleSettings.HUD_SCALE_KEY);
            }
        }

        [TestCase(1f, "100 %")]
        [TestCase(1.4f, "140 %")]
        [TestCase(0.75f, "75 %")]
        public void FormatPercent_RoundsToWholePercent(float scale, string expected)
        {
            Assert.AreEqual(expected, UiScaleSettings.FormatPercent(scale));
        }

        // ---------- Math ----------

        [Test]
        public void RowHeightGrowth_IsZeroAt100Percent_AndGrowsWithTheLargestText()
        {
            Assert.AreEqual(0f, UiScaleMath.RowHeightGrowth(24f, 1f), EPS);
            Assert.AreEqual(24f * 1f * UiScaleMath.ROW_GROWTH_PER_FONT_PIXEL, UiScaleMath.RowHeightGrowth(24f, 2f), EPS);
            Assert.AreEqual(0f, UiScaleMath.RowHeightGrowth(0f, 2f), EPS);
        }

        [Test]
        public void CappedWidth_GrowsUpToTheCap_NeverUnderTheBase()
        {
            Assert.AreEqual(400f, UiScaleMath.CappedWidth(400f, 1f, 500f), EPS);
            Assert.AreEqual(440f, UiScaleMath.CappedWidth(400f, 1.1f, 500f), EPS);
            Assert.AreEqual(500f, UiScaleMath.CappedWidth(400f, 2f, 500f), EPS);
            Assert.AreEqual(400f, UiScaleMath.CappedWidth(400f, 2f, 300f), EPS, "a cap under the base keeps the base");
            Assert.AreEqual(400f, UiScaleMath.CappedWidth(400f, 2f, 0f), EPS, "no cap keeps the base");
        }

        [Test]
        public void ColumnGrowth_IsCapped()
        {
            Assert.AreEqual(0f, UiScaleMath.ColumnGrowth(100f, 1f, 40f), EPS);
            Assert.AreEqual(20f, UiScaleMath.ColumnGrowth(100f, 1.2f, 40f), EPS);
            Assert.AreEqual(40f, UiScaleMath.ColumnGrowth(100f, 2f, 40f), EPS);
            Assert.AreEqual(0f, UiScaleMath.ColumnGrowth(0f, 2f, 40f), EPS, "a flexible column has no grow base");
        }

        // ---------- UiTextScaleGroup ----------

        private GameObject NewRect(string name, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            else _created.Add(go);
            return go;
        }

        private TextMeshProUGUI NewText(Transform parent, float size, string name = "Text")
        {
            var text = NewRect(name, parent).AddComponent<TextMeshProUGUI>();
            text.fontSize = size;
            text.text = "Sample";
            ((RectTransform)text.transform).sizeDelta = new Vector2(400f, 200f);
            return text;
        }

        [Test]
        public void Group_ScalesTextFromItsBase_AndRestoresItExactlyAt100Percent()
        {
            GameObject root = NewRect("Root");
            var group = root.AddComponent<UiTextScaleGroup>();
            TextMeshProUGUI text = NewText(root.transform, 20f);

            group.Apply(2f);
            Assert.AreEqual(40f, text.fontSize, EPS);
            Assert.IsTrue(text.enableAutoSizing, "a grown text may shrink back to fit its box");
            Assert.AreEqual(20f, text.fontSizeMin, EPS, "never under its 100 % size");
            Assert.AreEqual(40f, text.fontSizeMax, EPS);

            group.Apply(1.4f);
            Assert.AreEqual(28f, text.fontSize, EPS, "scales from the base, not from the last applied size");

            group.Apply(1f);
            Assert.AreEqual(20f, text.fontSize, EPS);
            Assert.IsFalse(text.enableAutoSizing, "100 % restores the authored settings");
        }

        [Test]
        public void Group_At100Percent_LeavesANeverScaledTextAlone()
        {
            GameObject root = NewRect("Root");
            var group = root.AddComponent<UiTextScaleGroup>();
            TextMeshProUGUI text = NewText(root.transform, 20f);

            group.Apply(1f);
            text.fontSize = 33f; // set by code, never scaled
            group.Apply(1f);
            Assert.AreEqual(33f, text.fontSize, EPS);
            Assert.IsNull(text.GetComponent<UiTextBase>(), "no base is recorded at 100 %");
        }

        [Test]
        public void Group_KeepsAnAuthoredAutoSizeRange()
        {
            GameObject root = NewRect("Root");
            var group = root.AddComponent<UiTextScaleGroup>();
            TextMeshProUGUI text = NewText(root.transform, 30f);
            text.enableAutoSizing = true;
            text.fontSizeMin = 18f;
            text.fontSizeMax = 26f;

            group.Apply(2f);
            Assert.AreEqual(18f, text.fontSizeMin, EPS);
            Assert.AreEqual(52f, text.fontSizeMax, EPS);

            group.Apply(1f);
            Assert.IsTrue(text.enableAutoSizing);
            Assert.AreEqual(18f, text.fontSizeMin, EPS);
            Assert.AreEqual(26f, text.fontSizeMax, EPS);
            Assert.AreEqual(30f, text.fontSize, EPS);
        }

        [Test]
        public void Group_SkipsTextsOfANestedGroup_AndIgnoredTexts()
        {
            GameObject root = NewRect("Root");
            var group = root.AddComponent<UiTextScaleGroup>();
            GameObject nested = NewRect("Nested", root.transform);
            nested.AddComponent<UiTextScaleGroup>();
            TextMeshProUGUI nestedText = NewText(nested.transform, 20f);
            GameObject ignored = NewRect("Ignored", root.transform);
            ignored.AddComponent<UiTextScaleIgnore>();
            TextMeshProUGUI ignoredText = NewText(ignored.transform, 20f);

            group.Apply(2f);
            Assert.AreEqual(20f, nestedText.fontSize, EPS, "the nested group owns its texts");
            Assert.AreEqual(20f, ignoredText.fontSize, EPS);
        }

        [Test]
        public void Group_GrowHeight_MakesTheRowTaller()
        {
            GameObject row = NewRect("Row");
            ((RectTransform)row.transform).sizeDelta = new Vector2(600f, 60f);
            var group = row.AddComponent<UiTextScaleGroup>();
            var so = new SerializedObject(group);
            so.FindProperty("_growHeight").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            NewText(row.transform, 24f);

            group.Apply(2f);
            Assert.AreEqual(60f + UiScaleMath.RowHeightGrowth(24f, 2f), ((RectTransform)row.transform).sizeDelta.y, EPS);
            group.Apply(1f);
            Assert.AreEqual(60f, ((RectTransform)row.transform).sizeDelta.y, EPS);
        }

        [Test]
        public void Group_MaxWidth_WidensACardUpToItsCap()
        {
            GameObject card = NewRect("Card");
            ((RectTransform)card.transform).sizeDelta = new Vector2(400f, 300f);
            var group = card.AddComponent<UiTextScaleGroup>();
            var so = new SerializedObject(group);
            so.FindProperty("_maxWidth").floatValue = 450f;
            so.ApplyModifiedPropertiesWithoutUndo();
            NewText(card.transform, 20f);

            group.Apply(2f);
            Assert.AreEqual(450f, ((RectTransform)card.transform).sizeDelta.x, EPS);
            group.Apply(1f);
            Assert.AreEqual(400f, ((RectTransform)card.transform).sizeDelta.x, EPS);
        }

        [Test]
        public void SetBaseSize_ChangesTheSizeTheGroupScalesFrom()
        {
            GameObject root = NewRect("Root");
            var group = root.AddComponent<UiTextScaleGroup>();
            TextMeshProUGUI text = NewText(root.transform, 20f);
            group.Apply(2f);

            UiTextScaleGroup.SetBaseSize(text, 30f);
            Assert.AreEqual(30f, UiTextScaleGroup.GetBaseSize(text), EPS);
            group.Apply(2f);
            Assert.AreEqual(60f, text.fontSize, EPS);
        }

        // ---------- HudScaleUI ----------

        [Test]
        public void HudScale_ScalesAroundItsScreenCorner()
        {
            GameObject canvas = NewRect("Canvas");
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1920f, 1080f);
            GameObject vitals = NewRect("Vitals", canvas.transform);
            var rt = (RectTransform)vitals.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(340f, 113f);
            rt.anchoredPosition = new Vector2(-600f, -400f);
            var hud = vitals.AddComponent<HudScaleUI>();
            var so = new SerializedObject(hud);
            so.FindProperty("_corner").vector2Value = new Vector2(0f, 0f);
            so.ApplyModifiedPropertiesWithoutUndo();

            Vector2 BottomLeft()
            {
                var corners = new Vector3[4];
                rt.GetWorldCorners(corners);
                return canvas.transform.InverseTransformPoint(corners[0]);
            }

            Vector2 before = BottomLeft();
            hud.Apply(1.5f);
            Assert.AreEqual(1.5f, rt.localScale.x, EPS);
            Assert.AreEqual(before.x, BottomLeft().x, 0.01f, "the bottom-left corner stays put");
            Assert.AreEqual(before.y, BottomLeft().y, 0.01f);
            hud.Apply(1f);
            Assert.AreEqual(1f, rt.localScale.x, EPS);
            Assert.AreEqual(-600f, rt.anchoredPosition.x, EPS);
        }

        // ---------- Prefab setup ----------

        private static IEnumerable<(string path, GameObject prefab)> UiPrefabs()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Game/Prefabs/UI" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                yield return (path, AssetDatabase.LoadAssetAtPath<GameObject>(path));
            }
        }

        [Test]
        public void EveryUiPrefabWithText_HasAGroupOnItsRoot()
        {
            var missing = new List<string>();
            foreach (var (path, prefab) in UiPrefabs())
                if (prefab.GetComponentInChildren<TMP_Text>(true) != null && prefab.GetComponent<UiTextScaleGroup>() == null)
                    missing.Add(path);
            Assert.IsEmpty(missing, "run Tools/UI/Apply UI Scale Setup");
        }

        [Test]
        public void UiText_IsNeverUnder18PixelsAt100Percent()
        {
            var small = new List<string>();
            foreach (var (path, prefab) in UiPrefabs())
                foreach (TMP_Text text in prefab.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (UiScaleSetup.IsSmallTextAllowed(text)) continue;
                    bool tooSmall = text.enableAutoSizing
                        ? text.fontSizeMin < UiSlate.MIN_TEXT_SIZE || text.fontSizeMax < UiSlate.MIN_TEXT_SIZE
                        : text.fontSize < UiSlate.MIN_TEXT_SIZE;
                    if (tooSmall) small.Add($"{path}: {text.name} ({text.fontSize}, auto {text.fontSizeMin})");
                }
            Assert.IsEmpty(small);
        }

        [Test]
        public void UiCanvas_ScalesWithScreenSizeFrom1080p()
        {
            var canvas = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/UI/UICanvas.prefab");
            var scaler = canvas.GetComponent<CanvasScaler>();
            Assert.IsNotNull(scaler);
            Assert.AreEqual(CanvasScaler.ScaleMode.ScaleWithScreenSize, scaler.uiScaleMode);
            Assert.AreEqual(new Vector2(1920f, 1080f), scaler.referenceResolution);
            Assert.AreEqual(CanvasScaler.ScreenMatchMode.Expand, scaler.screenMatchMode);
        }
    }
}
