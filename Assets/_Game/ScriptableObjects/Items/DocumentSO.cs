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

    /// <summary>Whose handwriting a document is in; the window holds a font for each. Saved in assets as an int: append only.</summary>
    public enum DocumentHand
    {
        /// <summary>Someone who takes care over it: Aldo, Tonio.</summary>
        Neat = 0,
        /// <summary>Someone who scrawls: Rainer, the guard.</summary>
        Rough = 1,
        /// <summary>Brossard.</summary>
        Warden = 2,
        /// <summary>The Company's clerk: ledgers and bills.</summary>
        Clerk = 3,
        /// <summary>Chalk, on slate or on paper: Rocco.</summary>
        Chalk = 4,
    }

    /// <summary>
    /// The text of something the player can read (spec-readable-documents). An item names its document in
    /// <see cref="ItemSO.document"/>; the reading window (<c>DocumentWindowUI</c>) shows it. Reading changes nothing in the world.
    /// </summary>
    [CreateAssetMenu(menuName = "Items/Document", fileName = "Document_")]
    public class DocumentSO : ScriptableObject
    {
        [SerializeField] private DocumentLook _look;
        [SerializeField] private DocumentHand _hand;
        [Tooltip("Larger, centred, at the top of the first page. Empty: none.")]
        [SerializeField] private string _heading;
        [Tooltip("One entry starts one page. A text too long for its page runs on to the next by itself.\n" +
                 "Table: 'Bread | 5 |' is a row, its cells in columns; a line of --- draws a rule under the row above.")]
        [SerializeField, TextArea(4, 16)] private string[] _pages;
        [Tooltip("On the right, under the last line. Empty: none.")]
        [SerializeField] private string _signature;

        public DocumentLook Look => _look;
        public DocumentHand Hand => _hand;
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
        public void EditorSet(DocumentLook look, string heading, string[] pages, string signature,
            DocumentHand hand = DocumentHand.Neat)
        {
            _look = look;
            _hand = hand;
            _heading = heading;
            _pages = pages;
            _signature = signature;
        }
#endif
    }
}
