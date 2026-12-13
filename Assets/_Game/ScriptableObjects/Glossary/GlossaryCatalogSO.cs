using System.Collections.Generic;
using UnityEngine;

namespace Game.Glossary
{
    /// <summary>
    /// Every Glossary entry, in display order (spec-glossary-tab): a group heading appears where its first entry is, and
    /// rows keep this order under it. Referenced by the Glossary tab (<c>GlossaryUI</c>).
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Glossary/Catalog", fileName = "GlossaryCatalog")]
    public class GlossaryCatalogSO : ScriptableObject
    {
        [SerializeField] private List<GlossaryEntrySO> _people = new();
        [SerializeField] private List<GlossaryEntrySO> _places = new();

        public IReadOnlyList<GlossaryEntrySO> People => _people;
        public IReadOnlyList<GlossaryEntrySO> Places => _places;

        public IReadOnlyList<GlossaryEntrySO> Entries(GlossaryKind kind) => kind == GlossaryKind.Person ? _people : _places;
    }
}
