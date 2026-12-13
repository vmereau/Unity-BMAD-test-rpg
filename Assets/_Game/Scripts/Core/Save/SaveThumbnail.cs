using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Core
{
    /// <summary>
    /// The small picture each save carries (save row 27C, spec-esc-menu-save-load-slate-and-bone): the gameplay camera
    /// rendered into its own texture, so the open Esc menu, the HUD and world-space labels never end up in it, then stored
    /// as a base64 JPEG in <see cref="SaveMeta.thumbnail"/>. Never throws.
    /// </summary>
    public static class SaveThumbnail
    {
        private const string TAG = "[Save]";

        /// <summary>Stored size: twice the 112 × 63 well, so it stays sharp at 200 % UI scale.</summary>
        public const int WIDTH = 224, HEIGHT = 126;
        private const int SUPERSAMPLE = 2;
        private const int JPEG_QUALITY = 75;
        /// <summary>A 224×126 JPEG is ~10 KB of base64; anything far larger was not made by this game.</summary>
        public const int MAX_BASE64_LENGTH = 128 * 1024;

        /// <summary>Renders <paramref name="camera"/> and returns the base64 JPEG, or null (no camera, render error).</summary>
        public static string Capture(Camera camera)
        {
            if (camera == null) return null;

            RenderTexture big = null, small = null;
            Texture2D texture = null;
            RenderTexture previousActive = RenderTexture.active;
            RenderTexture previousTarget = camera.targetTexture;
            int previousMask = camera.cullingMask;
            List<Canvas> hiddenCanvases = null;
            try
            {
                big = RenderTexture.GetTemporary(WIDTH * SUPERSAMPLE, HEIGHT * SUPERSAMPLE, 24, RenderTextureFormat.ARGB32);
                small = RenderTexture.GetTemporary(WIDTH, HEIGHT, 0, RenderTextureFormat.ARGB32);

                int uiLayer = LayerMask.NameToLayer("UI");
                if (uiLayer >= 0) camera.cullingMask &= ~(1 << uiLayer);
                hiddenCanvases = HideWorldCanvases(); // entity name / health labels sit on the Default layer

                var request = new RenderPipeline.StandardRequest { destination = big };
                if (RenderPipeline.SupportsRenderRequest(camera, request))
                {
                    RenderPipeline.SubmitRenderRequest(camera, request);
                }
                else
                {
                    camera.targetTexture = big;
                    camera.Render();
                }

                Graphics.Blit(big, small); // bilinear downsample
                RenderTexture.active = small;
                texture = new Texture2D(WIDTH, HEIGHT, TextureFormat.RGB24, false);
                texture.ReadPixels(new Rect(0, 0, WIDTH, HEIGHT), 0, 0);
                texture.Apply(false);
                return Convert.ToBase64String(texture.EncodeToJPG(JPEG_QUALITY));
            }
            catch (Exception e)
            {
                GameLog.Warn(TAG, $"Save picture not captured: {e.Message}");
                return null;
            }
            finally
            {
                camera.cullingMask = previousMask;
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                if (hiddenCanvases != null) foreach (var canvas in hiddenCanvases) if (canvas != null) canvas.enabled = true;
                if (big != null) RenderTexture.ReleaseTemporary(big);
                if (small != null) RenderTexture.ReleaseTemporary(small);
                DestroyTexture(texture);
            }
        }

        /// <summary>Disables every enabled world-space canvas for the render; the caller re-enables the returned ones.</summary>
        private static List<Canvas> HideWorldCanvases()
        {
            var hidden = new List<Canvas>();
            foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!canvas.enabled || !canvas.isRootCanvas || canvas.renderMode != RenderMode.WorldSpace) continue;
                canvas.enabled = false;
                hidden.Add(canvas);
            }
            return hidden;
        }

        /// <summary>
        /// The picture of a save, or null when there is none or it does not decode (the row shows an empty well). The
        /// caller owns the texture and destroys it.
        /// </summary>
        public static Texture2D Decode(string base64)
        {
            if (string.IsNullOrEmpty(base64) || base64.Length > MAX_BASE64_LENGTH) return null;
            byte[] bytes;
            try { bytes = Convert.FromBase64String(base64); }
            catch (FormatException) { return null; }

            var texture = new Texture2D(2, 2, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp };
            if (bytes.Length > 0 && texture.LoadImage(bytes, true)
                && texture.width <= WIDTH * 2 && texture.height <= HEIGHT * 2) return texture; // not a picture this game made
            DestroyTexture(texture);
            return null;
        }

        /// <summary>Destroy that also works in edit mode (tests, layout previews).</summary>
        public static void DestroyTexture(Texture texture)
        {
            if (texture == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(texture);
            else UnityEngine.Object.DestroyImmediate(texture);
        }
    }
}
