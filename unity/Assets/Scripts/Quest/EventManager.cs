using System.Collections.Generic;
using UnityEngine;
using Assets.Scripts.Content;
using Assets.Scripts.UI.Screens;
using ValkyrieTools;
using System.IO;
using System.Text.RegularExpressions;
using System;
using System.Linq;
using Assets.Scripts;

public partial class EventManager
{
    // A dictionary of available events
    public Dictionary<string, Event> events;

    // events should display monster image when not null
    public Quest.Monster monsterImage;
    // events should display monster health if true
    public bool monsterHealth = false;

    // Stack of events to be triggered
    public Stack<Event> eventStack;

    public Game game;

    // Event currently open
    public Event currentEvent;

    public EventManager()
    {
        Init(null);
    }

    public EventManager(Dictionary<string, string> data)
    {
        Init(data);
    }

    public void Init(Dictionary<string, string> data)
    {
        game = Game.Get();

        // This is filled out later but is required for loading saves
        game.CurrentQuest.eManager = this;

        events = new Dictionary<string, Event>();
        eventStack = new Stack<Event>();

        // Find quest events
        foreach (KeyValuePair<string, QuestData.QuestComponent> kv in game.CurrentQuest.qd.components)
        {
            if (kv.Value is QuestData.Event)
            {
                // If the event is a monster type cast it
                if (kv.Value is QuestData.Spawn)
                {
                    events.Add(kv.Key, new MonsterEvent(kv.Key));
                }
                else if (kv.Value is QuestData.Token)
                {
                    events.Add(kv.Key, new Token(kv.Key));
                }
                else
                {
                    events.Add(kv.Key, new Event(kv.Key));
                }
            }
        }

        // Add game content perils as available events
        foreach (string perilKey in game.cd.Keys<PerilData>())
        {
            events.Add(perilKey, new Peril(perilKey));
        }

        if (data != null)
        {
            if (data.ContainsKey("queue"))
            {
                foreach (string s in data["queue"].Split(" ".ToCharArray(), System.StringSplitOptions.RemoveEmptyEntries))
                {
                    eventStack.Push(events[s]);
                }
            }
            if (data.ContainsKey("monsterimage"))
            {
                monsterImage = Quest.Monster.GetMonster(data["monsterimage"]);
            }
            if (data.ContainsKey("monsterhealth"))
            {
                bool.TryParse(data["monsterhealth"], out monsterHealth);
            }
            if (data.ContainsKey("currentevent") && game.CurrentQuest.activeShop != data["currentevent"])
            {
                currentEvent = events[data["currentevent"]];
                ResumeEvent();
            }
        }
    }

    // Queue all events by trigger, optionally start
    public bool EventTriggerType(string type, bool trigger=true)
    {
        bool queued = false;
        foreach (KeyValuePair<string, Event> kv in events)
        {
            if (kv.Value.qEvent != null && kv.Value.qEvent.trigger.Equals(type))
            {
                queued |= QueueEvent(kv.Key, trigger);
            }
        }

        return queued;
    }

    // Queue event, optionally trigger next event
    public bool QueueEvent(string name, bool trigger=true)
    {
        // Check if the event doesn't exists - quest fault
        if (!events.ContainsKey(name))
        {
            string questToTransition = game.CurrentQuest.originalPath + Path.DirectorySeparatorChar + name;
            if (game.CurrentQuest.fromSavegame)
            {
                questToTransition = ContentData.ValkyrieLoadQuestPath + Path.DirectorySeparatorChar + name;
            }
            if (File.Exists(questToTransition))
            {
                events.Add(name, new StartQuestEvent(name));
            }
            else
            {
                ValkyrieDebug.Log("Warning: Missing event called: " + name);
                game.CurrentQuest.log.Add(new Quest.LogEntry("Warning: Missing event called: " + name, true));
                return false;
            }
        }

        // Don't queue disabled events
        if (events[name].Disabled()) return false;

        // Place this on top of the stack
        eventStack.Push(events[name]);

        // IF there is a current event trigger if specified
        if (currentEvent == null && trigger)
        {
            TriggerEvent();
        }

        return true;
    }

    /// <summary>Pushes cutscene beat events onto the stack in reverse order so beat 1 runs first.</summary>
    public static void QueueCutsceneBeats(QuestData.Event qEvent, Stack<Event> stack, Dictionary<string, Event> eventMap = null)
    {
        if (qEvent == null || qEvent.cutsceneBeats == null || qEvent.cutsceneBeats.Length == 0 || stack == null)
        {
            return;
        }
        Dictionary<string, Event> map = eventMap ?? Game.Get().CurrentQuest.eManager.events;
        for (int i = qEvent.cutsceneBeats.Length - 1; i >= 0; i--)
        {
            string beatName = qEvent.cutsceneBeats[i];
            if (map.TryGetValue(beatName, out Event beatEvent))
            {
                stack.Push(beatEvent);
            }
        }
    }

