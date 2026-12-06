using UnityEngine;

namespace MythArmy
{
    public class LocalAudio : IGameAudio
    {
        public bool Muted { get; set; }
        public int PlayCount { get; private set; }

        public void PlayOneShot(AudioClip clip)
        {
            PlayCount++;
            if (!Muted && clip != null)
            {
                AudioSource.PlayClipAtPoint(clip, Vector3.zero);
            }
        }
    }
}
