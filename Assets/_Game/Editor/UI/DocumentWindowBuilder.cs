using Game.Inventory;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using B = Game.Editor.InventorySlateLayoutBuilder;
using T = Game.Editor.TwoListSlateLayoutBuilder;

namespace Game.Editor
{
    /// <summary>
    /// Builds <c>Inventory/DocumentWindow.prefab</c> (spec-readable-documents): the darkened screen, one page picture per
    /// <see cref="DocumentLook"/> with its text boxes, and the button row under it. Adds the Read button to
    /// <c>InventoryDetailActions.prefab</c> and wires <c>InventoryUI.prefab</c>. Idempotent.
    /// Pictures: <c>Tools/UI/build_document_art.py</c>, or painted ones saved over them; when a painted page has other
    /// margins, change the text boxes here.
    /// MCP: <c>return Game.Editor.DocumentWindowBuilder.Build();</c>
    /// </summary>
    public static class DocumentWindowBuilder
    {
        internal const string WindowPrefab = "Assets/_Game/Prefabs/UI/Inventory/DocumentWindow.prefab";
        private const string InventoryPrefab = "Assets/_Game/Prefabs/UI/Inventory/InventoryUI.prefab";
        private const string ActionsPrefab = "Assets/_Game/Prefabs/UI/Inventory/InventoryDetailActions.prefab";
        private const string Art = "Assets/_Game/Art/UI/Documents/UI_Document_";

        private const string ChalkMaterial = "Assets/_Game/Art/UI/Fonts/Schoolbell SDF Chalk.mat";
        private const string ChalkGrain = "Assets/_Game/Art/UI/Documents/T_ChalkGrain.png";

        /// <summary>Handwriting per <see cref="DocumentHand"/>: font file, its size and its line pitch, both against the 28 px of the page text.</summary>
        private static readonly (DocumentHand hand, string face, float scale, float pitch)[] Hands =
        {
            (DocumentHand.Neat, "NothingYouCouldDo", 1.1f, 1.4f),
            (DocumentHand.Rough, "ReenieBeanie", 1.45f, 1.4f),
            (DocumentHand.Warden, "LaBelleAurore", 1.25f, 1.35f),
            (DocumentHand.Clerk, "CedarvilleCursive", 1.05f, 1.25f),
            (DocumentHand.Chalk, "Schoolbell", 1.25f, 1.6f),
        };

        private const float ScrimAlpha = 0.78f;
        private const float PageRise = 32f;   // the page stands this far above the middle: room for the buttons
        private const float BarBottom = 26f, BarH = 48f;

        [MenuItem("Tools/UI/Build Document Window")]
        public static string Build()
        {
            var fonts = new TMP_FontAsset[Hands.Length];
            for (int i = 0; i < Hands.Length; i++)
            {
                fonts[i] = SlateFonts.EnsureHandFont(Hands[i].face);
                if (fonts[i] == null) return $"ERROR: the font {Hands[i].face} could not be built";
            }
            var chalk = EnsureChalk(fonts[System.Array.FindIndex(Hands, h => h.hand == DocumentHand.Chalk)]);
            if (chalk == null) return $"ERROR: {ChalkGrain} not found (run python Tools/UI/build_document_art.py)";
            foreach (DocumentLook look in System.Enum.GetValues(typeof(DocumentLook)))
            {
                string error = ImportArt(Art + look + ".png");
                if (error != null) return "ERROR: " + error;
            }
            foreach (string path in new[] { InventoryPrefab, ActionsPrefab })
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return "ERROR: " + path + " not found";

            BuildWindow(fonts, chalk);
            string read = AddReadButton();
            if (read != null) return "ERROR: " + read;
            var window = AssetDatabase.LoadAssetAtPath<GameObject>(WindowPrefab).GetComponent<DocumentWindowUI>();
            B.EditPrefab(InventoryPrefab, null, root =>
            {
                var so = new SerializedObject(root.GetComponent<InventoryUI>());
                B.Ref(so, "_documentWindowPrefab", window);
                so.ApplyModifiedPropertiesWithoutUndo();
            });
            AssetDatabase.SaveAssets();
            return "Document window built: DocumentWindow, Read button, InventoryUI wired";
        }

