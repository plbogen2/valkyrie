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
    // All components in the quest
    public Dictionary<string, QuestComponent> components;

    // Custom activations
    public Dictionary<string, ActivationData> questActivations;

    // List of ini files containing quest data
    List<string> iniFiles;
    // List of localization files containing quest texts
    List<string> localizationFiles;

    // Location of the quest.ini file
    public string questPath = "";

    // Dictionary of items to rename on reading
    public Dictionary<string, string> rename;

    // Data from 'Quest' section
    public Quest quest;

    /// <summary>
    /// Returns the minimum quest format version required to represent the given components.
    /// Keeps 3.2 compatibility (format 21) unless 4.x-only gameplay features are used (format 22).
    /// </summary>
    public static int GetRequiredFormat(IEnumerable<QuestComponent> questComponents)
    {
        if (questComponents != null)
        {
            foreach (QuestComponent component in questComponents)
            {
                if (RequiresV4Format(component))
                {
                    return (int) QuestFormat.Versions.RELEASE_4_2_0;
                }
            }
        }
        return (int) QuestFormat.Versions.RELEASE_3_2_0;
    }

    private static bool RequiresV4Format(QuestComponent component)
    {
        if (component is Puzzle puzzle &&
            !string.IsNullOrEmpty(puzzle.puzzleClass) &&
            QuestFormat.V4_ONLY_PUZZLE_CLASSES.Contains(puzzle.puzzleClass))
        {
            return true;
        }

        if (component is Event evt)
        {
            return evt.once
                || (evt.cutsceneBeats != null && evt.cutsceneBeats.Length > 0)
                || !string.IsNullOrEmpty(evt.moveTile)
                || evt.defeatAllMonsters
                || evt.cooldownChange != 0;
        }

        return false;
    }

    Game game;

    // Create from quest loader entry
    public QuestData(QuestData.Quest q)
    {
        questPath = q.path + Path.DirectorySeparatorChar + "quest.ini";
        LoadQuestData();
    }

    // Read all data files and populate components for quest
    public QuestData(string path)
    {
        questPath = path;
        LoadQuestData();
    }
    
    // Populate data
    public void LoadQuestData()
    {
        ValkyrieDebug.Log("Loading quest from: \"" + questPath + "\"" + System.Environment.NewLine);
        game = Game.Get();

        components = new Dictionary<string, QuestComponent>();
        questActivations = new Dictionary<string, ActivationData>();

        // Read the main quest file
        IniData questIniData = IniRead.ReadFromIni(questPath);
        // Failure to read quest is fatal
        if(questIniData == null)
        {
            ValkyrieDebug.Log("Failed to load quest from: \"" + questPath + "\"");
            Application.Quit();
        }

        // List of data files
        iniFiles = new List<string>();
        localizationFiles = new List<string>();
        // The main data file is included
        iniFiles.Add("quest.ini");

        // Quest is a special component, must be in quest.ini
        if (questIniData.Get("Quest") == null)
        {
            ValkyrieDebug.Log("Error: Quest section missing from quest.ini");
            return;
        }
        quest = new Quest(string.Empty, questIniData.Get("Quest"));

        // Find others (no addition files is not fatal)
        if (questIniData.Get("QuestData") != null)
        {
            foreach (string file in questIniData.Get("QuestData").Keys)
            {
                if (file != null && file.Length > 0)
                {
                    // path is relative to the main file (absolute not supported)
                    iniFiles.Add(file);
                }
            }
        }
        else
        {
            ValkyrieDebug.Log("No QuestData extra files");
        }

        // Find Localization texts
        if (questIniData.Get("QuestText") != null)
        {
            foreach (string file in questIniData.Get("QuestText").Keys)
            {
                if (file != null && file.Length > 0)
                {
                    // path is relative to the main file (absolute not supported)
                    localizationFiles.Add(Path.GetDirectoryName(questPath) + Path.DirectorySeparatorChar + file);
                }
            }
        }
        else
        {
            ValkyrieDebug.Log("No QuestText extra files");
        }

        // Reset scenario dict
        DictionaryI18n qstDict = new DictionaryI18n(game.currentLang);
        if (!string.IsNullOrEmpty(game.fallbackLang))
        {
            qstDict.AddRequiredLanguage(game.fallbackLang);
        }
        foreach (string file in localizationFiles)
        {
            qstDict.AddDataFromFile(file);
        }
        LocalizationRead.RemoveDictionary("qst");
        LocalizationRead.AddDictionary("qst", qstDict);

        foreach (string f in iniFiles)
        {
            string fullPath = Path.Combine(Path.GetDirectoryName(questPath), f);
            // Read each file
            questIniData = IniRead.ReadFromIni(fullPath);
            // Failure to read a file is fatal
            if (questIniData == null)
            {
                ValkyrieDebug.Log("Unable to read quest file: \"" + fullPath + "\"");
                Application.Quit();
            }

            rename = new Dictionary<string, string>();
            // Loop through all ini sections
            foreach (KeyValuePair<string, Dictionary<string, string>> section in questIniData.data)
            {
                // Add the section to our quest data
                AddData(section.Key, section.Value, f);
            }

            // Update all references to this component
            foreach (QuestComponent qc in components.Values)
            {
                foreach (KeyValuePair<string, string> kv in rename)
                {
                    qc.ChangeReference(kv.Key, kv.Value);
                    LocalizationRead.dicts["qst"].RenamePrefix(kv.Key + ".", kv.Value + ".");
                }
            }
        }
    }

    // Add a section from an ini file to the quest data.  Duplicates are not allowed
    void AddData(string name, Dictionary<string, string> content, string source)
    {
        // Fatal error on duplicates
        if(components.ContainsKey(name))
        {
            ValkyrieDebug.Log("Duplicate component in quest: " + name);
            Application.Quit();
        }

        // Check for known types and create
        if (name.IndexOf(Tile.type) == 0)
        {
            Tile c = new Tile(name, content, source);
            components.Add(name, c);
        }
        if (name.IndexOf(Door.type) == 0)
        {
            Door c = new Door(name, content, game, source);
            components.Add(name, c);
        }
        if (name.IndexOf(Token.type) == 0)
        {
            Token c = new Token(name, content, game, source);
            components.Add(name, c);
        }
        if (name.IndexOf(UI.type) == 0)
        {
            UI c = new UI(name, content, game, source);
            components.Add(name, c);
        }
        if (name.IndexOf(Event.type) == 0)
        {
            Event c = new Event(name, content, source, quest.format);
            components.Add(name, c);
        }
        if (name.IndexOf(Spawn.type) == 0)
        {
            Spawn c = new Spawn(name, content, game, source);
            components.Add(name, c);
        }
        if (name.IndexOf(MPlace.type) == 0)
        {
            MPlace c = new MPlace(name, content, source);
            components.Add(name, c);
        }
        if (name.IndexOf(QItem.type) == 0)
        {
            QItem c = new QItem(name, content, source);
            components.Add(name, c);
        }
        // Depreciated (format 3)
        if (name.IndexOf("StartingItem") == 0)
        {
            string fixedName = "QItem" + name.Substring("StartingItem".Length);
            QItem c = new QItem(fixedName, content, source);
            components.Add(fixedName, c);
        }
        if (name.IndexOf(Puzzle.type) == 0)
        {
            Puzzle c = new Puzzle(name, content, source);
            components.Add(name, c);
        }
        if (name.IndexOf(CustomMonster.type) == 0)
        {
            CustomMonster c = new CustomMonster(name, content, source);
            components.Add(name, c);
        }
        if (name.IndexOf(Activation.type) == 0)
        {
            Activation c = new Activation(name, content, source);
            components.Add(name, c);
        }
        // If not known ignore
    }

    // Class for Tile components (use TileSide content data)
    public class QuestLoaderContext
    {
        public string gameType;
        public int maxHeroes;
        public int defaultHeroes;
        public string currentLang;
        public bool isMoM;
        public QuestsManager.QuestListMode questListMode;
    }

    // Quest ini component has special data
}
