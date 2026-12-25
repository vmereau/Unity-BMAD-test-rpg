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
        private const char CELL = '|';
        private const string RULE = "---";
        private const int COLUMN = 22;      // width of every column but the first, in % of the page
        private const int DIGITS = 3;       // figures line up on their last digit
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
                    text.Append(Lines(page.Replace("\r", "").Trim()));
                    first = false;
                }
            }
            if (!string.IsNullOrWhiteSpace(signature))
                text.Append("\n\n<align=right>").Append(signature.Trim()).Append("</align>");
            return text.ToString();
        }

        /// <summary>A page's lines, its table rows set in columns; a rule goes under the row before it.</summary>
        private static string Lines(string page)
        {
            if (page.IndexOf(CELL) < 0) return page;
            string[] lines = page.Split('\n');
            var text = new StringBuilder();
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim() == RULE) continue;
                if (text.Length > 0) text.Append('\n');
                bool ruled = i + 1 < lines.Length && lines[i + 1].Trim() == RULE;
                text.Append(ruled ? "<u>" + Row(lines[i]) + "</u>" : Row(lines[i]));
            }
            return text.ToString();
        }

        /// <summary>"Bread | 5 |": the first cell on the left, the others in columns against the right edge.</summary>
        public static string Row(string line)
        {
            if (line.IndexOf(CELL) < 0) return line;
            string[] cells = line.Split(CELL);
            var row = new StringBuilder(cells[0].Trim());
            for (int i = 1; i < cells.Length; i++)
            {
                string cell = cells[i].Trim();
                if (cell.Length == 0) continue;
                row.Append("<pos=").Append(100 - (cells.Length - i) * COLUMN).Append("%>");
                if (int.TryParse(cell, out _)) row.Append("<mspace=0.55em>").Append(cell.PadLeft(DIGITS)).Append("</mspace>");
                else row.Append(cell);
            }
            return row.ToString();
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
