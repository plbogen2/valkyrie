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
    public class Event
    {
        private bool addsFallbackContinueButton;
        public Game game;
        public QuestData.Event qEvent;

        // Create event from quest data
        public Event(string name, bool addsFallbackContinueButton = true)
        {
            this.addsFallbackContinueButton = addsFallbackContinueButton;
            game = Game.Get();
            if (game.CurrentQuest.qd.components.ContainsKey(name))
            {
                qEvent = game.CurrentQuest.qd.components[name] as QuestData.Event;
            }
        }

        // Get the text to display for the event
        virtual public string GetText()
        {
            string text = qEvent.text.Translate(true);

            // Find and replace {q:element with the name of the
            // element

            text = ReplaceComponentText(text);

            // Find and replace rnd:hero with a hero
            // replaces all occurances with the one hero

            Quest.Hero h = game.CurrentQuest.GetRandomHero();
            if (text.Contains("{rnd:hero"))
            {
                h.selected = true;
            }
            text = text.Replace("{rnd:hero}", h.heroData.name.Translate());

            // Random heroes can have custom lookups
            if (text.StartsWith("{rnd:hero:"))
            {
                HeroData hero = h.heroData;
                int start = "{rnd:hero:".Length;
                if (!hero.ContainsTrait("male"))
                {
                    if (text[start] == '{')
                    {
                        start = text.IndexOf("}", start);
                    }
                    start = text.IndexOf(":{", start) + 1;
                    if (text[start] == '{')
                    {
                        start = text.IndexOf("}", start);
                    }
                    start = text.IndexOf(":", start) + 1;
                }
                int next = start;
                if (text[next] == '{')
                {
                    next = text.IndexOf("}", next);
                }
                next = text.IndexOf(":{", next) + 1;
                int end = next;
                if (text[end] == '{')
                {
                    end = text.IndexOf("}", end);
                }
                end = text.IndexOf(":", end);
                if (end < 0) end = text.Length - 1;
                string toReplace = text.Substring(next, end - next);
                text = new StringKey(text.Substring(start, (next - start) - 1)).Translate();
                text = text.Replace(toReplace, hero.name.Translate());
            }

            // Fix new lines and replace symbol text with special characters
            return OutputSymbolReplace(text).Replace("\\n", "\n");
        }

        public static string ReplaceComponentText(string input)
        {
            string toReturn = input;
            if (toReturn.Contains("{c:"))
            {
                Regex questItemRegex = new Regex("{c:(((?!{).)*?)}");
                string replaceFrom;
                string componentName;
                string componentText;
                foreach (Match oneVar in questItemRegex.Matches(toReturn))
                {
                    replaceFrom = oneVar.Value;                    
                    componentName = oneVar.Groups[1].Value;
                    QuestData.QuestComponent component;
                    if (Game.Get().CurrentQuest.qd.components.TryGetValue(componentName, out component))
                    {
                        componentText = getComponentText(component);
                        toReturn = toReturn.Replace(replaceFrom, componentText);
                    }
                }
            }
            return toReturn;
        }

        /// <summary>
        /// Get text related with selected component
        /// </summary>
        /// <param name="component">component to get text</param>
        /// <returns>extracted text</returns>
        public static string getComponentText(QuestData.QuestComponent component)
        {
            Game game = Game.Get();
            switch (component.GetType().Name)
            {
                case "Event":
                    if(!game.CurrentQuest.heroSelection.ContainsKey(component.sectionName) || game.CurrentQuest.heroSelection[component.sectionName].Count == 0)
                    {
                        return component.sectionName;
                    }
                    return game.CurrentQuest.heroSelection[component.sectionName][0].heroData.name.Translate();
                case "Tile":
                    // Replaced with the name of the Tile
                    string sideName = ((QuestData.Tile)component).tileSideName;
                    if (game.CurrentQuest.tileSelect != null && game.CurrentQuest.tileSelect.ContainsKey(component.sectionName))
                    {
                        sideName = game.CurrentQuest.tileSelect[component.sectionName];
                    }
                    if (Quest.TryFindTileSide(game.cd, sideName, out TileSideData resolvedTile))
                    {
                        return resolvedTile.name.Translate();
                    }
                    return component.sectionName;
                case "CustomMonster":
                    // Replaced with the custom nonster name
                    return ((QuestData.CustomMonster)component).monsterName.Translate();
                case "Spawn":
                    if (!game.CurrentQuest.monsterSelect.ContainsKey(component.sectionName))
                    {
                        return component.sectionName;
                    }
                    // Replaced with the text shown in the spawn
                    string monsterName = game.CurrentQuest.monsterSelect[component.sectionName];
                    if (monsterName.StartsWith("Custom")) {
                        return ((QuestData.CustomMonster)game.CurrentQuest.qd.components[monsterName]).monsterName.Translate();
                    } else
                    {
                        var monsterData = game.cd.Get<MonsterData>(game.CurrentQuest.monsterSelect[component.sectionName]);
                        return monsterData.name.Translate();
                    }
                case "QItem":
                    if (!game.CurrentQuest.itemSelect.ContainsKey(component.sectionName))
                    {
                        return component.sectionName;
                    }
                    // Replaced with the first element in the list
                    var itemData = game.cd.Get<ItemData>(game.CurrentQuest.itemSelect[component.sectionName]);
                    return itemData.name.Translate();
                default:
                    return component.sectionName;
            }
        }

        public static explicit operator Event(QuestData.QuestComponent v)
        {
            throw new NotImplementedException();
        }

        public List<DialogWindow.EventButton> GetButtons()
        {
            List<DialogWindow.EventButton> buttons = new List<DialogWindow.EventButton>();

            // Determine if no buttons should be displayed
            if (!ButtonsPresent())
            {
                return buttons;
            }

            for (int i = 0; i < qEvent.buttons.Count; i++)
            {
                buttons.Add(new DialogWindow.EventButton(qEvent.buttons[i]));
            }

            // If there are no enabled buttons - add a default continue button
            var atLeastOneButtonActive = buttons.Any(b => b.action == QuestButtonAction.NONE 
                                                          || Game.Get().CurrentQuest.vars.Test(b.condition));
            if (addsFallbackContinueButton && !atLeastOneButtonActive)
            {
                buttons.Add(new DialogWindow.EventButton(new QuestButtonData(CommonStringKeys.CONTINUE)));
            }
            
            return buttons;
        }

        // Is the confirm button present?
        public bool ButtonsPresent()
        {
            // If the event can't be canceled it must have buttons
            if (!qEvent.cancelable) return true;
            // Check if any of the next events are enabled
            foreach (QuestButtonData l in qEvent.buttons)
            {
                foreach (string s in l.EventNames)
                {
                    // Check if the event doesn't exists - quest fault
                    if (!game.CurrentQuest.eManager.events.ContainsKey(s))
                    {
                        string questToTransition = game.CurrentQuest.originalPath + Path.DirectorySeparatorChar + s;
                        if (game.CurrentQuest.fromSavegame)
                        {
                            questToTransition = ContentData.ValkyrieLoadQuestPath + Path.DirectorySeparatorChar + s;
                        }
                        if (File.Exists(questToTransition))
                        {
                            game.CurrentQuest.eManager.events.Add(s, new StartQuestEvent(s));
                            return true;
                        }
                        else
                        {
                            ValkyrieDebug.Log("Warning: Missing event called: " + s);
                            game.CurrentQuest.log.Add(new Quest.LogEntry("Warning: Missing event called: " + s, true));
                            return false;
                        }
                    }
                    if (!game.CurrentQuest.eManager.events[s].Disabled()) return true;
                }
            }
            // Nothing valid, no buttons
            return false;
        }

        public static string OnceVarName(string eventSectionName)
        {
            return "$used_" + eventSectionName;
        }

        // Is this event disabled?
        virtual public bool Disabled()
        {
            if (qEvent != null && qEvent.once && game.CurrentQuest != null && game.CurrentQuest.vars != null &&
                game.CurrentQuest.vars.GetValue(OnceVarName(qEvent.sectionName)) != 0)
            {
                return true;
            }
            if (game.debugTests)
                ValkyrieDebug.Log("Event test " + qEvent.sectionName + " result is : " + game.CurrentQuest.vars.Test(qEvent.tests));

            // check if condition is valid, and if there is something to do in this event (see #916)
            return (!game.CurrentQuest.vars.Test(qEvent.tests));
        }
    }

    public class StartQuestEvent : Event
    {
        public string name;

        public StartQuestEvent(string n) : base(n)
        {
            name = n;
        }

        override public bool Disabled()
        {
            return false;
        }
    }

    // Monster event extends event for adding monsters
    public class MonsterEvent : Event
    {
        public QuestData.Spawn qMonster;
        public MonsterData cMonster;

        public MonsterEvent(string name) : base(name)
        {
            // cast the monster event
            qMonster = qEvent as QuestData.Spawn;

            // monsters are generated on the fly to avoid duplicate for D2E when using random
        }

        public void MonsterEventSelection()
        {
            if (!game.CurrentQuest.RuntimeMonsterSelection(qMonster.sectionName))
            {
                ValkyrieDebug.Log("Warning: Monster type unknown in event: " + qMonster.sectionName);
                return;
            }
            string t = game.CurrentQuest.monsterSelect[qMonster.sectionName];
            if (game.CurrentQuest.qd.components.ContainsKey(t))
            {
                cMonster = new QuestMonster(game.CurrentQuest.qd.components[t] as QuestData.CustomMonster);
            }
            else
            {
                cMonster = game.cd.Get<MonsterData>(t);
            }
        }

        // Event text
        override public string GetText()
        {
            // Monster events have {type} replaced with the selected type
            return base.GetText().Replace("{type}", cMonster.name.Translate());
        }

        // Unique monsters can have a special name
        public StringKey GetUniqueTitle()
        {
            // Default to Master {type}
            if (qMonster.uniqueTitle.KeyExists())
            {
                return new StringKey("val", "MONSTER_MASTER_X", cMonster.name);
            }
            return new StringKey(qMonster.uniqueTitle,"{type}",cMonster.name.fullKey);
        }
    }

    // Peril extends event
    public class Peril : Event
    {
        public PerilData cPeril;

        public Peril(string name) : base(name)
        {
            // Event is pulled from content data not quest data
            cPeril = game.cd.Get<PerilData>(name);
            qEvent = cPeril;
        }
    }


    // Token event extends event for handling tokens
    public class Token : Event
    {
        public Token(string name) : base(name, false)
        {
        }
    }

    public override string ToString()
    {
        //Game game = Game.Get();
        string nl = System.Environment.NewLine;
        // General quest state block
        string r = "[EventManager]" + nl;
        r += "queue=";
        foreach (Event e in eventStack.ToArray())
        {
            r += e.qEvent.sectionName + " ";
        }
        r += nl;
        if (currentEvent != null)
        {
            r += "currentevent=" + currentEvent.qEvent.sectionName + nl;
        }
        if (monsterImage != null)
        {
            r += "monsterimage=" + monsterImage.GetIdentifier() + nl;
        }
        if (monsterHealth)
        {
            r += "monsterhealth=" + monsterHealth.ToString() + nl;
        }
        return r;
    }

    /// <summary>
    /// Replace symbol markers with special characters to be shown in Quest
    /// </summary>
    /// <param name="input">text to show</param>
    /// <returns></returns>
    public static string OutputSymbolReplace(string input)
    {
        string output = input;
        Game game = Game.Get();

        // Fill in variable data
        try
        {
            // Find first random number tag
            int index = output.IndexOf("{var:");
            // loop through event text
            while (index != -1)
            {
                // find end of tag
                string statement = output.Substring(index, output.IndexOf("}", index) + 1 - index);
                // Replace with variable data
                output = output.Replace(statement, game.CurrentQuest.vars.GetValue(statement.Substring(5, statement.Length - 6)).ToString());
                //find next random tag
                index = output.IndexOf("{var:");
            }
        }
        catch (System.Exception)
        {
            game.CurrentQuest.log.Add(new Quest.LogEntry("Warning: Invalid var clause in text: " + input, true));
        }

        foreach (var conversion in GetCharacterMap(false, true))
        {
            output = output.Replace(conversion.Key, conversion.Value);
        }

        return output;
    }

    /// <summary>
    /// Replace symbol markers with special characters to be stored in editor
    /// </summary>
    /// <param name="input">text to store</param>
    /// <returns></returns>
    public static string InputSymbolReplace(string input)
    {
        string output = input;

        foreach (var conversion in GetCharacterMap(false, true))
        {
            output = output.Replace(conversion.Value, conversion.Key);
        }

        return output;
    }

    public static Dictionary<string, string> GetCharacterMap(bool addRnd = false, bool addPacks = false)
    {
        if (!CHARS_MAP.ContainsKey(Game.Get().gameType.TypeName()))
        {
            return null;
        }
        Dictionary<string, string> toReturn = new Dictionary<string, string>(CHARS_MAP[Game.Get().gameType.TypeName()]);
        if (addRnd)
        {
            toReturn.Add("{rnd:hero}", "Rnd");
        }
        if (addPacks)
        {
            foreach (var entry in CHAR_PACKS_MAP[Game.Get().gameType.TypeName()])
            {
                toReturn.Add(entry.Key, entry.Value);
            }
        }
        return toReturn;
    }

    public static Dictionary<string, Dictionary<string, string>> CHARS_MAP = new Dictionary<string, Dictionary<string, string>>
    {
        { "D2E", new Dictionary<string,string>()
            {
                {"{heart}", "≥"},
                {"{fatigue}", "∏"},
                {"{might}", "∂"},
                {"{will}", "π"},
                {"{action}", "∞"},
                {"{knowledge}", "∑"},
                {"{awareness}", "μ"},
                {"{shield}", "≤"},
                {"{surge}", "±"},
            }
        },
        { "MoM", new Dictionary<string,string>()
            {
                {"{will}", ""},
                {"{action}", ""},
                {"{strength}", ""},
                {"{agility}", ""},
                {"{lore}", ""},
                {"{influence}", ""},
                {"{observation}", ""},
                {"{success}", ""},
                {"{clue}", ""},
            }
        },

    };

    public static Dictionary<string, Dictionary<string, string>> CHAR_PACKS_MAP = new Dictionary<string, Dictionary<string, string>>
    {
        { "D2E", new Dictionary<string,string>()
        },
        { "MoM", new Dictionary<string,string>()
            {
                {"{MAD01}", ""},
                {"{MAD06}", ""},
                {"{MAD09}", ""},
                {"{MAD20}", ""},
                {"{MAD21}", ""},
                {"{MAD22}", ""},
                {"{MAD23}", ""},
                {"{MAD25}", ""},
                {"{MAD26}", ""},
                {"{MAD27}", ""},
                {"{MAD28}", ""},
            }
        },

    };
}
