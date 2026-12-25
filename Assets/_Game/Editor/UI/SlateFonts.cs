using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Game.Editor
{
    /// <summary>
    /// Slate &amp; Bone text faces (UX DESIGN.md → Typography, decision-log entry 30): the Source Sans 3 body font
    /// and the IM Fell English Italic map hand, both static SDF atlases built from the OFL TTFs in
    /// <c>Art/UI/Fonts/</c>, and the swap of the Liberation Sans placeholder for the body font on every Slate &amp;
    /// Bone screen and the HUD (spec-slate-and-bone-final-colours-and-body-font). Idempotent.
    /// MCP: <c>return Game.Editor.SlateFonts.ApplyBodyFont();</c>
    /// </summary>
    public static class SlateFonts
    {
        private const string FontsFolder = "Assets/_Game/Art/UI/Fonts/";
        private const string BodyTtf = FontsFolder + "SourceSans3-Regular.ttf";
        public const string BodyFont = FontsFolder + "SourceSans3-Regular SDF.asset";
        private const string MapTtf = FontsFolder + "IMFellEnglish-Italic.ttf";
        public const string MapFont = FontsFolder + "IMFellEnglish-Italic SDF.asset";
        public const string PlaceholderFont = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        private const string PrefabsFolder = "Assets/_Game/Prefabs/UI/";
        private const string CanvasPrefab = PrefabsFolder + "UICanvas.prefab";

        /// <summary>
        /// The Slate &amp; Bone prefabs whose Liberation texts take the body font. Shared prefabs that non-Slate screens
        /// also use (<c>Common/ActionButton</c>: Esc menu, confirm, death, save slots, crafting) stay on Liberation;
        /// their instances inside these prefabs get the body font as an override.
        /// </summary>
        private static readonly string[] ScopePrefabs =
        {
            // HUD
            "InteractionPrompt.prefab", "QuestProgressToast.prefab", "SpeechBubble.prefab", "ActionBar/ActionBarSlot.prefab",
            "StatusEffectIcon.prefab",
            // Inventory
            "Inventory/InventoryUI.prefab", "Inventory/InventoryRow.prefab", "Inventory/InventoryFilterTab.prefab",
            "Inventory/ItemContextMenu.prefab", "Inventory/SplitStackCard.prefab", "Items/ItemDetailPanel.prefab", "Items/ItemStatRow.prefab",
            "Equipment/EquipmentSlot.prefab", "Inventory/InventoryDetailActions.prefab", "Inventory/DocumentWindow.prefab", "Trade/TradeDetailActions.prefab",
            // Container / trade / give
            "Container/ContainerUI.prefab", "Trade/NPCTradeUI.prefab", "Give/GiveItemUI.prefab",
            // Dialogue
            "Dialogue/DialoguePanel.prefab", "Dialogue/TopicButtonPrefab.prefab",
            // Stats / Skills / Factions tabs
            "Stats/CharacterStatsUI.prefab", "Stats/StatsRow.prefab", "Skills/SkillsUI.prefab", "Skills/SkillRow.prefab",
            "Factions/FactionRow.prefab",
            // Map tab (spec-map-tab)
            "Map/MapUI.prefab",
            // Crafting (spec-crafting-slate-and-bone)
            "Cooking/CookingUI.prefab", "Cooking/CookingRecipeRow.prefab", "Cooking/CookingRecipeActions.prefab",
            // Esc menu, save / load, confirm (spec-esc-menu-save-load-slate-and-bone)
            "SaveSlotList.prefab", "SaveSlotEntry.prefab", "ConfirmDialog.prefab",
            // Origin pick rows (spec-death-main-menu-origin-sleep-loading-slate-and-bone)
            "SlateMenuRow.prefab",
        };

        /// <summary>UICanvas subtrees that are Slate &amp; Bone (the flat screens of UILayoutCapture).</summary>
        private static readonly string[] CanvasRoots =
            {
                "Game", "Menus/TabBar", "Menus/InventoryUI", "ContainerUI", "NPCTradeUI", "GiveItemUI", "DialoguePanel",
                "Menus/FactionScreenUI", "CookingUI", "GameMenu", "DeathScreen", "SleepScreen", "LoadingOverlay",
            };

        /// <summary>Non-Latin-1 marks the UI strings use, plus typographic quotes.</summary>
        private const string BodyExtras = "–—‘’“”•…−×±≈≤≥°→←↑↓↔";

        /// <summary>Marks the headings use beyond ASCII.</summary>
        private const string HeadingExtras = "–—‘’“”•·…−×";

        /// <summary>Marks beyond Latin-1 that place names on the map may use.</summary>
        private const string MapExtras = "‘’“”…–—";

        // Body: ~340 glyphs at sampling 90 fill about 60 % of 2048². Map: ~190 glyphs fit 1024² at sampling 64.
        private const int BodySampling = 90, BodyPadding = 9, BodyAtlas = 2048;
        private const int HeadingSampling = 90, HeadingPadding = 9, HeadingAtlas = 1024;
        private const int MapSampling = 64, MapPadding = 6, MapAtlas = 1024;

        public static TMP_FontAsset EnsureBodyFont()
        {
            var chars = new StringBuilder();
            AppendRange(chars, ' ', '~');
            AppendRange(chars, '\u00A0', '\u00FF');
            AppendRange(chars, '\u0100', '\u017F');
            chars.Append(BodyExtras);
            var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PlaceholderFont);
            return EnsureStaticFont(BodyTtf, BodyFont, "SourceSans3-Regular SDF", chars.ToString(), fallback,
                BodySampling, BodyPadding, BodyAtlas);
        }

        /// <summary>
        /// Barlow Condensed, the heading face. Static like the others, so drawing a new glyph in Play no longer rewrites the
        /// asset in git. Headings are English capitals: ASCII and punctuation, the rest falls back.
        /// </summary>
        public static TMP_FontAsset EnsureHeadingFont()
        {
            var chars = new StringBuilder();
            AppendRange(chars, ' ', '~');
            chars.Append(HeadingExtras);
            var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PlaceholderFont);
            return EnsureStaticFont(InventorySlateLayoutBuilder.HeadingTtf, InventorySlateLayoutBuilder.HeadingFont,
                "BarlowCondensed-SemiBold SDF", chars.ToString(), fallback, HeadingSampling, HeadingPadding, HeadingAtlas);
        }

        [MenuItem("Tools/UI/Complete Slate Heading Font")]
        private static void EnsureHeadingFontMenu() => Debug.Log($"[SlateFonts] {EnsureHeadingFont()}");

        public static TMP_FontAsset EnsureMapFont()
        {
            var chars = new StringBuilder();
            AppendRange(chars, ' ', '~');
            AppendRange(chars, '\u00A0', '\u00FF');
            chars.Append(MapExtras);
            var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PlaceholderFont);
            return EnsureStaticFont(MapTtf, MapFont, "IMFellEnglish-Italic SDF", chars.ToString(), fallback,
                MapSampling, MapPadding, MapAtlas);
        }

        /// <summary>
        /// The handwriting faces of the documents the player reads (spec-readable-documents), all of them free for commercial use
        /// (licence files beside them): ASCII, typographic quotes and dashes.
        /// </summary>
        public static TMP_FontAsset EnsureHandFont(string face)
        {
            var chars = new StringBuilder();
            AppendRange(chars, ' ', '~');
            chars.Append(MapExtras);
            var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PlaceholderFont);
            return EnsureStaticFont(FontsFolder + face + ".ttf", FontsFolder + face + " SDF.asset", face + " SDF", chars.ToString(),
                fallback, MapSampling, MapPadding, MapAtlas);
        }

        [MenuItem("Tools/UI/Apply Slate Body Font")]
        private static void ApplyBodyFontMenu() => Debug.Log($"[SlateFonts] {ApplyBodyFont()}");

        /// <summary>
        /// Creates or completes both font assets, then swaps Liberation Sans (or no font, which renders as the TMP
        /// default) for Source Sans 3 in the scope prefabs (nested prefabs first, so outer prefabs inherit instead of
        /// overriding) and the UICanvas slate subtrees. Returns a report, or an "ERROR: …" string.
        /// </summary>
        public static string ApplyBodyFont()
        {
            var placeholder = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PlaceholderFont);
            if (placeholder == null) return $"ERROR: {PlaceholderFont} not found";
            var body = EnsureBodyFont();
            if (body == null) return "ERROR: the body font asset could not be built (see the console)";
            var warnings = new StringBuilder();
            if (EnsureMapFont() == null) warnings.AppendLine("WARNING: the map font asset could not be built (see the console)");

            var paths = ScopePrefabs.Select(p => PrefabsFolder + p).ToList();
            foreach (string p in paths)
                if (AssetDatabase.LoadAssetAtPath<GameObject>(p) == null)
                    return $"ERROR: {p} not found";

            var report = new StringBuilder();
            int total = 0;
            foreach (string path in DependencyOrder(paths))
                total += SwapInPrefab(path, null, body, placeholder, report, warnings);
            total += SwapInPrefab(CanvasPrefab, CanvasRoots, body, placeholder, report, warnings);
            report.Insert(0, $"{total} text(s) changed\n{warnings}");
            return report.ToString();
        }

        private static int SwapInPrefab(string path, string[] roots, TMP_FontAsset body, TMP_FontAsset placeholder,
            StringBuilder report, StringBuilder warnings)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            int changed = 0;
            try
            {
                var texts = new List<TMP_Text>();
                if (roots == null) texts.AddRange(root.GetComponentsInChildren<TMP_Text>(true));
                else
                    foreach (string r in roots)
                    {
                        var t = root.transform.Find(r);
                        if (t == null) { warnings.AppendLine($"WARNING: {path}: '{r}' not found, left as it is"); continue; }
                        texts.AddRange(t.GetComponentsInChildren<TMP_Text>(true));
                    }

                foreach (var text in texts)
                {
                    if (text.font != null && text.font != placeholder) continue;
                    if (RevertToSource(text, body)) { changed++; continue; }
                    if (text.fontSharedMaterial != null && text.fontSharedMaterial != placeholder.material)
                        Debug.LogWarning($"[SlateFonts] {path}: '{text.name}' used the custom material " +
                                         $"'{text.fontSharedMaterial.name}', now the body font's default");
                    text.font = body;
                    text.fontSharedMaterial = body.material;
                    changed++;
                }

                if (changed > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    report.AppendLine($"{path}: {changed}");
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            return changed;
        }

        /// <summary>A nested-prefab text whose source already uses the body font only needs its override dropped.</summary>
        private static bool RevertToSource(TMP_Text text, TMP_FontAsset body)
        {
            if (!PrefabUtility.IsPartOfPrefabInstance(text)) return false;
            var source = PrefabUtility.GetCorrespondingObjectFromSource(text);
            if (source == null || source.font != body) return false;
            var so = new SerializedObject(text);
            foreach (string prop in new[] { "m_fontAsset", "m_sharedMaterial" })
            {
                var sp = so.FindProperty(prop);
                if (sp != null && sp.prefabOverride)
                    PrefabUtility.RevertPropertyOverride(sp, InteractionMode.AutomatedAction);
            }
            return text.font == body;
        }

        /// <summary>Prefabs ordered so that each comes after the scope prefabs it nests.</summary>
        private static List<string> DependencyOrder(List<string> paths)
        {
            var set = new HashSet<string>(paths);
            var deps = paths.ToDictionary(p => p,
                p => AssetDatabase.GetDependencies(p, true).Where(d => d != p && set.Contains(d)).ToList());
            var ordered = new List<string>();
            var done = new HashSet<string>();
            while (ordered.Count < paths.Count)
            {
                bool progressed = false;
                foreach (string p in paths)
                {
                    if (done.Contains(p) || !deps[p].All(done.Contains)) continue;
                    ordered.Add(p);
                    done.Add(p);
                    progressed = true;
                }
                if (progressed) continue;
                ordered.AddRange(paths.Where(p => !done.Contains(p))); // cycle: keep the listed order
                break;
            }
            return ordered;
        }

        /// <summary>
        /// Loads the static font asset at <paramref name="assetPath"/>, or builds it from the TTF. An existing asset that
        /// lacks some of <paramref name="chars"/> is completed in place (Dynamic, add, back to Static), so its GUID and
        /// material fileID — what every prefab reference points at — never change.
        /// </summary>
        private static TMP_FontAsset EnsureStaticFont(string ttfPath, string assetPath, string assetName, string chars,
            TMP_FontAsset fallback, int sampling, int padding, int atlasSize)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null)
            {
                Debug.LogError($"[SlateFonts] {ttfPath} not found");
                return null;
            }

            var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (asset == null)
            {
                asset = TMP_FontAsset.CreateFontAsset(font, sampling, padding, GlyphRenderMode.SDFAA,
                    atlasSize, atlasSize, AtlasPopulationMode.Dynamic, false);
                if (asset == null) return null;
                asset.name = assetName;
                AssetDatabase.CreateAsset(asset, assetPath);
                asset.material.name = assetName + " Material";
                asset.atlasTexture.name = assetName + " Atlas";
                AssetDatabase.AddObjectToAsset(asset.material, asset);
                AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
            }

            var have = new HashSet<uint>(asset.characterTable.Select(c => c.unicode));
            string wanted = new string(chars.Distinct().Where(c => !have.Contains(c)).ToArray());
            bool fallbackMissing = fallback != null && (asset.fallbackFontAssetTable == null || !asset.fallbackFontAssetTable.Contains(fallback)); // null on a new asset
            if (wanted.Length == 0 && !fallbackMissing && asset.atlasPopulationMode == AtlasPopulationMode.Static)
                return asset;

            if (wanted.Length > 0)
            {
                asset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                asset.TryAddCharacters(wanted, out string missing);
                if (!string.IsNullOrEmpty(missing))
                    Debug.LogWarning($"[SlateFonts] {assetName} lacks: {string.Join(" ", missing.Select(c => $"U+{(int)c:X4}"))}");
            }
            asset.atlasPopulationMode = AtlasPopulationMode.Static;
            if (fallbackMissing) asset.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };

            EditorUtility.SetDirty(asset.atlasTexture);
            EditorUtility.SetDirty(asset.material);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }

        private static void AppendRange(StringBuilder sb, char from, char to)
        {
            for (char c = from; c <= to; c++) sb.Append(c);
        }
    }
}
