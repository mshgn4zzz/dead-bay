using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace DeadBay.Editor.QA
{
    public static class DeadBaySmokeCapture
    {
        private const int Width = 1280;
        private const int Height = 720;
        private const int DepthBits = 24;

        public static void Write(Camera camera, string path)
        {
            RenderTexture target = RenderTexture.GetTemporary(Width, Height, DepthBits, RenderTextureFormat.ARGB32);
            Texture2D image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            RenderTexture previousTarget = RenderTexture.active;
            RenderTexture previousCameraTarget = camera.targetTexture;
            camera.targetTexture = target;
            Dictionary<Canvas, float> overlays = MoveOverlaysToCamera(camera);

            try
            {
                RenderPipeline.StandardRequest request = new RenderPipeline.StandardRequest();
                request.destination = target;
                if (RenderPipeline.SupportsRenderRequest(camera, request) == false)
                {
                    throw new InvalidOperationException("URP camera capture requires a graphics device.");
                }

                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                Validate(image, path);
                File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                RestoreOverlays(overlays);
                camera.targetTexture = previousCameraTarget;
                RenderTexture.active = previousTarget;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(image);
            }
        }

        private static Dictionary<Canvas, float> MoveOverlaysToCamera(Camera camera)
        {
            Dictionary<Canvas, float> overlays = new Dictionary<Canvas, float>();
            Canvas[] canvases = Object.FindObjectsByType<Canvas>();
            foreach (Canvas canvas in canvases)
            {
                if (canvas.isRootCanvas == false || canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                {
                    continue;
                }

                overlays.Add(canvas, canvas.planeDistance);
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = camera.nearClipPlane + 0.1f;
            }

            Canvas.ForceUpdateCanvases();
            return overlays;
        }

        private static void RestoreOverlays(Dictionary<Canvas, float> overlays)
        {
            foreach (KeyValuePair<Canvas, float> overlay in overlays)
            {
                Canvas canvas = overlay.Key;
                canvas.planeDistance = overlay.Value;
                canvas.worldCamera = null;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }
        }

        private static void Validate(Texture2D image, string path)
        {
            Color32[] pixels = image.GetPixels32();
            int visiblePixels = 0;
            int magentaPixels = 0;
            foreach (Color32 pixel in pixels)
            {
                if (pixel.r > 15 || pixel.g > 15 || pixel.b > 15)
                {
                    visiblePixels++;
                }

                if (pixel.r > 175 && pixel.b > 175 && pixel.g < 30)
                {
                    magentaPixels++;
                }
            }

            if (visiblePixels < pixels.Length / 500 || magentaPixels > pixels.Length / 200)
            {
                string filename = Path.GetFileName(path);
                throw new InvalidOperationException($"Invalid URP frame {filename}: " +
                    $"{visiblePixels} visible and {magentaPixels} magenta pixels out of {pixels.Length}.");
            }
        }
    }
}