        private static string ImportArt(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return $"{path} not found (run python Tools/UI/build_document_art.py)";
            if (importer.textureType == TextureImporterType.Sprite && importer.mipmapEnabled
                && importer.textureCompression == TextureImporterCompression.CompressedHQ) return null;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true; // drawn larger than shown at 1080p
            importer.filterMode = FilterMode.Trilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return null;
        }

        /// <summary>The chalk letters' material: the font's own atlas, eaten by a grain. Made once; a hand tune survives.</summary>
        private static Material EnsureChalk(TMP_FontAsset font)
        {
            var importer = AssetImporter.GetAtPath(ChalkGrain) as TextureImporter;
            if (importer == null) return null;
            if (importer.wrapMode != TextureWrapMode.Repeat || !importer.alphaIsTransparency)
            {
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = true;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            var material = AssetDatabase.LoadAssetAtPath<Material>(ChalkMaterial);
            if (material != null) return material;
            material = new Material(font.material) { shader = Shader.Find("TextMeshPro/Distance Field") }; // the mobile one has no face texture
            material.SetTexture("_FaceTex", AssetDatabase.LoadAssetAtPath<Texture2D>(ChalkGrain));
            material.SetTextureScale("_FaceTex", new Vector2(2f, 1.5f));
            material.SetFloat("_FaceDilate", 0.12f);
            material.SetFloat("_OutlineSoftness", 0.08f);
            AssetDatabase.CreateAsset(material, ChalkMaterial);
            return material;
        }

        private static void BuildWindow(TMP_FontAsset[] fonts, Material chalk)
        {
            var hand = fonts[0];
            B.EditPrefab(WindowPrefab, "DocumentWindow", root =>
            {
                var rt = (RectTransform)root.transform;
                B.Stretch(rt, 0f);
                B.Flat(rt, UiSlate.WithAlpha(UiSlate.Scrim, ScrimAlpha)).raycastTarget = true; // a click beside the page closes
                B.Get<UiTextScaleGroup>(rt);
                var ui = B.Get<DocumentWindowUI>(rt);
                var so = new SerializedObject(ui);

                // Text boxes: x, y from the picture's top-left corner, width, height.
                var looks = so.FindProperty("_looks");
                looks.arraySize = 3;
                var sheet = Look(rt, looks, 0, DocumentLook.Sheet, new Vector2(720f, 920f), UiSlate.Ink, hand,
                    new Rect(92f, 88f, 536f, 744f));
                Look(rt, looks, 1, DocumentLook.Book, new Vector2(1400f, 900f), UiSlate.Ink, hand,
                    new Rect(100f, 90f, 520f, 720f), new Rect(780f, 90f, 520f, 720f));
                Look(rt, looks, 2, DocumentLook.Slate, new Vector2(720f, 900f), UiSlate.Chalk, hand,
                    new Rect(104f, 100f, 512f, 700f));
                sheet.gameObject.SetActive(true); // the preview look

                var hands = so.FindProperty("_hands");
                hands.arraySize = Hands.Length;
                for (int i = 0; i < Hands.Length; i++)
                {
                    var entry = hands.GetArrayElementAtIndex(i);
                    entry.FindPropertyRelative("Hand").intValue = (int)Hands[i].hand;
                    entry.FindPropertyRelative("Font").objectReferenceValue = fonts[i];
                    entry.FindPropertyRelative("Material").objectReferenceValue = Hands[i].hand == DocumentHand.Chalk ? chalk : null;
                    entry.FindPropertyRelative("Scale").floatValue = Hands[i].scale;
                    entry.FindPropertyRelative("LinePitch").floatValue = Hands[i].pitch;
                }

                var bar = B.Child(rt, "Bar");
                bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0.5f, 0f);
                bar.anchoredPosition = new Vector2(0f, BarBottom);
                bar.sizeDelta = new Vector2(760f, BarH);
                var catcher = B.Flat(bar, Color.clear);
                catcher.raycastTarget = true;
                var row = B.Get<HorizontalLayoutGroup>(bar);
                row.childAlignment = TextAnchor.MiddleCenter;
                row.childControlWidth = row.childControlHeight = true;
                row.childForceExpandWidth = row.childForceExpandHeight = false;

                var previous = T.BuildButton(bar, "PreviousButton", "Previous");
                var label = B.Child(bar, "PageLabel");
                var labelText = B.BodyText(label, UiSlate.Bone, TextAlignmentOptions.Center);
                labelText.overflowMode = TextOverflowModes.Overflow;
                labelText.text = "1 / 2";
                var labelLayout = B.Get<LayoutElement>(label);
                labelLayout.preferredWidth = labelLayout.minWidth = 100f;
                labelLayout.preferredHeight = labelLayout.minHeight = 40f;
                var next = T.BuildButton(bar, "NextButton", "Next");
                var use = T.BuildButton(bar, "UseButton", "Learn");
                var close = T.BuildButton(bar, "CloseButton", "Close");
                B.SkinActionButtons(bar.gameObject, greyDisabled: true);
                row.spacing = 10f;
                foreach (var button in new[] { previous, next, use, close })
                {
                    var word = (RectTransform)button.transform.Find("Text");
                    word.offsetMin = new Vector2(10f, 2f); // larger text sizes stay inside the outline
                    word.offsetMax = new Vector2(-10f, -2f);
                }

                so.FindProperty("_textSize").floatValue = 28f;
                B.Ref(so, "_bar", bar);
                B.Ref(so, "_previousButton", previous);
                B.Ref(so, "_nextButton", next);
                B.Ref(so, "_pageLabel", labelText);
                B.Ref(so, "_useButton", use);
                B.Ref(so, "_useLabel", use.GetComponentInChildren<TMP_Text>(true));
                B.Ref(so, "_closeButton", close);
                so.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        private static RectTransform Look(RectTransform root, SerializedProperty looks, int index, DocumentLook look, Vector2 size,
            Color ink, TMP_FontAsset hand, params Rect[] boxes)
        {
            var rt = B.Child(root, look.ToString());
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, PageRise);
            rt.sizeDelta = size;
            var image = B.Get<Image>(rt);
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + look + ".png");
            image.type = Image.Type.Simple;
            image.color = Color.white;
            image.raycastTarget = true;
            B.Get<UiTextScaleIgnore>(rt); // the window sizes the page text itself: it runs on to the next page, never shrinks

            var texts = new TMP_Text[2];
            for (int i = 0; i < boxes.Length; i++)
            {
                var box = B.Child(rt, i == 0 ? "Page" : "FacingPage");
                B.TopLeft(box, boxes[i].position, boxes[i].size);
                var text = B.BodyText(box, ink, TextAlignmentOptions.TopLeft);
                text.font = hand;
                text.fontSize = 28f;
                text.textWrappingMode = TextWrappingModes.Normal;
                text.overflowMode = TextOverflowModes.Page;
                text.richText = true;
                text.text = "";
                texts[i] = text;
            }

            var entry = looks.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("Look").intValue = (int)look;
            entry.FindPropertyRelative("Root").objectReferenceValue = rt;
            entry.FindPropertyRelative("Page").objectReferenceValue = texts[0];
            entry.FindPropertyRelative("FacingPage").objectReferenceValue = texts[1];
            rt.gameObject.SetActive(false);
            return rt;
        }

        /// <summary>The card's Read button: another instance of the prefab the Use button is made of.</summary>
        private static string AddReadButton()
        {
            string error = null;
            B.EditPrefab(ActionsPrefab, null, root =>
            {
                var use = root.transform.Find("UseButton");
                if (use == null) { error = "InventoryDetailActions.prefab has no UseButton"; return; }
                var read = root.transform.Find("ReadButton");
                if (read == null)
                {
                    var source = PrefabUtility.GetCorrespondingObjectFromSource(use.gameObject);
                    if (source == null) { error = "UseButton is no prefab instance"; return; }
                    read = ((GameObject)PrefabUtility.InstantiatePrefab(source, root.transform)).transform;
                    read.name = "ReadButton";
                }
                read.SetSiblingIndex(use.GetSiblingIndex() < read.GetSiblingIndex() ? use.GetSiblingIndex() : use.GetSiblingIndex() - 1);
                read.GetComponentInChildren<TMP_Text>(true).text = ItemContextMenuRules.READ;
                B.SkinActionButtons(root);
                var so = new SerializedObject(root.GetComponent<InventoryDetailActions>());
                B.Ref(so, "_readButton", read.GetComponent<Button>());
                so.ApplyModifiedPropertiesWithoutUndo();
            });
            return error;
        }
    }
}
