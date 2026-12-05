using System;
using KruChaang.Games;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythArmy
{
    public class StartOverConfirmView : PanelView
    {
        [SerializeField] TMP_Text bodyText;
        [SerializeField] Button confirmButton;
        [SerializeField] TMP_Text confirmLabel;
        [SerializeField] Button cancelButton;
        [SerializeField] TMP_Text cancelLabel;

        public void Bind(RunController controller, GameUi ui, Action onConfirm, Action onCancel)
        {
            base.Bind(controller, ui);
            confirmButton.onClick.RemoveAllListeners();
            confirmButton.onClick.AddListener(() => onConfirm());
            cancelButton.onClick.RemoveAllListeners();
            cancelButton.onClick.AddListener(() => onCancel());
        }

        public override void Refresh()
        {
            bodyText.text = Ui.Text(MythArmyTexts.StartOverConfirm, Controller.StartOverPoints);
            confirmLabel.text = Ui.Text(MythArmyTexts.StartOverPoints, Controller.StartOverPoints);
            cancelLabel.text = Ui.Text(MythArmyTexts.ButtonCancel);
        }
    }
}
