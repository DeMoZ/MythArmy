using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MythArmy.Tests
{
    public class ThemeAssetTests
    {
        const string Path = "Packages/com.kruchaang.mytharmy/Content/MythArmyTheme.asset";
        const string EntryPath = "Packages/com.kruchaang.mytharmy/Content/MythArmyEntry.prefab";

        [Test]
        public void ThemeHoldsTheThaiFontsAndTheColors()
        {
            var theme = AssetDatabase.LoadAssetAtPath<GameTheme>(Path);
            Assert.NotNull(theme);
            Assert.AreEqual("NotoSansThaiLooped-Regular SDF", theme.Font.name);
            Assert.AreEqual("NotoSansThaiLooped-Bold SDF", theme.BoldFont.name);
            Assert.AreEqual(new Color(0.20f, 0.55f, 0.95f), theme.Accent);
            Assert.AreEqual(new Color(0.95f, 0.95f, 0.95f), theme.Surface);
            Assert.AreEqual(new Color(0.10f, 0.10f, 0.10f), theme.Text);
            Assert.AreEqual(new Color(0.20f, 0.70f, 0.30f), theme.Positive);
            Assert.AreEqual(new Color(0.85f, 0.25f, 0.25f), theme.Negative);
        }

        [Test]
        public void EntryPrefabUsesTheTheme()
        {
            var game = AssetDatabase.LoadAssetAtPath<GameObject>(EntryPath).GetComponent<MythArmyGame>();
            var property = new SerializedObject(game).FindProperty("theme");
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<GameTheme>(Path), property.objectReferenceValue);
        }
    }
}
