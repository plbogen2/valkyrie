using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;
using System.IO;
using Assets.Scripts.Content;
using Assets.Scripts.UI;
using ValkyrieTools;

public class EditorComponentPuzzle : EditorComponentEvent
{
    private readonly StringKey PUZZLE_CLASS = new StringKey("val", "PUZZLE_CLASS");
    private readonly StringKey PUZZLE_CLASS_SELECT = new StringKey("val", "PUZZLE_CLASS_SELECT");
    private readonly StringKey PUZZLE_LEVEL = new StringKey("val", "PUZZLE_LEVEL");
    private readonly StringKey IMAGE = new StringKey("val", "IMAGE");
    private readonly StringKey PUZZLE_ALT_LEVEL = new StringKey("val", "PUZZLE_ALT_LEVEL");
    private readonly StringKey PUZZLE_SOLUTION = new StringKey("val", "PUZZLE_SOLUTION");

    private readonly StringKey PUZZLE_SELECT_SKILL = new StringKey("val", "PUZZLE_SELECT_SKILL");
    private readonly StringKey SELECT_IMAGE = new StringKey("val", "SELECT_IMAGE");

    QuestData.Puzzle puzzleComponent;

    TextField levelField;
    TextField altLevelField;
    TextField puzzleSolutionField;

    public EditorComponentPuzzle(string nameIn) : base(nameIn)
    {
    }

    override protected void AddPosition(VisualElement parent)
    {
    }

    private string BuildPuzzleSolutionExample()
    {
        string example_str = "";
        for (int i = 0; i < puzzleComponent.puzzleLevel; i++)
        {
            example_str += ((i % puzzleComponent.puzzleAltLevel) + 1).ToString() + " ";
        }
        return example_str.TrimEnd();
    }

    override protected void AddSubEventComponents(VisualElement parent)
    {
        puzzleComponent = component as QuestData.Puzzle;

        AddToolkitLabeledButtonRow(
            parent,
            new StringKey("val", "X_COLON", PUZZLE_CLASS),
            new StringKey("val", puzzleComponent.puzzleClass).Translate(),
            Class);

        AddToolkitLabeledButtonRow(
            parent,
            new StringKey("val", "X_COLON", CommonStringKeys.SKILL),
            puzzleComponent.skill,
            Skill);

        VisualElement lvlRow = AddToolkitRow(parent);
        AddToolkitRowLabel(lvlRow, new StringKey("val", "X_COLON", PUZZLE_LEVEL).Translate());
        levelField = AddToolkitInlineField(lvlRow, puzzleComponent.puzzleLevel.ToString(), UpdateLevel, width: 72f);

        if (puzzleComponent.puzzleClass.Equals("image") || puzzleComponent.puzzleClass.Equals("code"))
        {
            VisualElement altRow = AddToolkitRow(parent);
            AddToolkitRowLabel(altRow, new StringKey("val", "X_COLON", PUZZLE_ALT_LEVEL).Translate());
            altLevelField = AddToolkitInlineField(altRow, puzzleComponent.puzzleAltLevel.ToString(), UpdateAltLevel, width: 72f);

            AddToolkitLabeledButtonRow(
                parent,
                new StringKey("val", "X_COLON", IMAGE),
                puzzleComponent.imageType,
                Image);
        }

        if (puzzleComponent.puzzleClass.Equals("code"))
        {
            VisualElement solRow = AddToolkitRow(parent);
            AddToolkitRowLabel(solRow, new StringKey("val", "X_COLON", PUZZLE_SOLUTION).Translate());
            string initialSol = puzzleComponent.puzzleSolution.Length == 0
                ? BuildPuzzleSolutionExample()
                : puzzleComponent.puzzleSolution;
            puzzleSolutionField = AddToolkitInlineField(solRow, initialSol, UpdatePuzzleSolution, marginRight: 0f);
        }
    }

    override protected void AddEventDialog(VisualElement parent)
    {
    }

    override public void Highlight()
    {
    }

