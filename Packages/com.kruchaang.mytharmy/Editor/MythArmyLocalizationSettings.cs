using UnityEngine;

namespace MythArmy
{
    [CreateAssetMenu(fileName = "MythArmyLocalizationSettings", menuName = "MythArmy/Localization Settings")]
    public class MythArmyLocalizationSettings : ScriptableObject
    {
        public string SpreadsheetId;
        public string SheetName = "MythArmy";
    }
}
