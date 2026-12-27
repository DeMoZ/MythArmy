using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythArmy
{
    public class CampView : PanelView
    {
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text pointsText;
        [SerializeField] Button backButton;
        [SerializeField] TMP_Text backLabel;
        [SerializeField] Transform ranksRoot;
        [SerializeField] CampRankRowView rankTemplate;
        [SerializeField] Sprite[] unitIcons;
        [SerializeField] TMP_Text achievementsTitle;
        [SerializeField] Transform achievementsRoot;
        [SerializeField] CampAchievementRowView achievementTemplate;
        [SerializeField] GameObject footerRoot;
        [SerializeField] Button accountButton;
        [SerializeField] TMP_Text accountLabel;

        CampRankRowView[] rankRows;
        CampAchievementRowView[] achievementRows;

        public void Bind(RunController controller, GameUi ui, Action onBack)
        {
            rankTemplate.gameObject.SetActive(false);
            achievementTemplate.gameObject.SetActive(false);
            rankRows = new CampRankRowView[controller.TierCount];
            for (var i = 0; i < rankRows.Length; i++)
            {
                var tier = i;
                rankRows[i] = Instantiate(rankTemplate, ranksRoot, false);
                rankRows[i].gameObject.SetActive(true);
                rankRows[i].Bind(() => controller.BuyRank(tier), tier < unitIcons.Length ? unitIcons[tier] : null);
            }

            achievementRows = new CampAchievementRowView[Achievements.Ids.Length];
            for (var i = 0; i < achievementRows.Length; i++)
            {
                achievementRows[i] = Instantiate(achievementTemplate, achievementsRoot, false);
                achievementRows[i].gameObject.SetActive(true);
            }

            base.Bind(controller, ui);
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(() => onBack());
            if (accountButton != null)
            {
                accountButton.onClick.RemoveAllListeners();
                accountButton.onClick.AddListener(OnAccountClicked);
            }
        }

        public override void Refresh()
        {
            titleText.text = Ui.Text(MythArmyTexts.CampTitle);
            pointsText.text = Ui.Text(MythArmyTexts.CampPoints, Controller.Save.Meta.Points);
            backLabel.text = Ui.Text(MythArmyTexts.ButtonBack);
            achievementsTitle.text = Ui.Text(MythArmyTexts.Achievements);
            for (var i = 0; i < rankRows.Length; i++)
            {
                rankRows[i].Refresh(Controller, Ui, i);
            }

            for (var i = 0; i < achievementRows.Length; i++)
            {
                achievementRows[i].Refresh(Controller, Ui, Achievements.Ids[i]);
            }

            if (footerRoot != null)
            {
                var show = Controller.HasStandaloneAccount;
                footerRoot.SetActive(show);
                if (show && accountLabel != null)
                {
                    accountLabel.text = Ui.Text(Controller.IsGuest ? MythArmyTexts.AppLoginGoogle : MythArmyTexts.SignOut);
                }
            }
        }

        void OnAccountClicked()
        {
            if (Controller.IsGuest)
            {
                Controller.ContinueWithGoogle();
            }
            else
            {
                Controller.SignOut();
            }
        }
    }
}
