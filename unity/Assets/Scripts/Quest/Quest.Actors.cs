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
    public class Hero
    {
        // This can be null if not selected
        public HeroData heroData;
        public bool activated = false;

        public bool defeated = false;

        //  Heros are in a list so they need ID... maybe at some point this can move to an array
        public int id = 0;

        // Used for events that can select or highlight heros
        public bool selected;
        public string className = "";
        public string hybridClass = "";
        public List<string> skills;
        public int xp = 0;

        // Constuct with content hero data and an index for hero
        public Hero(HeroData h, int i)
        {
            heroData = h;
            id = i;
            skills = new List<string>();
        }

        // Construct with saved data
        public Hero(Dictionary<string, string> data)
        {
            bool.TryParse(data["activated"], out activated);
            bool.TryParse(data["defeated"], out defeated);
            int.TryParse(data["id"], out id);
            if (data.ContainsKey("class"))
            {
                string[] classes = data["class"].Split(" ".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                className = classes[0];
                if (classes.Length > 1)
                {
                    hybridClass = classes[1];
                }
            }

            Game game = Game.Get();
            // Saved content reference, look it up
            if (data.ContainsKey("type"))
            {
                foreach (HeroData hd in game.cd.Values<HeroData>())
                {
                    if (hd.sectionName.Equals(data["type"]))
                    {
                        heroData = hd;
                    }
                }
            }

            skills = new List<string>();
            if (data.ContainsKey("skills"))
            {
                skills.AddRange(data["skills"].Split(" ".ToCharArray(), StringSplitOptions.RemoveEmptyEntries));
            }

            if (data.ContainsKey("xp"))
            {
                int.TryParse(data["xp"], out xp);
            }
        }

        public static int CalculateAvailableXP(int baseXp, int heroId, VarManager vars, IEnumerable<string> skills, ContentData cd)
        {
            int aXP = baseXp;
            if (vars != null)
            {
                aXP += Mathf.RoundToInt(vars.GetValue("$%xp"))
                    + Mathf.RoundToInt(vars.GetValue("$xpHero" + heroId))
                    + Mathf.RoundToInt(vars.GetValue("$%xpHero" + heroId));
            }
            if (skills != null && cd != null)
            {
                foreach (string s in skills)
                {
                    aXP -= cd.Get<SkillData>(s).xp;
                }
            }
            return aXP;
        }

        public int AvailableXP()
        {
            Game game = Game.Get();
            return CalculateAvailableXP(xp, id, game.CurrentQuest.vars, skills, game.cd);
        }

        // Save hero to string for saves/undo
        override public string ToString()
        {
            string nl = Environment.NewLine;

            string r = "[Hero" + id + "]" + nl;
            r += "id=" + id + nl;
            r += "activated=" + activated + nl;
            r += "defeated=" + defeated + nl;
            if (className.Length > 0)
            {
                r += "class=" + className + " " + hybridClass + nl;
            }

            if (heroData != null)
            {
                r += "type=" + heroData.sectionName + nl;
            }

            if (skills.Count > 0)
            {
                r += "skills=";
                foreach (string s in skills)
                {
                    r += s + ' ';
                }

                r += nl;
            }

            if (xp != 0)
            {
                r += "xp=" + xp + nl;
            }

            return r + nl;
        }
    }

    // Class for holding current monster status
    public class Monster
    {
        // Content Data
        public MonsterData monsterData;

        // Spawn event name used later for defeated triggers
        public string spawnEventName;

        // What dulpicate number is the monster?
        public int duplicate = 0;

        // State
        public bool activated = false;
        public bool minionStarted = false;

        public bool masterStarted = false;

        // Accumulated damage
        public int damage = 0;

        // Quest specific info
        /// <summary>Returns true if this monster can activate in the current Mythos phase.</summary>
        public bool CanActivate()
        {
            return !activated && activationDelay <= 0;
        }

        /// <summary>Resets per-round activation flags and decrements any activation delay.</summary>
        public void ResetForNextRound()
        {
            activated = false;
            minionStarted = false;
            masterStarted = false;
            currentActivation = null;
            if (activationDelay > 0)
            {
                activationDelay--;
            }
        }

        public bool unique = false;
        public StringKey uniqueText = StringKey.NULL;
        public StringKey uniqueTitle = StringKey.NULL;

        public int healthMod = 0;
        public int activationDelay = 0;

        // Activation is reset each round so that master/minion use the same data and forcing doesn't re roll
        // Note that in RtL forcing activation WILL reroll the selected activation
        public ActivationInstance currentActivation;

        // Initialise from monster event
        // When an event adds a monster group this is called
        public Monster(EventManager.MonsterEvent monsterEvent)
        {
            monsterData = monsterEvent.cMonster;
            spawnEventName = monsterEvent.qMonster.sectionName;
            activated = monsterEvent.qMonster.activated;
            activationDelay = monsterEvent.qMonster.activationDelay;
            unique = monsterEvent.qMonster.unique;
            uniqueTitle = monsterEvent.GetUniqueTitle();
            uniqueText = monsterEvent.qMonster.uniqueText;
            healthMod = Mathf.RoundToInt(monsterEvent.qMonster.uniqueHealthBase +
                                         (Game.Get().CurrentQuest.GetHeroCount() * monsterEvent.qMonster.uniqueHealthHero));

            Game game = Game.Get();
            HashSet<int> dupe = new HashSet<int>();
            foreach (Monster m in game.CurrentQuest.monsters)
            {
                string active_monster = "";
                string new_monster = "";

                // also check for custom monster base type
                if (m.monsterData.sectionName.IndexOf("CustomMonster") == 0)
                    active_monster = ((m.monsterData) as QuestMonster).derivedType;
                else
                    active_monster = m.monsterData.sectionName;

                if (monsterData.sectionName.IndexOf("CustomMonster") == 0)
                    new_monster = ((monsterData) as QuestMonster).derivedType;
                else
                    new_monster = monsterData.sectionName;

                if (active_monster == new_monster || m.duplicate != 0)
                {
                    dupe.Add(m.duplicate);
                }
            }

            while (dupe.Contains(duplicate))
            {
                duplicate++;
            }
        }

        // Create new activation
        public void NewActivation(ActivationData contentActivation)
        {
            currentActivation = new ActivationInstance(contentActivation, monsterData.name.Translate());
        }

        // Construct from save data
        public Monster(Dictionary<string, string> data)
        {
            bool.TryParse(data["activated"], out activated);
            bool.TryParse(data["minionStarted"], out minionStarted);
            bool.TryParse(data["masterStarted"], out masterStarted);
            bool.TryParse(data["unique"], out unique);
            int.TryParse(data["damage"], out damage);
            int.TryParse(data["duplicate"], out duplicate);

            if (data.TryGetValue("healthmod", out string healthModString))
            {
                int.TryParse(healthModString, out healthMod);
            }

            data.TryGetValue("spawnEventName", out spawnEventName);

            uniqueText = new StringKey(data["uniqueText"]);
            uniqueTitle = new StringKey(data["uniqueTitle"]);

            // Support old saves (deprectiated)
            if (data["type"].IndexOf("UniqueMonster") == 0)
            {
                data["type"] = "CustomMonster" + data["type"].Substring("UniqueMonster".Length);
            }

            // Find base type
            Game game = Game.Get();

            game.cd.TryGet(data["type"], out monsterData);

            // Check if type is a special quest specific type
            if (game.CurrentQuest.qd.components.ContainsKey(data["type"]) &&
                game.CurrentQuest.qd.components[data["type"]] is QuestData.CustomMonster)
            {
                monsterData = new QuestMonster(game.CurrentQuest.qd.components[data["type"]] as QuestData.CustomMonster);
            }

            // If we have already selected an activation find it
            if (data.ContainsKey("activation"))
            {
                game.cd.TryGet(data["activation"], out ActivationData saveActivation);
                // Activations can be specific to the quest
                if (game.CurrentQuest.qd.components.ContainsKey(data["activation"]))
                {
                    saveActivation =
                        new QuestActivation(game.CurrentQuest.qd.components[data["activation"]] as QuestData.Activation);
                }

                currentActivation = new ActivationInstance(saveActivation, monsterData.name.Translate());
            }
        }

        public string GetIdentifier()
        {
            return monsterData.sectionName + ":" + duplicate;
        }

        public static Monster GetMonster(string identifier)
        {
            Game game = Game.Get();
            string[] parts = identifier.Split(':');
            if (parts.Length != 2) return null;
            int d = 0;
            int.TryParse(parts[1], out d);
            foreach (Monster m in game.CurrentQuest.monsters)
            {
                if (m.monsterData.sectionName.Equals(parts[0]) && m.duplicate == d)
                {
                    return m;
                }
            }

            return null;
        }

        public int GetHealth()
        {
            return Mathf.RoundToInt(monsterData.healthBase +
                                    (Game.Get().CurrentQuest.GetHeroCount() * monsterData.healthPerHero)) + healthMod;
        }

        // Activation instance is requresd to track variables in the activation
        public class ActivationInstance
        {
            public ActivationData ad;

            // String is populated on creation of the activation
            public string effect;
            public string move;
            public string minionActions;
            public string masterActions;

            // Construct activation
            public ActivationInstance(ActivationData contentActivation, string monsterName)
            {
                ad = contentActivation;
                minionActions =
                    EventManager.OutputSymbolReplace(ad.minionActions.Translate().Replace("{0}", monsterName));
                masterActions =
                    EventManager.OutputSymbolReplace(ad.masterActions.Translate().Replace("{0}", monsterName));

                // Fill in hero, monster names
                // Note: Random hero selection is NOT kept on load/undo FIXME
                if (Game.Get().gameType is MoMGameType)
                {
                    effect = ad.ability.Translate().Replace("{0}", monsterName);
                    move = ad.move.Translate().Replace("{0}", monsterName);
                    move = EventManager.OutputSymbolReplace(move).Replace("\\n", "\n");
                }
                else
                {
                    effect = ad.ability.Translate()
                        .Replace("{0}", Game.Get().CurrentQuest.GetRandomHero().heroData.name.Translate());
                    effect = effect.Replace("{1}", monsterName);
                }

                // Fix new lines
                effect = EventManager.OutputSymbolReplace(effect).Replace("\\n", "\n");
            }
        }

        // Save monster data to string
        override public string ToString()
        {
            string nl = Environment.NewLine;

            // Section name must be unique
            string r = "[Monster" + monsterData.sectionName + duplicate + "]" + nl;
            r += "activated=" + activated + nl;
            r += "type=" + monsterData.sectionName + nl;
            r += "minionStarted=" + minionStarted + nl;
            r += "masterStarted=" + masterStarted + nl;
            r += "unique=" + unique + nl;
            r += "uniqueText=" + uniqueText + nl;
            r += "uniqueTitle=" + uniqueTitle + nl;
            r += "damage=" + damage + nl;
            r += "duplicate=" + duplicate + nl;
            r += "healthmod=" + healthMod + nl;
            r += "spawnEventName=" + spawnEventName + nl;
            // Save the activation (currently doesn't save the effect string)
            if (currentActivation != null)
            {
                r += "activation=" + currentActivation.ad.sectionName + nl;
            }

            return r;
        }
    }

    public enum MoMPhase
    {
        investigator,
        mythos,
        monsters,
        horror
    }

    public class LogEntry
    {
        string entry;
        bool valkyrie = false;
        bool editor = false;

        public LogEntry(string e, bool editorIn = false, bool valkyrieIn = false)
        {
            entry = e;
            editor = editorIn;
            valkyrie = valkyrieIn;
        }

        public LogEntry(string type, string e)
        {
            if (type.IndexOf("valkyrie") == 0)
            {
                valkyrie = true;
            }

            if (type.IndexOf("editor") == 0)
            {
                editor = true;
            }

            entry = e;
        }

        public string ToString(int id)
        {
            string r = "";
            if (valkyrie)
            {
                r += "valkyrie" + id + "=";
            }
            else if (editor)
            {
                r += "editor" + id + "=";
            }
            else
            {
                r += "quest" + id + "=";
            }

            r += entry.Replace("\n", "\\n") + Environment.NewLine;
            return r;
        }

        public string GetEntry(bool editorSet = false)
        {
            if (valkyrie && !Application.isEditor)
            {
                return "";
            }

            if (editor && !editorSet)
            {
                return "";
            }

            return entry.Replace("\\n", "\n") + "\n\n";
        }
    }
}
