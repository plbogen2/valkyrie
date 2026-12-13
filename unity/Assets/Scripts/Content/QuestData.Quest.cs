using System;
using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Text;
using Assets.Scripts.Content;
using UnityEngine.UI;
using ValkyrieTools;
using TextAlignment = Assets.Scripts.Content.TextAlignment;
using Assets.Scripts;


public partial class QuestData
{
    public class Quest
    {
        public static int minumumFormat = 4;
        // Increment during changes, and again at release
        public static int currentFormat = QuestFormat.CURRENT_VERSION;
        public int format = 0;
        public bool hidden = false;
        public bool valid = false;
        public string path = "";
        public string identifier = "";
        // quest type (MoM, D2E)
        public string type;
        // Content packs required for quest
        public string[] packs;
        // Default language for the text
        public string defaultLanguage = ValkyrieConstants.DefaultLanguage;
        //Default music will be played when starting the quest
        public bool defaultMusicOn = false;
        // raw localization dictionary
        public DictionaryI18n localizationDict = null;

        public string image = "";
        public string tableMat = "";

        public int minHero = 2;
        public string[] variants = new string[0];
        public int maxHero = 5;
        public float difficulty = 0;
        public int lengthMin = 0;
        public int lengthMax = 0;

        // -- data for initial scenario listing
        // CRC32 of valkyrie package
        public string version = "";
        // languages availables with scenario name <"English", "The Fall of House Lynch">
        public Dictionary<string, string> languages_name = null;
        // languages availables with synopsys name <"English", "This is the synopsys">
        public Dictionary<string, string> languages_synopsys = null;
        // languages availables with synopsys name <"English", "Authors in one line">
        public Dictionary<string, string> languages_authors_short = null;
        // URL of the package
        public string package_url = "";
        // latest_update date if file is stored on Github
        public System.DateTime latest_update;
        // is package available locally
        public bool downloaded = false;
        public bool update_available = false;

        // -- data inside translation file (for unzipped quest)
        public string name_key { get { return "quest.name"; } }
        public string description_key { get { return "quest.description"; } }
        public string synopsys_key { get { return "quest.synopsys"; } }
        public string authors_key { get { return "quest.authors"; } }
        public string authors_short_key { get { return "quest.authors_short"; } }

        public StringKey name { get { return new StringKey("qst", name_key); } }
        public StringKey description { get { return new StringKey("qst", description_key); } }
        public StringKey synopsys { get { return new StringKey("qst", synopsys_key); } }
        public StringKey authors { get { return new StringKey("qst", authors_key); } }
        public StringKey authors_short { get { return new StringKey("qst", authors_short_key); } }

        // Context for async loading
        private QuestLoaderContext context = null;

        // Create from path
        public Quest(string pathIn)
        {
            // Default context from Game.Get() for main thread usage
            CreateDefaultContext();
            Load(pathIn);
        }

        public Quest(string pathIn, QuestLoaderContext ctx)
        {
            context = ctx;
            Load(pathIn);
        }

        private void CreateDefaultContext()
        {
            context = new QuestLoaderContext
            {
                gameType = "MoM",
                maxHeroes = 5,
                defaultHeroes = 5,
                currentLang = "English",
                isMoM = true
            };
            if (Game.game == null) return;
            context.gameType = Game.Get().gameType.TypeName();
            context.maxHeroes = Game.Get().gameType.MaxHeroes();
            context.defaultHeroes = Game.Get().gameType.DefaultHeroes();
            context.currentLang = Game.Get().currentLang;
            context.isMoM = Game.Get().gameType is MoMGameType;
            context.questListMode = Game.Get().questsList.quest_list_mode;
        }

        private void Load(string pathIn)
        {
            path = pathIn;
            if (path.EndsWith("\\") || path.EndsWith("/"))
            {
                path = path.Substring(0, path.Length - 1);
            }

            identifier = Path.GetFileNameWithoutExtension(path).ToLower();

            Dictionary<string, string> iniData = IniRead.ReadFromIni(path + Path.DirectorySeparatorChar + "quest.ini", "Quest");
            if (iniData == null)
            {
                ValkyrieDebug.Log("Could not load the quest.ini file in " + path + Path.DirectorySeparatorChar + "quest.ini");
                valid = false;
                return;
            }

            // do not parse the content of a quest from another game type
            if (iniData.ContainsKey("type") && iniData["type"] != context.gameType)
            {
                ValkyrieDebug.Log("Quest " + identifier + " is not compatible with the current game type: " + context.gameType + ", it is for " + iniData["type"]);
                valid = false;
                return;
            }

            //Read the localization data
            Dictionary<string, string> localizationData = IniRead.ReadFromIni(path + Path.DirectorySeparatorChar + "quest.ini", "QuestText");

            localizationDict = new DictionaryI18n(defaultLanguage);
            foreach (string file in localizationData.Keys)
            {
                localizationDict.AddDataFromFile(path + '/' + file);
            }

            valid = Populate(iniData);
        }

