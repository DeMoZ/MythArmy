using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythArmy
{
    public class PaywallPanelView : PanelView
    {
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text bodyText;
        [SerializeField] Button unlockButton;
        [SerializeField] TMP_Text unlockLabel;
        [SerializeField] TMP_Text hintText;
        [SerializeField] TMP_Text messageText;
        [SerializeField] Button startOverButton;
        [SerializeField] TMP_Text startOverLabel;
        [SerializeField] Button keepButton;
        [SerializeField] TMP_Text keepLabel;

        string messageKey;

        public static string UnlockLabel(GameUi ui, PaywallInfo info)
        {
            switch (info.Mode)
            {
                case UnlockMode.ComingSoon: return ui.Text(MythArmyTexts.PaywallComingSoon);
                case UnlockMode.SignIn: return ui.Text(MythArmyTexts.PaywallSignIn, string.Empty).TrimEnd(' ', '\u2014');
                default: return ui.Text(MythArmyTexts.PaywallUnlock, string.Empty).TrimEnd(' ', '\u2014');
            }
        }

        public void Bind(RunController controller, GameUi ui, Action onUnlock, Action onStartOver, Action onKeep)
        {
            base.Bind(controller, ui);
            unlockButton.onClick.RemoveAllListeners();
            unlockButton.onClick.AddListener(() => onUnlock());
            startOverButton.onClick.RemoveAllListeners();
            startOverButton.onClick.AddListener(() => onStartOver());
            keepButton.onClick.RemoveAllListeners();
            keepButton.onClick.AddListener(() => onKeep());
        }

        public static string MessageKey(PurchaseOutcome result)
        {
            return result == PurchaseOutcome.Cancelled
                ? MythArmyTexts.PaywallCancelled
                : result == PurchaseOutcome.Failed || result == PurchaseOutcome.NotAvailable
                    ? MythArmyTexts.PaywallFailed
                    : null;
        }

        public void ShowResult(PurchaseOutcome result)
        {
            messageKey = MessageKey(result);
            Refresh();
        }

        public override void Show()
        {
            messageKey = null;
            base.Show();
        }

        public override void Refresh()
        {
            titleText.text = Ui.Text(MythArmyTexts.PaywallTitle);
            bodyText.text = Ui.Text(MythArmyTexts.PaywallText);
            var info = Controller.GetPaywall();
            unlockLabel.text = UnlockLabel(Ui, info);
            unlockButton.interactable = info.Mode != UnlockMode.ComingSoon;
            hintText.gameObject.SetActive(info.Mode == UnlockMode.SignIn);
            hintText.text = Ui.Text(MythArmyTexts.PaywallSignInHint);
            messageText.gameObject.SetActive(messageKey != null);
            messageText.text = messageKey == null ? string.Empty : Ui.Text(messageKey);
            startOverLabel.text = Ui.Text(MythArmyTexts.StartOverPoints, Controller.StartOverPoints);
            keepLabel.text = Ui.Text(MythArmyTexts.PaywallKeep);
        }
    }
}
