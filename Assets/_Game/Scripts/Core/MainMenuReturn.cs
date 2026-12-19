using Game.AI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Core
{
    /// <summary>
    /// Leaves a running game for the start menu (death screen "Quit to main menu"). <c>MainMenu</c> loads Single (Core
    /// and the region unload); once it has loaded, the two <c>DontDestroyOnLoad</c> singletons (<see cref="SaveSystem"/>,
    /// <see cref="WorldStateManager"/>) are destroyed rather than reset, so the next Core boot builds them fresh exactly as
    /// a launch does, and the play-session statics are cleared. Doing both after the load means the region's own
    /// <c>OnDisable</c> / <c>OnDestroy</c> still find the managers, and anything they write to a session static is cleared too.
    /// </summary>
    public static class MainMenuReturn
    {
        private const string TAG = "[Session]";

        private static bool s_returning;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            s_returning = false;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        /// <summary>Loads the start menu, then destroys the persistent managers and clears the session statics.</summary>
        public static void Go()
        {
            if (s_returning) return; // a second activation in the same frame (click + Submit)
            s_returning = true;
            GameLog.Info(TAG, "Returning to the main menu");
            Time.timeScale = 1f;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            SceneManager.LoadScene(GameConstants.MAIN_MENU_SCENE_NAME, LoadSceneMode.Single);
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != GameConstants.MAIN_MENU_SCENE_NAME) return;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (SaveSystem.Instance != null) Object.Destroy(SaveSystem.Instance.gameObject);
            if (WorldStateManager.Instance != null) Object.Destroy(WorldStateManager.Instance.gameObject);
            ResetSession();
            s_returning = false;
        }

        /// <summary>
        /// Clears the statics that hold one play session's state (save blockers, fight-record participants, the start-menu hand-off, stolen goods,
        /// attack tokens, theft claims). Id counters and warn-once sets keep running: harmless across sessions.
        /// Session reset exception to the event-channel rule: these registries are static classes with no
        /// <c>OnEnable</c> to subscribe from.
        /// </summary>
        public static void ResetSession()
        {
            SaveSystem.ClearSaveBlockers();
            FightRecord.Clear();
            GameSession.Reset();
            StolenGoodsLedger.ClearAll();
            AttackTokenRegistry.Reset();
            TheftPursuitRegistry.ResetOnPlay();
        }
    }
}
