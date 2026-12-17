using Game.Combat;
using Game.Editor;
using Game.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Tests.EditMode
{
    /// <summary>spec-hud-kick-cooldown-icon: the slot's display rule and the HUD builder's wiring.</summary>
    public class AbilityCooldownTests
    {
        private const string CanvasPrefab = "Assets/_Game/Prefabs/UI/UICanvas.prefab";
        private const string PlayerPrefab = "Assets/_Game/Prefabs/Player/Player.prefab";

        // ── Display rule (I/O matrix) ────────────────────────────────────────────

        [Test]
        public void Ready_IsFullWithNoLabel()
        {
            Assert.AreEqual(1f, AbilityCooldownRules.Refill(0f, 3f));
            Assert.AreEqual(0, AbilityCooldownRules.WholeSeconds(0f));
            Assert.AreEqual(string.Empty, AbilityCooldownRules.Label(0));
            Assert.IsFalse(AbilityCooldownRules.IsCooling(true, 0f, 3f));
        }

        [Test]
        public void JustUsed_IsEmptyAndShowsFullDuration()
        {
            Assert.AreEqual(0f, AbilityCooldownRules.Refill(3f, 3f));
            Assert.AreEqual("3", AbilityCooldownRules.Label(AbilityCooldownRules.WholeSeconds(3f)));
        }

        [Test]
        public void Cooling_RefillsAndRoundsSecondsUp()
        {
            Assert.AreEqual(0.6f, AbilityCooldownRules.Refill(1.2f, 3f), 1e-5f);
            Assert.AreEqual("2", AbilityCooldownRules.Label(AbilityCooldownRules.WholeSeconds(1.2f)));
            Assert.IsTrue(AbilityCooldownRules.IsCooling(true, 1.2f, 3f));
        }

        [Test]
        public void AlmostReady_StillShowsOne()
        {
            Assert.AreEqual("1", AbilityCooldownRules.Label(AbilityCooldownRules.WholeSeconds(0.01f)));
            Assert.Greater(AbilityCooldownRules.Refill(0.01f, 3f), 0.99f);
        }

        [Test]
        public void BadDuration_ReadsReadyButKeepsTheSeconds()
        {
            Assert.AreEqual(1f, AbilityCooldownRules.Refill(2f, 0f));
            Assert.AreEqual(1f, AbilityCooldownRules.Refill(2f, -1f));
            Assert.AreEqual("2", AbilityCooldownRules.Label(AbilityCooldownRules.WholeSeconds(2f)));
            Assert.IsFalse(AbilityCooldownRules.IsCooling(true, 2f, 0f), "shown ready: bone, not the cooling tint");
        }

        [Test]
        public void NaNOrInfinite_NeverBreaksTheSlot()
        {
            Assert.AreEqual(1f, AbilityCooldownRules.Refill(float.NaN, 3f));
            Assert.AreEqual(1f, AbilityCooldownRules.Refill(1f, float.NaN));
            Assert.AreEqual(0f, AbilityCooldownRules.Refill(float.PositiveInfinity, 3f));
            Assert.AreEqual(0, AbilityCooldownRules.WholeSeconds(float.NaN));
            Assert.AreEqual((int)AbilityCooldownRules.MAX_SECONDS, AbilityCooldownRules.WholeSeconds(float.PositiveInfinity));
        }

        [Test]
        public void RemainingOverDuration_ClampsToEmpty()
        {
            Assert.AreEqual(0f, AbilityCooldownRules.Refill(5f, 3f));
        }

        [Test]
        public void Unlearned_IsNeverCooling()
        {
            Assert.IsFalse(AbilityCooldownRules.IsCooling(false, 2f, 3f));
        }

        // ── Builder wiring (Tools/UI/Build Slate HUD) ───────────────────────────

        private static Transform KickSlot(GameObject root)
        {
            foreach (var slot in root.GetComponentsInChildren<AbilityCooldownSlotUI>(true))
                if (slot.name == HudSlateLayoutBuilder.KickSlotName) return slot.transform;
            return null;
        }

        [Test]
        public void UiCanvas_KickSlotSitsInVitalsWithItsOwnSwitch()
        {
            var canvas = AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPrefab);
            var slot = KickSlot(canvas);
            Assert.IsNotNull(slot, "Vitals/KickCooldown with AbilityCooldownSlotUI");
            Assert.AreEqual("Vitals", slot.parent.name, "child of Vitals: scales, docks and hides with it");
            Assert.IsNotNull(slot.parent.GetComponent<HudScaleUI>());
            Assert.IsNotNull(slot.parent.GetComponent<HudDockUI>());

            var toggle = slot.GetComponent<HudElementToggle>();
            Assert.IsNotNull(toggle);
            Assert.AreEqual(HudElement.Vitals, toggle.Element);
            Assert.IsNotNull(slot.GetComponent<Canvas>(), "own nested canvas for the switch");
            Assert.AreSame(slot.GetComponent<Canvas>(), new SerializedObject(toggle).FindProperty("_canvas").objectReferenceValue);
            var baseGlyph = slot.Find("Glyph")?.GetComponent<Image>();
            Assert.IsNotNull(baseGlyph, "dim base glyph under the fill");
            Assert.IsNotNull(baseGlyph.sprite);
            Assert.Less(baseGlyph.transform.GetSiblingIndex(), slot.Find("Fill").GetSiblingIndex(), "base draws under the fill");
            Assert.IsNull(slot.GetComponent<GraphicRaycaster>(), "takes no clicks");

            var so = new SerializedObject(slot.GetComponent<AbilityCooldownSlotUI>());
            Assert.AreSame(slot.GetComponent<CanvasGroup>(), so.FindProperty("_group").objectReferenceValue);
            var fill = so.FindProperty("_fillGlyph").objectReferenceValue as Image;
            Assert.IsNotNull(fill);
            Assert.AreEqual(Image.Type.Filled, fill.type);
            Assert.AreEqual(Image.FillMethod.Radial360, fill.fillMethod);
            Assert.IsNotNull(fill.sprite, "glyph sprite");
            var label = so.FindProperty("_label").objectReferenceValue as TMP_Text;
            Assert.IsNotNull(label);
            Assert.GreaterOrEqual(label.fontSize, UiSlate.MIN_TEXT_SIZE);
        }

        [Test]
        public void UiCanvas_KickSlotIsRightOfTheBars()
        {
            var slot = (RectTransform)KickSlot(AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPrefab));
            Assert.IsNotNull(slot);
            var vitals = (RectTransform)slot.parent;
            Assert.GreaterOrEqual(slot.anchoredPosition.x, vitals.sizeDelta.x, "starts right of the 340 px bars");
            Assert.AreEqual(new Vector2(HudSlateLayoutBuilder.AbilityWell, HudSlateLayoutBuilder.AbilityWell), slot.sizeDelta);
        }

        [Test]
        public void PlayerPrefab_KickSlotReadsTheKickSource()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab);
            var combat = player.GetComponentInChildren<PlayerCombat>(true);
            Assert.IsNotNull(combat);
            var source = combat.GetComponent<KickCooldownSource>();
            Assert.IsNotNull(source, "KickCooldownSource beside PlayerCombat");
            var sourceSo = new SerializedObject(source);
            Assert.AreSame(combat, sourceSo.FindProperty("_combat").objectReferenceValue);
            Assert.AreSame(new SerializedObject(combat).FindProperty("_config").objectReferenceValue,
                sourceSo.FindProperty("_config").objectReferenceValue, "the same CombatConfigSO as PlayerCombat");
            Assert.AreSame(player.GetComponentInChildren<Game.Progression.PlayerSkills>(true),
                sourceSo.FindProperty("_skills").objectReferenceValue);

            var slot = KickSlot(player);
            Assert.IsNotNull(slot, "the nested UICanvas carries the slot");
            Assert.AreSame(source, slot.GetComponent<AbilityCooldownSlotUI>().Source);
        }
    }
}
