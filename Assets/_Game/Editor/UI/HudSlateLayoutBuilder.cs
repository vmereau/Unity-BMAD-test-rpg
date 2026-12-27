using System;
using Game.Combat;
using Game.Player;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using B = Game.Editor.InventorySlateLayoutBuilder;

namespace Game.Editor
{
    /// <summary>
    /// Builds the in-play HUD and its feedback in the "Slate &amp; Bone" look (spec-hud-slate-and-bone; UX decision log
    /// picks 7A split corners, 9C bark subtitles, 10B grouped toast cards): vitals bottom left, quick bar bottom right,
    /// toast cards on the right edge, bark subtitles bottom centre, the prompt card, quest banner, clock, pickpocket meter,
    /// witness eye, the inventory's vitals dock and the NPC focus name (<c>EntityUI</c>). Idempotent.
    /// MCP: <c>return Game.Editor.HudSlateLayoutBuilder.Build();</c>
    /// </summary>
    public static class HudSlateLayoutBuilder
    {
        private const string UiDir = "Assets/_Game/Prefabs/UI/";
        private const string CanvasPrefab = UiDir + "UICanvas.prefab";
        private const string HealthBarPrefab = UiDir + "HealthBar.prefab";
        private const string StaminaBarPrefab = UiDir + "StaminaBar.prefab";
        private const string XpBarPrefab = UiDir + "ExperienceBar.prefab";
        private const string StatusIconPrefab = UiDir + "StatusEffectIcon.prefab";
        private const string ActionBarPrefab = UiDir + "ActionBar/ActionBar.prefab";
        private const string ActionSlotPrefab = UiDir + "ActionBar/ActionBarSlot.prefab";
        private const string PromptPrefab = UiDir + "InteractionPrompt.prefab";
        private const string CardPrefab = UiDir + "QuestProgressToast.prefab";
        private const string SubtitlePrefab = UiDir + "SpeechBubble.prefab";
        private const string BannerPrefab = UiDir + "QuestBanner.prefab";
        private const string InventoryPrefab = UiDir + "Inventory/InventoryUI.prefab";
        private const string PlayerPrefab = "Assets/_Game/Prefabs/Player/Player.prefab";
        private const string EntityPrefab = "Assets/_Game/Prefabs/Entities/Entity_base.prefab";
        public const string ShadowMaterial = "Assets/_Game/Art/UI/Fonts/BarlowCondensed-SemiBold SDF Shadow.mat";
        public const string KickGlyph = "Assets/_Game/Art/UI/Sprites/UI_AbilityKick.png";
        public const string KickSlotName = "KickCooldown";

        // Layout at 1920×1080 (mockup build_directions.py B_CSS HUD, build_b_compare2.py).
        private const float Margin = 60f;
        // Vitals group: top at y 912, 340 wide; local tops of its rows.
        private const float VitalsW = 340f, VitalsTop = 912f, VitalsH = 113f;
        private const float StatusTop = 0f, StatusH = 64f, HpTop = 72f, StaTop = 90f, BarH = 14f, XpTop = 108f, XpH = 5f;
        private const float IconCell = 64f, IconWell = 40f;
        // Ability cooldown slots (spec-hud-kick-cooldown-icon): 40 px wells right of the bars, from the HP row's top.
        public const float AbilityWell = 40f, AbilityGap = 8f, AbilityStep = AbilityWell + 6f, AbilityGlyphInset = 5f;
        // Quick bar: 6 wells of 60, gap 6, right edge at 1860, top at 976.
        public const float SlotSize = 60f, SlotGap = 6f, QuickBarTop = 976f;
        private const float QuickBarW = 6f * SlotSize + 5f * SlotGap; // 390
        // Toast cards: right edge 1860, from y 300, 380 wide.
        private const float ToastTop = 300f, ToastW = 380f, ToastH = 640f;
        // Subtitles: bottom edge at y 950, up to 1000 wide.
        private const float SubtitleBottom = 950f, SubtitleW = 1000f, SubtitleStackH = 420f;
        // Vitals docked in the Inventory tab: under the paper doll (1396,150 496×800), bottom at y 1060.
        private const float DockedVitalsX = 1396f + (496f - VitalsW) * 0.5f, DockedVitalsBottom = 1060f;

        // Compass: square of the clock's height, left of it.
        private const float CompassSize = 100f, CompassGap = 8f, CompassRadius = 33f;

        private static TMP_FontAsset _heading, _body;
        private static Sprite _well, _frame;

        [MenuItem("Tools/UI/Build Slate HUD")]
        public static string Build()
        {
            _heading = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(B.HeadingFont);
            _body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(B.BodyFont);
            _well = AssetDatabase.LoadAssetAtPath<Sprite>(B.WellSprite);
            _frame = AssetDatabase.LoadAssetAtPath<Sprite>(B.FrameSprite);
            if (_heading == null || _body == null || _well == null || _frame == null)
                return "ERROR: heading / body font or UI_SlateWell / UI_OutlineFrame sprite missing (run Tools/UI/Build Slate Inventory first)";
            var kickGlyph = EnsureGlyphSprite(KickGlyph);
            if (kickGlyph == null) return "ERROR: " + KickGlyph + " not found (run Tools/UI/make_ability_glyphs.py)";
            foreach (var path in new[] { CanvasPrefab, HealthBarPrefab, StaminaBarPrefab, XpBarPrefab, StatusIconPrefab, ActionBarPrefab,
                                         ActionSlotPrefab, PromptPrefab, CardPrefab, SubtitlePrefab, BannerPrefab, InventoryPrefab,
                                         PlayerPrefab, EntityPrefab })
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return "ERROR: " + path + " not found";

            var shadow = EnsureShadowMaterial();

            // Assets first: the UICanvas instances below then already carry their children.
            B.EditPrefab(HealthBarPrefab, null, root => SkinBar(root, UiSlate.HealthFill, UiSlate.HealthPending, BarH));
            B.EditPrefab(StaminaBarPrefab, null, root => SkinBar(root, UiSlate.StaminaFill, null, BarH));
            B.EditPrefab(XpBarPrefab, null, root => SkinBar(root, UiSlate.Bone, null, XpH));
            B.EditPrefab(StatusIconPrefab, null, SkinStatusIcon);
            B.EditPrefab(ActionSlotPrefab, null, root => SkinSlots(root));
            B.EditPrefab(ActionBarPrefab, null, SkinActionBar);
            B.EditPrefab(PromptPrefab, null, SkinPrompt);
            B.EditPrefab(CardPrefab, null, SkinCard);
            B.EditPrefab(SubtitlePrefab, null, SkinSubtitle);
            B.EditPrefab(BannerPrefab, null, SkinBanner);

            B.EditPrefab(InventoryPrefab, null, root => BuildVitalsDockPoint(root));

            string error = null;
            B.EditPrefab(CanvasPrefab, null, root => error = BuildCanvas(root, kickGlyph));
            if (error != null) return "ERROR: " + error;

            B.EditPrefab(PlayerPrefab, null, root =>
            {
                var bark = root.GetComponentInChildren<SpeechBubbleUI>(true);
                var state = root.GetComponent<PlayerStateManager>();
                if (bark == null || state == null) { error = "Player.prefab: SpeechBubbleUI or PlayerStateManager not found"; return; }
                var so = new SerializedObject(bark);
                B.Ref(so, "_playerState", state);
                so.ApplyModifiedPropertiesWithoutUndo();
                error = WireKickSource(root);
            });
            if (error != null) return "ERROR: " + error;

            B.EditPrefab(EntityPrefab, null, root => error = SkinEntityUI(root, shadow));
            if (error != null) return "ERROR: " + error;

            AssetDatabase.SaveAssets();
            return "Slate HUD built: vitals, quick bar, prompt, toast cards, bark subtitles, banner, clock, compass, pickpocket meter, " +
                   "witness eye, kick cooldown slot, inventory vitals dock, EntityUI.";
        }

