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
        [SerializeField] Button noHostGoogleButton;
        [SerializeField] TMP_Text noHostGoogleLabel;
        [SerializeField] Button noHostGuestButton;
        [SerializeField] TMP_Text noHostGuestLabel;
        [SerializeField] TMP_Text noHostGuestHint;
        [SerializeField] TMP_Text noHostAuthError;
        [SerializeField] Button noHostPreviewButton;
        [SerializeField] TMP_Text noHostPreviewLabel;
        [SerializeField] GameObject loginPanel;
        [SerializeField] TMP_Text loginTitle;
        [SerializeField] Button loginGoogleButton;
        [SerializeField] TMP_Text loginGoogleLabel;
        [SerializeField] Button loginGuestButton;
        [SerializeField] TMP_Text loginGuestLabel;
        [SerializeField] TMP_Text loginGuestHint;
        [SerializeField] TMP_Text loginAuthError;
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

        public event Action GoogleClicked;
        public event Action GuestClicked;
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
                if (noHostGoogleButton != null) noHostGoogleButton.onClick.AddListener(() => GoogleClicked?.Invoke());
                if (loginGoogleButton != null) loginGoogleButton.onClick.AddListener(() => GoogleClicked?.Invoke());
                if (noHostGuestButton != null) noHostGuestButton.onClick.AddListener(() => GuestClicked?.Invoke());
                if (loginGuestButton != null) loginGuestButton.onClick.AddListener(() => GuestClicked?.Invoke());
                noHostPreviewButton.onClick.AddListener(() => PreviewClicked?.Invoke());
                loginPreviewButton.onClick.AddListener(() => PreviewClicked?.Invoke());
                retryButton.onClick.AddListener(() => RetryClicked?.Invoke());
            }

            ui.Style(transform);
            RefreshTexts(ui);
            SetAuthState(false, string.Empty);
        }

        public void RefreshTexts(GameUi ui)
        {
            splashTitle.text = ui.Text(MythArmyTexts.Title);
            splashStatus.text = ui.Text(MythArmyTexts.AppLoading);
            waitingText.text = ui.Text(MythArmyTexts.AppWaitingHost);
            noHostTitle.text = ui.Text(MythArmyTexts.AppNoHostTitle);
            noHostText.text = ui.Text(MythArmyTexts.AppNoHostText);
            if (noHostGoogleLabel != null) noHostGoogleLabel.text = ui.Text(MythArmyTexts.AppLoginGoogle);
            if (noHostGuestLabel != null) noHostGuestLabel.text = ui.Text(MythArmyTexts.AppLoginGuest);
            if (noHostGuestHint != null) noHostGuestHint.text = ui.Text(MythArmyTexts.AppLoginGuestHint);
            noHostPreviewLabel.text = ui.Text(MythArmyTexts.AppPreview);
            loginTitle.text = ui.Text(MythArmyTexts.AppLoginTitle);
            if (loginGoogleLabel != null) loginGoogleLabel.text = ui.Text(MythArmyTexts.AppLoginGoogle);
            if (loginGuestLabel != null) loginGuestLabel.text = ui.Text(MythArmyTexts.AppLoginGuest);
            if (loginGuestHint != null) loginGuestHint.text = ui.Text(MythArmyTexts.AppLoginGuestHint);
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

        public void SetAuthState(bool busy, string error)
        {
            if (noHostGoogleButton != null) noHostGoogleButton.interactable = !busy;
            if (loginGoogleButton != null) loginGoogleButton.interactable = !busy;
            if (noHostGuestButton != null) noHostGuestButton.interactable = !busy;
            if (loginGuestButton != null) loginGuestButton.interactable = !busy;
            if (noHostPreviewButton != null) noHostPreviewButton.interactable = !busy;
            if (loginPreviewButton != null) loginPreviewButton.interactable = !busy;
            var hasError = !string.IsNullOrEmpty(error);
            if (noHostAuthError != null)
            {
                noHostAuthError.gameObject.SetActive(hasError);
                noHostAuthError.text = hasError ? error : string.Empty;
            }

            if (loginAuthError != null)
            {
                loginAuthError.gameObject.SetActive(hasError);
                loginAuthError.text = hasError ? error : string.Empty;
            }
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
