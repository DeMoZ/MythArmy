using UnityEngine;

namespace MythArmy
{
    public interface IGameAudio
    {
        bool Muted { get; set; }
        void PlayOneShot(AudioClip clip);
    }
}
