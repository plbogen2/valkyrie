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
    public class Event : QuestComponent
    {
        new public static string type = "Event";

        public bool display = true;
        public string trigger = "";
        public List<QuestButtonData> buttons;
        public string heroListName = "";
        public int minHeroes = 0;
        public int maxHeroes = 0;
        public string[] addComponents;
        public string[] removeComponents;
        public bool cancelable = false;
        public bool highlight = false;
        public bool randomEvents = false;
        public bool minCam = false;
        public bool maxCam = false;
        public int quota = 0;
        public string quotaVar = "";
        public string audio = "";
        public string ambient = "";
        public bool once = false;
        public List<string> music;
        public string targetTile = "";
        public string targetToken = "";
        public bool hasRelativeOffset = false;
        public UnityEngine.Vector2 relativeOffset = UnityEngine.Vector2.zero;
        public string flare = "";
        public float duration = 0f;
        public string[] cutsceneBeats = new string[0];
        public string moveTile = "";
        public bool defeatAllMonsters = false;
        public int cooldownChange = 0;

        public string text_key { get { return genKey("text"); } }

        virtual public StringKey text { get { return genQuery("text"); } }

        // Create a new event with name (editor)
        public Event(string s) : base(s)
        {
            source = "events.ini";
            display = false;
            typeDynamic = type;
            buttons = new List<QuestButtonData>();
            addComponents = new string[0];
            removeComponents = new string[0];
            operations = new List<VarOperation>();
            tests = new VarTests();
            minCam = false;
            maxCam = false;
            music = new List<string>();
        }

        // Create event from ini data
        public Event(string name, Dictionary<string, string> data, string path, int format) : base(name, data, path, format)
        {
            typeDynamic = type;

            if (data.ContainsKey("display"))
            {
                bool.TryParse(data["display"], out display);
            }

            // Should the target location by highlighted?
            if (data.ContainsKey("highlight"))
            {
                bool.TryParse(data["highlight"], out highlight);
            }
            if (data.ContainsKey("ambient"))
            {
                ambient = data["ambient"];
            }
            if (data.ContainsKey("once"))
            {
                bool.TryParse(data["once"], out once);
            }

            buttons = new List<QuestButtonData>();

            int buttonCount = 0;
            if (data.ContainsKey("buttons"))
            {
                int.TryParse(data["buttons"], out buttonCount);
            }

            // Displayed events must have a button
            if (display && buttonCount == 0)
            {
                buttonCount = 1;
            }

            for (int buttonNum = 1; buttonNum <= buttonCount; buttonNum++)
            {
                buttons.Add(QuestButtonDataSerializer.FromData(data, buttonNum, sectionName));
            }

            // Heros from another event can be hilighted
            if (data.ContainsKey("hero"))
            {
                heroListName = data["hero"];
            }

            // Success quota
            if (data.ContainsKey("quota"))
            {
                int.TryParse(data["quota"], out quota);
                if (data["quota"].Length > 0 && !char.IsNumber(data["quota"][0]))
                {
                    quotaVar = data["quota"];
                }
            }

            // minimum heros required to be selected for event
            if (data.ContainsKey("minhero"))
            {
                int.TryParse(data["minhero"], out minHeroes);
            }

            // maximum heros selectable for event (0 disables)
            if (data.ContainsKey("maxhero"))
            {
                int.TryParse(data["maxhero"], out maxHeroes);
            }

            // Display hidden components (space separated list)
            if (data.ContainsKey("add"))
            {
                addComponents = data["add"].Split(" ".ToCharArray(), System.StringSplitOptions.RemoveEmptyEntries);
            }
            else
            {
                addComponents = new string[0];
            }

            // Hide components (space separated list)
            if (data.ContainsKey("remove"))
            {
                removeComponents = data["remove"].Split(" ".ToCharArray(), System.StringSplitOptions.RemoveEmptyEntries);
            }
            else
            {
                removeComponents = new string[0];
            }

            if (data.ContainsKey("movetile"))
            {
                moveTile = data["movetile"];
            }

            if (data.ContainsKey("defeatallmonsters"))
            {
                bool.TryParse(data["defeatallmonsters"], out defeatAllMonsters);
            }

            if (data.ContainsKey("cooldownchange"))
            {
                int.TryParse(data["cooldownchange"], out cooldownChange);
            }

            // trigger event on condition
            if (data.ContainsKey("trigger"))
            {
                trigger = data["trigger"];
            }

            // Randomise next event setting
            if (data.ContainsKey("randomevents"))
            {
                bool.TryParse(data["randomevents"], out randomEvents);
            }
            // Randomise next event setting
            if (data.ContainsKey("mincam"))
            {
                locationSpecified = false;
                bool.TryParse(data["mincam"], out minCam);
            }
            // Randomise next event setting
            if (data.ContainsKey("maxcam"))
            {
                locationSpecified = false;
                bool.TryParse(data["maxcam"], out maxCam);
            }
            if (data.ContainsKey("audio"))
            {
                string value = data["audio"];
                audio = value != null ? value.Replace('\\', '/') : value;
            }
            music = new List<string>();
            if (data.ContainsKey("music"))
            {
                music = new List<string>(data["music"].Split(" ".ToCharArray(), System.StringSplitOptions.RemoveEmptyEntries));
                for (int i = 0; i < music.Count; i++)
                {
                    music[i] = music[i].Replace('\\', '/');
                }
            }
            if (data.ContainsKey("targettile"))
            {
                targetTile = data["targettile"];
            }
            if (data.ContainsKey("targettoken"))
            {
                targetToken = data["targettoken"];
            }
            if ((!string.IsNullOrEmpty(targetTile) || !string.IsNullOrEmpty(targetToken)) && locationSpecified)
            {
                hasRelativeOffset = true;
                relativeOffset = location;
            }
            if (data.ContainsKey("flare"))
            {
                flare = data["flare"];
            }
            if (data.ContainsKey("duration"))
            {
                float.TryParse(data["duration"], NumberStyles.Float, CultureInfo.InvariantCulture, out duration);
            }
            if (data.ContainsKey("cutscene"))
            {
                cutsceneBeats = data["cutscene"].Split(" ".ToCharArray(), System.StringSplitOptions.RemoveEmptyEntries);
            }
        }

        // Check all references when a component name is changed
        override public void ChangeReference(string oldName, string newName)
        {
            if (sectionName.Equals(oldName) && newName != "")
            {
                for (int i = 1; i <= buttons.Count; i++)
                {
                    buttons[i - 1].Label = new StringKey("qst", newName + '.' + "button" + i);
                }
            }

            // hero list event is changed
            if (heroListName.Equals(oldName))
            {
                heroListName = newName;
            }

            bool isRemoveOperation = newName == string.Empty;
            // a next event is changed
            for (int i = 0; i < buttons.Count; i++)
            {
                List<string> eventNames = buttons[i].EventNames;
            
                // Handle event removal
                if (isRemoveOperation)
                {
                    eventNames.Remove(oldName);
                    continue;
                }
                
                // Handle event name change
                for (int j = 0; j < eventNames.Count; j++)
                {
                    if (eventNames[j].Equals(oldName))
                    {
                        eventNames[j] = newName;
                    }
                }
            }

            // If CustomMonster renamed update trigger
            if (trigger.IndexOf("Defeated" + oldName) == 0)
            {
                trigger = "Defeated" + newName;
            }
            if (trigger.IndexOf("DefeatedUnique" + oldName) == 0)
            {
                trigger = "DefeatedUnique" + newName;
            }

            // component to add renamed
            for (int i = 0; i < addComponents.Length; i++)
            {
                if (addComponents[i].Equals(oldName))
                {
                    addComponents[i] = newName;
                }
            }
            // If component is deleted, trim array
            addComponents = RemoveFromArray(addComponents, "");

            // component to remove renamed
            for (int i = 0; i < removeComponents.Length; i++)
            {
                if (removeComponents[i].Equals(oldName))
                {
                    removeComponents[i] = newName;
                }
            }
            // If component is deleted, trim array
            removeComponents = RemoveFromArray(removeComponents, "");
        }

        // Save event to string (editor)
        override public string ToString()
        {
            string nl = System.Environment.NewLine;
            string r = base.ToString();

            if (!display)
            {
                r += "display=false" + nl;
            }

            if (highlight)
            {
                r += "highlight=true" + nl;
            }

            r += "buttons=" + buttons.Count + nl;

            foreach (var i in buttons.Select((b, i) => new { index = i + 1, buttonData = b }))
            {
                r += QuestButtonDataSerializer.ToEventString(i.index, i.buttonData);
            }

            if (!heroListName.Equals(""))
            {
                r += "hero=" + heroListName + nl;
            }
            if (!string.IsNullOrEmpty(targetTile))
            {
                r += "targettile=" + targetTile + nl;
            }
            if (!string.IsNullOrEmpty(targetToken))
            {
                r += "targettoken=" + targetToken + nl;
            }
            if (!string.IsNullOrEmpty(flare))
            {
                r += "flare=" + flare + nl;
            }
            if (duration > 0f)
            {
                r += "duration=" + duration.ToString(CultureInfo.InvariantCulture) + nl;
            }
            if (cutsceneBeats != null && cutsceneBeats.Length > 0)
            {
                r += "cutscene=" + string.Join(" ", cutsceneBeats) + nl;
            }
            if (quotaVar.Length > 0)
            {
                r += "quota=" + quotaVar + nl;
            }
            else if (quota != 0)
            {
                r += "quota=" + quota + nl;
            }
            if (minHeroes != 0)
            {
                r += "minhero=" + minHeroes + nl;
            }
            if (maxHeroes != 0)
            {
                r += "maxhero=" + maxHeroes + nl;
            }
            if (addComponents.Length > 0)
            {
                r += "add=";
                foreach (string s in addComponents)
                {
                    r += s + " ";
                }
                r = r.Substring(0, r.Length - 1) + nl;
            }
            if (removeComponents.Length > 0)
            {
                r += "remove=";
                foreach (string s in removeComponents)
                {
                    r += s + " ";
                }
                r = r.Substring(0, r.Length - 1) + nl;
            }
            if (!trigger.Equals(""))
            {
                r += "trigger=" + trigger + nl;
            }
            if (!string.IsNullOrEmpty(moveTile))
            {
                r += "movetile=" + moveTile + nl;
            }
            if (defeatAllMonsters)
            {
                r += "defeatallmonsters=true" + nl;
            }
            if (cooldownChange != 0)
            {
                r += "cooldownchange=" + cooldownChange + nl;
            }
            if (!string.IsNullOrEmpty(ambient))
            {
                r += "ambient=" + ambient + nl;
            }
            if (once)
            {
                r += "once=true" + nl;
            }

            if (randomEvents)
            {
                r += "randomevents=true" + nl;
            }
            // Randomise next event setting
            if (minCam)
            {
                r += "mincam=true" + nl;
            }
            if (maxCam)
            {
                r += "maxcam=true" + nl;
            }
            if (maxCam || minCam)
            {
                r += "xposition=" + location.x + nl;
                r += "yposition=" + location.y + nl;
            }

            if (audio.Length > 0)
            {
                r += "audio=" + audio + nl;
            }

            if (music.Count > 0)
            {
                r += "music=";
                foreach (string s in music)
                {
                    r += s + " ";
                }
                r = r.Substring(0, r.Length - 1) + nl;
            }

            return r;
        }
    }

    // MPlaces are used to position individual monsters
    public class Spawn : Event
    {
        new public static string type = "Spawn";
        // Array of placements by hero count
        public string[][] placement;
        public bool activated = false;
        public bool unique = false;
        public float uniqueHealthBase = 0;
        public float uniqueHealthHero = 0;
        public int activationDelay = 0;
        public string[] mTypes;
        public string[] mTraitsRequired;
        public string[] mTraitsPool;
        public string[] mTraitsExclude;

        public string uniquetitle_key { get { return genKey("uniquetitle"); } }
        public string uniquetext_key { get { return genKey("uniquetext"); } }

        public StringKey uniqueTitle { get { return genQuery("uniquetitle"); } }
        public StringKey uniqueText { get { return genQuery("uniquetext"); } }

        // Create new with name (used by editor)
        public Spawn(string s) : base(s)
        {
            source = "spawns.ini";
            // Location defaults to specified
            locationSpecified = true;
            typeDynamic = type;
            Game game = Game.Get();
            mTypes = new string[1];
            mTypes[0] = game.cd.Keys<MonsterData>().First();
            
            mTraitsRequired = new string[0];
            mTraitsPool = new string[0];
            mTraitsExclude = new string[0];

            // Initialise array
            int maxHeroes = 4;
            if (game != null && game.gameType != null)
            {
                maxHeroes = game.gameType.MaxHeroes() + 1;
            }
            placement = new string[maxHeroes][];
            for (int i = 0; i < placement.Length; i++)
            {
                placement[i] = new string[0];
            }
        }

        // Create from ini data
        public Spawn(string name, Dictionary<string, string> data, Game game, string path) : base(name, data, path, Quest.currentFormat)
        {
            typeDynamic = type;
            // First try to a list of specific types
            if (data.ContainsKey("monster"))
            {
                mTypes = data["monster"].Split(" ".ToCharArray(), System.StringSplitOptions.RemoveEmptyEntries);
            }
            else
            {
                mTypes = new string[0];
            }

            // A list of traits to match
            mTraitsRequired = new string[0];
            if (data.ContainsKey("traits"))
            {
                mTraitsRequired = data["traits"].Split(" ".ToCharArray(), System.StringSplitOptions.RemoveEmptyEntries);
            }

            // A list of traits to match
            mTraitsPool = new string[0];
            if (data.ContainsKey("traitpool"))
            {
                mTraitsPool = data["traitpool"].Split(" ".ToCharArray(), System.StringSplitOptions.RemoveEmptyEntries);
            }
            mTraitsExclude = new string[0];
            if (data.ContainsKey("traitexclude"))
            {
                mTraitsExclude = data["traitexclude"].Split(" ".ToCharArray(), System.StringSplitOptions.RemoveEmptyEntries);
            }

            // Array of placements by hero count
            int maxHeroes = 4;
            if (game != null && game.gameType != null)
            {
                maxHeroes = game.gameType.MaxHeroes() + 1;
            }
            placement = new string[maxHeroes][];
            for (int i = 0; i < placement.Length; i++)
            {
                placement[i] = new string[0];
                if (data.ContainsKey("placement" + i))
                {
                    placement[i] = data["placement" + i].Split(" ".ToCharArray(), System.StringSplitOptions.RemoveEmptyEntries);
                }
            }

            if (data.ContainsKey("unique"))
            {
                bool.TryParse(data["unique"], out unique);
            }
            if (data.ContainsKey("activated"))
            {
                bool.TryParse(data["activated"], out activated);
            }
            if (data.ContainsKey("uniquehealth"))
            {
                float.TryParse(data["uniquehealth"], NumberStyles.Float, CultureInfo.InvariantCulture, out uniqueHealthBase);
            }
            if (data.ContainsKey("uniquehealthhero"))
            {
                float.TryParse(data["uniquehealthhero"], NumberStyles.Float, CultureInfo.InvariantCulture, out uniqueHealthHero);
            }
            if (data.ContainsKey("activationdelay"))
            {
                int.TryParse(data["activationdelay"], out activationDelay);
            }
        }

        // When changing the name placement event need to update in array
        override public void ChangeReference(string oldName, string newName)
        {
            base.ChangeReference(oldName, newName);

            for (int j = 0; j < placement.Length; j++)
            {
                for (int i = 0; i < placement[j].Length; i++)
                {
                    // Placement used is being renamed
                    if (placement[j][i].Equals(oldName))
                    {
                        placement[j][i] = newName;
                    }
                }
                // If any were replaced with "", remove them
                placement[j] = RemoveFromArray(placement[j], "");
            }

            for (int i = 0; i < mTypes.Length; i++)
            {
                // Placement used is being renamed
                if (mTypes[i].Equals(oldName) && oldName.IndexOf("Monster") != 0)
                {
                    mTypes[i] = newName;
                }
            }
            // If any were replaced with "", remove them
            mTypes = RemoveFromArray(mTypes, "");
        }

        // Save to string (editor)
        override public string ToString()
        {
            string nl = System.Environment.NewLine;
            string r = base.ToString();

            if (mTypes.Length > 0)
            {
                r += "monster=";
                foreach (string s in mTypes)
                {
                    r += s + " ";
                }
                r = r.Substring(0, r.Length - 1) + nl;
            }
            if (mTraitsRequired.Length > 0)
            {
                r += "traits=";
                foreach (string s in mTraitsRequired)
                {
                    r += s + " ";
                }
                r = r.Substring(0, r.Length - 1) + nl;
            }
            if (mTraitsPool.Length > 0)
            {
                r += "traitpool=";
                foreach (string s in mTraitsPool)
                {
                    r += s + " ";
                }
                r = r.Substring(0, r.Length - 1) + nl;
            }
            for (int i = 0; i < placement.Length; i++)
            {
                if (placement[i].Length > 0)
                {
                    r += "placement" + i + "=";
                    foreach (string s in placement[i])
                    {
                        r += s + " ";
                    }
                    r = r.Substring(0, r.Length - 1) + nl;
                }
            }
            if(unique)
            {
                r += "unique=true" + nl;
                r += "uniquehealth=" + uniqueHealthBase + nl;
                r += "uniquehealthhero=" + uniqueHealthHero + nl;
            }
            if(uniqueHealthBase != 0 && !unique)
            {
                r += "uniquehealth=" + uniqueHealthBase + nl;
            }
            if(uniqueHealthHero != 0 && !unique)
            {
                r += "uniquehealthhero=" + uniqueHealthHero + nl;
            }

            if (activated)
            {
                r += "activated=true" + nl;
            }
            if (activationDelay > 0)
            {
                r += "activationdelay=" + activationDelay + nl;
            }
            if (mTraitsExclude != null && mTraitsExclude.Length > 0)
            {
                r += "traitexclude=" + string.Join(" ", mTraitsExclude) + nl;
            }
            return r;
        }
    }


    // Events are used to create dialogs that control the quest
    public class Puzzle : Event
    {
        new public static string type = "Puzzle";
        public string puzzleClass = "slide";
        public string skill = "{observation}";
        public int puzzleLevel = 4;
        public int puzzleAltLevel = 3;
        public string puzzleSolution = "";

        public string imageType = "";
        public string fadeSpeed = "instant";

        // Create a new puzzle with name (editor)
        public Puzzle(string s) : base(s)
        {
            source = "puzzles.ini";
            typeDynamic = type;
            buttons.Add(new QuestButtonData(genQuery("button1")));
            LocalizationRead.updateScenarioText(genKey("button1"),
                new StringKey("val","PUZZLE_GUESS").Translate());
        }

        // Construct from ini data
        public Puzzle(string name, Dictionary<string, string> data, string path) : base(name, data, path, Quest.currentFormat)
        {
            typeDynamic = type;

            if (data.ContainsKey("class"))
            {
                puzzleClass = data["class"];
            }
            if (data.ContainsKey("image"))
            {
                string value = data["image"];
                imageType = value != null ? value.Replace('\\', '/') : value;
            }
            if (data.ContainsKey("fadespeed"))
            {
                fadeSpeed = data["fadespeed"];
            }
            if (data.ContainsKey("skill"))
            {
                skill = data["skill"];
            }
            if (data.ContainsKey("puzzlelevel"))
            {
                int.TryParse(data["puzzlelevel"], out puzzleLevel);
            }
            if (data.ContainsKey("puzzlealtlevel"))
            {
                int.TryParse(data["puzzlealtlevel"], out puzzleAltLevel);
            }
            if (data.ContainsKey("puzzlesolution"))
            {
                puzzleSolution = data["puzzlesolution"];
            }
        }

        // Save to string (editor)
        override public string ToString()
        {
            string nl = System.Environment.NewLine;
            string r = base.ToString();

            if (!puzzleClass.Equals("slide"))
            {
                r += "class=" + puzzleClass + nl;
            }
            if (!skill.Equals("{observation}"))
            {
                r += "skill=" + skill + nl;
            }
            if (!imageType.Equals(""))
            {
                r += "image=" + imageType + nl;
            }
            if (puzzleLevel != 4)
            {
                r += "puzzlelevel=" + puzzleLevel + nl;
            }
            if (puzzleAltLevel != 3)
            {
                r += "puzzlealtlevel=" + puzzleAltLevel + nl;
            }
            if (!puzzleSolution.Equals(""))
            {
                r += "puzzlesolution=" + puzzleSolution + nl;
            }
            if (!fadeSpeed.Equals("instant"))
            {
                r += "fadespeed=" + fadeSpeed + nl;
            }
            return r;
        }
    }

    // Super class for all quest components
}
