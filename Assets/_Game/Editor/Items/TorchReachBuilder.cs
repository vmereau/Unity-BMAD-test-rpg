using System;
using Game.Inventory;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// The held torch's light shape: a point light falls off so fast that lighting the ground at 7 m with a plain one burns the
    /// ground at the feet. This light is as strong as before straight down and <see cref="GAIN"/> times stronger toward the far
    /// ground, through a cookie (a cubemap read by direction, up = world up: <see cref="TorchLight"/> keeps the light upright).
    /// Change a value here, then run the menu: it writes the cookie, and the intensity, range and cookie of the torch prefab.
    /// </summary>
    public static class TorchReachBuilder
    {
        public const string PREFAB = "Assets/_Game/Prefabs/Items/Torch/Torch_Visual.prefab";
        public const string COOKIE = "Assets/_Game/Prefabs/Items/Torch/Torch_Reach.asset";

        /// <summary>Light at the feet (the intensity of a plain torch), and how much more goes toward the far ground.</summary>
        public const float NEAR_INTENSITY = 6f, GAIN = 8f, RANGE = 22f;

        // Ground distance over light height: unchanged up to 1 (2 m from the feet), full from 3.5 (7 m).
        private const float NEAR = 1f, FAR = 3.5f;
        // Degrees from the horizon: the gain leaves between them, so that walls and ceilings close by don't turn white.
        private const float FULL_BELOW = -6f, GONE_ABOVE = 32f;
        private const int SIZE = 32;

        [MenuItem("Tools/Items/Build Torch Reach")]
        public static void Build()
        {
            var cookie = AssetDatabase.LoadAssetAtPath<Cubemap>(COOKIE);
            if (cookie == null)
            {
                cookie = new Cubemap(SIZE, TextureFormat.RGBA32, false, true) { name = "Torch_Reach" };
                AssetDatabase.CreateAsset(cookie, COOKIE);
            }
            var pixels = new Color[SIZE * SIZE];
            foreach (CubemapFace face in new[] { CubemapFace.PositiveX, CubemapFace.NegativeX, CubemapFace.PositiveY,
                         CubemapFace.NegativeY, CubemapFace.PositiveZ, CubemapFace.NegativeZ })
            {
                for (int y = 0; y < SIZE; y++)
                    for (int x = 0; x < SIZE; x++)
                    {
                        float share = Gain(Direction(face, (x + 0.5f) / SIZE * 2f - 1f, (y + 0.5f) / SIZE * 2f - 1f)) / GAIN;
                        pixels[y * SIZE + x] = new Color(share, share, share, share);
                    }
                cookie.SetPixels(pixels, face);
            }
            cookie.wrapMode = TextureWrapMode.Clamp;
            cookie.Apply(false);
            EditorUtility.SetDirty(cookie);

            GameObject root = PrefabUtility.LoadPrefabContents(PREFAB);
            try
            {
                var light = root.GetComponentInChildren<TorchLight>(true).GetComponentInChildren<Light>(true);
                light.intensity = NEAR_INTENSITY * GAIN;
                light.range = RANGE;
                light.cookie = cookie;
                PrefabUtility.SaveAsPrefabAsset(root, PREFAB);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[TorchReach] {COOKIE}: x{GAIN} toward the far ground, range {RANGE} m");
        }

        /// <summary>Strength of the light along a direction from the flame, 1 = as at the feet.</summary>
        public static float Gain(Vector3 direction)
        {
            direction.Normalize();
            float flat = new Vector2(direction.x, direction.z).magnitude;
            float elevation = Mathf.Asin(Mathf.Clamp(direction.y, -1f, 1f)) * Mathf.Rad2Deg;
            float far = direction.y < 0f ? Mathf.InverseLerp(NEAR, FAR, flat / -direction.y) : 1f;
            float high = Mathf.InverseLerp(FULL_BELOW, GONE_ABOVE, elevation);
            return Mathf.Lerp(1f, GAIN, Mathf.SmoothStep(0f, 1f, far) * Mathf.SmoothStep(1f, 0f, high));
        }

        // A cubemap face's texel, u and v from -1 to 1, v down.
        private static Vector3 Direction(CubemapFace face, float u, float v) => face switch
        {
            CubemapFace.PositiveX => new Vector3(1f, -v, -u),
            CubemapFace.NegativeX => new Vector3(-1f, -v, u),
            CubemapFace.PositiveY => new Vector3(u, 1f, v),
            CubemapFace.NegativeY => new Vector3(u, -1f, -v),
            CubemapFace.PositiveZ => new Vector3(u, -v, 1f),
            CubemapFace.NegativeZ => new Vector3(-u, -v, -1f),
            _ => throw new ArgumentOutOfRangeException(nameof(face)),
        };
    }
}
