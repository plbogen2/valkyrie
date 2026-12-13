using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Assets.Scripts.Content;
using Assets.Scripts.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ValkyrieTools;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;
using TextAlignment = Assets.Scripts.Content.TextAlignment;
using System.Globalization;

public partial class Quest
{
    /// QuestData
    /// </summary>
    public QuestData qd;

    /// <summary>
    /// Current Quest Path
    /// </summary>
    public string questPath = "";

    /// <summary>
    /// Original Quest Path (required for quest within a quest)
    /// </summary>
    public string originalPath = "";

    /// <summary>
    /// components on the board (tiles, tokens, doors)
    /// </summary>
    public Dictionary<string, BoardComponent> boardItems;

    /// <summary>
    /// list of components on the board (tiles, tokens, doors) in the right order for savegames
    ///  we need to use an ordered list of board item, to preserve items stacking order, Dictionary do not preserve order
    /// </summary>
    public List<string> ordered_boardItems;

    /// <summary>
    /// vars for the quest 
    /// </summary>
    public VarManager vars;

    // A list of items that have been given to the investigators
    public HashSet<string> items;

    // Dictionary of shops and items
    public Dictionary<string, List<string>> shops;

    // The open shop
    public string activeShop = "";

    // Dictionary of picked items
    public Dictionary<string, string> itemSelect;

    // Dictionary item inspect events
    public Dictionary<string, string> itemInspect;

    // A dictionary of heros that have been selected in events
    public Dictionary<string, List<Hero>> heroSelection;

    // A dictionary of puzzle state
    public Dictionary<string, Puzzle> puzzle;

    // A count of successes from events
    public Dictionary<string, int> eventQuota;

    // Event manager handles the events
    public EventManager eManager;

    /// <summary>
    /// List of heros and their status
    /// </summary>
    public List<Hero> heroes;

    /// <summary>
    /// List of active monsters and their status
    /// </summary>
    public List<Monster> monsters;

    // Stack of saved game state for undo
    public Stack<string> undo;

    // Event Log
    public QuestLog log;

    // Event list
    public List<string> eventList;

    // Dictionary of picked monster types
    public Dictionary<string, string> monsterSelect;

    // Dictionary of picked tile sides
    public Dictionary<string, string> tileSelect;

    // game state variables
    public MoMPhase phase = MoMPhase.investigator;

    // This is true when the quest is finished
    public bool questHasEnded = false;

    // This is true once heros are selected and the quest is started
    public bool heroesSelected = false;

    // This is true once the first tile has been displayed
    public bool firstTileDisplayed = false;

    // This is true once the first autoSave has been done
    public bool firstAutoSaveDone = false;

    // This is true if the game is loaded from a savegame
    public bool fromSavegame = false;

    // Quest start time (or load time)
    public DateTime start_time;

    // Quest gameplay duration
    public int duration;

    // Default music will be played when you start the quest
    public bool defaultMusicOn;

    // A list of music if custom music has been selected - used for save games
    public List<string> music = new List<string>();

    // Reference back to the game object
    public Game game;

    /// <summary>
    /// Find and return audio or picture file for localization. Use only for scenarios.
    /// </summary>
    /// <param name="name">Path from root folder scenario to file and File Name</param>
    /// <param name="source">Path to root scenario folder</param>
    /// <returns>Find and return audio or picture file for localization, if it exists. Otherwise return default file</returns>
    /// <remarks> 
    /// param "name" should contain name and path from root folder scenario to file, as in *.ini. Real path ".../.../[ScenarioName]/.../FileName", "name" = ".../FileName".
    /// param "source" should contain path to scenario. ".../.../[ScenarioName]".
    /// </remarks>
    public static string FindLocalisedMultimediaFile(string name, string source)
    {
        return FindLocalisedMultimediaFile(name, source, Game.game.currentLang, Game.game.fallbackLang, Game.game.editMode);
    }

