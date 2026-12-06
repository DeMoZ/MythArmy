using UnityEngine;

namespace MythArmy
{
    public interface IGameAudio
    {
        bool Muted { get; }
        void PlayOneShot(AudioClip clip);
    }
}