    // Trigger next event in stack
    public void TriggerEvent()
    {
        Game game = Game.Get();
        // First check if things need to be added to the queue at end round
        if (game.roundControl.CheckNewRound()) return;

        // No events to trigger
        if (eventStack.Count == 0) return;

        // Get the next event
        Event e = eventStack.Pop();
        currentEvent = e;

        // Move to another quest
        if (e is StartQuestEvent)
        {
            // This loads the game
            game.CurrentQuest.ChangeQuest((e as StartQuestEvent).name);
            return;
        }

        // Event may have been disabled since added
        if (e.Disabled())
        {
            currentEvent = null;
            TriggerEvent();
            return;
        }
        if (e.qEvent != null && e.qEvent.once && game.CurrentQuest != null && game.CurrentQuest.vars != null)
        {
            game.CurrentQuest.vars.SetValue(Event.OnceVarName(e.qEvent.sectionName), 1);
        }

        Quest.TryResolveDynamicLocation(e.qEvent, game.CurrentQuest.boardItems, game.CurrentQuest.qd.components, game.cd.GetAll<TileSideData>());

        // Play audio (or Auto-TTS fallback for displayed events without audio)
        if (game.cd.TryGet(e.qEvent.audio, out AudioData audioData))
        {
            game.audioControl.Play(audioData.file, true);
        }
        else if (e.qEvent.audio.Length > 0)
        {
            game.audioControl.Play(Quest.FindLocalisedMultimediaFile(e.qEvent.audio, Path.GetDirectoryName(game.CurrentQuest.qd.questPath)), true);
        }
        else if (TextToSpeech.IsEnabled() && e.qEvent.display && !(e.qEvent is QuestData.Puzzle))
        {
            TextToSpeech.Speak(e.GetText());
        }

        // Set looping ambient audio
        if (!string.IsNullOrEmpty(e.qEvent.ambient) && game.audioControl != null)
        {
            if (e.qEvent.ambient.Equals("none") || e.qEvent.ambient.Equals("stop"))
            {
                game.audioControl.StopAmbient();
            }
            else if (game.cd.TryGet(e.qEvent.ambient, out AudioData ambientData))
            {
                game.audioControl.PlayAmbient(ambientData.file);
            }
            else
            {
                game.audioControl.PlayAmbient(Quest.FindLocalisedMultimediaFile(e.qEvent.ambient, Path.GetDirectoryName(game.CurrentQuest.qd.questPath)));
            }
        }

        // Set Music
        if (e.qEvent.music.Count > 0)
        {
            List<string> music = new List<string>();
            foreach (string s in e.qEvent.music)
            {
                if (game.cd.TryGet(s, out AudioData musicData))
                {
                    music.Add(musicData.file);
                }
                else
                {
                    music.Add(Quest.FindLocalisedMultimediaFile(s, Path.GetDirectoryName(game.CurrentQuest.qd.questPath)));
                }
            }
            game.audioControl.PlayMusic(music);
            if (music.Count > 0)
            {
                game.CurrentQuest.music = new List<string>(e.qEvent.music);
            }
        }

        // Perform var operations
        game.CurrentQuest.vars.Perform(e.qEvent.operations);
        QueueCutsceneBeats(e.qEvent, eventStack);
        // Update morale change
        if (game.gameType is D2EGameType)
        {
            game.CurrentQuest.AdjustMorale(0);
        }
        if (game.CurrentQuest.vars.GetValue("$restock") == 1)
        {
            game.CurrentQuest.GenerateItemSelection();
        }

        // If a dialog window is open we force it closed (this shouldn't happen)
        foreach (GameObject go in GameObject.FindGameObjectsWithTag(Game.DIALOG))
            UnityEngine.Object.Destroy(go);

        // If this is a monster event then add the monster group
        if (e is MonsterEvent)
        {
            MonsterEvent qe = (MonsterEvent)e;

            qe.MonsterEventSelection();

            // Is this type new?
            Quest.Monster oldMonster = null;
            foreach (Quest.Monster m in game.CurrentQuest.monsters)
            {
                if (m.monsterData.sectionName.Equals(qe.cMonster.sectionName))
                {
                    // Matched existing monster
                    oldMonster = m;
                }
            }

            // Add the new type
            if (!game.gameType.MonstersGrouped() || oldMonster == null)
            {
                var monster = new Quest.Monster(qe);
                game.CurrentQuest.monsters.Add(monster);
                game.monsterCanvas.UpdateList();
                // Update monster var
                game.CurrentQuest.vars.SetValue("#monsters", game.CurrentQuest.monsters.Count);
            }
            // There is an existing group, but now it is unique
            else if (qe.qMonster.unique)
            {
                oldMonster.unique = true;
                oldMonster.uniqueText = qe.qMonster.uniqueText;
                oldMonster.uniqueTitle = qe.GetUniqueTitle();
                oldMonster.healthMod = Mathf.RoundToInt(qe.qMonster.uniqueHealthBase + (Game.Get().CurrentQuest.GetHeroCount() * qe.qMonster.uniqueHealthHero));
            }

            // Display the location(s)
            if (qe.qEvent.locationSpecified && e.qEvent.display)
            {
                game.tokenBoard.AddMonster(qe);
            }
        }

        // Highlight a space on the board
        if (e.qEvent.highlight || !string.IsNullOrEmpty(e.qEvent.flare))
        {
            game.tokenBoard.AddHighlight(e.qEvent);
        }

        // Is this a shop?
        List<string> itemList = new List<string>();
        foreach (string s in e.qEvent.addComponents)
        {
            if (s.IndexOf("QItem") == 0)
            {
                // Fix #998
                if (game.gameType.TypeName() == "MoM" && itemList.Count==1)
                {
                    ValkyrieDebug.Log("WARNING: only one QItem can be used in event " + e.qEvent.sectionName + ", ignoring other items");
                    break;
                }
                itemList.Add(s);
            }
        }
        // Add board components
        game.CurrentQuest.Add(e.qEvent.addComponents, itemList.Count > 1);
        // Remove board components
        game.CurrentQuest.Remove(e.qEvent.removeComponents);
        // Move tile, defeat all monsters, or adjust monster cooldowns
        if (!string.IsNullOrEmpty(e.qEvent.moveTile))
        {
            game.CurrentQuest.MoveTile(e.qEvent.moveTile);
        }
        if (e.qEvent.defeatAllMonsters)
        {
            game.CurrentQuest.DefeatAllMonsters();
        }
        if (e.qEvent.cooldownChange != 0)
        {
            game.CurrentQuest.ChangeMonsterCooldowns(e.qEvent.cooldownChange);
        }

        // Move camera
        if (e.qEvent.locationSpecified && !(e.qEvent is QuestData.UI))
        {
            CameraController.SetCamera(e.qEvent.location);
        }

        if (e.qEvent is QuestData.Puzzle)
        {
            OpenPuzzleWindow(e);
            return;
        }

        // Set camera limits
        if (e.qEvent.minCam)
        {
            CameraController.SetCameraMin(e.qEvent.location);
        }
        if (e.qEvent.maxCam)
        {
            CameraController.SetCameraMax(e.qEvent.location);
        }

        // Is this a shop?
        if (itemList.Count > 1 && !game.CurrentQuest.boardItems.ContainsKey("#shop"))
        {
            game.CurrentQuest.boardItems.Add("#shop", new ShopInterface(itemList, Game.Get(), e.qEvent.sectionName));
            game.CurrentQuest.ordered_boardItems.Add("#shop");
        }
        else if (!e.qEvent.display)
        {
            // Only raise dialog if there is text, otherwise auto confirm

            var firstEnabledButtonIndex = e.qEvent.buttons
                .TakeWhile(b => !IsButtonEnabled(b, game.CurrentQuest.vars))
                .Count();
            EndEvent(firstEnabledButtonIndex);
        }
        else
        {
            if (monsterImage != null)
            {
                MonsterDialogMoM.DrawMonster(monsterImage, true);
                if (monsterHealth)
                {
                }
            }
            new DialogWindow(e);
        }
    }

