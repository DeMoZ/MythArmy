using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythArmy
{
    public class CampRankRowView : MonoBehaviour
    {
        [SerializeField] Image icon;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text thaiText;
        [SerializeField] TMP_Text rankText;
        [SerializeField] Button upgradeButton;
        [SerializeField] TMP_Text upgradeLabel;

        public void Bind(Action onUpgrade, Sprite sprite)
        {
            icon.sprite = sprite;
            upgradeButton.onClick.RemoveAllListeners();
            upgradeButton.onClick.AddListener(() => onUpgrade());
        }

        public void Refresh(RunController controller, GameUi ui, int tier)
        {
            var config = controller.Config;
            var meta = controller.Save.Meta;
            var rank = meta.Ranks[tier];
            nameText.text = MythArmyTexts.UnitName(ui.Loc, config.Units[tier]);
            thaiText.text = config.Units[tier].Thai;
            rankText.text = ui.Text(MythArmyTexts.CampRank, rank);
            var maxed = rank >= config.Meta.MaxRank;
            upgradeLabel.text = maxed
                ? ui.Text(MythArmyTexts.CampMax)
                : ui.Text(MythArmyTexts.CampUpgrade, MetaRules.RankCost(config.Meta, rank));
            upgradeButton.interactable = MetaRules.CanBuy(meta, config.Meta, tier);
        }
    }
}
