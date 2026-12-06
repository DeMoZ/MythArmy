using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythArmy
{
    public class UnitRowView : MonoBehaviour
    {
        [SerializeField] Image icon;
        [SerializeField] TMP_Text levelBadge;
        [SerializeField] GameObject levelBadgeRoot;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text thaiText;
        [SerializeField] TMP_Text taskText;
        [SerializeField] TMP_Text starsText;
        [SerializeField] GameObject progressRoot;
        [SerializeField] Image progressFill;
        [SerializeField] TMP_Text rateText;
        [SerializeField] TMP_Text damageText;
        [SerializeField] TMP_Text rankText;
        [SerializeField] Image[] pips;
        [SerializeField] Button answerButton;
        [SerializeField] TMP_Text answerLabel;
        [SerializeField] GameObject lockIcon;
        [SerializeField] GameObject lockedBadge;
        [SerializeField] GameObject rankChip;
        [SerializeField] GameObject reasonRoot;
        [SerializeField] TMP_Text reasonText;
        [SerializeField] CanvasGroup group;

        RunController controller;
        GameUi ui;
        int tier;

        public int Tier
        {
            get { return tier; }
        }

        public Image Icon
        {
            get { return icon; }
        }

        public void Bind(RunController controller, GameUi ui, int tier, Action<int> onAnswer)
        {
            this.controller = controller;
            this.ui = ui;
            this.tier = tier;
            ui.Style(transform);
            answerButton.onClick.RemoveAllListeners();
            answerButton.onClick.AddListener(() => onAnswer(this.tier));
            Refresh();
        }

        public void Refresh()
        {
            var config = controller.Config;
            var run = controller.Save.Run;
            var level = run.UnitLevels[tier];
            var rank = controller.Save.Meta.Ranks[tier];
            var unit = config.Units[tier];
            var row = controller.GetRow(tier);
            nameText.text = MythArmyTexts.UnitName(ui.Loc, unit);
            thaiText.text = unit.Thai;
            taskText.text = ui.Text(MythArmyTexts.TaskKey(tier));
            levelBadge.text = level > 0 ? ui.Text(MythArmyTexts.UnitLevel, level) : "-";
            levelBadgeRoot.SetActive(level > 0);
            var stars = Stats.Stars(config.Battle, level);
            starsText.text = $"{ui.Star} {stars}";
            var every = Math.Max(1, config.Battle.StarEvery);
            progressFill.fillAmount = level > 0 ? (level % every) / (float)every : 0f;
            var rate = Stats.UnitRate(unit, config.Battle, level);
            var damage = Stats.UnitDamage(unit, config.Battle, config.Meta, level, rank);
            rateText.text = ui.Text(MythArmyTexts.UnitsPerSecond, rate.ToString("0.#", CultureInfo.InvariantCulture));
            damageText.text = ui.Text(MythArmyTexts.Damage, damage.ToString("0.#", CultureInfo.InvariantCulture));
            rankText.text = rank > 0 ? ui.Text(MythArmyTexts.CampRank, rank) : string.Empty;
            for (var i = 0; i < pips.Length; i++)
            {
                pips[i].enabled = i < rank;
            }

            var available = row.Status != RowStatus.Locked;
            progressRoot.SetActive(row.Status == RowStatus.Available);
            rateText.gameObject.SetActive(level > 0);
            damageText.gameObject.SetActive(level > 0);
            var tappable = available || row.Reason == LockReason.NoContent;
            answerButton.gameObject.SetActive(tappable);
            answerLabel.text = ui.Text(MythArmyTexts.ButtonAnswer);
            answerLabel.gameObject.SetActive(tappable);
            lockedBadge.SetActive(row.Status == RowStatus.Locked);
            rankChip.SetActive(rank > 0);
            lockIcon.SetActive(row.Status == RowStatus.Capped);
            var showReason = !available || row.Status == RowStatus.Capped;
            reasonText.gameObject.SetActive(showReason);
            reasonRoot.SetActive(showReason);
            reasonText.text = ReasonOf(row, config);
            group.alpha = available ? 1f : 0.6f;
        }

        string ReasonOf(RowState row, MythArmyConfig config)
        {
            switch (row.Reason)
            {
                case LockReason.PreviousLevel:
                    return ui.Text(MythArmyTexts.LockedPreviousLevel, row.RequiredLevel,
                        MythArmyTexts.UnitName(ui.Loc, config.Units[row.PreviousTier]));
                case LockReason.NeedsPlayedWords:
                    return ui.Text(MythArmyTexts.LockedNeedsWords);
                case LockReason.NeedsPlayedSentences:
                    return ui.Text(MythArmyTexts.LockedNeedsSentences, row.MinWords);
                case LockReason.Unsupported:
                    return ui.Text(MythArmyTexts.LockedUnsupported);
                case LockReason.NoContent:
                    return ui.Text(MythArmyTexts.LockedNoContent);
                default:
                    return row.Status == RowStatus.Capped ? ui.Text(MythArmyTexts.LockedCap) : string.Empty;
            }
        }
    }
}