    private static bool IsButtonEnabled(QuestButtonData b, VarManager varManager)
    {
        return b.ConditionFailedAction == QuestButtonAction.NONE || !b.HasCondition || varManager.Test(b.Condition);
    }

    public void ResumeEvent()
    {
        Event e = currentEvent;
        if (e is MonsterEvent)
        {
            // Display the location(s)
            if (e.qEvent.locationSpecified && e.qEvent.display)
            {
                game.tokenBoard.AddMonster(e as MonsterEvent);
            }
        }

        // Highlight a space on the board
        if (e.qEvent.highlight || !string.IsNullOrEmpty(e.qEvent.flare))
        {
            game.tokenBoard.AddHighlight(e.qEvent);
        }

        if (e.qEvent is QuestData.Puzzle)
        {
            OpenPuzzleWindow(e);
            return;
        }
        new DialogWindow(e);
    }

    private static void OpenPuzzleWindow(Event e)
    {
        QuestData.Puzzle p = e.qEvent as QuestData.Puzzle;
        if (p.puzzleClass.Equals("slide")) new PuzzleSlideWindow(e);
        else if (p.puzzleClass.Equals("code")) new PuzzleCodeWindow(e);
        else if (p.puzzleClass.Equals("image")) new PuzzleImageWindow(e);
        else if (p.puzzleClass.Equals("tower")) new PuzzleTowerWindow(e);
        else if (p.puzzleClass.Equals("pipe")) new PuzzlePipeWindow(e);
        else if (p.puzzleClass.Equals("rotate")) new PuzzleRotateWindow(e);
        else if (p.puzzleClass.Equals("lock")) new PuzzleLockWindow(e);
    }

