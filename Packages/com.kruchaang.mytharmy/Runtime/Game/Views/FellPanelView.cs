using System;
using KruChaang.Games;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythArmy
{
    public class FellPanelView : PanelView
    {
        [SerializeField] TMP_Text titleText;
        [SerializeField] Button retryButton;
        [SerializeField] TMP_Text retryLabel;
        [SerializeField] Button startOverButton;
        [SerializeField] TMP_Text startOverLabel;
        [SerializeField] Button unlockButton;
        [SerializeField] TMP_Text unlockLabel;

        public void Bind(RunController controller, GameUi ui, Action onRetry, Action onStartOver, Action onUnlock)
        {
            base.Bind(controller, ui);
            retryButton.onClick.RemoveAllListeners();
            retryButton.onClick.AddListener(() => onRetry());
            startOverButton.onClick.RemoveAllListeners();
            startOverButton.onClick.AddListener(() => onStartOver());
            unlockButton.onClick.RemoveAllListeners();
            unlockButton.onClick.AddListener(() => onUnlock());
        }

        public override void Refresh()
        {
            titleText.text = Ui.Text(MythArmyTexts.FellTitle);
            retryLabel.text = Ui.Text(MythArmyTexts.FellRetry);
            startOverLabel.text = Ui.Text(MythArmyTexts.StartOverPoints, Controller.StartOverPoints);
            unlockButton.gameObject.SetActive(Controller.IsCapped);
            var info = Controller.GetPaywall();
            unlockLabel.text = PaywallPanelView.UnlockLabel(Ui, info);
            unlockButton.interactable = info.Mode != UnlockMode.ComingSoon;
        }
    }
}
