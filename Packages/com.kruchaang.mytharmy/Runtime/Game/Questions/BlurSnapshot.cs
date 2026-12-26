using System;
using System.Threading;
using UnityEngine;

namespace MythArmy
{
    public class BlurSnapshot : IDisposable
    {
        const int Downsample = 4;

        RenderTexture blurred;
        bool disposed;

        public Texture Texture => blurred;

        public async Awaitable<bool> CaptureAsync(CancellationToken ct = default)
        {
            if (disposed || Screen.width <= 0 || Screen.height <= 0)
            {
                return false;
            }

            var material = Resources.Load<Material>("UIBlur");
            if (material == null)
            {
                return false;
            }

            try
            {
                await Awaitable.EndOfFrameAsync(ct);
                if (disposed || ct.IsCancellationRequested)
                {
                    return false;
                }

                var width = Mathf.Max(1, Screen.width / Downsample);
                var height = Mathf.Max(1, Screen.height / Downsample);
                var source = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.Default);
                try
                {
                    ScreenCapture.CaptureScreenshotIntoRenderTexture(source);
                    Release();
                    blurred = new RenderTexture(width, height, 0, RenderTextureFormat.Default);
                    Graphics.Blit(source, blurred, material);
                    return true;
                }
                finally
                {
                    RenderTexture.ReleaseTemporary(source);
                }
            }
            catch (OperationCanceledException)
            {
                return false;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"BlurSnapshot failed: {exception.Message}");
                return false;
            }
        }

        public void Dispose()
        {
            disposed = true;
            Release();
        }

        void Release()
        {
            if (blurred != null)
            {
                blurred.Release();
                UnityEngine.Object.Destroy(blurred);
                blurred = null;
            }
        }
    }
}
