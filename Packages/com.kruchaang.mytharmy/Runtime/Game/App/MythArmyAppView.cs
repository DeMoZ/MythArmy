using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythArmy
{
    public class MythArmyAppView : MonoBehaviour
    {
        [SerializeField] GameObject overlayRoot;
        [SerializeField] GameObject splashPanel;
        [SerializeField] TMP_Text splashTitle;
        [SerializeField] TMP_Text splashStatus;
        [SerializeField] GameObject waitingPanel;
        [SerializeField] TMP_Text waitingText;
        [SerializeField] GameObject noHostPanel;
        [SerializeField] TMP_Text noHostTitle;
        [SerializeField] TMP_Text noHostText;
        [SerializeField] Button noHostPreviewButton;
        [SerializeField] TMP_Text noHostPreviewLabel;
        [SerializeField] GameObject loginPanel;
        [SerializeField] TMP_Text loginTitle;
        [SerializeField] Button loginPreviewButton;
        [SerializeField] TMP_Text loginPreviewLabel;
        [SerializeField] GameObject loadingPanel;
        [SerializeField] TMP_Text loadingText;
        [SerializeField] GameObject errorPanel;
        [SerializeField] TMP_Text errorText;
        [SerializeField] Button retryButton;
        [SerializeField] TMP_Text retryLabel;
        [SerializeField] GameObject debugLabelRoot;
        [SerializeField] TMP_Text debugLabelText;

        bool wired;

        public event Action PreviewClicked;
        public event Action RetryClicked;

        public string DebugLabelText => debugLabelRoot != null && debugLabelRoot.activeSelf && debugLabelText != null
            ? debugLabelText.text
            : string.Empty;

        public void Bind(GameUi ui)
        {
            if (!wired)
            {
                wired = true;
                noHostPreviewButton.onClick.AddListener(() => PreviewClicked?.Invoke());
                loginPreviewButton.onClick.AddListener(() => PreviewClicked?.Invoke());
                retryButton.onClick.AddListener(() => RetryClicked?.Invoke());
            }

            ui.Style(transform);
            RefreshTexts(ui);
        }

        public void RefreshTexts(GameUi ui)
        {
            splashTitle.text = ui.Text(MythArmyTexts.Title);
            splashStatus.text = ui.Text(MythArmyTexts.AppLoading);
            waitingText.text = ui.Text(MythArmyTexts.AppWaitingHost);
            noHostTitle.text = ui.Text(MythArmyTexts.AppNoHostTitle);
            noHostText.text = ui.Text(MythArmyTexts.AppNoHostText);
            noHostPreviewLabel.text = ui.Text(MythArmyTexts.AppPreview);
            loginTitle.text = ui.Text(MythArmyTexts.AppLoginTitle);
            loginPreviewLabel.text = ui.Text(MythArmyTexts.AppPreview);
            loadingText.text = ui.Text(MythArmyTexts.AppLoading);
            errorText.text = ui.Text(MythArmyTexts.AppError);
            retryLabel.text = ui.Text(MythArmyTexts.AppRetry);
        }

        public void ShowState(AppState state, bool previewAvailable)
        {
            overlayRoot.SetActive(state != AppState.Run);
            splashPanel.SetActive(state == AppState.Splash);
            waitingPanel.SetActive(state == AppState.WaitingForHost);
            noHostPanel.SetActive(state == AppState.NoHost);
            loginPanel.SetActive(state == AppState.Login);
            loadingPanel.SetActive(state == AppState.Loading);
            errorPanel.SetActive(state == AppState.LoadFailed);
            noHostPreviewButton.gameObject.SetActive(previewAvailable);
            loginPreviewButton.gameObject.SetActive(previewAvailable);
        }

        public void SetDebugLabel(string text)
        {
            var show = !string.IsNullOrEmpty(text);
            debugLabelRoot.SetActive(show);
            if (show)
            {
                debugLabelText.text = text;
            }
        }
    }
}
