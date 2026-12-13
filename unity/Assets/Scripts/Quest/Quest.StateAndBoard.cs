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
    // Read save data
    public void LoadQuest(IniData saveData)
    {
        game = Game.Get();
        
        fromSavegame = true;

        // Set static quest data
        qd = new QuestData(saveData.Get("Quest", "path"));

        // This happens anyway but we need it to be here before the following code is executed (also needed for loading saves)
        game.CurrentQuest = this;
        
        // Get state
        bool.TryParse(saveData.Get("Quest", "heroesSelected"), out heroesSelected);
        bool horror;
        bool.TryParse(saveData.Get("Quest", "horror"), out horror);
        if (horror)
        {
            phase = MoMPhase.horror;
        }

        // Set camera
        float camx, camy, camz;
        float.TryParse(saveData.Get("Quest", "camx"), out camx);
        float.TryParse(saveData.Get("Quest", "camy"), out camy);
        float.TryParse(saveData.Get("Quest", "camz"), out camz);
        game.cc.gameObject.transform.position = new Vector3(camx, camy, camz);

        game.cc.minLimit = false;
        if (saveData.Get("Quest", "camxmin").Length > 0)
        {
            game.cc.minLimit = true;
            int.TryParse(saveData.Get("Quest", "camxmin"), out game.cc.minPanX);
            int.TryParse(saveData.Get("Quest", "camymin"), out game.cc.minPanY);
        }

        game.cc.maxLimit = false;
        if (saveData.Get("Quest", "camxmax").Length > 0)
        {
            game.cc.maxLimit = true;
            int.TryParse(saveData.Get("Quest", "camxmax"), out game.cc.maxPanX);
            int.TryParse(saveData.Get("Quest", "camymax"), out game.cc.maxPanY);
        }

        shops = new Dictionary<string, List<string>>();
        if (saveData.Get("Shops") != null)
        {
            foreach (KeyValuePair<string, string> kv in saveData.Get("Shops"))
            {
                List<string> shopList = new List<string>();
                foreach (string s in kv.Value.Split(" ".ToCharArray(), StringSplitOptions.RemoveEmptyEntries))
                {
                    shopList.Add(s);
                }

                shops.Add(kv.Key, shopList);
            }
        }

        activeShop = "";
        if (saveData.Get("ActiveShop") != null)
        {
            foreach (KeyValuePair<string, string> kv in saveData.Get("ActiveShop"))
            {
                activeShop = kv.Key;
            }
        }

        // Restore event log
        log = new QuestLog();
        foreach (KeyValuePair<string, string> kv in saveData.Get("Log"))
        {
            log.Add(new LogEntry(kv.Key, kv.Value));
        }

        // Restore event list (do nothing if empty: '??' is here to avoid null exception)
        eventList = new List<string>();
        foreach (KeyValuePair<string, string> kv in saveData.Get("EventList") ??
                                                    Enumerable.Empty<KeyValuePair<string, string>>())
        {
            eventList.Add(kv.Value);
        }

        // Set start time to now
        start_time = DateTime.UtcNow;
        // get previous duration, if not present, we are using an old savegame so do not use the duration
        if (!int.TryParse(saveData.Get("Quest", "duration"), out duration))
        {
            duration = -1;
        }

        Dictionary<string, string> saveVars = saveData.Get("Vars");
        vars = new VarManager(saveVars);
        InitializeDefaultVars(vars);

        itemSelect = saveData.Get("SelectItem");
        if (itemSelect == null)
        {
            // Support old saves
            itemSelect = new Dictionary<string, string>();
            GenerateItemSelection();
        }

        itemInspect = saveData.Get("ItemInspect");
        if (itemInspect == null)
        {
            itemInspect = new Dictionary<string, string>();
        }

        // Set items
        items = new HashSet<string>();
        Dictionary<string, string> saveItems = saveData.Get("Items");
        foreach (KeyValuePair<string, string> kv in saveItems)
        {
            items.Add(kv.Key);
        }

        originalPath = saveData.Get("Quest", "originalpath");
        questPath = saveData.Get("Quest", "path");

        monsterSelect = saveData.Get("SelectMonster");
        if (monsterSelect == null)
        {
            // Support old saves
            monsterSelect = new Dictionary<string, string>();
        }

        tileSelect = saveData.Get("SelectTile");
        if (tileSelect == null)
        {
            tileSelect = new Dictionary<string, string>();
        }

        // Clear all tokens
        game.tokenBoard.Clear();
        // Clean up everything marked as 'board'
        foreach (GameObject go in GameObject.FindGameObjectsWithTag(Game.BOARD))
            Object.Destroy(go);

        // Repopulate items on the baord
        boardItems = new Dictionary<string, BoardComponent>();
        ordered_boardItems = new List<string>();
        Dictionary<string, string> saveBoard = saveData.Get("Board");
        foreach (KeyValuePair<string, string> kv in saveBoard)
        {
            string boardItem = kv.Key;
            if (boardItem[0] == '\\')
            {
                boardItem = boardItem.Substring(1);
            }

            if (!qd.components.ContainsKey(boardItem))
            {
                ValkyrieDebug.Log("Missing component:" + boardItem + "Probably corrupted save");
            }

            if (boardItem.IndexOf("Door") == 0)
            {
                boardItems.Add(boardItem, new Door(qd.components[boardItem] as QuestData.Door, game));
                ordered_boardItems.Add(boardItem);
            }

            if (boardItem.IndexOf("Token") == 0)
            {
                boardItems.Add(boardItem, new Token(qd.components[boardItem] as QuestData.Token, game));
                ordered_boardItems.Add(boardItem);
            }

            if (boardItem.IndexOf("Tile") == 0)
            {
                boardItems.Add(boardItem, new Tile(qd.components[boardItem] as QuestData.Tile, game));
                ordered_boardItems.Add(boardItem);
            }

            if (boardItem.IndexOf("UI") == 0)
            {
                boardItems.Add(boardItem, new UI(qd.components[boardItem] as QuestData.UI, game));
                ordered_boardItems.Add(boardItem);
            }

            if (boardItem.IndexOf("#shop") == 0)
            {
                boardItems.Add(boardItem, new ShopInterface(new List<string>(), Game.Get(), activeShop));
                ordered_boardItems.Add(boardItem);
            }
        }

        // Clean undo stack (we don't save undo stack)
        // When performing undo this is replaced later
        undo = new Stack<string>();

        // Fetch hero state
        heroes = new List<Hero>();
        monsters = new List<Monster>();
        int heroCount = 0;
        foreach (KeyValuePair<string, Dictionary<string, string>> kv in saveData.data)
        {
            // Only real heroes contains key "type" in loaded dictionary
            if (kv.Key.IndexOf("Hero") == 0 && kv.Key.IndexOf("HeroSelection") != 0 && kv.Value.ContainsKey("type"))
            {
                heroCount++;
                heroes.Add(new Hero(kv.Value));
            }
        }

        game.CurrentQuest.vars.SetValue("#heroes", heroCount);

        // Monsters must be after heros because some activations refer to heros
        foreach (KeyValuePair<string, Dictionary<string, string>> kv in saveData.data)
        {
            if (kv.Key.IndexOf("Monster") == 0)
            {
                monsters.Add(new Monster(kv.Value));
            }
        }

        // Restore hero selections
        heroSelection = new Dictionary<string, List<Hero>>();
        Dictionary<string, string> saveSelection = saveData.Get("HeroSelection");
        foreach (KeyValuePair<string, string> kv in saveSelection)
        {
            // List of selected heroes
            string[] selectHeroes = kv.Value.Split(" ".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
            List<Hero> heroList = new List<Hero>();

            foreach (string s in selectHeroes)
            {
                foreach (Hero h in heroes)
                {
                    // Match hero id
                    int id;
                    int.TryParse(s, out id);
                    if (id == h.id)
                    {
                        heroList.Add(h);
                    }
                }
            }

            // Add this selection
            heroSelection.Add(kv.Key, heroList);
        }

        puzzle = new Dictionary<string, Puzzle>();
        foreach (KeyValuePair<string, Dictionary<string, string>> kv in saveData.data)
        {
            if (kv.Key.IndexOf("PuzzleSlide") == 0)
            {
                puzzle.Add(kv.Key.Substring("PuzzleSlide".Length, kv.Key.Length - "PuzzleSlide".Length),
                    new PuzzleSlide(kv.Value));
            }

            if (kv.Key.IndexOf("PuzzleCode") == 0)
            {
                puzzle.Add(kv.Key.Substring("PuzzleCode".Length, kv.Key.Length - "PuzzleCode".Length),
                    new PuzzleCode(kv.Value));
            }

            if (kv.Key.IndexOf("PuzzleImage") == 0)
            {
                puzzle.Add(kv.Key.Substring("PuzzleImage".Length, kv.Key.Length - "PuzzleImage".Length),
                    new PuzzleImage(kv.Value));
            }

            if (kv.Key.IndexOf("PuzzleTower") == 0)
            {
                puzzle.Add(kv.Key.Substring("PuzzleTower".Length, kv.Key.Length - "PuzzleTower".Length),
                    new PuzzleTower(kv.Value));
            }
            if (kv.Key.IndexOf("PuzzlePipe") == 0)
            {
                puzzle.Add(kv.Key.Substring("PuzzlePipe".Length), new PuzzlePipe(kv.Value));
            }
            if (kv.Key.IndexOf("PuzzleRotate") == 0)
            {
                puzzle.Add(kv.Key.Substring("PuzzleRotate".Length), new PuzzleRotate(kv.Value));
            }
            if (kv.Key.IndexOf("PuzzleLock") == 0)
            {
                puzzle.Add(kv.Key.Substring("PuzzleLock".Length), new PuzzleLock(kv.Value));
            }
        }

        // Restore event quotas
        eventQuota = new Dictionary<string, int>();
        foreach (KeyValuePair<string, string> kv in saveData.Get("EventQuota"))
        {
            int value;
            int.TryParse(kv.Value, out value);
            eventQuota.Add(kv.Key, value);
        }

        eManager = new EventManager(saveData.Get("EventManager"));

        // Update the screen
        game.stageUI = new NextStageButton();
        game.monsterCanvas.UpdateList();
        game.heroCanvas.UpdateStatus();

        var loadedDefaultOn = Boolean.TryParse(saveData.Get("Quest", "defaultmusicon"), out bool defaultOn);
        defaultMusicOn = !loadedDefaultOn || defaultOn;
        // Start quest music
        game.PlayDefaultQuestMusic();
        List<string> music = new List<string>();
        if (saveData.Get("Music") != null)
        {
            music = new List<string>(saveData.Get("Music").Values);
            List<string> toPlay = new List<string>();
            foreach (string s in music)
            {
                if (game.cd.TryGet(s, out AudioData musicData))
                {
                    toPlay.Add(musicData.file);
                }
                else
                {
                    toPlay.Add(FindLocalisedMultimediaFile(s, Path.GetDirectoryName(qd.questPath)));
                }
            }

            game.audioControl.PlayMusic(toPlay);
        }
    }

    // Save to the undo stack
    // This is called on user actions (such as defeated monsters, heros activated)
    public void Save()
    {
        undo.Push(ToString(false));
    }

    // Load from the undo stack
    public void Undo()
    {
        // Nothing to undo
        if (undo.Count == 0) return;
        // Load the old state.  This will also set game.CurrentQuest
        var currentLog = this.log;
        currentLog.Add(new LogEntry("Notice: Undo", true));     
        Quest oldQuest = new Quest(undo.Pop());
        // Transfer the undo stack to the loaded state
        oldQuest.undo = undo;
        oldQuest.log = currentLog;
    }

    // This function adjusts morale.  We don't write directly so that NoMorale can be triggered
    // Delay is used if we can't raise the nomorale event at this point (need to recall this later)
    public void AdjustMorale(int m, bool delay = false)
    {
        Game game = Game.Get();

        float morale = vars.GetValue("$%morale") + m;
        vars.SetValue("$%morale", morale);

        // Test for no morale ending
        if (morale < 0)
        {
            morale = 0;
            game.moraleDisplay.Update();
            // Hold loss during activation
            if (delay)
            {
                morale = -1;
                return;
            }

            eManager.EventTriggerType("NoMorale");
        }

        game.moraleDisplay.Update();
    }

    // Function to return a hero at random
    public Hero GetRandomHero()
    {
        // We have to create a list with the null heroes trimmed
        List<Hero> hList = new List<Hero>();
        foreach (Hero h in heroes)
        {
            if (h.heroData != null)
            {
                hList.Add(h);
            }
        }

        return hList[Random.Range(0, hList.Count)];
    }

    public int GetHeroCount()
    {
        int count = 0;
        foreach (Hero h in heroes)
        {
            if (h.heroData != null)
            {
                count++;
            }
        }

        return count;
    }

    // Add a list of components (token, tile, etc)
    public void Add(string[] names, bool shop = false)
    {
        foreach (string s in names)
        {
            Add(s, shop);
        }
    }

    // Add a component to the board
    public void Add(string name, bool shop = false)
    {
        // Check that the component is valid
        if (!game.CurrentQuest.qd.components.ContainsKey(name))
        {
            ValkyrieDebug.Log("Error: Unable to create missing quest component: " + name);
            Application.Quit();
        }

        // Add to active list
        QuestData.QuestComponent qc = game.CurrentQuest.qd.components[name];

        if (boardItems.ContainsKey(name)) return;

        // Add to board
        if (qc is QuestData.Tile)
        {
            boardItems.Add(name, new Tile((QuestData.Tile) qc, game));
            ordered_boardItems.Add(name);
        }

        if (qc is QuestData.Door)
        {
            boardItems.Add(name, new Door((QuestData.Door) qc, game));
            ordered_boardItems.Add(name);
        }

        if (qc is QuestData.Token)
        {
            boardItems.Add(name, new Token((QuestData.Token) qc, game));
            ordered_boardItems.Add(name);
        }

        if (qc is QuestData.UI)
        {
            boardItems.Add(name, new UI((QuestData.UI) qc, game));
            ordered_boardItems.Add(name);
        }

        if (qc is QuestData.QItem && !shop)
        {
            if (itemSelect.ContainsKey(name))
            {
                items.Add(itemSelect[name]);
                if (((QuestData.QItem) qc).inspect.Length > 0)
                {
                    if (game.CurrentQuest.itemInspect.ContainsKey(itemSelect[name]))
                    {
                        game.CurrentQuest.itemInspect.Remove(itemSelect[name]);
                    }

                    game.CurrentQuest.itemInspect.Add(itemSelect[name], ((QuestData.QItem) qc).inspect);
                }
            }
        }
    }

    // Remove a list of active components
    public void Remove(string[] names)
    {
        foreach (string s in names)
        {
            Remove(s);
        }
    }

    // Remove an activate component
    public void Remove(string name)
    {
        if (boardItems.ContainsKey(name))
        {
            boardItems[name].Remove();
            boardItems.Remove(name);
            ordered_boardItems.Remove(name);
        }

        if (monsterSelect.ContainsKey(name))
        {
            List<Monster> toRemove = new List<Monster>();
            foreach (Monster m in monsters)
            {
                if (m.monsterData.sectionName.Equals(monsterSelect[name]))
                {
                    toRemove.Add(m);
                }
            }

            foreach (Monster m in toRemove)
            {
                monsters.Remove(m);
                game.monsterCanvas.UpdateList();
                game.CurrentQuest.vars.SetValue("#monsters", game.CurrentQuest.monsters.Count);
            }
        }

        if (itemSelect.ContainsKey(name) && items.Contains(itemSelect[name]))
        {
            items.Remove(itemSelect[name]);
            if (itemInspect.ContainsKey(itemSelect[name]))
            {
                itemInspect.Remove(itemSelect[name]);
            }
        }

        if (name.Equals("#monsters"))
        {
            monsters.Clear();
            if (game != null && game.monsterCanvas != null)
            {
                game.monsterCanvas.UpdateList();
            }
            if (vars != null)
            {
                vars.SetValue("#monsters", 0);
            }
        }

        if (name.Equals("#boardcomponents"))
        {
            foreach (BoardComponent bc in boardItems.Values)
            {
                bc.Remove();
            }

            boardItems.Clear();
            ordered_boardItems.Clear();
        }

        if (name.Equals("#uicomponents"))
        {
            List<string> toRemove = new List<string>();
            foreach (KeyValuePair<string, BoardComponent> kv in boardItems)
            {
                if (kv.Value is UI)
                {
                    kv.Value.Remove();
                    toRemove.Add(kv.Key);
                }
            }

            foreach (string s in toRemove)
            {
                boardItems.Remove(s);
                ordered_boardItems.Remove(s);
            }
        }

        if (name.Equals("#doors"))
        {
            List<string> toRemove = new List<string>();
            foreach (KeyValuePair<string, BoardComponent> kv in boardItems)
            {
                if (kv.Value is Door)
                {
                    kv.Value.Remove();
                    toRemove.Add(kv.Key);
                }
            }

            foreach (string s in toRemove)
            {
                boardItems.Remove(s);
                ordered_boardItems.Remove(s);
            }
        }

        if (name.Equals("#tiles"))
        {
            List<string> toRemove = new List<string>();
            foreach (KeyValuePair<string, BoardComponent> kv in boardItems)
            {
                if (kv.Value is Tile)
                {
                    kv.Value.Remove();
                    toRemove.Add(kv.Key);
                }
            }

            foreach (string s in toRemove)
            {
                boardItems.Remove(s);
                ordered_boardItems.Remove(s);
            }
        }

        if (name.Equals("#qitems"))
        {
            List<string> toRemove = new List<string>();
            foreach (KeyValuePair<string, string> kv in itemSelect)
            {
                if (items.Contains(kv.Value))
                {
                    items.Remove(kv.Value);
                    if (itemInspect.ContainsKey(kv.Value))
                    {
                        itemInspect.Remove(kv.Value);
                    }
                    toRemove.Add(kv.Key);
                }
            }
            
            // We should probably remove the QItem from itemSelect?
            // "Remove" function usually removes components from "active" lists.
            // But QItems are not in BoardItems.
            // If we remove from itemSelect, we lose the mapping?
            // But the item is gone from inventory.
            // If the QItem is triggered again, it will try to re-add?
            // "Remove" means revert the effect of adding.
            // So removing from "items" is correct.
            // Wait, "itemSelect" is populated at quest start based on available items.
            // Should not modify "itemSelect".
        }

        if (name.Equals("#tokens"))
        {
            List<string> toRemove = new List<string>();
            foreach (KeyValuePair<string, BoardComponent> kv in boardItems)
            {
                if (kv.Value is Token)
                {
                    kv.Value.Remove();
                    toRemove.Add(kv.Key);
                }
            }

            foreach (string s in toRemove)
            {
                boardItems.Remove(s);
                ordered_boardItems.Remove(s);
            }
        }
    }

    public bool UIItemsPresent()
    {
        foreach (BoardComponent c in boardItems.Values)
        {
            if (c is UI) return true;
            if (c is ShopInterface) return true;
        }

        return false;
    }

    // Remove all active components
    public void RemoveAll()
    {
        foreach (KeyValuePair<string, BoardComponent> kv in boardItems)
        {
            kv.Value.Remove();
        }

        boardItems.Clear();
        ordered_boardItems.Clear();
    }

    // Change the transparency of a component on the board
    public void ChangeAlpha(string name, float alpha)
    {
        // Check is component is active
        if (!boardItems.ContainsKey(name)) return;
        boardItems[name].SetVisible(alpha);
    }

    // Change the transparency of all board components
    public void ChangeAlphaAll()
    {
        foreach (KeyValuePair<string, BoardComponent> kv in boardItems)
        {
            kv.Value.SetVisible(game.editorTransparency);
        }
    }

    public void Update()
    {
        foreach (KeyValuePair<string, BoardComponent> kv in boardItems)
        {
            kv.Value.UpdateAlpha(Time.deltaTime);
        }
    }

    override public string ToString()
    {
        return ToString(true);
    } 
    
    // Save the quest state to a string for save games and undo
    public string ToString(bool includeLog)
    {
        //Game game = Game.Get();
        string nl = Environment.NewLine;
        // General quest state block
        string r = "[Quest]" + nl;

        r += "time=" + DateTime.Now.ToString() + nl;

        // Current game duration + duration of previous game session before loading
        if (duration >= 0)
        {
            TimeSpan current_duration = DateTime.UtcNow.Subtract(start_time);
            r += "duration=" + (int) (this.duration + current_duration.TotalMinutes) + nl;
        }
        else
        {
            // if previous duration is invalid, we are using an old savegame do not try to calculate anything
            r += "duration=" + (-1) + nl;
        }

        // Save valkyrie version
        r += "valkyrie=" + game.version + nl;

        r += "path=" + qd.questPath + nl;
        r += "originalpath=" + originalPath + nl;
        r += "questname=" + qd.quest.name.Translate() + nl;

        if (phase == MoMPhase.horror)
        {
            r += "horror=true" + nl;
        }
        else
        {
            r += "horror=false" + nl;
        }

        r += "heroesSelected=" + heroesSelected + nl;
        r += "camx=" + game.cc.gameObject.transform.position.x + nl;
        r += "camy=" + game.cc.gameObject.transform.position.y + nl;
        r += "camz=" + game.cc.gameObject.transform.position.z + nl;
        if (game.cc.minLimit)
        {
            r += "camxmin=" + game.cc.minPanX + nl;
            r += "camymin=" + game.cc.minPanY + nl;
        }

        if (game.cc.maxLimit)
        {
            r += "camxmax=" + game.cc.maxPanX + nl;
            r += "camymax=" + game.cc.maxPanY + nl;
        }

        r += "[Packs]" + nl;
        foreach (string pack in game.cd.GetLoadedPackIDs())
        {
            r += pack + nl;
        }

        r += "[Board]" + nl;
        // we need to use an ordered list of board item, to preserve items stacking order, Dictionary do not preserve order
        // foreach (KeyValuePair<string, BoardComponent> kv in boardItems)
        foreach (string item in ordered_boardItems)
        {
            // Hack to prevent items from being treated as comments
            r += '\\' + item + nl;
        }

        r += vars.ToString();

        r += "[Items]" + nl;
        foreach (string s in items)
        {
            r += s + nl;
        }

        // Hero selection is a list of selections, each with space separated hero lists
        r += "[HeroSelection]" + nl;
        foreach (KeyValuePair<string, List<Hero>> kv in heroSelection)
        {
            r += kv.Key + "=";
            foreach (Hero h in kv.Value)
            {
                r += h.id + " ";
            }

            r = r.Substring(0, r.Length - 1) + nl;
        }

        // Save event quotas
        r += "[EventQuota]" + nl;
        foreach (KeyValuePair<string, int> kv in eventQuota)
        {
            r += kv.Key + "=" + kv.Value + nl;
        }

        // Save hero state
        foreach (Hero h in heroes)
        {
            r += h.ToString();
        }

        // Save monster state
        foreach (Monster m in monsters)
        {
            r += m.ToString();
        }

        foreach (KeyValuePair<string, Puzzle> kv in puzzle)
        {
            r += kv.Value.ToString(kv.Key);
        }

        int i = 0;
        r += "[Log]" + nl;
        
        if (includeLog)
        {
            foreach (LogEntry e in log)
            {
                r += e.ToString(i++);
            }
        }

        r += "[EventList]" + nl;
        i = 0;
        foreach (string eventName in eventList)
        {
            r += "Event" + i + "=" + eventName + nl;
            i++;
        }

        r += "[SelectMonster]" + nl;
        foreach (KeyValuePair<string, string> kv in monsterSelect)
        {
            r += kv.Key + "=" + kv.Value + nl;
        }

        r += "[SelectTile]" + nl;
        foreach (KeyValuePair<string, string> kv in tileSelect)
        {
            r += kv.Key + "=" + kv.Value + nl;
        }

        r += "[SelectItem]" + nl;
        foreach (KeyValuePair<string, string> kv in itemSelect)
        {
            r += kv.Key + "=" + kv.Value + nl;
        }

        r += "[ItemInspect]" + nl;
        foreach (KeyValuePair<string, string> kv in itemInspect)
        {
            r += kv.Key + "=" + kv.Value + nl;
        }

        if (activeShop.Length > 0)
        {
            r += "[ActiveShop]" + nl;
            r += activeShop + nl;
        }

        r += eManager.ToString();

        r += "[Shops]" + nl;
        foreach (KeyValuePair<string, List<string>> kv in shops)
        {
            r += kv.Key + "=";
            foreach (string s in kv.Value)
            {
                r += s + " ";
            }

            r = r.Substring(0, r.Length - 1) + nl;
        }

        if (music.Count > 0)
        {
            r += "[Music]" + nl;
            for (int j = 0; j < music.Count; j++)
            {
                r += "track" + j + "=" + music[j] + nl;
            }

            r += nl;
        }

        return r;
    }

    public static bool TryFindTileSide(ContentData cd, string sideName, out TileSideData tileData)
    {
        tileData = null;
        if (cd == null || string.IsNullOrEmpty(sideName))
        {
            return false;
        }
        if (cd.TryGet(sideName, out tileData))
        {
            return true;
        }
        return cd.TryGet("TileSide" + sideName, out tileData);
    }

    public static TileSideData SelectTileSide(QuestData.Tile qTile, ContentData cd, Dictionary<string, string> tileSelect)
    {
        if (qTile == null || cd == null)
        {
            return null;
        }
        if (tileSelect != null && tileSelect.TryGetValue(qTile.sectionName, out string cached) && TryFindTileSide(cd, cached, out TileSideData cachedTile))
        {
            return cachedTile;
        }

        string[] candidates = (qTile.tileSideNames != null && qTile.tileSideNames.Length > 0)
            ? qTile.tileSideNames
            : (string.IsNullOrEmpty(qTile.tileSideName) ? new string[0] : new string[] { qTile.tileSideName });

        List<string> valid = new List<string>();
        foreach (string candidate in candidates)
        {
            if (TryFindTileSide(cd, candidate, out _))
            {
                valid.Add(candidate);
            }
        }
        if (valid.Count == 0)
        {
            return null;
        }

        string chosen = valid.Count == 1 ? valid[0] : valid[Random.Range(0, valid.Count)];
        if (tileSelect != null)
        {
            tileSelect[qTile.sectionName] = chosen;
        }
        TryFindTileSide(cd, chosen, out TileSideData result);
        return result;
    }

    // Class for Tile components (use TileSide content data)
    // Move an active tile on the board ("TileName:x:y")
    public bool MoveTile(string spec)
    {
        if (string.IsNullOrEmpty(spec) || boardItems == null) return false;
        string[] parts = spec.Split(':');
        if (parts.Length != 3) return false;
        float x;
        float y;
        if (!float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out x)) return false;
        if (!float.TryParse(parts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out y)) return false;
        BoardComponent bc;
        if (!boardItems.TryGetValue(parts[0], out bc)) return false;
        Tile tile = bc as Tile;
        if (tile == null) return false;
        tile.MoveTo(x, y);
        return true;
    }

    // Defeat/remove all active monsters
    public void DefeatAllMonsters()
    {
        Remove("#monsters");
    }

    // Adjust activation delay cooldown on all active monsters
    public void ChangeMonsterCooldowns(int delta)
    {
        if (monsters == null || delta == 0) return;
        foreach (Monster m in monsters)
        {
            m.activationDelay = Mathf.Max(0, m.activationDelay + delta);
        }
    }

}
