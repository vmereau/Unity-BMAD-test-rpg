using System.Text;
using Game.Inventory;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Pure rules of the reading window (spec-readable-documents; <c>DocumentTextTests</c>): a document as one rich text
    /// whose pages TextMeshPro cuts (<c>TextOverflowModes.Page</c>), and the page-turning arithmetic. A "view" is what is
    /// seen at once: one page of a sheet or a slate, two of a book.
    /// </summary>
    public static class DocumentText
    {
        private const string PAGE_BREAK = "<page>";
        public const string LEARN = "Learn";
        public const string USE = "Use";

        /// <summary>Heading, pages (each on a new page) and signature. Empty pages are left out.</summary>
        public static string Compose(string heading, string[] pages, string signature)
        {
            var text = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(heading))
                text.Append("<align=center><size=130%>").Append(heading.Trim()).Append("</size></align>\n\n");
            bool first = true;
            if (pages != null)
            {
                foreach (string page in pages)
                {
                    if (string.IsNullOrWhiteSpace(page)) continue;
                    if (!first) text.Append(PAGE_BREAK);
                    text.Append(page.Replace("\r", "").Trim());
                    first = false;
                }
            }
            if (!string.IsNullOrWhiteSpace(signature))
                text.Append("\n\n<align=right>").Append(signature.Trim()).Append("</align>");
            return text.ToString();
        }

        public static string Compose(DocumentSO document) =>
            document == null ? "" : Compose(document.Heading, document.Pages, document.Signature);

        public static int PagesPerView(DocumentLook look) => look == DocumentLook.Book ? 2 : 1;

        public static int ViewCount(int pages, int perView) => Mathf.Max(1, (Mathf.Max(1, pages) + perView - 1) / perView);

        public static int ClampView(int view, int pages, int perView) => Mathf.Clamp(view, 0, ViewCount(pages, perView) - 1);

        /// <summary>First page (from 1, as <c>TMP_Text.pageToDisplay</c>) of a view.</summary>
        public static int FirstPage(int view, int perView) => view * perView + 1;

        /// <summary>The view holding <paramref name="page"/> (from 1).</summary>
        public static int ViewOf(int page, int perView) => Mathf.Max(0, page - 1) / perView;

        /// <summary>"2 / 5"; empty when everything is on one view.</summary>
        public static string PageLabel(int view, int pages, int perView)
        {
            int views = ViewCount(pages, perView);
            return views <= 1 ? "" : $"{view + 1} / {views}";
        }

        /// <summary>The word on the window's own button for an item that is also used: a recipe or a tome teaches.</summary>
        public static string UseVerb(UsableItemSO item) => item is RecipeItemSO || item is SkillItemSO ? LEARN : USE;
    }
}