        // Create from ini data
        public Quest(string identifier, Dictionary<string, string> iniData)
        {
            CreateDefaultContext();
            this.identifier = identifier.ToLower();
            if (LocalizationRead.dicts.ContainsKey("qst"))
            { 
                localizationDict = LocalizationRead.dicts["qst"];
            } else {
                localizationDict = new DictionaryI18n(new string[1] { ".," + context.currentLang }, defaultLanguage);
            }
            valid = Populate(iniData);
        }

        /// <summary>
        /// Create from ini data
        /// </summary>
        /// <param name="iniData">ini data to populate quest</param>
        /// <returns>true if the quest is valid</returns>
        public bool Populate(Dictionary<string, string> iniData)
        {
            if (iniData.ContainsKey("format"))
            {
                int.TryParse(iniData["format"], out format);
            }

            if (format > currentFormat || format < minumumFormat)
            {
                ValkyrieDebug.Log("Quest " + identifier + " has an unknown format: " + format + ", expected between " + minumumFormat + " and " + currentFormat);
                return false;
            }

            type = "";
            if (iniData.ContainsKey("type"))
            {
                type = iniData["type"];
            }

            SortedSet<String> requiredPacks = new SortedSet<string>();
            if (context.isMoM &&
                format < (int) QuestFormat.Versions.SPLIT_BASE_MOM_AND_CONVERSION_KIT &&
                QuestFormat.SCENARIOS_THAT_REQUIRE_CONVERSION_KIT.Contains(identifier))
            {
                requiredPacks.Add("MoM1CK");
            }
            if (iniData.ContainsKey("packs"))
            {
                packs = iniData["packs"].Split(" ".ToCharArray(), System.StringSplitOptions.RemoveEmptyEntries);
                // Depreciated Format 5
                foreach (string s in packs)
                {
                    if (s.Equals("MoM1E"))
                    {
                        requiredPacks.Add("MoM1ET");
                        requiredPacks.Add("MoM1EI");
                        requiredPacks.Add("MoM1EM");
                    }
                    else if (s.Equals("FA"))
                    {
                        requiredPacks.Add("FAT");
                        requiredPacks.Add("FAI");
                        requiredPacks.Add("FAM");
                    }
                    else if (s.Equals("CotW"))
                    {
                        requiredPacks.Add("CotWT");
                        requiredPacks.Add("CotWI");
                        requiredPacks.Add("CotWM");
                    }
                    else
                    {
                        requiredPacks.Add(s);
                    }
                }
            }

            packs = requiredPacks.ToArray();

            if (iniData.ContainsKey("defaultlanguage"))
            {
                defaultLanguage = iniData["defaultlanguage"];
                localizationDict.defaultLanguage = defaultLanguage;
            }

            if (iniData.ContainsKey("defaultmusicon"))
            {
                bool.TryParse(iniData["defaultmusicon"], out defaultMusicOn);
            }
            else
            {
                defaultMusicOn = true;
            }

            if (iniData.ContainsKey("hidden"))
            {
                bool.TryParse(iniData["hidden"], out hidden);
            }

            if (iniData.ContainsKey("minhero"))
            {
                int.TryParse(iniData["minhero"], out minHero);
            }
            if (minHero < 1) minHero = 1;

            maxHero = context.defaultHeroes;
            if (iniData.ContainsKey("maxhero"))
            {
                int.TryParse(iniData["maxhero"], out maxHero);
            }
            if (maxHero > context.maxHeroes)
            {
                maxHero = context.maxHeroes;
            }

            if (iniData.ContainsKey("difficulty"))
            {
                float.TryParse(iniData["difficulty"], out difficulty);
            }
            if (iniData.ContainsKey("variants"))
            {
                variants = iniData["variants"].Split(" ".ToCharArray(), System.StringSplitOptions.RemoveEmptyEntries);
            }
            if (iniData.ContainsKey("tablemat"))
            {
                tableMat = iniData["tablemat"];
            }

            if (iniData.ContainsKey("lengthmin"))
            {
                int.TryParse(iniData["lengthmin"], out lengthMin);
            }
            if (iniData.ContainsKey("lengthmax"))
            {
                int.TryParse(iniData["lengthmax"], out lengthMax);
            }

            if (iniData.ContainsKey("image"))
            {
                string value = iniData["image"];
                image = value != null ? value.Replace('\\', '/') : value;
            }

            // parse data for scenario explorer
            version = "";
            if (iniData.ContainsKey("version"))
            {
                version = iniData["version"];
            }

            languages_name = new Dictionary<string, string>();
            if (iniData.ContainsKey("name."+defaultLanguage))
            {
                foreach(KeyValuePair<string,string> kv in iniData)
                {
                    if(kv.Key.Contains("name."))
                    {
                        languages_name.Add(kv.Key.Substring(5), kv.Value);
                    }
                }
            }

            languages_synopsys = new Dictionary<string, string>();
            if (iniData.ContainsKey("synopsys." + defaultLanguage))
            {
                foreach (KeyValuePair<string, string> kv in iniData)
                {
                    if (kv.Key.Contains("synopsys."))
                    {
                        languages_synopsys.Add(kv.Key.Substring(9), kv.Value);
                    }
                }
            }

            languages_authors_short = new Dictionary<string, string>();
            if (iniData.ContainsKey("authors_short." + defaultLanguage))
            {
                foreach (KeyValuePair<string, string> kv in iniData)
                {
                    if (kv.Key.Contains("authors_short."))
                    {
                        languages_authors_short.Add(kv.Key.Substring(14), kv.Value);
                    }
                }
            }

            package_url = "";
            if (iniData.ContainsKey("url"))
            {
                package_url = iniData["url"];
            }

            latest_update = new System.DateTime(0);
            if (iniData.ContainsKey("latest_update"))
            {
                System.DateTime.TryParse(iniData["latest_update"], out latest_update);
            }

            return true;
        }


