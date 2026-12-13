using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// The 100 % font settings of one TMP text, added at runtime by <see cref="UiTextScaleGroup"/> the first time it
    /// scales the text (never authored, never saved in a prefab). It lives on the text's GameObject so a clone of a
    /// scaled template keeps the true base instead of taking its scaled size as the base.
    /// </summary>
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    public class UiTextBase : MonoBehaviour
    {
        public float Size;
        public bool AutoSize;
        public float Min;
        public float Max;
    }
}