    /// <summary>
    /// Testable overload of FindLocalisedMultimediaFile with explicit parameters instead of reading Game state.
    /// </summary>
    public static string FindLocalisedMultimediaFile(string name, string source, string currentLang, string fallbackLang, bool editMode)
    {
        // First try language folder directly under the scenario root: source/<lang>/<path>
        string langPathRoot = Path.Combine(Path.Combine(source, currentLang), name);
        if (!editMode && File.Exists(langPathRoot))
        {
            return langPathRoot;
        }

        // If the file name contains subfolders (e.g. "image/map.png"), also support placing
        // the language folder inside that subfolder: source/<dir>/<lang>/<file>
        string dir = Path.GetDirectoryName(name);
        string file = Path.GetFileName(name);
        if (!editMode && !string.IsNullOrEmpty(dir))
        {
            string langPathInDir = Path.Combine(source, dir, currentLang, file);
            if (File.Exists(langPathInDir))
                return langPathInDir;
        }

        // Try fallback language using the same two patterns
        if (!editMode
            && !string.IsNullOrEmpty(fallbackLang)
            && fallbackLang != currentLang)
        {
            string fallbackPathRoot = Path.Combine(Path.Combine(source, fallbackLang), name);
            if (File.Exists(fallbackPathRoot))
            {
                return fallbackPathRoot;
            }

            if (!string.IsNullOrEmpty(dir))
            {
                string fallbackPathInDir = Path.Combine(source, dir, fallbackLang, file);
                if (File.Exists(fallbackPathInDir))
                    return fallbackPathInDir;
            }
        }

        return Path.Combine(source, name);
    }

    // Construct a new quest from quest data
    public Quest(QuestData.Quest q)
    {
        game = Game.Get();

        // This happens anyway but we need it to be here before the following code is executed
        game.CurrentQuest = this;

        // Static data from the quest file
        qd = new QuestData(q);
        questPath = Path.GetDirectoryName(qd.questPath);
        originalPath = Path.GetDirectoryName(qd.questPath);

        // Initialise data
        boardItems = new Dictionary<string, BoardComponent>();
        ordered_boardItems = new List<string>();
        vars = new VarManager();
        items = new HashSet<string>();
        shops = new Dictionary<string, List<string>>();
        itemSelect = new Dictionary<string, string>();
        itemInspect = new Dictionary<string, string>();
        monsters = new List<Monster>();
        heroSelection = new Dictionary<string, List<Hero>>();
        puzzle = new Dictionary<string, Puzzle>();
        eventQuota = new Dictionary<string, int>();
        undo = new Stack<string>();
        log = new QuestLog();
        eventList = new List<string>();
        monsterSelect = new Dictionary<string, string>();
        tileSelect = new Dictionary<string, string>();

        start_time = DateTime.UtcNow;
        duration = 0;
        defaultMusicOn = q.defaultMusicOn;

        GenerateItemSelection();
        TableMatManager.Apply(this);
        eManager = new EventManager();

        // Populate null hero list, these can then be selected as hero types
        heroes = new List<Hero>();
        for (int i = 1; i <= qd.quest.maxHero; i++)
        {
            heroes.Add(new Hero(null, i));
        }

        // Set quest vars for selected expansions
        foreach (string s in game.cd.GetLoadedPackIDs())
        {
            if (s.Length > 0)
            {
                vars.SetValue("#" + s, 1);
            }
        }

        // Depreciated support for quest formats < 6
        if (game.cd.GetLoadedPackIDs().Contains("MoM1ET") && game.cd.GetLoadedPackIDs().Contains("MoM1EI") &&
            game.cd.GetLoadedPackIDs().Contains("MoM1EM"))
        {
            vars.SetValue("#MoM1E", 1);
        }

        if (game.cd.GetLoadedPackIDs().Contains("CotWT") && game.cd.GetLoadedPackIDs().Contains("CotWI") &&
            game.cd.GetLoadedPackIDs().Contains("CotWM"))
        {
            vars.SetValue("#CotW", 1);
        }

        if (game.cd.GetLoadedPackIDs().Contains("FAT") && game.cd.GetLoadedPackIDs().Contains("FAI") &&
            game.cd.GetLoadedPackIDs().Contains("FAM"))
        {
            vars.SetValue("#FA", 1);
        }

        vars.SetValue("#round", 1);
        InitializeDefaultVars(vars);
        ApplyScenarioVariant(qd.quest, vars, eManager);

        DictionaryI18n questDict = null;
        LocalizationRead.dicts.TryGetValue("qst", out questDict);
        foreach (string w in QuestValidator.Validate(qd, game.gameType is MoMGameType, game.cd.GetAll<ItemData>(), questDict, game.cd.GetAll<TileSideData>()))
        {
            ValkyrieDebug.Log("Validation warning: " + w);
        }
    }