        // Save to string (editor)
        override public string ToString()
        {
            return ToString(currentFormat);
        }

        /// <summary>
        /// Serialize quest header using an explicit format version.
        /// </summary>
        public string ToString(int formatVersion)
        {
            string nl = System.Environment.NewLine;
            StringBuilder r = new StringBuilder();
            r.AppendLine("[Quest]");
            r.Append("format=").AppendLine(formatVersion.ToString());
            r.Append("hidden=").AppendLine(hidden.ToString());
            // This is mostly editor side, so Game.Get() is fine, or we use context if available
            string typeName = (context != null) ? context.gameType : Game.Get().gameType.TypeName();
            r.Append("type=").AppendLine(typeName);
            r.Append("defaultlanguage=").AppendLine(defaultLanguage);
            r.Append("defaultmusicon=").AppendLine(defaultMusicOn.ToString());
            if (packs.Length > 0)
            {
                r.Append("packs=");
                r.AppendLine(string.Join(" ", packs));
            }

            if (minHero != 2)
            {
                r.Append("minhero=").AppendLine(minHero.ToString());
            }
            int defaultHeroes = (context != null) ? context.defaultHeroes : Game.Get().gameType.DefaultHeroes();
            if (maxHero != defaultHeroes)
            {
                r.Append("maxhero=").AppendLine(maxHero.ToString());
            }

            if (difficulty != 0)
            {
                r.Append("difficulty=").AppendLine(difficulty.ToString());
            }
            if (variants != null && variants.Length > 0)
            {
                r.Append("variants=").AppendLine(string.Join(" ", variants));
            }

            if (lengthMin != 0)
            {
                r.Append("lengthmin=").AppendLine(lengthMin.ToString());
            }
            if (lengthMax != 0)
            {
                r.Append("lengthmax=").AppendLine(lengthMax.ToString());
            }
            if (image.Length > 0)
            {
                r.Append("image=").AppendLine(image);
            }
            if (!string.IsNullOrEmpty(tableMat))
            {
                r.Append("tablemat=").AppendLine(tableMat);
            }

            if(version != "")
            {
                r.Append("version=").AppendLine(version);
            }

            if(package_url != "")
            {
                r.Append("url=").AppendLine(package_url);
            }

            foreach (KeyValuePair<string, string> kv in languages_name)
            {
                r.Append("name."+ kv.Key + "=").AppendLine(kv.Value);
            }

            foreach (KeyValuePair<string, string> kv in languages_synopsys)
            {
                r.Append("synopsys." + kv.Key + "=").AppendLine(kv.Value);
            }

            foreach (KeyValuePair<string, string> kv in languages_authors_short)
            {
                r.Append("authors_short." + kv.Key + "=").AppendLine(kv.Value);
            }

            return r.ToString();
        }

        public List<string> GetMissingPacks(List<string> selected)
        {
            List<string> r = new List<string>();
            foreach (string s in packs)
            {
                if (!selected.Contains(s))
                {
                    r.Add(s);
                }
            }
            return r;
        }

        public string GetShortAuthor()
        {
            string authors_short_translation = "";

            QuestsManager.QuestListMode qlm = (context != null) ? context.questListMode : Game.Get().questsList.quest_list_mode;
            string clang = (context != null) ? context.currentLang : Game.Get().currentLang;

            // if languages_authors_short is available, we are online in scenarios explorer and don't have access to .txt files yet
            if (qlm == QuestsManager.QuestListMode.ONLINE)
            {
                if (languages_authors_short.Count != 0)
                {
                    // Try to get current language
                    if (!languages_authors_short.TryGetValue(clang, out authors_short_translation))
                    {
                        // Try to get default language
                        if (!languages_authors_short.TryGetValue(defaultLanguage, out authors_short_translation))
                        {
                            // if not translated, returns unknown
                            authors_short_translation = new StringKey("val", "AUTHORS_UNKNOWN").Translate();
                        }
                    }
                }
            }
            else
            {
                authors_short_translation = authors_short.Translate(true);
            }

            if (authors_short_translation == "")
            {
                authors_short_translation = new StringKey("val", "AUTHORS_UNKNOWN").Translate();
            }

            if (authors_short_translation.Length > 80)
                authors_short_translation = authors_short_translation.Substring(0, 75) + "(...)";

            return authors_short_translation;
        }
    }
}
