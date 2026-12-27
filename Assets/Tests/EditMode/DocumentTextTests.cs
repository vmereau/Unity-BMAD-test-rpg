using System.Collections.Generic;
using System.Linq;
using Game.Inventory;
using Game.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>Readable items (spec-readable-documents): text composition, page turning, and the shipped documents in the window.</summary>
    public class DocumentTextTests
    {
        private const string WindowPrefab = "Assets/_Game/Prefabs/UI/Inventory/DocumentWindow.prefab";
        private const string DocumentsFolder = "Assets/_Game/Data/Items/Documents";
        private const string ItemsFolder = "Assets/_Game/Data/Items";

        private const float SLACK = 14f; // a swash letter leans a little out of its line; at 100 %, well inside the page margin

        private static IEnumerable<T> Assets<T>(string folder) where T : Object =>
            AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { folder })
                .Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g))).Where(a => a != null);

        // ── Composition ──────────────────────────────────────────────────────

        [Test]
        public void Compose_JoinsPagesWithBreaks_AndLeavesEmptyOnesOut()
        {
            Assert.AreEqual("one<page>two", DocumentText.Compose("", new[] { "one", " ", null, "two\r\n" }, ""));
        }

        [Test]
        public void Compose_PutsTheHeadingFirst_AndTheSignatureLast()
        {
            string text = DocumentText.Compose("Notice", new[] { "body" }, "Brossard");
            StringAssert.StartsWith("<align=center>", text);
            StringAssert.EndsWith("Brossard</align>", text);
            Assert.Less(text.IndexOf("Notice"), text.IndexOf("body"));
        }

        [Test]
        public void Compose_Nothing_IsEmpty()
        {
            Assert.AreEqual("", DocumentText.Compose(null, null, null));
            Assert.AreEqual("", DocumentText.Compose(null));
        }

        [Test]
        public void Row_SetsCellsInColumns_AndLinesUpTheFigures()
        {
            Assert.AreEqual("no table here", DocumentText.Row("no table here"));
            Assert.AreEqual("Bread<pos=56%><mspace=0.55em>  5</mspace>", DocumentText.Row("Bread | 5 |"));
            Assert.AreEqual("Work<pos=78%><mspace=0.55em>  3</mspace>", DocumentText.Row("Work | | 3"));
            Assert.AreEqual("Rusk<pos=56%>Cost<pos=78%>Paid", DocumentText.Row("Rusk | Cost | Paid"));
        }

        [Test]
        public void Compose_DrawsARuleUnderTheRowBeforeIt()
        {
            Assert.AreEqual("a<pos=78%>b\n<u>c<pos=78%>d</u>\ntext", DocumentText.Compose("", new[] { "a|b\nc|d\n---\ntext" }, ""));
        }

        // ── Page turning ─────────────────────────────────────────────────────

        [TestCase(0, 1, 1)]
        [TestCase(1, 1, 1)]
        [TestCase(3, 1, 3)]
        [TestCase(1, 2, 1)]
        [TestCase(2, 2, 1)]
        [TestCase(3, 2, 2)]
        public void ViewCount(int pages, int perView, int expected)
        {
            Assert.AreEqual(expected, DocumentText.ViewCount(pages, perView));
        }

        [Test]
        public void Turning_StopsAtBothEnds()
        {
            Assert.AreEqual(0, DocumentText.ClampView(-1, 5, 2));
            Assert.AreEqual(2, DocumentText.ClampView(9, 5, 2));
        }

        [Test]
        public void ViewOf_IsTheViewItsFirstPageOpens()
        {
            for (int perView = 1; perView <= 2; perView++)
                for (int view = 0; view < 4; view++)
                    Assert.AreEqual(view, DocumentText.ViewOf(DocumentText.FirstPage(view, perView), perView));
        }

        [Test]
        public void PageLabel_OnlyWhenThereIsSomethingToTurn()
        {
            Assert.AreEqual("", DocumentText.PageLabel(0, 2, 2));
            Assert.AreEqual("2 / 3", DocumentText.PageLabel(1, 3, 1));
        }

        [Test]
        public void EmptyDocument_IsNotReadable()
        {
            var item = ScriptableObject.CreateInstance<ItemSO>();
            var document = ScriptableObject.CreateInstance<DocumentSO>();
            try
            {
                Assert.IsFalse(item.IsReadable);
                item.document = document;
                document.EditorSet(DocumentLook.Sheet, "Heading", new[] { "  " }, "");
                Assert.IsFalse(item.IsReadable);
                document.EditorSet(DocumentLook.Sheet, "", new[] { "text" }, "");
                Assert.IsTrue(item.IsReadable);
            }
            finally
            {
                Object.DestroyImmediate(item);
                Object.DestroyImmediate(document);
            }
        }

        // ── Shipped data and prefab ──────────────────────────────────────────

        [Test]
        public void EveryDocument_IsUsedByAnItem_AndHasText()
        {
            var documents = Assets<DocumentSO>(DocumentsFolder).ToList();
            Assert.IsNotEmpty(documents);
            var used = new HashSet<DocumentSO>(Assets<ItemSO>(ItemsFolder).Select(i => i.document).Where(d => d != null));
            foreach (var document in documents)
            {
                Assert.IsTrue(document.HasText, $"{document.name} has no text");
                Assert.IsTrue(used.Contains(document), $"no item opens {document.name}");
            }
        }

        [Test]
        public void EveryRecipe_CanBeRead()
        {
            foreach (var recipe in Assets<RecipeItemSO>(ItemsFolder))
                Assert.IsTrue(recipe.IsReadable, $"{recipe.name} has no document");
        }

        [Test]
        public void EveryDocument_IsWrittenWithTheFontsGlyphs()
        {
            var window = AssetDatabase.LoadAssetAtPath<GameObject>(WindowPrefab);
            var hands = new SerializedObject(window.GetComponent<DocumentWindowUI>()).FindProperty("_hands");
            var fonts = Enumerable.Range(0, hands.arraySize).Select(i => hands.GetArrayElementAtIndex(i)).ToDictionary(
                h => (DocumentHand)h.FindPropertyRelative("Hand").intValue, h => (TMP_FontAsset)h.FindPropertyRelative("Font").objectReferenceValue);
            foreach (DocumentHand hand in System.Enum.GetValues(typeof(DocumentHand)))
                Assert.IsTrue(fonts.ContainsKey(hand) && fonts[hand] != null, $"the window has no font for {hand}");
            foreach (var document in Assets<DocumentSO>(DocumentsFolder))
            {
                var font = fonts[document.Hand];
                string plain = string.Join("", document.Pages) + document.Heading + document.Signature;
                foreach (char c in plain.Where(c => c != '\n' && c != '\r'))
                    Assert.IsTrue(font.HasCharacter(c), $"{document.name}: '{c}' is not in {font.name}");
            }
        }

        [TestCase(1f)]
        [TestCase(2f)]
        public void EveryDocument_ShowsAllItsTextOverItsPages(float textScale)
        {
            float slack = SLACK * textScale;
            var canvas = new GameObject("Canvas", typeof(Canvas));
            var window = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(WindowPrefab), canvas.transform);
            try
            {
                var ui = window.GetComponent<DocumentWindowUI>();
                foreach (var document in Assets<DocumentSO>(DocumentsFolder))
                {
                    ui.Paint(document, textScale);
                    Assert.GreaterOrEqual(ui.PageCount, document.Pages.Count(p => !string.IsNullOrWhiteSpace(p)), document.name);
                    // Turn through it as a reader does, and note every letter seen.
                    var seen = new HashSet<int>();
                    TMP_Text text = null;
                    for (int view = 0; view < DocumentText.ViewCount(ui.PageCount, DocumentText.PagesPerView(document.Look)); view++)
                    {
                        Assert.AreEqual(view, ui.View, document.name);
                        foreach (var page in window.GetComponentsInChildren<TMP_Text>(false).Where(t => t.name.EndsWith("Page") && t.enabled))
                        {
                            text = page;
                            page.ForceMeshUpdate(true);
                            int before = seen.Count;
                            Rect box = page.rectTransform.rect;
                            for (int i = 0; i < page.textInfo.characterCount; i++)
                            {
                                var c = page.textInfo.characterInfo[i];
                                if (!c.isVisible) continue;
                                string where = $"{document.name} at {textScale}: '{c.character}' ({i}, page {c.pageNumber + 1})";
                                Assert.IsTrue(seen.Add(i), where + " shown twice");
                                var previous = i > 0 ? page.textInfo.characterInfo[i - 1] : default;
                                if (i > 0 && previous.lineNumber == c.lineNumber && previous.pageNumber == c.pageNumber) // a cell must not run into the next column
                                    Assert.GreaterOrEqual(c.origin, previous.xAdvance - 1f, where + " drawn over the letter before it");
                                Assert.LessOrEqual(c.topRight.x, box.xMax + slack, where);
                                Assert.GreaterOrEqual(c.bottomLeft.x, box.xMin - slack, where);
                                Assert.LessOrEqual(c.topLeft.y, box.yMax + slack, where);
                                Assert.GreaterOrEqual(c.bottomLeft.y, box.yMin - slack, where);
                            }
                            Assert.Greater(seen.Count, before, $"{document.name} at {textScale}: blank page");
                        }
                        ui.Turn(1);
                    }
                    int letters = Enumerable.Range(0, text.textInfo.characterCount).Count(i => !char.IsWhiteSpace(text.textInfo.characterInfo[i].character));
                    Assert.AreEqual(letters, seen.Count, $"{document.name} at {textScale}: letters never shown");
                }
            }
            finally
            {
                Object.DestroyImmediate(canvas);
            }
        }
    }
}
