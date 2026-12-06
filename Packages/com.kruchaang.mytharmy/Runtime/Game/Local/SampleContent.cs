using UnityEngine;

namespace MythArmy
{
    [CreateAssetMenu(fileName = "SampleContent", menuName = "MythArmy/Sample Content")]
    public class SampleContent : ScriptableObject
    {
        public TextAsset Base;
        public TextAsset Progress;
        public string[] MediaPaths;
        public AudioClip[] Clips;

        public AudioClip Clip(string mediaPath)
        {
            var index = System.Array.IndexOf(MediaPaths, mediaPath);
            return index >= 0 ? Clips[index] : null;
        }
    }
}
