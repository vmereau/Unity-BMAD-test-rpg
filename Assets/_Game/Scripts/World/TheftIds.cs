using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// <b>Static.</b> The one theft incident counter, shared by <see cref="InteractionSystem"/> (owned objects) and
    /// <c>PlayerPickpocket</c> (spec-pickpocket-core) so incident ids never collide. Reset on play-mode enter.
    /// </summary>
    public static class TheftIds
    {
        private static int s_next;

        public static int Next() => ++s_next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => s_next = 0;
    }
}
