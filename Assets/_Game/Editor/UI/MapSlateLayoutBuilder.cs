using Game.Core;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using B = Game.Editor.InventorySlateLayoutBuilder;
using J = Game.Editor.JournalSlateLayoutBuilder;

namespace Game.Editor
{
    /// <summary>
    /// Builds the Map tab in the "Slate &amp; Bone" look (spec-map-tab; UX picks 23A, 24A, 25A, mockup b-compare-8): the
    /// slate column holds MAPS I CARRY with one row per carried map and the key hints at the bottom; the map sits in a
    /// framed parchment window on the right over the world (x 968, y 120, an 880 × 690 map inside a 12 px frame).
    /// Creates <c>MapUI.prefab</c> (rows: the shared <c>StatsRow</c> and Glossary heading), nests it under
    /// <c>UICanvas/Menus</c>, wires <c>UIScreenManager</c> (<see cref="ScreenTab.Map"/>, the refusal toast and its
    /// refresh channels) and <c>NotificationToastUI</c>, imports the map art and rebuilds the hub strip (MAP becomes a tab).
    /// Idempotent: run it again after changing a constant here.
    /// MCP: <c>return Game.Editor.MapSlateLayoutBuilder.Build();</c>
    /// </summary>
    public static class MapSlateLayoutBuilder
    {
        private const string Folder = "Assets/_Game/Prefabs/UI/Map";
        internal const string MapPrefab = Folder + "/MapUI.prefab";
        private const string RowPrefab = "Assets/_Game/Prefabs/UI/Stats/StatsRow.prefab";
        private const string HeadingPrefab = "Assets/_Game/Prefabs/UI/Glossary/GlossaryHeading.prefab";
        private const string CanvasPrefab = "Assets/_Game/Prefabs/UI/UICanvas.prefab";
        internal const string MapArt = "Assets/_Game/Art/UI/Maps/Map_Area1_Valley.png";
        private const string RefusedChannel = "Assets/_Game/Data/Events/OnTabRefused.asset";
        private const string InventoryChannel = "Assets/_Game/Data/Events/OnPlayerInventoryChanged.asset";
        private const string LoadFinishedChannel = "Assets/_Game/Data/Events/OnLoadFinished.asset";

        // Layout at 1920×1080 (DESIGN.md → Layout & Spacing; mockup b-compare-8 frame_a).
        private const float ColumnX = 70f, ColumnW = 850f;
        private const float ListX = 56f, ListW = 754f, ListTop = 122f, ListBottom = 950f;
        private const float HintTop = 980f, HintH = 34f, KeyH = 30f, HintPairGap = 22f, HintCapGap = 8f, WordRoom = 8f;
        private const float FrameX = 968f, FrameY = 120f, MapW = 880f, MapH = 690f, FramePad = 12f;
        private static readonly (string key, string word)[] Hints =
            { ("Wheel", "zoom"), ("Drag", "move"), ("Home", "whole map"), ("M", "close") };

        [MenuItem("Tools/UI/Build Slate Map")]
        public static string Build()
        {
            B.EnsureWellSprite();
            var heading = B.EnsureHeadingFont();
            if (heading == null) return "ERROR: heading font asset could not be created";
            var body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(B.BodyFont);
            if (body == null) return $"ERROR: body font {B.BodyFont} not found";
            if (AssetDatabase.LoadAssetAtPath<HubListRowUI>(RowPrefab) == null) return $"ERROR: {RowPrefab} not found (run Tools/UI/Build Slate Stats Skills Factions)";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(HeadingPrefab) == null) return $"ERROR: {HeadingPrefab} not found (run Tools/UI/Build Slate Glossary)";
            string art = ImportMapArt();
            if (art != null) return "ERROR: " + art;
            var refused = EnsureRefusedChannel();
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Game/Prefabs/UI", "Map");

            BuildMapPrefab(heading, body);
            string strip = B.BuildTabStrip();
            if (strip != null) return "ERROR: " + strip;
            string canvas = WireCanvas(refused);
            if (canvas != null) return "ERROR: " + canvas;
            AssetDatabase.SaveAssets();
            string scale = UiScaleSetup.Apply(); // text-scale group on the new prefab
            return "Slate map built (column, hints, frame, strip, UICanvas); scale setup: " + scale.Split('\n')[0];
        }

