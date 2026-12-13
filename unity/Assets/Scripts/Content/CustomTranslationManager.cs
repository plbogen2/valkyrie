using System;
using System.Collections.Generic;
using System.IO;
using ValkyrieTools;

namespace Assets.Scripts.Content
{
    /// <summary>Manages user-supplied custom localization overrides for a scenario (backported from Valkyrie Universalis).</summary>
    public static class CustomTranslationManager
    {
        public static string GetCustomTranslationDir(string questPath)
        {
            if (string.IsNullOrEmpty(questPath)) return "";
            return Path.Combine(questPath, "custom_translations");
        }

        public static List<string> ListLanguages(string questPath)
        {
            List<string> languages = new List<string>();
            string dir = GetCustomTranslationDir(questPath);
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return languages;

            foreach (string file in Directory.GetFiles(dir, "Localization.*.txt"))
            {
                string name = Path.GetFileNameWithoutExtension(file);
                if (name.StartsWith("Localization.", StringComparison.OrdinalIgnoreCase))
                {
                    languages.Add(name.Substring("Localization.".Length));
                }
            }
            return languages;
        }

        public static bool InstallTranslationFile(string questPath, string language, string sourceFilePath)
        {
            if (string.IsNullOrEmpty(questPath) || string.IsNullOrEmpty(language) || !File.Exists(sourceFilePath))
            {
                return false;
            }
            try
            {
                string dir = GetCustomTranslationDir(questPath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string target = Path.Combine(dir, "Localization." + language + ".txt");
                File.Copy(sourceFilePath, target, true);
                return true;
            }
            catch (Exception ex)
            {
                ValkyrieDebug.Log("Warning: Failed to install custom translation: " + ex.Message);
                return false;
            }
        }

        public static void ApplyToDictionary(string questPath, DictionaryI18n dict)
        {
            if (dict == null) return;
            string dir = GetCustomTranslationDir(questPath);
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;

            foreach (string file in Directory.GetFiles(dir, "Localization.*.txt"))
            {
                try
                {
                    dict.AddDataFromFile(file);
                }
                catch (Exception ex)
                {
                    ValkyrieDebug.Log("Warning: Failed to apply custom translation " + file + ": " + ex.Message);
                }
            }
        }
    }
}