    // Event ended
    public void EndEvent(int state = 0)
    {
        EndEvent(currentEvent.qEvent, state);
    }

    // Event ended
    public void EndEvent(QuestData.Event eventData, int state=0)
    {
        TextToSpeech.Stop();
        // Get list of next events
        List<string> eventList = new List<string>();
        if (eventData.buttons.Count > state)
        {
            eventList = eventData.buttons[state].EventNames;
        }

        // Only take enabled events from list
        List<string> enabledEvents = new List<string>();
        foreach (string s in eventList)
        {
            // Check if the event doesn't exists - quest fault
            if (!events.ContainsKey(s))
            {
                string questToTransition = game.CurrentQuest.originalPath + Path.DirectorySeparatorChar + s;
                if (game.CurrentQuest.fromSavegame)
                {
                    questToTransition = ContentData.ValkyrieLoadQuestPath + Path.DirectorySeparatorChar + s;
                }
                if (File.Exists(questToTransition))
                {
                    events.Add(s, new StartQuestEvent(s));
                    enabledEvents.Add(s);
                }
                else
                {
                    ValkyrieDebug.Log("Warning: Missing event called: " + s);
                    game.CurrentQuest.log.Add(new Quest.LogEntry("Warning: Missing event called: " + s, true));
                }
            }
            else if (!game.CurrentQuest.eManager.events[s].Disabled())
            {
                enabledEvents.Add(s);
            }
        }

        // Has the quest ended?
        if (game.CurrentQuest.vars.GetValue("$end") != 0)
        {
            game.CurrentQuest.questHasEnded = true;

            if( Path.GetFileName(game.CurrentQuest.originalPath).StartsWith("EditorScenario") 
             || !Path.GetFileName(game.CurrentQuest.originalPath).EndsWith(ValkyrieConstants.ScenarioDownloadContainerExtension) )
            {
                // do not show score screen for scenario with a non customized name, or if the scenario is not a package (most probably a test)
                GameStateManager.MainMenu();
            }
            else
            {
                new EndGameScreen();
            }
            
            return;
        }

        currentEvent = null;
        // Are there any events?
        if (enabledEvents.Count > 0)
        {
            // Are we picking at random?
            if (eventData.randomEvents)
            {
                // Add a random event
                game.CurrentQuest.eManager.QueueEvent(enabledEvents[UnityEngine.Random.Range(0, enabledEvents.Count)], false);
            }
            else
            {
                // Add the first valid event
                game.CurrentQuest.eManager.QueueEvent(enabledEvents[0], false);
            }
        }

        // Add any custom triggered events
        AddCustomTriggers();

        if (eventStack.Count == 0)
        {
            monsterImage = null;
            monsterHealth = false;
            if (game.CurrentQuest.phase == Quest.MoMPhase.monsters)
            {
                game.roundControl.MonsterActivated();
                return;
            }
        }

        // Trigger a stacked event
        TriggerEvent();
    }

    public void AddCustomTriggers()
    {
        foreach (KeyValuePair<string, float> kv in game.CurrentQuest.vars.GetPrefixVars("@"))
        {
            if (kv.Value > 0)
            {
                game.CurrentQuest.vars.SetValue(kv.Key, 0);
                EventTriggerType("Var" + kv.Key.Substring(1), false);
            }
        }
        foreach (KeyValuePair<string, float> kv in game.CurrentQuest.vars.GetPrefixVars("$@"))
        {
            if (kv.Value > 0)
            {
                game.CurrentQuest.vars.SetValue(kv.Key, 0);
                EventTriggerType("Var" + "$" + kv.Key.Substring(2), false);
            }
        }
    }

    // Event control class
}