    /// <summary>Sets default quest variables that preserve legacy behavior unless overridden.</summary>
    public static void InitializeDefaultVars(VarManager varManager)
    {
        if (!varManager.vars.ContainsKey("$jungleMythos"))
        {
            varManager.vars["$jungleMythos"] = 1f;
        }
    }

    /// <summary>Resolves targettile / targettoken on an Event or Spawn into world coordinates.</summary>
    public static bool TryResolveDynamicLocation(
        QuestData.Event qEvent,
        Dictionary<string, BoardComponent> boardItems,
        Dictionary<string, QuestData.QuestComponent> allComponents,
        IEnumerable<KeyValuePair<string, TileSideData>> tileSides = null,
        System.Random rng = null)
    {
        if (qEvent == null || (string.IsNullOrEmpty(qEvent.targetTile) && string.IsNullOrEmpty(qEvent.targetToken)))
        {
            return false;
        }
        System.Random rand = rng ?? new System.Random();

        if (!string.IsNullOrEmpty(qEvent.targetToken))
        {
            string[] names = qEvent.targetToken.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            List<Vector2> candidates = new List<Vector2>();
            foreach (string n in names)
            {
                if (boardItems != null && boardItems.TryGetValue(n, out BoardComponent bc) && bc is Token tok)
                {
                    candidates.Add(tok.qToken.location);
                }
            }
            if (candidates.Count == 0 && allComponents != null)
            {
                foreach (string n in names)
                {
                    if (allComponents.TryGetValue(n, out QuestData.QuestComponent qc) && qc.locationSpecified)
                    {
                        candidates.Add(qc.location);
                    }
                }
            }
            if (candidates.Count == 0) return false;

            Vector2 chosen = candidates[rand.Next(candidates.Count)];
            qEvent.location = qEvent.hasRelativeOffset ? chosen + qEvent.relativeOffset : chosen;
            qEvent.locationSpecified = true;
            return true;
        }

        List<QuestData.Tile> tileCandidates = new List<QuestData.Tile>();
        if (qEvent.targetTile.Trim() == "*")
        {
            if (boardItems != null)
            {
                foreach (BoardComponent bc in boardItems.Values)
                {
                    if (bc is Tile activeTile) tileCandidates.Add(activeTile.qTile);
                }
            }
            if (tileCandidates.Count == 0 && allComponents != null)
            {
                foreach (QuestData.QuestComponent qc in allComponents.Values)
                {
                    if (qc is QuestData.Tile qt && qt.locationSpecified) tileCandidates.Add(qt);
                }
            }
        }
        else
        {
            string[] names = qEvent.targetTile.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            foreach (string n in names)
            {
                if (boardItems != null && boardItems.TryGetValue(n, out BoardComponent bc) && bc is Tile activeTile)
                {
                    tileCandidates.Add(activeTile.qTile);
                }
            }
            if (tileCandidates.Count == 0 && allComponents != null)
            {
                foreach (string n in names)
                {
                    if (allComponents.TryGetValue(n, out QuestData.QuestComponent qc) && qc is QuestData.Tile qt)
                    {
                        tileCandidates.Add(qt);
                    }
                }
            }
        }
        if (tileCandidates.Count == 0) return false;

        QuestData.Tile selectedTile = tileCandidates[rand.Next(tileCandidates.Count)];
        if (qEvent.hasRelativeOffset)
        {
            qEvent.location = selectedTile.location + qEvent.relativeOffset;
        }
        else
        {
            Vector2 centerOffset = new Vector2(3.5f, -3.5f);
            if (tileSides != null)
            {
                foreach (KeyValuePair<string, TileSideData> kv in tileSides)
                {
                    if (kv.Key == selectedTile.tileSideName)
                    {
                        centerOffset = kv.Value.ContainsTrait("small")
                            ? new Vector2(1.75f, -1.75f)
                            : new Vector2(3.5f, -3.5f);
                        break;
                    }
                }
            }
            qEvent.location = selectedTile.location + centerOffset;
        }
        qEvent.locationSpecified = true;
        return true;
    }

