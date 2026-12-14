using NUnit.Framework;
using Assets.Scripts.Content;

namespace Valkyrie.UnitTests
{
    [TestFixture]
    public class HybridLocalizationTests
    {
        [Test]
        public void ToLocaleCode_MapsSupportedLanguages()
        {
            Assert.AreEqual("en", HybridLocalizationBridge.ToLocaleCode("English"));
            Assert.AreEqual("es", HybridLocalizationBridge.ToLocaleCode("Spanish"));
            Assert.AreEqual("de", HybridLocalizationBridge.ToLocaleCode("German"));
            Assert.AreEqual("zh", HybridLocalizationBridge.ToLocaleCode("Chinese"));
            Assert.AreEqual("uk", HybridLocalizationBridge.ToLocaleCode("Ukrainian"));
            Assert.AreEqual("en", HybridLocalizationBridge.ToLocaleCode("Unknown"));
        }

        [Test]
        public void RegisterAndTranslateVal_ResolvesActiveAndDefaultFallback()
        {
            var enDict = new DictionaryI18n(new[] { ".,English", "HELLO,Hello World", "ONLY_EN,English Only" }, "English");
            var frDict = new DictionaryI18n(new[] { ".,French", "HELLO,Bonjour le monde" }, "French");

            HybridLocalizationBridge.RegisterValEntries("English", enDict);
            HybridLocalizationBridge.RegisterValEntries("French", frDict);
            HybridLocalizationBridge.SetActiveLanguage("French");

            Assert.IsTrue(HybridLocalizationBridge.TryTranslateVal("HELLO", out string frVal));
            Assert.AreEqual("Bonjour le monde", frVal);

            // Falls back to DefaultLanguage (English) when missing from active locale
            Assert.IsTrue(HybridLocalizationBridge.TryTranslateVal("ONLY_EN", out string fallbackVal));
            Assert.AreEqual("English Only", fallbackVal);

            Assert.IsFalse(HybridLocalizationBridge.TryTranslateVal("NONEXISTENT_KEY_XYZ", out _));

            // Restore default active language
            HybridLocalizationBridge.SetActiveLanguage("English");
        }
    }
}
