using System;
using UnityEngine;

namespace MythArmy
{
    public class LocalAudio : IGameAudio, IDisposable
    {
        GameObject host;

        public bool Muted { get; set; }
        public int PlayCount { get; private set; }
        public AudioSource Source { get; private set; }

        public void PlayOneShot(AudioClip clip)
        {
            PlayCount++;
            if (Muted || clip == null)
            {
                return;
            }

            if (Source == null)
            {
                host = new GameObject("LocalAudio") { hideFlags = HideFlags.HideAndDontSave };
                Source = host.AddComponent<AudioSource>();
                Source.spatialBlend = 0f;
            }

            Source.PlayOneShot(clip);
        }

        public void Dispose()
        {
            if (host != null)
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }
    }
}
