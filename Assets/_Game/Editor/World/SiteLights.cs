using Game.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Game.Editor.World
{
    /// <summary>Shared settings for the point lights the site builders place (fires, braziers, lanterns).</summary>
    public static class SiteLights
    {
        /// <summary>
        /// Shadowed site lights render at the Medium tier (512 px per cube face). At the default High tier (1024 px)
        /// a few point lights in view overflow the additional-lights shadow atlas and URP drops every shadow map in
        /// the frame to a quarter of its size ("Reduced additional punctual light shadows resolution...").
        /// Set through the serialized field: URP's property setter throws outside Play mode.
        /// </summary>
        public static void UseSiteShadowTier(Light light)
        {
            if (light == null || light.shadows == LightShadows.None) return;
            var data = new SerializedObject(light.GetUniversalAdditionalLightData());
            data.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue =
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Puts out a lamp of a closed underground room while the camera is above it (<see cref="BuriedLight"/>): its shadows
        /// draw all the camp over it. Heights are in the prefab's frame.
        /// </summary>
        /// <param name="eyeBottom">Also put it out while the camera is lower than this (a room on a level above another).</param>
        public static void Bury(Light light, float lightHeight, float eyeTop, float? eyeBottom = null)
        {
            var so = new SerializedObject(light.gameObject.AddComponent<BuriedLight>());
            so.FindProperty("_light").objectReferenceValue = light;
            so.FindProperty("_reachUp").floatValue = eyeTop - lightHeight;
            if (eyeBottom.HasValue) so.FindProperty("_reachDown").floatValue = lightHeight - eyeBottom.Value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