    /// <summary>Selects a scenario variant from quest.variants, sets $variant/$variant_&lt;name&gt;, and queues any matching Event.</summary>
    public static string ApplyScenarioVariant(QuestData.Quest quest, VarManager varManager, EventManager eventManager = null, System.Random rng = null)
    {
        if (quest == null || quest.variants == null || quest.variants.Length == 0 || varManager == null)
        {
            return string.Empty;
        }

        int index = -1;
        if (varManager.vars.TryGetValue("$variant", out float preset))
        {
            int pIdx = Mathf.RoundToInt(preset) - 1;
            if (pIdx >= 0 && pIdx < quest.variants.Length) index = pIdx;
        }
        if (index < 0)
        {
            System.Random rand = rng ?? new System.Random();
            index = rand.Next(quest.variants.Length);
        }

        string chosen = quest.variants[index];
        varManager.vars["$variant"] = index + 1;
        varManager.vars["$variant_" + chosen] = 1f;
        if (eventManager != null && eventManager.events != null && eventManager.events.ContainsKey(chosen))
        {
            eventManager.QueueEvent(chosen);
        }
        return chosen;
    }

    /// <summary>Returns true if data contains any trait listed in excludedTraits.</summary>
    public static bool HasExcludedTrait(GenericData data, string[] excludedTraits)
    {
        if (data == null || excludedTraits == null || excludedTraits.Length == 0) return false;
        foreach (string t in excludedTraits)
        {
            if (data.ContainsTrait(t)) return true;
        }
        return false;
    }

    public void GenerateItemSelection()
    {
        // Clear shops
        shops = new Dictionary<string, List<string>>();

        // Clear item matches
        itemSelect = new Dictionary<string, string>();

        // Determine fame level
        int fame = 1;
        if (vars.GetValue("$%fame") >= vars.GetValue("$%famenoteworthy")) fame = 2;
        if (vars.GetValue("$%fame") >= vars.GetValue("$%fameimpressive")) fame = 3;
        if (vars.GetValue("$%fame") >= vars.GetValue("$%famecelebrated")) fame = 4;
        if (vars.GetValue("$%fame") >= vars.GetValue("$%fameheroic")) fame = 5;
        if (vars.GetValue("$%fame") >= vars.GetValue("$%famelegendary")) fame = 6;

        // Determine monster types
        bool progress = false;
        bool force = false;
        bool done = false;
        while (!done)
        {
            progress = false;
            foreach (KeyValuePair<string, QuestData.QuestComponent> kv in qd.components)
            {
                QuestData.QItem qItem = kv.Value as QuestData.QItem;
                if (qItem != null)
                {
                    progress |= AttemptItemMatch(qItem, fame, force);
                    if (progress && force) force = false;
                }
            }

            if (!progress && !force)
            {
                force = true;
            }
            else if (!progress && force)
            {
                done = true;
            }
        }

        vars.SetValue("$restock", 0);
    }


    public bool AttemptItemMatch(QuestData.QItem qItem, int fame, bool force = true)
    {
        if (itemSelect.ContainsKey(qItem.sectionName))
        {
            return false;
        }

        if ((qItem.traitpool.Length + qItem.traits.Length) == 0)
        {
            foreach (string t in qItem.itemName)
            {
                if (itemSelect.ContainsKey(t))
                {
                    itemSelect.Add(qItem.sectionName, itemSelect[t]);
                    return true;
                }

                if (t.IndexOf("QItem") == 0)
                {
                    return false;
                }
                // Item type might exist in content packs
                else if (game.cd.ContainsKey<ItemData>(t))
                {
                    itemSelect.Add(qItem.sectionName, t);
                    return true;
                }
            }
        }
        else
        {
            // List of exclusions
            List<string> exclude = new List<string>();
            foreach (string t in qItem.itemName)
            {
                if (itemSelect.ContainsKey(t))
                {
                    exclude.Add(itemSelect[t]);
                }
                else if (t.IndexOf("QItem") == 0 && !force)
                {
                    return false;
                }
                else
                {
                    exclude.Add(t);
                }
            }

            // add user inventory in exclude list
            exclude.AddRange(items);

            // we don't want duplicate in the shop
            exclude.AddRange(itemSelect.Values.ToList());

            IEnumerable<KeyValuePair<string, ItemData>> allItems = game.cd.GetAll<ItemData>();
            List<string> list = FindMatchingItemKeys(qItem, allItems, exclude, fame, true);

            if (list.Count == 0)
            {
                game.CurrentQuest.log.Add(new LogEntry("Warning: Unable to find an item for QItem: " + qItem.sectionName,
                    true));
                // Fall back to matching any single requested trait so {c:QItem} does not render raw IDs
                list = FindMatchingItemKeys(qItem, allItems, exclude, fame, false);
                if (list.Count == 0)
                {
                    list = FindMatchingItemKeys(qItem, allItems, new List<string>(), fame, false);
                }
                if (list.Count == 0)
                {
                    return false;
                }
            }

            // Pick item at random from candidates
            itemSelect.Add(qItem.sectionName, list[Random.Range(0, list.Count)]);
            return true;
        }

        return false;
    }

