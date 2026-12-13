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
    public class QuestComponent: ITestable
    {
        // Source file
        public string source = "";
        // location on the board in squares
        public Vector2 location;
        // Has a location been speficied?
        public bool locationSpecified = false;
        // type for sub classes
        public static string type = "";
        public string typeDynamic = "";
        // name of section in ini file
        public string sectionName;
        // image for display
        public UnityEngine.UI.Image image;
        // comment for developers
        public string comment = "";
        // Var tests and operations if required
        public VarTests tests = null;
        public List<VarOperation> operations = null;
        public VarTests Tests => tests;
        public List<VarOperation> Operations => operations;

        private static char DOT = '.';
        public string genKey(string element)
        {
            return new StringBuilder(sectionName).Append(DOT).Append(element).ToString();
        }

        public StringKey genQuery(string element)
        {
            return new StringKey("qst", sectionName + DOT + element);
        }

        // Create new component in editor
        public QuestComponent(string nameIn)
        {
            typeDynamic = type;
            sectionName = nameIn;
            location = Vector2.zero;
        }

        // Construct from ini data
        public QuestComponent(string nameIn, Dictionary<string, string> data, string sourceIn, int format=-1)
        {
            typeDynamic = type;
            sectionName = nameIn;
            source = sourceIn;

            // Default to 0, 0 unless specified
            location = new Vector2(0, 0);
            locationSpecified = false;
            if (data.ContainsKey("xposition"))
            {
                locationSpecified = true;
                float.TryParse(data["xposition"], NumberStyles.Float, CultureInfo.InvariantCulture, out location.x);
            }

            if (data.ContainsKey("yposition"))
            {
                locationSpecified = true;
                float.TryParse(data["yposition"], NumberStyles.Float, CultureInfo.InvariantCulture, out location.y);
            }
            if (data.ContainsKey("comment"))
            {
                comment = data["comment"];
            }

            operations = new List<VarOperation>();
            if (data.ContainsKey("operations"))
            {
                string[] array = data["operations"].Split(" ".ToCharArray(), System.StringSplitOptions.RemoveEmptyEntries);
                foreach (string s in array)
                {
                    operations.Add(new VarOperation(s));
                }
            }

            // Backwards support for format < 8
            if (format <= 8 && sectionName.StartsWith("EventEnd"))
            {
                operations.Add(new VarOperation("$end,=,1"));
            }

            tests = new VarTests();
            if (data.ContainsKey("vartests"))
            {
                //todo load save
                string[] array = data["vartests"].Split(" ".ToCharArray(), System.StringSplitOptions.RemoveEmptyEntries);
                foreach (string s in array)
                {
                    tests.Add(s);
                }
            }
            // Backwards support for conditions
            else if (data.ContainsKey("conditions"))
            {
                string[] array = data["conditions"].Split(" ".ToCharArray(), System.StringSplitOptions.RemoveEmptyEntries);
                int i = 0;
                foreach (string s in array)
                {
                    if (i > 0) tests.Add(new VarTestsLogicalOperator("AND"));
                    tests.Add(new VarOperation(s));
                    i++;
                }
            }
        }

        // Helper function to remove an element form an array
        public static string[] RemoveFromArray(string[] array, string element)
        {
            // Count how many elements remain
            int count = 0;
            foreach (string s in array)
            {
                if (!s.Equals(element)) count++;
            }

            // Create new array
            string[] trimArray = new string[count];

            // Index through old array, storing in new array
            int j = 0;
            for (int i = 0; i < array.Length; i++)
            {
                if (!array[i].Equals(element))
                {
                    trimArray[j++] = array[i];
                }
            }

            return trimArray;
        }

        // Used to rename components
        virtual public void ChangeReference(string oldName, string newName)
        {

        }

        // Used to delete components
        virtual public void RemoveReference(string refName)
        {
            // Rename to "" is taken to be delete
            ChangeReference(refName, "");
        }

        // Helper for parsing floats with logging
        public static float ParseFloat(string s)
        {
            if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float result))
            {
                return result;
            }
            if (!string.IsNullOrEmpty(s))
            {
                ValkyrieDebug.Log("Warning: Failed to parse float: " + s);
            }
            return 0;
        }

        // Helper for parsing ints with logging
        public static int ParseInt(string s)
        {
            if (int.TryParse(s, out int result))
            {
                return result;
            }
            if (!string.IsNullOrEmpty(s))
            {
                ValkyrieDebug.Log("Warning: Failed to parse int: " + s);
            }
            return 0;
        }

        // Helper for parsing bools with logging
        public static bool ParseBool(string s)
        {
            if (bool.TryParse(s, out bool result))
            {
                return result;
            }
            if (!string.IsNullOrEmpty(s))
            {
                ValkyrieDebug.Log("Warning: Failed to parse bool: " + s);
            }
            return false;
        }

        // Save to string (editor)
        override public string ToString()
        {
            string nl = System.Environment.NewLine;
            string r = "[" + sectionName + "]" + nl;
            if (locationSpecified)
            {
                r += "xposition=" + location.x + nl;
                r += "yposition=" + location.y + nl;
            }
            if (comment.Length > 0)
            {
                r += "comment=" + comment + nl;
            }

            if (operations != null && operations.Count > 0)
            {
                r += "operations=";
                foreach (VarOperation o in operations)
                {
                    r += o.ToString() + " ";
                }
                r = r.Substring(0, r.Length - 1) + nl;
            }

            if (tests != null && tests.VarTestsComponents.Count > 0)
            {
                r += "vartests=" + tests.ToString() + nl;
            }

            return r;
        }
    }

    // Monster defined in the quest
    public class Tile : QuestComponent
    {
        new public static string type = "Tile";
        public int rotation = 0;
        public string tileSideName;
        public string[] tileSideNames;
        public string customImage = "";
        public float top = 0;
        public float left = 0;

        // Create new with name (used by editor)
        public Tile(string s) : base(s)
        {
            locationSpecified = true;
            typeDynamic = type;
            Game game = Game.Get();
            source = "tiles.ini";
            tileSideName = game.cd.Keys<TileSideData>().FirstOrDefault();
            tileSideNames = string.IsNullOrEmpty(tileSideName) ? new string[0] : new string[] { tileSideName };
        }

        // Create tile from ini data
        public Tile(string name, Dictionary<string, string> data, string path) : base(name, data, path)
        {
            // Tiles must have a location
            locationSpecified = true;
            typeDynamic = type;
            // Get rotation if specified
            if (data.ContainsKey("rotation"))
            {
                int.TryParse(data["rotation"], out rotation);
            }

            // Find the tileside that is used
            tileSideName = "";
            tileSideNames = new string[0];
            if (data.ContainsKey("side"))
            {
                tileSideNames = data["side"].Split(new char[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (tileSideNames.Length > 0)
                {
                    tileSideName = tileSideNames[0];
                }
            }
            if (data.ContainsKey("customImage"))
            {
                customImage = data["customImage"];
            }
            if (data.ContainsKey("top"))
            {
                float.TryParse(data["top"], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out top);
            }
            if (data.ContainsKey("left"))
            {
                float.TryParse(data["left"], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out left);
            }

            if (tileSideName.Length == 0 && customImage.Length == 0)
            {
                // Fatal if missing
                ValkyrieDebug.Log("Error: No TileSide specified in quest component: " + name);
                Application.Quit();
            }
        }

        // Save to ini string (used by editor)
        override public string ToString()
        {
            string nl = System.Environment.NewLine;
            string r = base.ToString();

            if (tileSideNames != null && tileSideNames.Length > 1)
            {
                r += "side=" + string.Join(" ", tileSideNames) + nl;
            }
            else if (tileSideName.Length > 0)
            {
                r += "side=" + tileSideName + nl;
            }
            if (rotation != 0)
            {
                r += "rotation=" + rotation + nl;
            }
            if (customImage.Length > 0)
            {
                r += "customImage=" + customImage + nl;
                if (top != 0)
                {
                    r += "top=" + top.ToString(System.Globalization.CultureInfo.InvariantCulture) + nl;
                }
                if (left != 0)
                {
                    r += "left=" + left.ToString(System.Globalization.CultureInfo.InvariantCulture) + nl;
                }
            }
            return r;
        }
    }

    // Doors are like tokens but placed differently and have different defaults
    public class Door : Event
    {
        new public static string type = "Door";
        public int rotation = 0;
        public GameObject gameObject;
        public string colourName = "white";

        // Create new with name (used by editor)
        public Door(string s) : base(s)
        {
            source = "door.ini";
            locationSpecified = true;
            typeDynamic = type;
            cancelable = true;
        }

        // Create from ini data
        public Door(string name, Dictionary<string, string> data, Game game, string path) : base(name, data, path, Quest.currentFormat)
        {
            locationSpecified = true;
            typeDynamic = type;
            // Doors are cancelable because you can select then cancel
            cancelable = true;

            if (data.ContainsKey("rotation"))
            {
                int.TryParse(data["rotation"], out rotation);
            }

            // color is only supported as a hexadecimal "#RRGGBB" format
            if (data.ContainsKey("color"))
            {
                colourName = data["color"];
            }
        }

        // Save to string
        override public string ToString()
        {
            string nl = System.Environment.NewLine;
            string r = base.ToString();

            if (!colourName.Equals("white"))
            {
                r += "color=" + colourName + nl;
            }
            if (rotation != 0)
            {
                r += "rotation=" + rotation + nl;
            }
            return r;
        }
    }

    // Tokens are events that are tied to a token placed on the board
    public class Token : Event
    {
        new public static string type = "Token";
        public int rotation = 0;
        public string tokenName;
        public string customImage = "";
        public string tokenSize = "";
        public bool enableClick = true;

        // Create new with name (used by editor)
        public Token(string s) : base(s)
        {
            source = "tokens.ini";
            locationSpecified = true;
            typeDynamic = type;
            tokenName = "TokenSearch";
            cancelable = true;
            enableClick = true;
            tokenSize = Game.Get().gameType is D2EGameType ? "small" : "";
        }

        // Create from ini data
        public Token(string name, Dictionary<string, string> data, Game game, string path) : base(name, data, path, Quest.currentFormat)
        {
            locationSpecified = true;
            typeDynamic = type;
            // Tokens are cancelable because you can select then cancel
            cancelable = true;

            // Tokens don't have conditions
            tests = null;

            tokenName = "";
            if (data.ContainsKey("type"))
            {
                tokenName = data["type"];
            }
            // Get rotation if specified
            if (data.ContainsKey("rotation"))
            {
                rotation = ParseInt(data["rotation"]);
            }
            if (data.ContainsKey("tokensize"))
            {
                tokenSize = data["tokensize"];
            }
            if (data.ContainsKey("clickeffect"))
            {
                enableClick = ParseBool(data["clickeffect"]);
            }
            if (data.ContainsKey("customImage"))
            {
                customImage = data["customImage"];
            }
        }

        // Save to string (for editor)
        override public string ToString()
        {
            string nl = System.Environment.NewLine;
            string r = base.ToString();

            r += "type=" + tokenName + nl;
            if (rotation != 0)
            {
                r += "rotation=" + rotation + nl;
            }
            if (tokenSize.Length > 0)
            {
                r += "tokensize=" + tokenSize + nl;
            }
            if (!enableClick)
            {
                r += "clickeffect=false" + nl;
            }
            if (customImage.Length > 0)
            {
                r += "customImage=" + customImage + nl;
            }
            return r;
        }
    }


    // UI is an image/button that is displayed to the user
    public class UI : Event
    {
        new public static string type = "UI";
        public string imageName = "";
        public bool verticalUnits = false;
        public int hAlign = 0;
        public int vAlign = 0;
        public float size = 1;
        public bool richText = false;
        public float textSize = 1;
        public string textColor = "white";
        public string textBackgroundColor = "transparent";
        public TextAlignment textAlignment = TextAlignment.CENTER;
        public float aspect = 1;

        public bool border = false;
        public string fadeSpeed = "fast";
        public bool enableClick = true;

        public string uitext_key { get { return genKey("uitext"); } }

        public StringKey uiText { get { return genQuery("uitext"); } }

        // Create new with name (used by editor)
        public UI(string s) : base(s)
        {
            source = "ui.ini";
            locationSpecified = true;
            typeDynamic = type;
            cancelable = true;
            enableClick = true;
        }

        // Create from ini data
        public UI(string name, Dictionary<string, string> data, Game game, string path) : base(name, data, path, Quest.currentFormat)
        {
            locationSpecified = true;
            typeDynamic = type;
            // Tokens are cancelable because you can select then cancel
            cancelable = true;

            if (data.ContainsKey("image"))
            {
                string value = data["image"];
                imageName = value != null ? value.Replace('\\', '/') : value;
            }

            if (data.ContainsKey("fadespeed"))
            {
                fadeSpeed = data["fadespeed"];
            }

            if (data.ContainsKey("vunits"))
            {
                bool.TryParse(data["vunits"], out verticalUnits);
            }

            if (data.ContainsKey("size"))
            {
                float.TryParse(data["size"], NumberStyles.Float, CultureInfo.InvariantCulture, out size);
            }

            if (data.ContainsKey("textsize"))
            {
                float.TryParse(data["textsize"], NumberStyles.Float, CultureInfo.InvariantCulture, out textSize);
            }

            if (data.ContainsKey("textaspect"))
            {
                float.TryParse(data["textaspect"], NumberStyles.Float, CultureInfo.InvariantCulture, out aspect);
            }

            if (data.ContainsKey("textcolor"))
            {
                textColor = data["textcolor"];
            }

            if (data.ContainsKey("textbackgroundcolor"))
            {
                textBackgroundColor = data["textbackgroundcolor"];
            }
            
            if (data.ContainsKey("halign"))
            {
                if (data["halign"].Equals("left"))
                {
                    hAlign = -1;
                }
                if (data["halign"].Equals("right"))
                {
                    hAlign = 1;
                }
            }

            if (data.ContainsKey("valign"))
            {
                if (data["valign"].Equals("top"))
                {
                    vAlign = -1;
                }
                if (data["valign"].Equals("bottom"))
                {
                    vAlign = 1;
                }
            }

            if (data.TryGetValue("textAlignment", out string textAlignString))
            {
                textAlignment = TextAlignmentUtils.ParseAlignment(textAlignString);
            }

            if (data.TryGetValue("richText", out string richTextString) 
                && bool.TryParse(richTextString, out bool richTextBool))
            {
                richText = richTextBool;
            }

            if (data.ContainsKey("border"))
            {
                bool.TryParse(data["border"], out border);
            }

            if (data.ContainsKey("clickeffect"))
            {
                bool.TryParse(data["clickeffect"], out enableClick);
            }
        }

        // Save to string (for editor)
        override public string ToString()
        {
            string nl = System.Environment.NewLine;
            string r = base.ToString();

            r += "image=" + imageName + nl;
            r += "size=" + size + nl;

            if (textSize != 1)
            {
                r += "textsize=" + textSize + nl;
            }

            if (!textColor.Equals("white"))
            {
                r += "textcolor=" + textColor + nl;
            }

            if (!textBackgroundColor.Equals("transparent"))
            {
                r += "textbackgroundcolor=" + textBackgroundColor + nl;
            }

            if (richText)
            {
                r += $"richText={richText}{nl}";
            }

            if (textAlignment != TextAlignment.CENTER)
            {
                r += $"textAlignment={textAlignment.ToString()}{nl}";
            }

            if (verticalUnits)
            {
                r += "vunits=" + verticalUnits + nl;
            }

            if (border)
            {
                r += "border=" + border + nl;
            }

            if (aspect != 1)
            {
                r += "textaspect=" + aspect + nl;
            }

            if (hAlign < 0)
            {
                r += "halign=left" + nl;
            }
            if (hAlign > 0)
            {
                r += "halign=right" + nl;
            }

            if (vAlign < 0)
            {
                r += "valign=top" + nl;
            }
            if (vAlign > 0)
            {
                r += "valign=bottom" + nl;
            }

            if (!fadeSpeed.Equals("fast"))
            {
                r += "fadespeed=" + fadeSpeed + nl;
            }

            if (!enableClick)
            {
                r += "clickeffect=" + enableClick + nl;
            }

            return r;
        }
    }

    // Spawn items are monster group placement events
    public class MPlace : QuestComponent
    {
        public const string KEY_MASTER = "master";
        public const string KEY_ROTATE = "rotate";
        public const string KEY_TOKENSIZE = "tokensize";

        public bool master = false;
        new public static string type = "MPlace";
        public bool rotate = false;
        public string tokenSize = "";

        // Create a new mplace with name (editor)
        public MPlace(string s) : base(s)
        {
            source = "mplaces.ini";
            locationSpecified = true;
            typeDynamic = type;
        }

        // Load mplace from ini data
        public MPlace(string name, Dictionary<string, string> data, string path) : base(name, data, path)
        {
            // Must have a location
            locationSpecified = true;
            typeDynamic = type;
            master = false;
            
            if (data.ContainsKey(KEY_MASTER))
            {
                master = ParseBool(data[KEY_MASTER]);
            }
            if (data.ContainsKey(KEY_ROTATE))
            {
                rotate = ParseBool(data[KEY_ROTATE]);
            }
            if (data.ContainsKey(KEY_TOKENSIZE))
            {
                tokenSize = data[KEY_TOKENSIZE];
            }
        }

        // Save to string (editor)
        override public string ToString()
        {
            string nl = System.Environment.NewLine;
            string r = base.ToString();
            if (master)
            {
                r += KEY_MASTER + "=true" + nl;
            }
            if (rotate)
            {
                r += KEY_ROTATE + "=true" + nl;
            }
            if (tokenSize.Length > 0)
            {
                r += KEY_TOKENSIZE + "=" + tokenSize + nl;
            }
            return r;
        }
    }

    // Puzzle component
}
