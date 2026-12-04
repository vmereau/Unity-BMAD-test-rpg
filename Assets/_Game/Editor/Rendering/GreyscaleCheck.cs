using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game.Editor.Rendering
{
    /// <summary>
    /// <c>Tools/Rendering/Greyscale Check</c> (spec-in-engine-look-foundation): toggles a temporary global Volume
    /// (saturation −100, priority 100, above every scene Volume and the parry pulse) so a view can be judged in values
    /// only — ART_DIRECTION → In-Engine Look → Readable values. Only saturation is overridden, so the scene's exposure and
    /// contrast still apply. The Volume is never saved (<c>DontSave</c>), is not destroyed by scene loads, and is found by
    /// name, so the check stays on across scenes, Play and domain reloads until toggled off.
    /// </summary>
    public static class GreyscaleCheck
    {
        private const string MENU_PATH = "Tools/Rendering/Greyscale Check";
        private const string VOLUME_NAME = "~GreyscaleCheck (editor only)";
        private const float PRIORITY = 100f;
        private const float SATURATION = -100f;
        private const int MAX_REMOVALS = 8; // guards the removal loop if an object can't be destroyed

        [MenuItem(MENU_PATH)]
        private static void Toggle()
        {
            Volume existing = Find();
            if (existing == null)
            {
                Create();
            }
            else
            {
                // Remove every copy, in case an older build of this tool left more than one.
                for (int i = 0; i < MAX_REMOVALS && existing != null; i++, existing = Find())
                    Remove(existing);
            }
            SceneView.RepaintAll();
        }

        [MenuItem(MENU_PATH, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(MENU_PATH, Find() != null);
            return true;
        }

        private static void Create()
        {
            var go = new GameObject(VOLUME_NAME) { hideFlags = HideFlags.DontSave };
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = PRIORITY;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.hideFlags = HideFlags.DontSave;
            // false = no parameter overridden by default: only saturation, or the check would reset exposure / contrast.
            var colour = profile.Add<ColorAdjustments>(false);
            colour.saturation.Override(SATURATION);
            volume.sharedProfile = profile;
        }

        private static void Remove(Volume volume)
        {
            VolumeProfile profile = volume.sharedProfile;
            if (profile != null && !EditorUtility.IsPersistent(profile))
            {
                foreach (VolumeComponent component in profile.components)
                    if (component != null) Object.DestroyImmediate(component);
                Object.DestroyImmediate(profile);
            }
            Object.DestroyImmediate(volume.gameObject);
        }

        // FindObjectsOfTypeAll, not FindObjectsByType: a DontSave object created in Play mode belongs to no scene, and
        // FindObjectsByType only sees scene objects (the toggle then stacked a second Volume instead of removing it).
        private static Volume Find()
        {
            foreach (Volume volume in Resources.FindObjectsOfTypeAll<Volume>())
                if (volume != null && volume.name == VOLUME_NAME && !EditorUtility.IsPersistent(volume)) return volume;
            return null;
        }
    }
}