    /// <summary>Returns the count of items matching the QItem's traits and traitpool.</summary>
    public static int CountMatchingItems(QuestData.QItem qItem, IEnumerable<KeyValuePair<string, ItemData>> allItems)
    {
        return FindMatchingItemKeys(qItem, allItems, new List<string>(), 0, true).Count;
    }

    /// <summary>Finds item keys matching the QItem's traits/traitpool (strict or single-trait fallback).</summary>
    public static List<string> FindMatchingItemKeys(
        QuestData.QItem qItem,
        IEnumerable<KeyValuePair<string, ItemData>> allItems,
        ICollection<string> exclude,
        int fame,
        bool requireAllTraits)
    {
        List<string> list = new List<string>();
        foreach (KeyValuePair<string, ItemData> kv in allItems)
        {
            if (exclude.Contains(kv.Key) || HasExcludedTrait(kv.Value, qItem.traitExclude)) continue;

            if (fame > 0 && kv.Value.minFame > 0)
            {
                if (kv.Value.minFame > fame || kv.Value.maxFame < fame) continue;
            }

            if (requireAllTraits)
            {
                bool missingTrait = false;
                foreach (string t in qItem.traits)
                {
                    if (!kv.Value.ContainsTrait(t))
                    {
                        missingTrait = true;
                        break;
                    }
                }
                if (missingTrait) continue;

                bool oneFound = (qItem.traitpool.Length == 0);
                foreach (string t in qItem.traitpool)
                {
                    if (kv.Value.ContainsTrait(t))
                    {
                        oneFound = true;
                        break;
                    }
                }
                if (oneFound)
                {
                    list.Add(kv.Key);
                }
            }
            else
            {
                bool anyMatch = false;
                foreach (string t in qItem.traits)
                {
                    if (kv.Value.ContainsTrait(t)) { anyMatch = true; break; }
                }
                if (!anyMatch)
                {
                    foreach (string t in qItem.traitpool)
                    {
                        if (kv.Value.ContainsTrait(t)) { anyMatch = true; break; }
                    }
                }
                if (anyMatch)
                {
                    list.Add(kv.Key);
                }
            }
        }
        return list;
    }

    public bool RuntimeMonsterSelection(string spawn_name)
    {
        // Determine monster types
        if (qd.components.ContainsKey(spawn_name))
        {
            QuestData.Spawn qs = qd.components[spawn_name] as QuestData.Spawn;
            return AttemptMonsterMatch(qs);
        }
        else
        {
            return false;
        }
    }

