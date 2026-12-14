using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Esc ownership for small overlays (the item context menu, the split-stack card): every <c>UI.Cancel</c> listener
    /// fires on the same press, in no fixed order. An overlay <see cref="Push"/>es while open and closes itself on Esc;
    /// the screens under it (hub tabs, container, trade) skip a press while <see cref="Blocks"/> — an overlay is open,
    /// or one closed during this frame (its own handler ran first).
    /// </summary>
    public static class UiCancelGuard
    {
        private static int _open;
        private static int _releasedFrame = -1;

        public static bool Blocks => _open > 0 || _releasedFrame == Time.frameCount;

        public static void Push() => _open++;

        public static void Pop()
        {
            if (_open > 0) _open--;
            _releasedFrame = Time.frameCount;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _open = 0;
            _releasedFrame = -1;
        }
    }
}