        // ── Shared bits ─────────────────────────────────────────────────────────

        /// <summary>Barlow Condensed with a soft dark underlay, for names drawn straight over the world.</summary>
        private static Material EnsureShadowMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(ShadowMaterial);
            if (mat == null)
            {
                mat = new Material(_heading.material) { name = "BarlowCondensed-SemiBold SDF Shadow" };
                AssetDatabase.CreateAsset(mat, ShadowMaterial);
            }
            mat.shader = _heading.material.shader;
            mat.SetTexture("_MainTex", _heading.material.GetTexture("_MainTex"));
            mat.EnableKeyword("UNDERLAY_ON");
            mat.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.85f));
            mat.SetFloat("_UnderlayOffsetX", 0f);
            mat.SetFloat("_UnderlayOffsetY", -0.4f);
            mat.SetFloat("_UnderlayDilate", 0.4f);
            mat.SetFloat("_UnderlaySoftness", 0.5f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static TMP_Text Heading(RectTransform rt, float size, Color color, TextAlignmentOptions align)
        {
            var text = B.Get<TextMeshProUGUI>(rt);
            text.font = _heading;
            text.fontSharedMaterial = _heading.material;
            text.fontSize = size;
            text.fontStyle = FontStyles.UpperCase;
            text.characterSpacing = 6f;
            text.color = color;
            text.alignment = align;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }

        private static TMP_Text Body(RectTransform rt, float size, Color color, TextAlignmentOptions align, bool wrap,
                                     FontStyles style = FontStyles.Normal)
        {
            var text = B.Get<TextMeshProUGUI>(rt);
            text.font = _body;
            text.fontSharedMaterial = _body.material;
            text.fontSize = size;
            text.fontStyle = style;
            text.characterSpacing = 0f;
            text.color = color;
            text.alignment = align;
            text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }

        private static Image Well(RectTransform rt, Color edge, float multiplier)
        {
            var image = B.Get<Image>(rt);
            image.sprite = _well;
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.pixelsPerUnitMultiplier = multiplier; // 1 = 2 px edge, 1.33 = 1.5 px
            image.color = edge;
            return image;
        }

        private static void Remove<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            if (c != null) UnityEngine.Object.DestroyImmediate(c, true);
        }

        /// <summary>Anchored to the parent's top centre; y down from the top.</summary>
        private static void TopCentre(RectTransform rt, float y, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -y);
            rt.sizeDelta = size;
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
        }

        /// <summary>Stretched inside its parent with an inset, pivot on the left (the stamina / XP fills scale in x).</summary>
        private static void Inset(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            rt.localRotation = Quaternion.identity;
        }

        // ── Vitals ──────────────────────────────────────────────────────────────

        /// <summary>Well track, 2 px bone edge (1 px on the thin XP bar), fill and optional pending fill inset.</summary>
        private static void SkinBar(GameObject root, Color fill, Color? pending, float height)
        {
            bool thin = height < 8f;
            float inset = thin ? 1f : 2f;
            var rt = (RectTransform)root.transform;
            rt.sizeDelta = new Vector2(VitalsW, height);
            var track = B.Get<Image>(rt);
            track.sprite = null;
            track.type = Image.Type.Simple;
            track.color = UiSlate.WithAlpha(UiSlate.Well, 0.8f);
            track.raycastTarget = false;

            var pendingT = root.transform.Find("PendingFill") as RectTransform;
            if (pendingT != null && pending.HasValue)
            {
                Inset(pendingT, inset);
                pendingT.GetComponent<Image>().color = pending.Value;
            }
            var fillT = root.transform.Find("Fill") as RectTransform;
            if (fillT != null)
            {
                Inset(fillT, inset);
                fillT.GetComponent<Image>().color = fill;
            }
            B.Frame(rt, "Edge", _frame, 0f, thin ? 3f : 1.5f, UiSlate.Bone);
            B.Child(rt, "Edge").SetAsLastSibling();
        }

        /// <summary>A 64 px cell: 40 px slate well with the icon, the remaining time (18 px) under it, the stack top-right.</summary>
        private static void SkinStatusIcon(GameObject root)
        {
            var rt = (RectTransform)root.transform;
            rt.sizeDelta = new Vector2(IconCell, StatusH);
            var bg = root.GetComponent<Image>();
            if (bg != null) { bg.sprite = null; bg.color = Color.clear; bg.raycastTarget = false; }
            var le = B.Get<LayoutElement>(rt);
            le.preferredWidth = le.minWidth = IconCell;
            le.preferredHeight = le.minHeight = StatusH;

            var well = B.Child(rt, "Well");
            TopCentre(well, 0f, new Vector2(IconWell, IconWell));
            Well(well, UiSlate.Bone, 1.33f).raycastTarget = false;
            well.SetAsFirstSibling();

            var icon = rt.Find("Icon") as RectTransform;
            if (icon != null) TopCentre(icon, 4f, new Vector2(IconWell - 8f, IconWell - 8f));

            var time = rt.Find("Time") as RectTransform;
            if (time != null)
            {
                TopCentre(time, IconWell + 2f, new Vector2(IconCell, 22f));
                Body(time, UiSlate.MIN_TEXT_SIZE, UiSlate.TextSecond, TextAlignmentOptions.Center, false);
            }
            var stack = rt.Find("Stack") as RectTransform;
            if (stack != null)
            {
                stack.anchorMin = stack.anchorMax = stack.pivot = new Vector2(1f, 1f);
                stack.anchoredPosition = new Vector2(2f, 4f);
                stack.sizeDelta = new Vector2(34f, 22f);
                var t = Body(stack, UiSlate.MIN_TEXT_SIZE, UiSlate.Bone, TextAlignmentOptions.Right, false, FontStyles.Bold);
                t.outlineWidth = 0f;
            }
        }

        // ── Quick bar ───────────────────────────────────────────────────────────

        private static void SkinActionBar(GameObject root)
        {
            var hlg = root.GetComponent<HorizontalLayoutGroup>();
            if (hlg != null)
            {
                hlg.spacing = SlotGap;
                hlg.padding = new RectOffset(0, 0, 0, 0);
                hlg.childControlWidth = hlg.childControlHeight = false;
                hlg.childForceExpandWidth = hlg.childForceExpandHeight = false;
            }
            SkinSlots(root);
        }

        /// <summary>60 px slate wells (grey edge at rest, bone on hover, torch when equipped), key digit on a bone tab.</summary>
        private static void SkinSlots(GameObject root)
        {
            foreach (var slot in root.GetComponentsInChildren<ActionBarSlotUI>(true))
            {
                var rt = (RectTransform)slot.transform;
                rt.sizeDelta = new Vector2(SlotSize, SlotSize);
                var so = new SerializedObject(slot);
                var bg = so.FindProperty("_backgroundImage").objectReferenceValue as Image;
                if (bg != null) Well((RectTransform)bg.transform, UiSlate.TextSecond, 1f);
                so.FindProperty("_normalColor").colorValue = UiSlate.TextSecond;
                so.FindProperty("_hoverColor").colorValue = UiSlate.Bone;
                so.FindProperty("_equippedColor").colorValue = UiSlate.Torch;

                var icon = so.FindProperty("_iconImage").objectReferenceValue as Image;
                if (icon != null)
                {
                    var irt = (RectTransform)icon.transform;
                    irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 0.5f);
                    irt.anchoredPosition = Vector2.zero;
                    irt.sizeDelta = new Vector2(48f, 48f);
                }

                var key = so.FindProperty("_keyLabelText").objectReferenceValue as TMP_Text;
                if (key != null)
                {
                    var tab = B.Child(rt, "KeyTab");
                    B.TopLeft(tab, Vector2.zero, new Vector2(18f, 18f));
                    B.Flat(tab, UiSlate.Bone);
                    tab.SetSiblingIndex(key.transform.GetSiblingIndex());
                    var krt = (RectTransform)key.transform;
                    B.TopLeft(krt, Vector2.zero, new Vector2(18f, 18f));
                    var kt = Heading(krt, 16f, UiSlate.Slate, TextAlignmentOptions.Center);
                    kt.characterSpacing = 0f;
                    krt.SetAsLastSibling();
                }

                var count = so.FindProperty("_stackCountText").objectReferenceValue as TMP_Text;
                if (count != null)
                {
                    var crt = (RectTransform)count.transform;
                    crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(1f, 0f);
                    crt.anchoredPosition = new Vector2(-4f, 1f);
                    crt.sizeDelta = new Vector2(44f, 24f);
                    Body(crt, UiSlate.MIN_TEXT_SIZE, UiSlate.Bone, TextAlignmentOptions.BottomRight, false, FontStyles.Bold);
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // ── Prompt card ─────────────────────────────────────────────────────────

        private static void SkinPrompt(GameObject root)
        {
            var card = root.transform.Find("Card") as RectTransform;
            if (card == null) return;
            B.Flat(card, UiSlate.WithAlpha(UiSlate.Slate, 0.9f));
            var vlg = card.GetComponent<VerticalLayoutGroup>();
            if (vlg != null) { vlg.padding = new RectOffset(12, 18, 10, 10); vlg.spacing = 8f; }

            foreach (var rowName in new[] { "PrimaryRow", "ExecuteRow" })
            {
                var row = card.Find(rowName) as RectTransform;
                if (row == null) continue;
                var hlg = row.GetComponent<HorizontalLayoutGroup>();
                if (hlg != null) hlg.spacing = 12f;
                var badge = row.Find("KeyBadge") as RectTransform;
                if (badge != null)
                {
                    Well(badge, UiSlate.Bone, 1f).raycastTarget = false;
                    var le = B.Get<LayoutElement>(badge);
                    le.minWidth = le.preferredWidth = 32f;
                    le.minHeight = le.preferredHeight = 32f;
                    var key = badge.Find("KeyText") as RectTransform;
                    if (key != null) { var t = Heading(key, 20f, UiSlate.Bone, TextAlignmentOptions.Center); t.characterSpacing = 0f; }
                }
                var texts = row.Find("Texts");
                if (texts == null) continue;
                if (texts.Find("VerbText") is RectTransform verb) Body(verb, 20f, UiSlate.Bone, TextAlignmentOptions.Left, false);
                if (texts.Find("NameText") is RectTransform nm) Body(nm, UiSlate.MIN_TEXT_SIZE, UiSlate.TextSecond, TextAlignmentOptions.Left, false);
                if (texts.Find("ReasonText") is RectTransform reason)
                    Body(reason, UiSlate.MIN_TEXT_SIZE, UiSlate.TextSecond, TextAlignmentOptions.Left, false, FontStyles.Italic);
            }

            var ui = root.GetComponent<InteractionPromptUI>();
            if (ui != null)
            {
                var so = new SerializedObject(ui);
                so.FindProperty("_illegalColor").colorValue = UiSlate.Danger;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // ── Toast card (10B) ────────────────────────────────────────────────────

        /// <summary>
        /// The one toast card: slate 90 % with a 3 px bone bar on the right, heading (Barlow 18 caps), body lines (18),
        /// XP line (18 torch). The old inner <c>Panel</c> is flattened into the root so the stack can size each card.
        /// </summary>
        private static void SkinCard(GameObject root)
        {
            var rt = (RectTransform)root.transform;
            var panel = rt.Find("Panel");
            if (panel != null)
            {
                for (int i = panel.childCount - 1; i >= 0; i--) panel.GetChild(i).SetParent(rt, false);
                UnityEngine.Object.DestroyImmediate(panel.gameObject, true);
            }
            Remove<ContentSizeFitter>(root);
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.sizeDelta = new Vector2(0f, 60f);
            B.Get<CanvasGroup>(rt);
            B.Flat(rt, UiSlate.WithAlpha(UiSlate.Slate, 0.9f));
            var vlg = B.Get<VerticalLayoutGroup>(rt);
            vlg.padding = new RectOffset(14, 17, 8, 10);
            vlg.spacing = 2f;
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var bar = B.Child(rt, "Bar");
            B.Get<LayoutElement>(bar).ignoreLayout = true;
            bar.anchorMin = new Vector2(1f, 0f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.pivot = new Vector2(1f, 0.5f);
            bar.anchoredPosition = Vector2.zero;
            bar.sizeDelta = new Vector2(3f, 0f);
            B.Flat(bar, UiSlate.Bone);

            var ui = root.GetComponent<QuestProgressToastUI>();
            var so = new SerializedObject(ui);
            if (so.FindProperty("_quest").objectReferenceValue is TMP_Text heading)
            {
                Heading((RectTransform)heading.transform, UiSlate.MIN_TEXT_SIZE, UiSlate.TextSecond, TextAlignmentOptions.Left);
                heading.overflowMode = TextOverflowModes.Truncate;
                heading.transform.SetSiblingIndex(0);
            }
            if (so.FindProperty("_reason").objectReferenceValue is TMP_Text body)
            {
                Body((RectTransform)body.transform, UiSlate.MIN_TEXT_SIZE, UiSlate.Bone, TextAlignmentOptions.Left, true);
                body.transform.SetSiblingIndex(1);
            }
            if (so.FindProperty("_xp").objectReferenceValue is TMP_Text xp)
            {
                Body((RectTransform)xp.transform, UiSlate.MIN_TEXT_SIZE, UiSlate.Torch, TextAlignmentOptions.Left, false);
                xp.transform.SetSiblingIndex(2);
            }
        }

        // ── Bark subtitle (9C) ──────────────────────────────────────────────────

        private static void SkinSubtitle(GameObject root)
        {
            var rt = (RectTransform)root.transform;
            Remove<ContentSizeFitter>(root);
            Remove<HorizontalLayoutGroup>(root);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
            B.Flat(rt, UiSlate.WithAlpha(UiSlate.Well, 0.85f));
            var vlg = B.Get<VerticalLayoutGroup>(rt);
            vlg.padding = new RectOffset(18, 18, 6, 8);
            vlg.spacing = 0f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = vlg.childControlHeight = true;
            vlg.childForceExpandWidth = vlg.childForceExpandHeight = false;

            var name = B.Child(rt, "Name");
            name.SetAsFirstSibling();
            Heading(name, SubtitleSettings.NAME_AT_LARGE, UiSlate.Torch, TextAlignmentOptions.Center);
            var text = rt.Find("Text") as RectTransform;
            // Default subtitle size Large (UX 37B): line 32, name 26; SubtitleSettings resizes them at runtime.
            if (text != null) Body(text, SubtitleSettings.LineSize(SubtitleSettings.DEFAULT_SIZE), UiSlate.Bone, TextAlignmentOptions.Center, true);

            var entry = root.GetComponent<SpeechBubbleEntryUI>();
            var so = new SerializedObject(entry);
            B.Ref(so, "_nameText", name.GetComponent<TMP_Text>());
            B.Ref(so, "_backing", rt.GetComponent<Image>());
            so.FindProperty("_maxTextWidth").floatValue = SubtitleW - 36f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ── Quest banner ────────────────────────────────────────────────────────

        /// <summary>Label (Barlow 22, kind colour) with a 4 px bar under it, title (Barlow 46 bone). No lozenge divider.</summary>
        private static void SkinBanner(GameObject root)
        {
            var rt = (RectTransform)root.transform;
            if (rt.Find("Label") is RectTransform label)
            {
                TopCentre(label, 22f, new Vector2(900f, 32f));
                var t = Heading(label, 22f, UiSlate.Bone, TextAlignmentOptions.Center);
                t.characterSpacing = 12f;
            }
            if (rt.Find("Divider") is RectTransform divider)
            {
                TopCentre(divider, 60f, new Vector2(240f, 4f));
                divider.pivot = new Vector2(0.5f, 1f);
                var image = divider.GetComponent<Image>();
                image.sprite = null;
                image.preserveAspect = false;
                image.color = UiSlate.Bone;
            }
            if (rt.Find("Title") is RectTransform title)
            {
                TopCentre(title, 72f, new Vector2(1000f, 64f));
                var t = Heading(title, 46f, UiSlate.Bone, TextAlignmentOptions.Center);
                t.characterSpacing = 4f;
                t.overflowMode = TextOverflowModes.Ellipsis;
            }
            var ui = root.GetComponent<QuestBannerUI>();
            var so = new SerializedObject(ui);
            so.FindProperty("_startedColor").colorValue = UiSlate.Bone;
            so.FindProperty("_completedColor").colorValue = UiSlate.Torch;
            so.FindProperty("_failedColor").colorValue = UiSlate.Danger;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ── Inventory dock marker ───────────────────────────────────────────────

        private static RectTransform BuildVitalsDockPoint(GameObject root)
        {
            var point = B.Child(root.transform, "VitalsDock");
            point.anchorMin = point.anchorMax = point.pivot = Vector2.zero; // root is full screen; pivot = the group's bottom-left
            point.sizeDelta = Vector2.zero;
            point.anchoredPosition = new Vector2(DockedVitalsX, 1080f - DockedVitalsBottom);
            var inv = root.GetComponent<InventoryUI>();
            var so = new SerializedObject(inv);
            B.Ref(so, "_vitalsDockPoint", point);
            so.ApplyModifiedPropertiesWithoutUndo();
            return point;
        }

        // ── UICanvas ────────────────────────────────────────────────────────────

        private static string BuildCanvas(GameObject root, Sprite kickGlyph)
        {
            var game = root.transform.Find("Game") as RectTransform;
            if (game == null) return "UICanvas/Game not found";
            var health = game.GetComponentInChildren<HealthBarUI>(true);
            var stamina = game.GetComponentInChildren<StaminaBarUI>(true);
            var xp = game.GetComponentInChildren<ExperienceBarUI>(true);
            var status = game.GetComponentInChildren<StatusEffectBarUI>(true);
            var bar = game.GetComponentInChildren<ActionBarUI>(true);
            var toasts = game.GetComponentInChildren<NotificationToastUI>(true);
            var barks = game.GetComponentInChildren<SpeechBubbleUI>(true);
            var clock = game.GetComponentInChildren<HudClockUI>(true);
            var meter = game.GetComponentInChildren<PickpocketMeterUI>(true);
            var eye = game.GetComponentInChildren<WitnessEyeUI>(true);
            var prompt = game.GetComponentInChildren<InteractionPromptUI>(true);
            var banner = game.GetComponentInChildren<QuestBannerUI>(true);
            var inv = root.GetComponentInChildren<InventoryUI>(true);
            if (health == null || stamina == null || xp == null || status == null || bar == null || toasts == null || barks == null ||
                clock == null || meter == null || eye == null || prompt == null || banner == null || inv == null)
                return "UICanvas: a HUD component (bars, status, action bar, toasts, barks, clock, meter, eye, prompt, banner) or InventoryUI not found";

            // Vitals (7A, bottom left): status icons over HP, stamina and XP; one group so the inventory can dock it.
            var vitals = B.Child(game, "Vitals");
            vitals.anchorMin = vitals.anchorMax = vitals.pivot = Vector2.zero;
            vitals.anchoredPosition = new Vector2(Margin, 1080f - VitalsTop - VitalsH);
            vitals.sizeDelta = new Vector2(VitalsW, VitalsH);
            if (health.transform.parent == game) vitals.SetSiblingIndex(health.transform.GetSiblingIndex()); // first build only
            B.Get<CanvasGroup>(vitals);
            var vitalsDock = B.Get<HudDockUI>(vitals);
            SetHudCorner(vitals, new Vector2(0f, 0f));
            Place(status.transform, vitals, StatusTop, StatusH);
            Place(health.transform, vitals, HpTop, BarH);
            Place(stamina.transform, vitals, StaTop, BarH);
            Place(xp.transform, vitals, XpTop, XpH);
            SkinBar(health.gameObject, UiSlate.HealthFill, UiSlate.HealthPending, BarH);
            SkinBar(stamina.gameObject, UiSlate.StaminaFill, null, BarH);
            SkinBar(xp.gameObject, UiSlate.Bone, null, XpH);
            BuildAbilitySlot(vitals, KickSlotName, kickGlyph, 0);
            var statusLayout = status.GetComponent<HorizontalLayoutGroup>();
            if (statusLayout != null)
            {
                statusLayout.childAlignment = TextAnchor.LowerLeft;
                statusLayout.spacing = 4f;
                statusLayout.childControlWidth = statusLayout.childControlHeight = false;
                statusLayout.childForceExpandWidth = statusLayout.childForceExpandHeight = false;
            }

            // Quick bar (7A, bottom right). The pivot stays bottom-centre: the inventory docks it by that point.
            var barRt = (RectTransform)bar.transform;
            barRt.anchorMin = barRt.anchorMax = new Vector2(1f, 0f);
            barRt.pivot = new Vector2(0.5f, 0f);
            barRt.anchoredPosition = new Vector2(-Margin - QuickBarW * 0.5f, 1080f - QuickBarTop - SlotSize);
            SkinActionBar(bar.gameObject);
            SetHudCorner(barRt, new Vector2(1f, 0f)); // HUD scale keeps the bar's right edge at 1860

            // Toast cards (10B), right edge.
            var toastRt = (RectTransform)toasts.transform;
            toastRt.anchorMin = toastRt.anchorMax = toastRt.pivot = new Vector2(1f, 1f);
            toastRt.anchoredPosition = new Vector2(-Margin, -ToastTop);
            toastRt.sizeDelta = new Vector2(ToastW, ToastH);
            SetHudCorner(toastRt, new Vector2(1f, 1f), keepWidth: true); // the cards grow, the lane beside the dialogue band stays 380
            var toastLayout = toasts.GetComponent<VerticalLayoutGroup>();
            toastLayout.childAlignment = TextAnchor.UpperRight;
            toastLayout.spacing = 6f;
            toastLayout.padding = new RectOffset(0, 0, 0, 0);
            toastLayout.childControlWidth = toastLayout.childControlHeight = true;
            toastLayout.childForceExpandWidth = true;
            toastLayout.childForceExpandHeight = false;
            var toastSo = new SerializedObject(toasts);
            B.Ref(toastSo, "_cardPrefab", AssetDatabase.LoadAssetAtPath<QuestProgressToastUI>(CardPrefab));
            toastSo.FindProperty("_maxVisible").intValue = ToastRules.MAX_CARDS;
            toastSo.FindProperty("_holdSeconds").floatValue = 3f;
            toastSo.ApplyModifiedPropertiesWithoutUndo();

            // Bark subtitles (9C), bottom centre; shown over the inventory and world screens like the toasts.
            var layer = (RectTransform)barks.transform;
            var layerCanvas = layer.GetComponent<Canvas>();
            if (layerCanvas != null) { layerCanvas.overrideSorting = true; layerCanvas.sortingOrder = 40; }
            var layerGroup = B.Get<CanvasGroup>(layer);
            layerGroup.ignoreParentGroups = true;
            layerGroup.blocksRaycasts = false;
            layerGroup.interactable = false;
            var stack = B.Child(layer, "Stack");
            stack.anchorMin = stack.anchorMax = stack.pivot = new Vector2(0.5f, 0f);
            stack.anchoredPosition = new Vector2(0f, 1080f - SubtitleBottom);
            stack.sizeDelta = new Vector2(SubtitleW, SubtitleStackH);
            var stackLayout = B.Get<VerticalLayoutGroup>(stack);
            stackLayout.childAlignment = TextAnchor.LowerCenter;
            stackLayout.spacing = 6f;
            stackLayout.childControlWidth = stackLayout.childControlHeight = true;
            stackLayout.childForceExpandWidth = stackLayout.childForceExpandHeight = false;
            var barkSo = new SerializedObject(barks);
            B.Ref(barkSo, "_container", stack);
            B.Ref(barkSo, "_entryPrefab", AssetDatabase.LoadAssetAtPath<SpeechBubbleEntryUI>(SubtitlePrefab));
            barkSo.FindProperty("_maxBubbles").intValue = 3;
            barkSo.FindProperty("_prewarmCount").intValue = 3;
            barkSo.ApplyModifiedPropertiesWithoutUndo();

            SkinPrompt(prompt.gameObject);
            SkinBanner(banner.gameObject);
            SkinClock(clock);
            SetHudCorner((RectTransform)clock.transform, new Vector2(1f, 1f));
            RectTransform compass = BuildCompass(game, (RectTransform)clock.transform);
            SkinMeter(meter);
            SkinEye(eye);
            if (game.Find("Crosshair") is RectTransform cross)
                cross.GetComponent<Image>().color = UiSlate.WithAlpha(UiSlate.Bone, 0.67f);

            var invSo = new SerializedObject(inv);
            B.Ref(invSo, "_vitalsDock", vitalsDock);
            invSo.ApplyModifiedPropertiesWithoutUndo();

            // Options → Interface switches (spec-options-screen): each element hides by its own nested canvas.
            // Vitals = the three bars, not the group: the status icons inside it have their own switch.
            RemoveHudToggle(vitals);
            SetHudToggle((RectTransform)health.transform, HudElement.Vitals, raycaster: false);
            SetHudToggle((RectTransform)stamina.transform, HudElement.Vitals, raycaster: false);
            SetHudToggle((RectTransform)xp.transform, HudElement.Vitals, raycaster: false);
            SetHudToggle(barRt, HudElement.QuickBar, raycaster: true); // drag and drop onto the slots
            SetHudToggle(toastRt, HudElement.Toasts, raycaster: false);
            SetHudToggle((RectTransform)prompt.transform, HudElement.Prompts, raycaster: false);
            SetHudToggle((RectTransform)banner.transform, HudElement.QuestBanner, raycaster: false);
            SetHudToggle((RectTransform)status.transform, HudElement.StatusIcons, raycaster: true); // hover captions
            SetHudToggle((RectTransform)clock.transform, HudElement.Clock, raycaster: false);
            SetHudToggle(compass, HudElement.Compass, raycaster: false);

            AddMenuPause(root);
            return null;
        }

        /// <summary>
        /// A <see cref="HudElementToggle"/> on <paramref name="rt"/> with its canvas. An element without a canvas gets a
        /// nested one (no sorting override: it draws where it did) and, when it takes clicks, a <c>GraphicRaycaster</c>.
        /// </summary>
        private static void SetHudToggle(RectTransform rt, HudElement element, bool raycaster)
        {
            var canvas = rt.GetComponent<Canvas>();
            if (canvas == null)
            {
                canvas = rt.gameObject.AddComponent<Canvas>();
                canvas.overrideSorting = false;
            }
            if (raycaster) B.Get<GraphicRaycaster>(rt);
            var toggle = B.Get<HudElementToggle>(rt);
            var so = new SerializedObject(toggle);
            so.FindProperty("_element").enumValueIndex = (int)element;
            B.Ref(so, "_canvas", canvas);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Removes a switch and the canvas it brought (an earlier build put the Vitals switch on the group).</summary>
        private static void RemoveHudToggle(RectTransform rt)
        {
            var toggle = rt.GetComponent<HudElementToggle>();
            if (toggle == null) return;
            UnityEngine.Object.DestroyImmediate(toggle);
            var raycaster = rt.GetComponent<GraphicRaycaster>();
            if (raycaster != null) UnityEngine.Object.DestroyImmediate(raycaster);
            var canvas = rt.GetComponent<Canvas>();
            if (canvas != null) UnityEngine.Object.DestroyImmediate(canvas);
        }

        /// <summary>
        /// "Pause while menus are open" (UX 42C, spec-options-screen): <see cref="PauseWhileOpen"/> on every hub tab root
        /// and on the container, trade, give and crafting screens. Never on dialogue, the sleep card or the death screen.
        /// </summary>
        private static void AddMenuPause(GameObject root)
        {
            var manager = root.GetComponentInChildren<UIScreenManager>(true);
            if (manager != null)
            {
                var tabs = new SerializedObject(manager).FindProperty("_tabPanelRoots");
                for (int i = 0; i < tabs.arraySize; i++)
                    if (tabs.GetArrayElementAtIndex(i).objectReferenceValue is GameObject tab) B.Get<PauseWhileOpen>(tab.transform);
            }
            else Debug.LogWarning("[HudSlateLayoutBuilder] UIScreenManager not found — tabs won't pause with the menu-pause option");
            foreach (var screen in root.GetComponentsInChildren<ContainerUI>(true)) B.Get<PauseWhileOpen>(screen);
            foreach (var screen in root.GetComponentsInChildren<NPCTradeUI>(true)) B.Get<PauseWhileOpen>(screen);
            foreach (var screen in root.GetComponentsInChildren<GiveItemUI>(true)) B.Get<PauseWhileOpen>(screen);
            foreach (var screen in root.GetComponentsInChildren<CookingUI>(true)) B.Get<PauseWhileOpen>(screen);
        }

        // ── Ability cooldown slots ──────────────────────────────────────────────

        /// <summary>
        /// One ability cooldown slot (spec-hud-kick-cooldown-icon) in <c>Vitals</c>, right of the bars: a 40 px bone-edged
        /// well, the glyph dim underneath, a radial copy that refills (bone when ready), the whole seconds in the middle.
        /// A child of Vitals so it scales, docks and hides with it; its own canvas carries the Vitals switch. Slot
        /// <paramref name="index"/> 0 is the first right of the bars, the next ones follow.
        /// </summary>
        private static AbilityCooldownSlotUI BuildAbilitySlot(RectTransform vitals, string name, Sprite glyph, int index)
        {
            var rt = B.Child(vitals, name);
            B.TopLeft(rt, new Vector2(VitalsW + AbilityGap + index * AbilityStep, HpTop), new Vector2(AbilityWell, AbilityWell));
            Well(rt, UiSlate.Bone, 1.33f).raycastTarget = false;
            var group = B.Get<CanvasGroup>(rt);
            group.alpha = 0f; // hidden until the ability is learned (the slot fades it)
            group.blocksRaycasts = false;
            group.interactable = false;

            var baseGlyph = B.Child(rt, "Glyph");
            B.Stretch(baseGlyph, AbilityGlyphInset);
            var baseImage = GlyphImage(baseGlyph, glyph, UiSlate.WithAlpha(UiSlate.TextSecond, 0.3f));
            baseImage.type = Image.Type.Simple;

            var fill = B.Child(rt, "Fill");
            B.Stretch(fill, AbilityGlyphInset);
            var fillImage = GlyphImage(fill, glyph, UiSlate.Bone);
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Radial360;
            fillImage.fillOrigin = (int)Image.Origin360.Top;
            fillImage.fillClockwise = true;
            fillImage.fillAmount = 1f;

            var label = B.Child(rt, "Seconds");
            B.Stretch(label, 0f);
            var text = Body(label, 22f, UiSlate.Bone, TextAlignmentOptions.Center, false, FontStyles.Bold);
            text.text = string.Empty;
            label.SetAsLastSibling();

            SetHudToggle(rt, HudElement.Vitals, raycaster: false);

            var slot = B.Get<AbilityCooldownSlotUI>(rt);
            var so = new SerializedObject(slot);
            B.Ref(so, "_group", group);
            B.Ref(so, "_fillGlyph", fillImage);
            B.Ref(so, "_label", text);
            so.FindProperty("_readyColor").colorValue = UiSlate.Bone;
            so.FindProperty("_coolingColor").colorValue = UiSlate.WithAlpha(UiSlate.TextSecond, 0.6f);
            so.ApplyModifiedPropertiesWithoutUndo();
            return slot;
        }

        private static Image GlyphImage(RectTransform rt, Sprite glyph, Color color)
        {
            var image = B.Get<Image>(rt);
            image.sprite = glyph;
            image.preserveAspect = true;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Imports a white-on-transparent glyph PNG as a sprite (no mipmaps, Clamp, bilinear) and returns it.</summary>
        private static Sprite EnsureGlyphSprite(string path)
        {
            if (AssetImporter.GetAtPath(path) == null && System.IO.File.Exists(path))
                AssetDatabase.ImportAsset(path); // written by the script, not imported yet
            if (AssetImporter.GetAtPath(path) is not TextureImporter ti) return null;
            bool dirty = ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single ||
                         ti.mipmapEnabled || ti.wrapMode != TextureWrapMode.Clamp || !ti.alphaIsTransparency ||
                         ti.maxTextureSize != 256 || ti.filterMode != FilterMode.Bilinear;
            if (dirty)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = false;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.alphaIsTransparency = true;
                ti.maxTextureSize = 256;
                ti.filterMode = FilterMode.Bilinear;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>
        /// <see cref="KickCooldownSource"/> beside <see cref="PlayerCombat"/> on <c>Player.prefab</c>, and the kick slot's
        /// <c>_source</c> (an override on the nested UICanvas). The source reads the same <c>CombatConfigSO</c> as
        /// <see cref="PlayerCombat"/>, so the refill's duration is the cooldown the kick counts.
        /// </summary>
        private static string WireKickSource(GameObject root)
        {
            var combat = root.GetComponentInChildren<PlayerCombat>(true);
            if (combat == null) return "Player.prefab: PlayerCombat not found";
            var config = new SerializedObject(combat).FindProperty("_config").objectReferenceValue as CombatConfigSO;
            if (config == null) return "Player.prefab: PlayerCombat._config not set";
            var skills = root.GetComponentInChildren<Game.Progression.PlayerSkills>(true);
            if (skills == null) return "Player.prefab: PlayerSkills not found";
            AbilityCooldownSlotUI slot = null;
            foreach (var s in root.GetComponentsInChildren<AbilityCooldownSlotUI>(true))
                if (s.name == KickSlotName) slot = s;
            if (slot == null) return "Player.prefab: Vitals/" + KickSlotName + " not found";

            var source = B.Get<KickCooldownSource>(combat);
            var so = new SerializedObject(source);
            B.Ref(so, "_combat", combat);
            B.Ref(so, "_skills", skills);
            B.Ref(so, "_config", config);
            so.ApplyModifiedPropertiesWithoutUndo();

            var slotSo = new SerializedObject(slot);
            B.Ref(slotSo, "_source", source);
            slotSo.ApplyModifiedPropertiesWithoutUndo();
            return null;
        }

        private static void Place(Transform t, RectTransform parent, float top, float height)
        {
            t.SetParent(parent, false);
            B.TopLeft((RectTransform)t, new Vector2(0f, top), new Vector2(VitalsW, height));
        }

        /// <summary>HUD scale (spec-ui-scale-text-size-hud-scale): the group scales toward <paramref name="corner"/> of its bounds.</summary>
        private static void SetHudCorner(RectTransform rt, Vector2 corner, bool keepWidth = false)
        {
            var scale = B.Get<HudScaleUI>(rt);
            var so = new SerializedObject(scale);
            so.FindProperty("_corner").vector2Value = corner;
            so.FindProperty("_keepWidth").boolValue = keepWidth;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SkinClock(HudClockUI clock)
        {
            var rt = (RectTransform)clock.transform;
            var bg = rt.GetComponent<Image>();
            if (bg != null) { bg.sprite = null; bg.type = Image.Type.Simple; bg.color = UiSlate.WithAlpha(UiSlate.Slate, 0.85f); }
            B.Frame(rt, "Edge", _frame, 0f, 3f, UiSlate.WithAlpha(UiSlate.Bone, 0.5f));
            var dial = rt.Find("Dial");
            if (dial != null)
            {
                if (dial.Find("Horizon") is Transform h) h.GetComponent<Image>().color = UiSlate.WithAlpha(UiSlate.Bone, 0.5f);
                if (dial.Find("Sun") is Transform s) s.GetComponent<Image>().color = UiSlate.Torch;
                if (dial.Find("Moon") is Transform m) m.GetComponent<Image>().color = UiSlate.Bone;
            }
            if (rt.Find("TimeText") is RectTransform time)
            {
                var t = Heading(time, 26f, UiSlate.Bone, TextAlignmentOptions.Center);
                t.characterSpacing = 2f;
            }
        }

        /// <summary>The compass (spec-hud-compass): the clock's plate, a fixed pointer at the top, N E S W and a tick between each two.</summary>
        private static RectTransform BuildCompass(RectTransform game, RectTransform clock)
        {
            var rt = B.Child(game, "Compass");
            rt.SetSiblingIndex(clock.GetSiblingIndex() + 1);
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.one;
            Vector2 clockCorner = clock.anchoredPosition + (Vector2.one - clock.pivot) * clock.sizeDelta; // its top right, from the screen's
            rt.anchoredPosition = clockCorner - new Vector2(clock.sizeDelta.x + CompassGap, 0f);
            rt.sizeDelta = new Vector2(CompassSize, CompassSize);
            var plate = B.Get<Image>(rt);
            plate.sprite = null;
            plate.color = UiSlate.WithAlpha(UiSlate.Slate, 0.85f);
            plate.raycastTarget = false;
            B.Frame(rt, "Edge", _frame, 0f, 3f, UiSlate.WithAlpha(UiSlate.Bone, 0.5f));

            var pointer = Mark(rt, "Pointer", new Vector2(3f, 9f), UiSlate.Torch);
            pointer.anchorMin = pointer.anchorMax = pointer.pivot = new Vector2(0.5f, 1f);
            pointer.anchoredPosition = Vector2.zero;

            const string letters = "NESW";
            var marks = new RectTransform[letters.Length * 2];
            for (int i = 0; i < marks.Length; i++)
            {
                if (i % 2 == 1) { marks[i] = Mark(rt, $"Tick_{i / 2}", new Vector2(2f, 8f), UiSlate.WithAlpha(UiSlate.Bone, 0.5f)); continue; }
                string letter = letters[i / 2].ToString();
                marks[i] = B.Child(rt, letter);
                marks[i].anchorMin = marks[i].anchorMax = marks[i].pivot = new Vector2(0.5f, 0.5f);
                marks[i].sizeDelta = new Vector2(24f, 24f);
                Heading(marks[i], i == 0 ? 24f : 20f, i == 0 ? UiSlate.Torch : UiSlate.Bone, TextAlignmentOptions.Center).text = letter;
            }

            var ui = B.Get<HudCompassUI>(rt);
            var so = new SerializedObject(ui);
            var list = so.FindProperty("_marks");
            list.arraySize = marks.Length;
            for (int i = 0; i < marks.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = marks[i];
            so.FindProperty("_radius").floatValue = CompassRadius;
            so.ApplyModifiedPropertiesWithoutUndo();
            ui.Show(0f);

            // It scales round the clock's corner, so the two stay side by side at any HUD scale.
            SetHudCorner(rt, new Vector2(1f + (clock.sizeDelta.x + CompassGap) / CompassSize, 1f));
            return rt;
        }

        private static RectTransform Mark(RectTransform parent, string name, Vector2 size, Color color)
        {
            var rt = B.Child(parent, name);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            var image = B.Get<Image>(rt);
            image.sprite = null;
            image.color = color;
            image.raycastTarget = false;
            return rt;
        }

        /// <summary>Slate panel, flat track and fill, tick notches, 18 px labels; colours on the component (it tints at runtime).</summary>
        private static void SkinMeter(PickpocketMeterUI meter)
        {
            var rt = (RectTransform)meter.transform;
            rt.sizeDelta = new Vector2(380f, 100f);
            if (rt.Find("Panel") is RectTransform panel)
            {
                B.Flat(panel, UiSlate.WithAlpha(UiSlate.Slate, 0.9f));
                B.Frame(panel, "Edge", _frame, 0f, 3f, UiSlate.WithAlpha(UiSlate.Bone, 0.5f));
            }
            if (rt.Find("Title") is RectTransform title)
            {
                title.sizeDelta = new Vector2(-24f, 24f);
                title.anchoredPosition = new Vector2(0f, -8f);
                Heading(title, UiSlate.MIN_TEXT_SIZE, UiSlate.TextSecond, TextAlignmentOptions.Center).overflowMode = TextOverflowModes.Truncate;
            }
            var track = rt.Find("Track") as RectTransform;
            if (track != null)
            {
                track.anchoredPosition = new Vector2(0f, 2f);
                track.sizeDelta = new Vector2(340f, 8f);
                var ti = track.GetComponent<Image>();
                ti.sprite = null;
                ti.type = Image.Type.Simple;
                var area = track.Find("FillArea") as RectTransform;
                if (area != null)
                {
                    area.anchorMin = new Vector2(0f, 0.5f);
                    area.anchorMax = new Vector2(1f, 0.5f);
                    area.sizeDelta = new Vector2(0f, 8f);
                    foreach (RectTransform child in area)
                    {
                        if (child.name.StartsWith("Notch"))
                        {
                            child.sizeDelta = new Vector2(3f, 20f);
                            var img = child.GetComponent<Image>();
                            img.sprite = null;
                            img.preserveAspect = false;
                        }
                        else if (child.name.StartsWith("Label"))
                        {
                            child.anchoredPosition = new Vector2(0f, -14f);
                            child.sizeDelta = new Vector2(90f, 24f);
                            Body(child, UiSlate.MIN_TEXT_SIZE, UiSlate.TextSecond, TextAlignmentOptions.Top, false)
                                .overflowMode = TextOverflowModes.Truncate;
                        }
                    }
                }
            }
            var so = new SerializedObject(meter);
            so.FindProperty("_trackColor").colorValue = UiSlate.Well;
            so.FindProperty("_fillColor").colorValue = UiSlate.Torch;
            so.FindProperty("_notchColor").colorValue = UiSlate.Bone;
            so.FindProperty("_notchReachedColor").colorValue = UiSlate.Torch;
            so.FindProperty("_twitchColor").colorValue = UiSlate.Danger;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SkinEye(WitnessEyeUI eye)
        {
            var so = new SerializedObject(eye);
            so.FindProperty("_seenColor").colorValue = UiSlate.Torch;
            so.FindProperty("_unseenColor").colorValue = UiSlate.WithAlpha(UiSlate.TextSecond, 0.75f);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ── NPC focus name (EntityUI) ───────────────────────────────────────────

        private static string SkinEntityUI(GameObject root, Material shadow)
        {
            var ui = root.GetComponent<EntityUI>();
            if (ui == null) return "Entity_base: EntityUI not found";
            var so = new SerializedObject(ui);
            var name = so.FindProperty("_nameText").objectReferenceValue as TextMeshProUGUI;
            var hpRoot = so.FindProperty("_healthBarRoot").objectReferenceValue as GameObject;
            if (name != null)
            {
                Heading((RectTransform)name.transform, 26f, UiSlate.Bone, TextAlignmentOptions.Center);
                name.fontSharedMaterial = shadow;
                name.characterSpacing = 4f;
            }
            if (hpRoot != null)
            {
                var hp = (RectTransform)hpRoot.transform;
                hp.sizeDelta = new Vector2(100f, 8f);
                var edge = hp.GetComponent<Image>();
                edge.sprite = null;
                edge.color = UiSlate.WithAlpha(UiSlate.Bone, 0.9f);
                var well = B.Child(hp, "Well");
                well.SetAsFirstSibling();
                B.Stretch(well, 1f);
                B.Flat(well, UiSlate.Well);
                foreach (var fillName in new[] { "PendingFill", "Fill" })
                    if (hp.Find(fillName) is RectTransform f)
                    {
                        Inset(f, 1.5f);
                        f.GetComponent<Image>().color = fillName == "Fill" ? UiSlate.HealthFill : UiSlate.HealthPending;
                    }
            }
            return null;
        }
    }
}