    public bool AttemptMonsterMatch(QuestData.Spawn spawn, bool force = true)
    {
        if (monsterSelect.ContainsKey(spawn.sectionName))
        {
            return true;
        }

        if ((spawn.mTraitsPool.Length + spawn.mTraitsRequired.Length) == 0)
        {
            foreach (string t in spawn.mTypes)
            {
                if (monsterSelect.ContainsKey(t))
                {
                    monsterSelect.Add(spawn.sectionName, monsterSelect[t]);
                    return true;
                }

                if (t.IndexOf("Spawn") == 0)
                {
                    return false;
                }

                string monster = t;
                if (monster.IndexOf("Monster") != 0 && monster.IndexOf("CustomMonster") != 0)
                {
                    monster = "Monster" + monster;
                }

                // Monster type might be a unique for this quest
                if (game.CurrentQuest.qd.components.ContainsKey(monster))
                {
                    monsterSelect.Add(spawn.sectionName, monster);
                    return true;
                }
                // Monster type might exist in content packs, 'Monster' is optional
                else if (game.cd.ContainsKey<MonsterData>(monster))
                {
                    monsterSelect.Add(spawn.sectionName, monster);
                    return true;
                }
            }
        }
        else
        {
            // List of exclusions
            List<string> exclude = new List<string>();
            foreach (string t in spawn.mTypes)
            {
                if (monsterSelect.ContainsKey(t))
                {
                    exclude.Add(monsterSelect[t]);
                }
                else if (t.IndexOf("Spawn") == 0 && !force)
                {
                    return false;
                }
                else
                {
                    exclude.Add(t);
                }
            }

            if (game.gameType.TypeName() == "D2E")
            {
                // monster already selected
                foreach (KeyValuePair<string, string> entry in monsterSelect)
                {
                    if (!exclude.Contains(entry.Value))
                    {
                        exclude.Add(entry.Value);
                    }
                }

                // monster already present in the board
                foreach (Monster entry in monsters)
                {
                    if (!exclude.Contains(entry.monsterData.sectionName))
                    {
                        exclude.Add(entry.monsterData.sectionName);
                    }
                }
            }

            // Start a list of matches
            List<string> list = new List<string>();
            foreach (KeyValuePair<string, MonsterData> kv in game.cd.GetAll<MonsterData>())
            {
                if (HasExcludedTrait(kv.Value, spawn.mTraitsExclude)) continue;
                bool allFound = true;
                foreach (string t in spawn.mTraitsRequired)
                {
                    // Does the monster have this trait?
                    if (!kv.Value.ContainsTrait(t))
                    {
                        // Trait missing, exclude monster
                        allFound = false;
                    }
                }

                // Must have one of these traits
                bool oneFound = (spawn.mTraitsPool.Length == 0);
                foreach (string t in spawn.mTraitsPool)
                {
                    // Does the monster have this trait?
                    if (kv.Value.ContainsTrait(t))
                    {
                        oneFound = true;
                    }
                }

                bool excludeBool = false;
                foreach (string t in exclude)
                {
                    if (t.Equals(kv.Key)) excludeBool = true;
                }

                // Monster has all traits
                if (allFound && oneFound && !excludeBool)
                {
                    list.Add(kv.Key);
                }
            }

            foreach (KeyValuePair<string, QuestData.QuestComponent> kv in game.CurrentQuest.qd.components)
            {
                QuestData.CustomMonster cm = kv.Value as QuestData.CustomMonster;
                if (cm == null) continue;

                string[] traits = cm.traits;
                // Check for content data monster defined as base
                if (game.cd.TryGet(cm.baseMonster, out MonsterData baseMonster))
                {
                    if (traits.Length == 0)
                    {
                        traits = baseMonster.traits;
                    }
                }

                bool allFound = true;
                foreach (string t in spawn.mTraitsRequired)
                {
                    // Does the monster have this trait?
                    if (!InArray(traits, t))
                    {
                        // Trait missing, exclude monster
                        allFound = false;
                    }
                }

                // Must have one of these traits
                bool oneFound = (spawn.mTraitsPool.Length == 0);
                foreach (string t in spawn.mTraitsPool)
                {
                    // Does the monster have this trait?
                    if (InArray(traits, t))
                    {
                        oneFound = true;
                    }
                }

                bool excludeBool = false;
                foreach (string t in exclude)
                {
                    if (t.Equals(kv.Key)) excludeBool = true;
                }

                // Monster has all traits
                if (allFound && oneFound && !excludeBool)
                {
                    list.Add(kv.Key);
                }
            }

            if (list.Count == 0)
            {
                ValkyrieDebug.Log("Error: Unable to find monster of traits specified in event: " + spawn.sectionName);
                game.CurrentQuest.log.Add(new LogEntry(
                    "Error: Unable to find monster of traits specified in spawn event: " + spawn.sectionName, true));
                return false;
            }

            // Pick monster at random from candidates
            monsterSelect.Add(spawn.sectionName, list[Random.Range(0, list.Count)]);
            return true;
        }

        return false;
    }