        /// <summary>Map art import: Sprite, mipmaps (it is shown at a third of its size), Clamp, Max Size 4096.</summary>
        private static string ImportMapArt()
        {
            var importer = AssetImporter.GetAtPath(MapArt) as TextureImporter;
            if (importer == null) return $"{MapArt} not found (run python Tools/UI/build_map_art.py)";
            bool dirty = importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single
                         || !importer.mipmapEnabled || importer.wrapMode != TextureWrapMode.Clamp || importer.maxTextureSize != 4096
                         || importer.filterMode != FilterMode.Trilinear || importer.alphaIsTransparency;
            if (!dirty) return null;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.maxTextureSize = 4096;
            importer.alphaIsTransparency = false;
            importer.SaveAndReimport();
            return null;
        }

        private static GameEventSO_String EnsureRefusedChannel()
        {
            var channel = AssetDatabase.LoadAssetAtPath<GameEventSO_String>(RefusedChannel);
            if (channel != null) return channel;
            channel = ScriptableObject.CreateInstance<GameEventSO_String>();
            AssetDatabase.CreateAsset(channel, RefusedChannel);
            return channel;
        }

        // ── MapUI.prefab: column + frame ────────────────────────────────────────

        private static void BuildMapPrefab(TMP_FontAsset heading, TMP_FontAsset body)
        {
            B.EditPrefab(MapPrefab, "MapUI", root =>
            {
                var rootRt = (RectTransform)root.transform;
                rootRt.anchorMin = Vector2.zero;
                rootRt.anchorMax = Vector2.one;
                rootRt.pivot = new Vector2(0.5f, 0.5f);
                rootRt.anchoredPosition = Vector2.zero;
                rootRt.sizeDelta = new Vector2(1920f, 1080f); // Menus is a zero-size rect at the screen centre
                var group = B.Get<UiTextScaleGroup>(rootRt);
                var ui = B.Get<MapScreenUI>(rootRt);

                var column = B.Child(rootRt, "MapColumn");
                var frame = B.Child(rootRt, "MapFrame");
                column.SetSiblingIndex(0);
                frame.SetSiblingIndex(1);
                B.EnsureTabScrim(rootRt); // the world darkened behind the tab, as the Inventory's
                var content = BuildColumn(column, heading, body);
                var view = BuildFrame(frame);

                var so = new SerializedObject(ui);
                B.Ref(so, "_view", view);
                B.Ref(so, "_listRoot", content);
                B.Ref(so, "_headingPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(HeadingPrefab));
                B.Ref(so, "_rowPrefab", AssetDatabase.LoadAssetAtPath<HubListRowUI>(RowPrefab));
                B.Ref(so, "_textScaleGroup", group);
                B.Ref(so, "_onInventoryChanged", AssetDatabase.LoadAssetAtPath<GameEventSO_Void>(InventoryChannel));
                so.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        private static RectTransform BuildColumn(RectTransform column, TMP_FontAsset heading, TMP_FontAsset body)
        {
            B.TopLeft(column, new Vector2(ColumnX, 0f), new Vector2(ColumnW, 1080f));
            var columnImg = B.Get<Image>(column);
            columnImg.sprite = null;
            columnImg.type = Image.Type.Simple;
            columnImg.color = UiSlate.WithAlpha(UiSlate.Slate, 0.92f);
            columnImg.raycastTarget = true;
            B.VLine(column, "EdgeL", 0f, 2f, UiSlate.Bone);
            B.VLine(column, "EdgeR", ColumnW - 2f, 2f, UiSlate.Bone);
            B.VLine(column, "HairL", 7f, 1f, UiSlate.WithAlpha(UiSlate.Bone, 0.31f));
            B.VLine(column, "HairR", ColumnW - 8f, 1f, UiSlate.WithAlpha(UiSlate.Bone, 0.31f));

            // MAPS I CARRY and the rows: a plain top-down list (few maps; no scroll).
            var list = B.Child(column, "List");
            B.TopLeft(list, new Vector2(ListX, ListTop), new Vector2(ListW, ListBottom - ListTop));
            var content = B.Child(list, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            var vlg = B.Get<VerticalLayoutGroup>(content);
            vlg.spacing = 0f;
            vlg.padding = new RectOffset(0, 0, 0, 0);
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            var fitter = B.Get<ContentSizeFitter>(content);
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            BuildHints(column, heading, body);
            return content;
        }

        /// <summary>
        /// Hairline, then "[WHEEL] zoom [DRAG] move [HOME] whole map [M] close". Each cap and word has a fixed width
        /// (its 100 % width): at larger text sizes the texts auto-size inside their boxes, so the line keeps its place.
        /// </summary>
        private static void BuildHints(RectTransform column, TMP_FontAsset heading, TMP_FontAsset body)
        {
            var line = B.Child(column, "HintLine");
            B.TopLeft(line, new Vector2(ListX + 6f, HintTop), new Vector2(ListW - 6f, 1f));
            B.Flat(line, UiSlate.WithAlpha(UiSlate.Bone, 0.38f));

            var hints = B.Child(column, "Hints");
            B.TopLeft(hints, new Vector2(ListX + 6f, HintTop + 12f), new Vector2(ListW - 6f, HintH));
            var hlg = B.Get<HorizontalLayoutGroup>(hints);
            hlg.spacing = 0f;
            hlg.padding = new RectOffset(0, 0, 0, 0);
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = hlg.childControlHeight = true;
            hlg.childForceExpandWidth = hlg.childForceExpandHeight = false;

            var well = AssetDatabase.LoadAssetAtPath<Sprite>(B.WellSprite);
            for (int i = 0; i < Hints.Length; i++)
            {
                var (key, word) = Hints[i];
                var cap = B.Child(hints, "Key_" + key);
                var capImg = B.Get<Image>(cap);
                capImg.sprite = well;
                capImg.type = Image.Type.Sliced;
                capImg.fillCenter = true;
                capImg.pixelsPerUnitMultiplier = 1.33f; // 1.5 px edge
                capImg.color = UiSlate.WithAlpha(UiSlate.Bone, 0.67f);
                capImg.raycastTarget = false;
                var capText = J.HeadingText(B.Child(cap, "Text"), heading, UiSlate.MIN_TEXT_SIZE, UiSlate.Bone, TextAlignmentOptions.Center);
                capText.characterSpacing = 2f;
                capText.text = key;
                var capTextRt = (RectTransform)capText.transform;
                B.Stretch(capTextRt, 0f);
                capTextRt.offsetMin = new Vector2(7f, 4f);  // margin inside the cap: larger text sizes
                capTextRt.offsetMax = new Vector2(-7f, -4f); // auto-size within it instead of touching the edge
                Fixed(cap, Mathf.Max(KeyH, Mathf.Ceil(capText.GetPreferredValues(key).x) + 16f), KeyH);

                Spacer(hints, "CapGap_" + key, HintCapGap);
                var wordRt = B.Child(hints, "Word_" + key);
                var wordText = J.BodyText(wordRt, body, UiSlate.MIN_TEXT_SIZE, UiSlate.TextSecond, TextAlignmentOptions.MidlineLeft);
                wordText.text = word;
                Fixed(wordRt, Mathf.Ceil(wordText.GetPreferredValues(word).x) + WordRoom, HintH);
                if (i < Hints.Length - 1) Spacer(hints, "PairGap_" + key, HintPairGap);
            }
        }

        private static void Fixed(RectTransform rt, float width, float height)
        {
            var layout = B.Get<LayoutElement>(rt);
            layout.minWidth = layout.preferredWidth = width;
            layout.minHeight = layout.preferredHeight = height;
            layout.flexibleWidth = layout.flexibleHeight = 0f;
        }

        private static void Spacer(RectTransform parent, string name, float width)
        {
            var rt = B.Child(parent, name);
            var layout = B.Get<LayoutElement>(rt);
            layout.minWidth = layout.preferredWidth = width;
            layout.flexibleWidth = 0f;
        }

        /// <summary>The framed parchment window: slate frame, 2 px bone edge, hairline 6 px out, masked map viewport.</summary>
        private static MapViewUI BuildFrame(RectTransform frame)
        {
            B.TopLeft(frame, new Vector2(FrameX, FrameY), new Vector2(MapW + 2f * FramePad, MapH + 2f * FramePad));
            var frameImg = B.Get<Image>(frame);
            frameImg.sprite = null;
            frameImg.type = Image.Type.Simple;
            frameImg.color = UiSlate.Slate;
            frameImg.raycastTarget = true;
            var outline = AssetDatabase.LoadAssetAtPath<Sprite>(B.FrameSprite);
            B.Frame(frame, "Edge", outline, 0f, 1.5f, UiSlate.Bone);                          // 2 px
            B.Frame(frame, "Hair", outline, -6f, 3f, UiSlate.WithAlpha(UiSlate.Bone, 0.31f)); // 1 px, 6 px out

            var viewport = B.Child(frame, "Viewport");
            B.Stretch(viewport, FramePad);
            var paper = B.Get<Image>(viewport);
            paper.sprite = null;
            paper.type = Image.Type.Simple;
            paper.color = UiSlate.Parchment; // shown alone when a map has no art
            paper.raycastTarget = true;      // catches the wheel and the drag
            B.Get<RectMask2D>(viewport);

            var map = B.Child(viewport, "MapArt");
            map.anchorMin = map.anchorMax = map.pivot = new Vector2(0.5f, 0.5f);
            map.anchoredPosition = Vector2.zero;
            map.sizeDelta = new Vector2(MapW, MapH);
            var mapImg = B.Get<Image>(map);
            mapImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(MapArt); // the preview look; the tab sets the picked map's
            mapImg.type = Image.Type.Simple;
            mapImg.preserveAspect = false;
            mapImg.color = Color.white;
            mapImg.raycastTarget = false;

            var view = B.Get<MapViewUI>(viewport);
            var so = new SerializedObject(view);
            B.Ref(so, "_viewport", viewport);
            B.Ref(so, "_mapImage", mapImg);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // ── UICanvas: the tab root under Menus, UIScreenManager slot 6, channels ─

        private static string WireCanvas(GameEventSO_String refused)
        {
            string error = null;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MapPrefab);
            var inventoryChanged = AssetDatabase.LoadAssetAtPath<GameEventSO_Void>(InventoryChannel);
            var loadFinished = AssetDatabase.LoadAssetAtPath<GameEventSO_Void>(LoadFinishedChannel);
            if (inventoryChanged == null || loadFinished == null) return $"{InventoryChannel} or {LoadFinishedChannel} not found";
            B.EditPrefab(CanvasPrefab, null, root =>
            {
                var menus = root.transform.Find("Menus");
                var manager = root.GetComponent<UIScreenManager>();
                var toasts = root.GetComponentInChildren<NotificationToastUI>(true);
                var tabBar = menus != null ? menus.Find("TabBar") : null;
                var button = tabBar != null ? tabBar.Find("TabButton_Map")?.GetComponent<Button>() : null;
                if (menus == null || manager == null || button == null || toasts == null)
                {
                    error = "UICanvas: Menus, UIScreenManager, NotificationToastUI or Menus/TabBar/TabButton_Map not found";
                    return;
                }
                var tab = menus.Find("MapUI");
                if (tab == null)
                {
                    tab = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, menus)).transform;
                    tab.name = "MapUI";
                }
                // Before the strip, which draws over the tabs (see GlossarySlateLayoutBuilder.WireCanvas).
                tab.SetSiblingIndex(tabBar.GetSiblingIndex());
                tabBar.SetAsLastSibling();
                tab.gameObject.SetActive(false);
                if (tab.GetComponent<MapScreenUI>() == null)
                {
                    error = "UICanvas/Menus/MapUI has no MapScreenUI component (delete it and run again)";
                    return;
                }

                var so = new SerializedObject(manager);
                int slot = (int)ScreenTab.Map;
                var roots = so.FindProperty("_tabPanelRoots");
                var buttons = so.FindProperty("_tabButtons");
                if (roots.arraySize <= slot) roots.arraySize = slot + 1;
                if (buttons.arraySize <= slot) buttons.arraySize = slot + 1;
                roots.GetArrayElementAtIndex(slot).objectReferenceValue = tab.gameObject;
                buttons.GetArrayElementAtIndex(slot).objectReferenceValue = button;
                B.Ref(so, "_onTabRefused", refused);
                B.Ref(so, "_onInventoryChanged", inventoryChanged);
                B.Ref(so, "_onLoadFinished", loadFinished);
                so.ApplyModifiedPropertiesWithoutUndo();

                var toastSo = new SerializedObject(toasts);
                B.Ref(toastSo, "_onTabRefused", refused);
                toastSo.ApplyModifiedPropertiesWithoutUndo();
            });
            return error;
        }
    }
}
