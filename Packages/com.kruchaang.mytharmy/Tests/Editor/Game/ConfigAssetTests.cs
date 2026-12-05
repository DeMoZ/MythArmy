using KruChaang.Games;
using NUnit.Framework;
using UnityEditor;

namespace MythArmy.Tests
{
    public class ConfigAssetTests
    {
        const string Path = "Packages/com.kruchaang.mytharmy/Content/MythArmyConfig.asset";

        [Test]
        public void AssetHoldsTheDefaults()
        {
            var config = AssetDatabase.LoadAssetAtPath<MythArmyConfig>(Path);
            Assert.NotNull(config);
            Assert.AreEqual(8, config.Units.Length);
            Assert.AreEqual(5, config.Enemies.Length);
            Assert.AreEqual(8, config.Presets.Length);
            Assert.AreEqual(3, config.Maps.Length);
            Assert.AreEqual(100f, config.Battle.LaneLength);
            Assert.AreEqual(200f, config.Battle.BaseHp);
            Assert.AreEqual(1500, config.Battle.MaxUnits);
            Assert.AreEqual(100, config.Meta.RunLevelCap);
            Assert.AreEqual(170, config.Waves.BaseCount);
            Assert.AreEqual(80, config.Waves.CountPerWave);
            Assert.AreEqual(0.14f, config.Waves.HpGrowth);
            Assert.AreEqual(4f, config.Units[0].Damage);
            Assert.AreEqual("Guard", config.Units[0].Name);
            Assert.AreEqual("Rocketeer", config.Units[7].Name);
            Assert.IsTrue(config.Enemies[4].IsBoss);
            Assert.AreEqual(4f, config.Enemies[4].Armor);
            Assert.AreEqual(0.4f, config.Units[6].Attack.AuraDamageBonus);
        }

        [Test]
        public void PresetsFollowTheTierList()
        {
            var presets = AssetDatabase.LoadAssetAtPath<MythArmyConfig>(Path).Presets;
            Assert.AreEqual(QuestionKind.SelectWord, presets[0].Kind);
            Assert.AreEqual(PromptMode.LearnWord, presets[0].Prompt);
            Assert.AreEqual(4, presets[0].Options);
            Assert.AreEqual(PromptMode.Translation, presets[1].Prompt);
            Assert.AreEqual(6, presets[1].Options);
            Assert.AreEqual(PromptMode.SoundOnly, presets[2].Prompt);
            Assert.AreEqual(6, presets[2].Options);
            int[] places = { 2, 3, 3, 4, 4 };
            int[] extra = { 0, 2, 3, 3, 4 };
            for (int i = 0; i < 5; i++)
            {
                Assert.AreEqual(QuestionKind.BuildSentence, presets[3 + i].Kind);
                Assert.AreEqual(places[i], presets[3 + i].WordsToPlace);
                Assert.AreEqual(extra[i], presets[3 + i].ExtraWords);
            }

            Assert.IsFalse(presets[5].ShowTransliteration);
            Assert.IsFalse(presets[6].ShowTransliteration);
            Assert.AreEqual(PromptMode.SoundOnly, presets[7].Prompt);
            Assert.IsFalse(presets[7].ShowTransliteration);
            Assert.IsFalse(presets[7].ShowTranslation);
        }

        [Test]
        public void MapsFollowThePlanPolylines()
        {
            var maps = AssetDatabase.LoadAssetAtPath<MythArmyConfig>(Path).Maps;
            Assert.AreEqual(6, maps[0].Points.Length);
            Assert.AreEqual(6, maps[1].Points.Length);
            Assert.AreEqual(8, maps[2].Points.Length);
            Assert.AreEqual(new UnityEngine.Vector2(0.25f, 0.72f), maps[0].Points[2]);
            Assert.AreEqual(new UnityEngine.Vector2(0.8f, 0.62f), maps[1].Points[2]);
            Assert.AreEqual(new UnityEngine.Vector2(0.15f, 0.55f), maps[2].Points[3]);
        }
    }
}
