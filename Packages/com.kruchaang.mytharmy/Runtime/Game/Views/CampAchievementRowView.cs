using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythArmy
{
    public class CampAchievementRowView : MonoBehaviour
    {
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text pointsText;
        [SerializeField] TMP_Text doneText;

        public void Refresh(RunController controller, GameUi ui, string id)
        {
            var done = controller.Save.Meta.Achievements.Contains(id);
            nameText.text = ui.Text(MythArmyTexts.AchievementKey(id));
            pointsText.text = $"+{Achievements.PointsOf(id)}";
            doneText.text = done ? ui.Text(MythArmyTexts.AchievementDone) : string.Empty;
            nameText.alpha = done ? 1f : 0.5f;
        }
    }
}
