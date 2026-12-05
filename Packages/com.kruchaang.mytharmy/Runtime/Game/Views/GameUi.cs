using KruChaang.Games;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythArmy
{
    public class GameUi
    {
        public readonly IGameLocalization Loc;
        public readonly IGameTheme Theme;

        public GameUi(IGameLocalization loc, IGameTheme theme)
        {
            Loc = loc;
            Theme = theme;
        }

        public string Star
        {
            get
            {
                var font = Theme.Font;
                return font != null && font.HasCharacter('\u2605', true, true) ? "\u2605" : "*";
            }
        }

        public string Text(string key)
        {
            return MythArmyTexts.Get(Loc, key);
        }

        public string Text(string key, object a)
        {
            return MythArmyTexts.Format(Loc, key, a);
        }

        public string Text(string key, object a, object b)
        {
            return MythArmyTexts.Format(Loc, key, a, b);
        }

        public Color RoleColor(ThemeRole role)
        {
            switch (role)
            {
                case ThemeRole.Accent: return Theme.Accent;
                case ThemeRole.Surface: return Theme.Surface;
                case ThemeRole.Positive: return Theme.Positive;
                case ThemeRole.Negative: return Theme.Negative;
                default: return Theme.Text;
            }
        }

        public void Style(Transform root)
        {
            var texts = root.GetComponentsInChildren<TMP_Text>(true);
            for (var i = 0; i < texts.Length; i++)
            {
                var text = texts[i];
                var bold = (text.fontStyle & FontStyles.Bold) != 0;
                var font = bold && Theme.BoldFont != null ? Theme.BoldFont : Theme.Font;
                if (font != null)
                {
                    text.font = font;
                }

                if (text.GetComponent<ThemeColor>() == null)
                {
                    text.color = Theme.Text;
                }
            }

            var colors = root.GetComponentsInChildren<ThemeColor>(true);
            for (var i = 0; i < colors.Length; i++)
            {
                var graphic = colors[i].GetComponent<Graphic>();
                if (graphic != null)
                {
                    var color = colors[i].Role == ThemeRole.Fixed ? colors[i].Tint : RoleColor(colors[i].Role);
                    color.a *= colors[i].Alpha;
                    graphic.color = color;
                }
            }
        }
    }
}
