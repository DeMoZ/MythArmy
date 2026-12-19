using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace MythArmy
{
    public static class LocalizationDownloader
    {
        const string SettingsPath = "Packages/com.kruchaang.mytharmy/Editor/MythArmyLocalizationSettings.asset";
        const string CsvPath = "Packages/com.kruchaang.mytharmy/Content/Localization/MythArmy.csv";
        const string UrlPattern = "https://docs.google.com/spreadsheets/d/{0}/gviz/tq?tqx=out:csv&sheet={1}";

        public static string BuildUrl(string spreadsheetId, string sheetName)
        {
            return string.Format(UrlPattern, UnityWebRequest.EscapeURL(spreadsheetId), UnityWebRequest.EscapeURL(sheetName));
        }

        public static bool IsValidCsv(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            var trimmed = text.TrimStart('﻿');
            return trimmed.StartsWith("Key,") || trimmed.StartsWith("\"Key\",");
        }

        [MenuItem("MythArmy/Localization/Download Sheet")]
        public static void Download()
        {
            var error = TryDownload();
            if (error == null)
            {
                Debug.Log($"MythArmy localization downloaded into {CsvPath}");
                return;
            }

            Debug.LogError($"MythArmy localization download failed: {error}");
            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog("Download Sheet", error, "OK");
            }
        }

        public static string TryDownload()
        {
            var settings = AssetDatabase.LoadAssetAtPath<MythArmyLocalizationSettings>(SettingsPath);
            if (settings == null)
            {
                return $"Settings asset not found at {SettingsPath}";
            }

            if (string.IsNullOrWhiteSpace(settings.SpreadsheetId))
            {
                return "The spreadsheet id is empty in MythArmyLocalizationSettings.asset";
            }

            var url = BuildUrl(settings.SpreadsheetId.Trim(), settings.SheetName);
            using (var request = UnityWebRequest.Get(url))
            {
                var operation = request.SendWebRequest();
                while (!operation.isDone)
                {
                    EditorUtility.DisplayProgressBar("Download Sheet", url, operation.progress);
                    System.Threading.Thread.Sleep(50);
                }

                EditorUtility.ClearProgressBar();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    return $"Request failed: {request.error}";
                }

                var text = request.downloadHandler.text;
                if (!IsValidCsv(text))
                {
                    return "The answer is not a CSV that starts with the Key column (is the sheet shared as \"anyone with the link can view\" and the sheet name right?)";
                }

                File.WriteAllText(CsvPath, text, new UTF8Encoding(false));
            }

            AssetDatabase.ImportAsset(CsvPath);
            return null;
        }
    }
}
