using UnityEngine;

namespace MythArmy
{
    public enum ThemeRole
    {
        Accent,
        Surface,
        Text,
        Positive,
        Negative,
        Fixed
    }

    public class ThemeColor : MonoBehaviour
    {
        public ThemeRole Role;
        public Color Tint = Color.white;
        [Range(0f, 1f)] public float Alpha = 1f;
    }
}
