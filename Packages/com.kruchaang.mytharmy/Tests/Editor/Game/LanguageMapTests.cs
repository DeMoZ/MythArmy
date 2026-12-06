using NUnit.Framework;
using UnityEngine;

namespace MythArmy.Game.Tests
{
    public class LanguageMapTests
    {
        static readonly string[] Names =
        {
            "English", "Russian", "German", "French", "ChineseSimplified", "ChineseTraditional", "Malay",
            "Indonesian", "Korean", "Japanese", "Lao", "Vietnamese"
        };

        [Test]
        public void ColumnName_Kept()
        {
            for (var i = 0; i < Names.Length; i++)
            {
                Assert.AreEqual(Names[i], LanguageMap.ColumnName(Names[i]));
            }
        }

        [Test]
        public void Code_MapsToColumn()
        {
            var codes = new[] { "en", "ru", "de", "fr", "zh-CN", "zh-TW", "ms", "id", "ko", "ja", "lo", "vi" };
            for (var i = 0; i < codes.Length; i++)
            {
                Assert.AreEqual(Names[i], LanguageMap.ColumnName(codes[i]), codes[i]);
            }

            Assert.AreEqual("Thai", LanguageMap.ColumnName("th"));
        }

        [Test]
        public void ChineseVariants_Map()
        {
            Assert.AreEqual("ChineseSimplified", LanguageMap.ColumnName("zh-CN"));
            Assert.AreEqual("ChineseTraditional", LanguageMap.ColumnName("zh-TW"));
            Assert.AreEqual("ChineseSimplified", LanguageMap.ColumnName(SystemLanguage.ChineseSimplified));
            Assert.AreEqual("ChineseTraditional", LanguageMap.ColumnName(SystemLanguage.ChineseTraditional));
            Assert.AreEqual("ChineseSimplified", LanguageMap.ColumnName(SystemLanguage.Chinese));
        }

        [Test]
        public void Code_FromColumnOrCode()
        {
            Assert.AreEqual("ru", LanguageMap.Code("Russian"));
            Assert.AreEqual("ru", LanguageMap.Code("ru"));
            Assert.AreEqual("zh-TW", LanguageMap.Code("ChineseTraditional"));
            Assert.AreEqual("en", LanguageMap.Code("xx"));
        }

        [Test]
        public void Unknown_English()
        {
            Assert.AreEqual("English", LanguageMap.ColumnName("xx"));
            Assert.AreEqual("English", LanguageMap.ColumnName(string.Empty));
            Assert.AreEqual("English", LanguageMap.ColumnName((string)null));
            Assert.AreEqual("English", LanguageMap.ColumnName(SystemLanguage.Arabic));
        }

        [Test]
        public void SystemLanguageRussian_Russian()
        {
            Assert.AreEqual("Russian", LanguageMap.ColumnName(SystemLanguage.Russian));
        }
    }
}