    public static bool InArray(string[] array, string item)
    {
        foreach (string s in array)
        {
            if (s.Equals(item)) return true;
        }

        return false;
    }

    // Construct a quest from save data string
    // Used for undo
    public Quest(string save)
    {
        LoadQuest(IniRead.ReadFromString(save));
    }

    // Construct a quest from save iniData
    public Quest(IniData saveData)
    {
        LoadQuest(saveData);
    }

    public void ChangeQuest(string path)
    {
        Game game = Game.Get();

        // Clean up everything marked as 'board'
        foreach (GameObject go in GameObject.FindGameObjectsWithTag(Game.BOARD))
        {
            // do not destroy Quest UI panel in case we are using it again :
            // findGameObject would find it as "Actual object destruction is always delayed until after the current Update loop" (see issue #820)
            if (go.name != "QuestUICanvas")
                Object.Destroy(go);
        }

        game.tokenBoard.tc.Clear();

        phase = MoMPhase.investigator;
        game.cc.gameObject.transform.position = new Vector3(0, 0, -8);

        game.cc.minLimit = false;
        game.cc.maxLimit = false;

        // Set static quest data
        if (path.StartsWith("\\") || path.StartsWith("/"))
        {
            path = path.Substring(1, path.Length - 1);
        }

        string questToTransition = game.CurrentQuest.originalPath + Path.DirectorySeparatorChar + path;
        if (game.CurrentQuest.fromSavegame)
        {
            questToTransition = ContentData.ValkyrieLoadQuestPath + Path.DirectorySeparatorChar + path;
        }

        qd = new QuestData(questToTransition);
        // set questPath but do not set original path, as we are loading from within a quest here.
        questPath = Path.GetDirectoryName(qd.questPath);

        vars.TrimQuest();

        undo = new Stack<string>();

        // Initialise data
        boardItems = new Dictionary<string, BoardComponent>();
        ordered_boardItems = new List<string>();
        monsters = new List<Monster>();
        heroSelection = new Dictionary<string, List<Hero>>();
        puzzle = new Dictionary<string, Puzzle>();
        eventQuota = new Dictionary<string, int>();
        undo = new Stack<string>();
        monsterSelect = new Dictionary<string, string>();
        tileSelect = new Dictionary<string, string>();
        itemSelect = new Dictionary<string, string>();
        itemInspect = new Dictionary<string, string>();
        shops = new Dictionary<string, List<string>>();
        activeShop = "";

        GenerateItemSelection();
        TableMatManager.Apply(this);
        eManager = new EventManager();

        // Set quest vars for selected expansions
        foreach (string s in game.cd.GetLoadedPackIDs())
        {
            if (s.Length > 0)
            {
                vars.SetValue("#" + s, 1);
            }
        }

        vars.SetValue("#round", 1);

        // Set quest flag based on hero count
        int heroCount = 0;
        foreach (Hero h in heroes)
        {
            h.activated = false;
            h.defeated = false;
            h.selected = false;
            if (h.heroData != null)
            {
                heroCount++;
                // Create variable to value 1 for each selected Hero and Class
                game.CurrentQuest.vars.SetValue("#" + h.heroData.sectionName, 1);
                if (!string.IsNullOrEmpty(h.className))
                {
                    game.CurrentQuest.vars.SetValue("#" + h.className, 1);
                }
            }
        }

        game.CurrentQuest.vars.SetValue("#heroes", heroCount);

        List<string> music = new List<string>();
        foreach (AudioData ad in game.cd.Values<AudioData>())
        {
            if (ad.ContainsTrait("quest")) music.Add(ad.file);
        }

        game.audioControl.PlayDefaultQuestMusic(music);

        // Update the screen
        game.monsterCanvas.UpdateList();
        game.heroCanvas.UpdateStatus();

        // when starting a new quest, reset round countroller
        game.roundControl.Reset();

        // Start round events
        eManager.EventTriggerType("StartRound", false);
        // Start the quest (top of stack)
        eManager.EventTriggerType("EventStart", false);
        eManager.TriggerEvent();
        SaveManager.Save(0);
    }

}
