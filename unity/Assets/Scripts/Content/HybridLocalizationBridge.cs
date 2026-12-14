using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace Assets.Scripts.Content
{
    /// <summary>
    /// Hybrid localization bridge: stores built-in app UI keys (val:*) in Unity Localization
    /// StringTables while leaving runtime-loaded ffg:* and qst:* dictionaries on DictionaryI18n.
    /// </summary>
    public static class HybridLocalizationBridge
    {
        private static readonly Dictionary<string, StringTable> ValTables =
            new Dictionary<string, StringTable>(StringComparer.OrdinalIgnoreCase);

        private static string activeLanguage = ValkyrieConstants.DefaultLanguage;

        public static void SetActiveLanguage(string language)
        {
            if (!string.IsNullOrEmpty(language))
            {
                activeLanguage = language;
            }
        }

        public static void RegisterValEntries(string language, DictionaryI18n dict)
        {
            if (string.IsNullOrEmpty(language) || dict == null) return;

            StringTable table = ScriptableObject.CreateInstance<StringTable>();
            LocaleIdentifier localeId = new LocaleIdentifier(ToLocaleCode(language));
            SharedTableData shared = ScriptableObject.CreateInstance<SharedTableData>();
            shared.TableCollectionName = "ValkyrieUI";
            table.SharedData = shared;
            table.LocaleIdentifier = localeId;

            foreach (KeyValuePair<string, string> kv in dict.GetLanguageEntries(language))
            {
                table.AddEntry(kv.Key, kv.Value);
            }

            ValTables[language] = table;
        }

        public static bool TryTranslateVal(string key, out string value)
        {
            return TryTranslateVal(activeLanguage, key, out value) ||
                   TryTranslateVal(ValkyrieConstants.DefaultLanguage, key, out value);
        }

        public static bool TryTranslateVal(string language, string key, out string value)
        {
            value = null;
            if (string.IsNullOrEmpty(language) || string.IsNullOrEmpty(key)) return false;

            if (ValTables.TryGetValue(language, out StringTable table) && table != null)
            {
                StringTableEntry entry = table.GetEntry(key);
                if (entry != null && !string.IsNullOrEmpty(entry.Value))
                {
                    value = entry.Value;
                    return true;
                }
            }
            return false;
        }

        public static string ToLocaleCode(string language)
        {
            switch (language)
            {
                case "Spanish": return "es";
                case "French": return "fr";
                case "Italian": return "it";
                case "German": return "de";
                case "Portuguese": return "pt";
                case "Polish": return "pl";
                case "Russian": return "ru";
                case "Chinese": return "zh";
                case "Korean": return "ko";
                case "Czech": return "cs";
                case "Japanese": return "ja";
                case "Ukrainian": return "uk";
                default: return "en";
            }
        }
    }
}