    public void Class()
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }

        UIWindowSelectionList select = new UIWindowSelectionList(SelectClass, PUZZLE_CLASS_SELECT);
        select.AddItem(new StringKey("val", "slide"));
        select.AddItem(new StringKey("val", "code"));
        select.AddItem(new StringKey("val", "image"));
        select.AddItem(new StringKey("val", "tower"));
        select.AddItem("pipe", "pipe");
        select.AddItem("rotate", "rotate");
        select.AddItem("lock", "lock");
        select.Draw();
    }

    public void SelectClass(string className)
    {
        if (!puzzleComponent.puzzleClass.Equals(className))
        {
            puzzleComponent.imageType = "";
        }
        // the selection has the key (ie:{val:PUZZLE_SLIDE_CLASS}) so we can build the StringKey.
        puzzleComponent.puzzleClass = className;
        Update();
    }

    public void Skill()
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }

        UIWindowSelectionList select = new UIWindowSelectionList(SelectSkill, PUZZLE_SELECT_SKILL);
        select.AddItem("{will} " + EventManager.OutputSymbolReplace("{will}"));
        select.AddItem("{strength} " + EventManager.OutputSymbolReplace("{strength}"));
        select.AddItem("{agility} " + EventManager.OutputSymbolReplace("{agility}"));
        select.AddItem("{lore} " + EventManager.OutputSymbolReplace("{lore}"));
        select.AddItem("{influence} " + EventManager.OutputSymbolReplace("{influence}"));
        select.AddItem("{observation} " + EventManager.OutputSymbolReplace("{observation}"));
        select.Draw();
    }

    public void SelectSkill(string skill)
    {
        puzzleComponent.skill = skill.Substring(0, skill.IndexOf(" "));
        Update();
    }

    public void UpdateLevel()
    {
        if (levelField != null)
        {
            int.TryParse(levelField.value, out puzzleComponent.puzzleLevel);
        }
        Update();
    }

    public void UpdateAltLevel()
    {
        if (altLevelField != null)
        {
            int.TryParse(altLevelField.value, out puzzleComponent.puzzleAltLevel);
        }
        Update();
    }

    // A pre-made puzzle solution has been specified. Validate it and update it.
    // A valid solution for a puzzle with level=5 and altlevel=4 might look like "3 2 1 4 1"
    public void UpdatePuzzleSolution()
    {
        ValkyrieDebug.Log("Setting puzzle solution");
        string raw = puzzleSolutionField != null ? puzzleSolutionField.value : "";
        var solutionArray = raw.Split(" ".ToCharArray());

        // Validate puzzle solution and mark it with red if it's not valid
        bool invalid = false;
        // Check the solution's length
        if (solutionArray.Length != puzzleComponent.puzzleLevel)
        {
            ValkyrieDebug.Log("Puzzle solution must be the same length as puzzleLevel");
            invalid = true;
        }

        // Check the solution's characters to be valid and in range
        foreach (string part in solutionArray)
        {
            int j;
            if (!int.TryParse(part, out j))
            {
                ValkyrieDebug.Log("Solution needs to be a number (e.g. 1 2 3)");
                invalid = true;
            }
            if (j == 0 || j > puzzleComponent.puzzleAltLevel)
            {
                ValkyrieDebug.Log("Puzzle solution " + j + " out of AltLevel " + puzzleComponent.puzzleAltLevel + " range.");
                invalid = true;
            }
        }

        // Error out if it's invalid and reset the puzzle solution
        if (invalid)
        {
            if (puzzleSolutionField != null)
            {
                puzzleSolutionField.style.color = Color.red;
            }
            puzzleComponent.puzzleSolution = "";
            return;
        }

        puzzleComponent.puzzleSolution = raw;
        Update();
    }

    public void Image()
    {
        if (puzzleComponent.puzzleClass.Equals("code"))
        {
            UIWindowSelectionList selectType = new UIWindowSelectionList(SelectImage, SELECT_IMAGE.Translate());
            selectType.AddItem("{NUMBERS}", "");
            selectType.AddItem(new StringKey("val", "SYMBOL").Translate(), "symbol");
            selectType.AddItem(new StringKey("val", "ELEMENT").Translate(), "element");
            selectType.Draw();
            return;
        }

        UIWindowSelectionListImage select = new UIWindowSelectionListImage(SelectImage, SELECT_IMAGE.Translate());

        Dictionary<string, IEnumerable<string>> traits = new Dictionary<string, IEnumerable<string>>();
        traits.Add(CommonStringKeys.SOURCE.Translate(), new string[] { CommonStringKeys.FILE.Translate() });
        string relativePath = new FileInfo(Path.GetDirectoryName(Game.Get().CurrentQuest.qd.questPath)).FullName;
        foreach (string s in Directory.GetFiles(relativePath, "*.png", SearchOption.AllDirectories))
        {
            select.AddItem(s.Substring(relativePath.Length + 1), traits);
        }
        foreach (string s in Directory.GetFiles(relativePath, "*.jpg", SearchOption.AllDirectories))
        {
            select.AddItem(s.Substring(relativePath.Length + 1), traits);
        }
        foreach (PuzzleData puzzleData in Game.Get().cd.Values<PuzzleData>())
        {
            select.AddItem(puzzleData);
        }
        select.ExcludeExpansions();
        select.Draw();
    }

    public void SelectImage(string image)
    {
        puzzleComponent.imageType = image;
        Update();
    }


}
