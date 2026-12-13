using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Marker: text under this object does not follow the text-size setting (bark subtitles, which get their own size
    /// setting, UX 37B). Every <see cref="UiTextScaleGroup"/> under it stays inert.
    /// </summary>
    [DisallowMultipleComponent]
    public class UiTextScaleIgnore : MonoBehaviour
    {
    }
}
