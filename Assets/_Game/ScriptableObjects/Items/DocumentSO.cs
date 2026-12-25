using UnityEngine;

namespace Game.Inventory
{
    /// <summary>What a document looks like once open. Saved in assets as an int: append only.</summary>
    public enum DocumentLook
    {
        /// <summary>One sheet of paper: notes, notices, recipes, slips.</summary>
        Sheet = 0,
        /// <summary>An open book: two facing pages.</summary>
        Book = 1,
        /// <summary>A slate board, written in chalk.</summary>
        Slate = 2,
    }

    /// <summary>
    /// The text of something the player can read (spec-readable-documents). An item names its document in
    /// <see cref="ItemSO.document"/>; the reading window (<c>DocumentWindowUI</c>) shows it. Reading changes nothing in the world.
    /// </summary>
    [CreateAssetMenu(menuName = "Items/Document", fileName = "Document_")]
    public class DocumentSO : ScriptableObject
    {
        [SerializeField] private DocumentLook _look;
        [Tooltip("Larger, centred, at the top of the first page. Empty: none.")]
        [SerializeField] private string _heading;
        [Tooltip("One entry starts one page. A text too long for its page runs on to the next by itself.")]
        [SerializeField, TextArea(4, 16)] private string[] _pages;
        [Tooltip("On the right, under the last line. Empty: none.")]
        [SerializeField] private string _signature;

        public DocumentLook Look => _look;
        public string Heading => _heading;
        public string[] Pages => _pages;
        public string Signature => _signature;

        /// <summary>False for an empty document: nothing to open.</summary>
        public bool HasText
        {
            get
            {
                if (_pages == null) return false;
                foreach (string page in _pages)
                    if (!string.IsNullOrWhiteSpace(page)) return true;
                return false;
            }
        }

#if UNITY_EDITOR
        /// <summary>Editor tools and tests only.</summary>
        public void EditorSet(DocumentLook look, string heading, string[] pages, string signature)
        {
            _look = look;
            _heading = heading;
            _pages = pages;
            _signature = signature;
        }
#endif
    }
}
