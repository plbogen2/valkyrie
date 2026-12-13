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
    public class CustomMonster : QuestComponent
    {
        new public static string type = "CustomMonster";
        // A bast type is used for default values
        public string baseMonster = "";
        public string imagePath = "";
        public string imagePlace = "";
        public string[] activations;
        public string[] traits;
        public string path = "";
        public float healthBase = 0;
        public float healthPerHero = 0;
        public bool healthDefined = false;
        public string evadeEvent = "";
        public string horrorEvent = "";
        public int horror = 0;
        public bool horrorDefined = false;
        public int awareness = 0;
        public bool awarenessDefined = false;
        public Dictionary<string, List<StringKey>> investigatorAttacks = new Dictionary<string, List<StringKey>>();

        public string monstername_key { get { return genKey("monstername"); } }
        public string info_key { get { return genKey("info"); } }

        public StringKey monsterName { get { return genQuery("monstername"); } }
        public StringKey info { get { return genQuery("info"); } }

        // Create new with name (editor)
        public CustomMonster(string s) : base(s)
        {
            source = "monsters.ini";
            LocalizationRead.updateScenarioText(monstername_key, sectionName);
            LocalizationRead.updateScenarioText(info_key, "-");
            activations = new string[0];
            traits = new string[0];
            typeDynamic = type;
        }

        // Create from ini data
        public CustomMonster(string iniName, Dictionary<string, string> data, string pathIn) : base(iniName, data, pathIn)
        {
            typeDynamic = type;
            path = Path.GetDirectoryName(pathIn);
            // Get base derived monster type
            if (data.ContainsKey("base"))
            {
                baseMonster = data["base"];
            }
            
            traits = new string[0];
            if (data.ContainsKey("traits"))
            {
                traits = data["traits"].Split(" ".ToCharArray(), System.StringSplitOptions.RemoveEmptyEntries);
            }

            if (data.ContainsKey("image"))
            {
                string value = data["image"];
                imagePath = value != null ? value.Replace('\\', '/') : value;
            }

            imagePlace = imagePath;
            if (data.ContainsKey("imageplace"))
            {
                imagePlace = data["imageplace"];
            }


            activations = new string[0];
            if (data.ContainsKey("activation"))
            {
                activations = data["activation"].Split(" ".ToCharArray(), System.StringSplitOptions.RemoveEmptyEntries);
            }

            if (data.ContainsKey("health"))
            {
                healthDefined = true;
                float.TryParse(data["health"], NumberStyles.Float, CultureInfo.InvariantCulture, out healthBase);
            }
            if (data.ContainsKey("healthperhero"))
            {
                healthDefined = true;
                float.TryParse(data["healthperhero"], NumberStyles.Float, CultureInfo.InvariantCulture, out healthPerHero);
            }

            if (data.ContainsKey("evadeevent"))
            {
                evadeEvent = data["evadeevent"];
            }
            if (data.ContainsKey("horrorevent"))
            {
                horrorEvent = data["horrorevent"];
            }

            if (data.ContainsKey("horror"))
            {
                horrorDefined = true;
                int.TryParse(data["horror"], out horror);
            }
            if (data.ContainsKey("awareness"))
            {
                awarenessDefined = true;
                int.TryParse(data["awareness"], out awareness);
            }

            if (data.ContainsKey("attacks"))
            {
                foreach(string typeEntry in data["attacks"].Split(" ".ToCharArray(), System.StringSplitOptions.RemoveEmptyEntries))
                {
                    string type = typeEntry;
                    int typeCount = 1;
                    int typeSeparator = typeEntry.IndexOf(':');
                    if (typeSeparator >= 0)
                    {
                        type = typeEntry.Substring(0, typeSeparator);
                        int.TryParse(typeEntry.Substring(typeSeparator + 1), out typeCount);
                    }

                    if (!investigatorAttacks.ContainsKey(type))
                    {
                        investigatorAttacks.Add(type, new List<StringKey>());
                    }

                    for (int i = 1; i <= typeCount; i++)
                    {
                        investigatorAttacks[type].Add(genQuery("Attack_" + type + "_" + i));
                    }
                }
            }
        }

        // get path of monster image
        public string GetImagePath()
        {
            if (imagePath.Length == 0)
            {
                // this will use the base monster type
                return "";
            }
            return path + Path.DirectorySeparatorChar + imagePath;
        }
        public string GetImagePlacePath()
        {
            if (imagePlace.Length == 0)
            {
                // this will use the base monster type
                return "";
            }
            return path + Path.DirectorySeparatorChar + imagePlace;
        }

        // Save to string (editor)
        override public string ToString()
        {
            StringBuilder r = new StringBuilder().Append(base.ToString());

            if (baseMonster.Length > 0)
            {
                r.Append("base=").AppendLine(baseMonster);
            }
            if (traits.Length > 0)
            {
                r.Append("traits=").AppendLine(string.Join(" ",traits));
            }
            if (imagePath.Length > 0)
            {
                r.Append("image=").AppendLine(imagePath);
            }
            if (imagePlace.Length > 0)
            {
                r.Append("imageplace=").AppendLine(imagePlace);
            }
            if (activations.Length > 0)
            {
                r.Append("activation=").AppendLine(string.Join(" ", activations));
            }
            if (healthDefined)
            {
                r.Append("health=").AppendLine(healthBase.ToString());
                r.Append("healthperhero=").AppendLine(healthPerHero.ToString());
            }
            if (evadeEvent.Length > 0)
            {
                r.Append("evadeevent=").AppendLine(evadeEvent);
            }
            if (horrorEvent.Length > 0)
            {
                r.Append("horrorevent=").AppendLine(horrorEvent);
            }

            if (horrorDefined)
            {
                r.Append("horror=").AppendLine(horror.ToString());
            }
            if (awarenessDefined)
            {
                r.Append("awareness=").AppendLine(awareness.ToString());
            }

            if (investigatorAttacks.Count > 0)
            {
                string attacksLine = "attacks=";
                foreach (string type in investigatorAttacks.Keys)
                {
                    attacksLine += type + ':' + investigatorAttacks[type].Count + " ";
                }
                r.AppendLine(attacksLine.Substring(0, attacksLine.Length - 1));
            }

            return r.ToString();
        }

        // When changing the name placement event need to update in array
        override public void ChangeReference(string oldName, string newName)
        {
            for (int i = 0; i < activations.Length; i++)
            {
                if (activations[i].Equals(oldName))
                {
                    activations[i] = newName;
                }
                else
                {
                    if (oldName.Equals("Activation" + activations[i]))
                    {
                        if (newName.IndexOf("Activation") == 0)
                        {
                            activations[i] = newName.Substring("Activation".Length);
                        }
                        if (newName.Length == 0)
                        {
                            activations[i] = "";
                        }
                    }
                }
            }
            // If any were replaced with "", remove them
            activations = RemoveFromArray(activations, "");

            if (evadeEvent.Equals(oldName))
            {
                evadeEvent = newName;
            }
            if (horrorEvent.Equals(oldName))
            {
                horrorEvent = newName;
            }
        }
    }

    // Quest defined Monster activation
    public class Activation : QuestComponent
    {
        new public static string type = "Activation";
        public bool minionFirst = false;
        public bool masterFirst = false;

        public string ability_key { get { return genKey("ability"); } }
        public string minion_key { get { return genKey("minion"); } }
        public string master_key { get { return genKey("master"); } }
        public string movebutton_key { get { return genKey("movebutton"); } }
        public string move_key { get { return genKey("move"); } }

        public StringKey ability { get { return genQuery("ability"); } }
        public StringKey minionActions { get { return genQuery("minion"); } }
        public StringKey masterActions { get { return genQuery("master"); } }
        public StringKey moveButton { get { return genQuery("movebutton"); } }
        public StringKey move { get { return genQuery("move"); } }

        // Create new (editor)
        public Activation(string s) : base(s)
        {
            source = "monsters.ini";
            LocalizationRead.updateScenarioText(ability_key, "-");
            typeDynamic = type;
        }

        // Create from ini data
        public Activation(string name, Dictionary<string, string> data, string path) : base(name, data, path)
        {
            typeDynamic = type;
            if (data.ContainsKey("minionfirst"))
            {
                bool.TryParse(data["minionfirst"], out minionFirst);
            }
            if (data.ContainsKey("masterfirst"))
            {
                bool.TryParse(data["masterfirst"], out masterFirst);
            }
        }

        // Save to string
        override public string ToString()
        {
            string nl = System.Environment.NewLine;
            string r = base.ToString();

            if (minionFirst)
            {
                r += "minionfirst=" + minionFirst.ToString() + nl;
            }
            if (masterFirst)
            {
                r += "masterfirst=" + masterFirst.ToString() + nl;
            }
            return r;
        }
    }


    // Scenario starting item
    public class QItem : QuestComponent
    {
        new public static string type = "QItem";
        public string[] itemName;
        public string[] traits;
        public string[] traitpool;
        public string[] traitExclude = new string[0];
        public bool starting = false;
        public string inspect = "";

        // Create new (editor)
        public QItem(string s) : base(s)
        {
            source = "items.ini";
            typeDynamic = type;
            itemName = new string[0];
            traits = new string[1];
            traitpool = new string[0];
            traits[0] = "weapon";
        }

        // Create from ini data
        public QItem(string name, Dictionary<string, string> data, string path) : base(name, data, path)
        {
            typeDynamic = type;
            if (data.ContainsKey("itemname"))
            {
                itemName = data["itemname"].Split(" ".ToCharArray(), System.StringSplitOptions.RemoveEmptyEntries);
            }
            else
            {
                itemName = new string[0];
            }

            if (data.ContainsKey("starting"))
            {
                bool.TryParse(data["starting"], out starting);
            }
            else
            {
                // Depreciated (Format 3)
                starting = true;
            }

            if (data.ContainsKey("traits"))
            {
                traits = data["traits"].Split(" ".ToCharArray(), System.StringSplitOptions.RemoveEmptyEntries);
            }
            else
            {
                traits = new string[0];
            }
            if (data.ContainsKey("traitpool"))
            {
                traitpool = data["traitpool"].Split(" ".ToCharArray(), System.StringSplitOptions.RemoveEmptyEntries);
            }
            else
            {
                traitpool = new string[0];
            }
            if (data.ContainsKey("traitexclude"))
            {
                traitExclude = data["traitexclude"].Split(" ".ToCharArray(), System.StringSplitOptions.RemoveEmptyEntries);
            }
            if (data.ContainsKey("inspect"))
            {
                inspect = data["inspect"];
            }
        }

        // Save to string
        override public string ToString()
        {
            string nl = System.Environment.NewLine;
            string r = base.ToString();

            if (itemName.Length > 0)
            {
                r += "itemname=";
                foreach (string s in itemName)
                {
                    r += s + " ";
                }
                r = r.Substring(0, r.Length - 1) + nl;
            }

            // Depreciated (Format 3) - To make default false
            r += "starting=" + starting + nl;

            if (traits.Length > 0)
            {
                r += "traits=";
                foreach (string s in traits)
                {
                    r += s + " ";
                }
                r = r.Substring(0, r.Length - 1) + nl;
            }
            if (traitpool.Length > 0)
            {
                r += "traitpool=";
                foreach (string s in traitpool)
                {
                    r += s + " ";
                }
                r = r.Substring(0, r.Length - 1) + nl;
            }

            if (traitExclude != null && traitExclude.Length > 0)
            {
                r += "traitexclude=" + string.Join(" ", traitExclude) + nl;
            }
            if (inspect.Length > 0)
            {
                r += "inspect=" + inspect + nl;
            }
            return r;
        }

        // When changing the name placement event need to update in array
        override public void ChangeReference(string oldName, string newName)
        {
            if (inspect.Equals(oldName))
            {
                inspect = newName;
            }
            for (int i = 0; i < itemName.Length; i++)
            {
                if (itemName[i].Equals(oldName))
                {
                    itemName[i] = newName;
                }
            }
            // If any were replaced with "", remove them
            itemName = RemoveFromArray(itemName, "");
        }
    }

}
