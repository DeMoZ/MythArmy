using TMPro;
using UnityEngine;

namespace MythArmy
{
    [CreateAssetMenu(fileName = "MythArmyTheme", menuName = "MythArmy/Theme")]
    public class GameTheme : ScriptableObject
    {
        public TMP_FontAsset Font;
        public TMP_FontAsset BoldFont;
        public Color Accent = new Color(0.20f, 0.55f, 0.95f);
        public Color Surface = new Color(0.95f, 0.95f, 0.95f);
        public Color Text = new Color(0.10f, 0.10f, 0.10f);
        public Color Positive = new Color(0.20f, 0.70f, 0.30f);
        public Color Negative = new Color(0.85f, 0.25f, 0.25f);
    }
}
