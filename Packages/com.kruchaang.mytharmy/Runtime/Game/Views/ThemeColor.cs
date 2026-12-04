using UnityEngine;

namespace MythArmy
{
    public enum ThemeRole
    {
        Accent,
        Surface,
        Text,
        Positive,
        Negative
    }

    public class ThemeColor : MonoBehaviour
    {
        public ThemeRole Role;
        [Range(0f, 1f)] public float Alpha = 1f;
    }
}
