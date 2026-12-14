using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Assets.Scripts.Content;
using Assets.Scripts.UI;
using UnityEngine;
using UnityEngine.UIElements;

public class EditorComponentQuest : EditorComponent
{
    private readonly StringKey HIDDEN = new StringKey("val", "HIDDEN");
    private readonly StringKey SELECT_PACK = new StringKey("val", "SELECT_PACK");
    private readonly StringKey REQUIRED_EXPANSIONS = new StringKey("val", "REQUIRED_EXPANSIONS");

    private TextField nameField;
    private TextField minHeroField;
    private TextField maxHeroField;
    private TextField difficultyField;
    private TextField minLengthField;
    private TextField maxLengthField;
    private TextField descriptionField;
    private TextField synopsysField;
    private TextField authorsField;
    private TextField authorsShortField;

    protected override bool UsesToolkitInspector => true;
    protected override bool ShowToolkitSelectionHeader => false;
    protected override bool ShowToolkitSource => false;
    protected override bool ShowToolkitComment => false;

    public EditorComponentQuest()
    {
        component = null;
        name = "";
        Update();
    }

    protected override void RefreshReference()
    {
    }

    protected override string GetToolkitTitle()
    {
        return game.gameType.QuestName().Translate();
    }

    protected override void OnToolkitTitleClick()
    {
        QuestEditorData.TypeSelect();
    }

    protected override void AddSubComponents(VisualElement parent)
    {
        Game g = Game.Get();
        UIThemePalette theme = UITheme.Current;

        AddToolkitSectionHeader(parent, "GENERAL");

        AddToolkitFieldLabel(parent, new StringKey("val", "NAME"));
        nameField = AddSingleLineField(parent, g.CurrentQuest.qd.quest.name.Translate(), UpdateQuestName);

        VisualElement imgRow = new VisualElement();
        imgRow.style.flexDirection = FlexDirection.Row;
        imgRow.style.alignItems = Align.Center;
        imgRow.style.marginBottom = 8;
        parent.Add(imgRow);

        Label imgLbl = new Label(new StringKey("val", "X_COLON", new StringKey("val", "IMAGE")).Translate());
        imgLbl.style.width = 112;
        imgLbl.style.fontSize = 13;
        imgLbl.style.color = new Color(0.84f, 0.83f, 0.78f);
        imgRow.Add(imgLbl);

        string imgLabel = string.IsNullOrEmpty(g.CurrentQuest.qd.quest.image) ? "{NONE}" : g.CurrentQuest.qd.quest.image;
        Button imgBtn = new Button(Image);
        imgBtn.text = imgLabel;
        imgBtn.AddToClassList("valk-btn");
        imgBtn.AddToClassList("valk-btn-secondary");
        imgBtn.style.minWidth = 0;
        imgBtn.style.flexGrow = 1;
        imgBtn.style.height = 28;
        imgBtn.style.fontSize = 13;
        imgBtn.style.color = new Color(0.85f, 0.92f, 1f);
        imgRow.Add(imgBtn);

        AddToolkitToggleRow(
            parent,
            new StringKey("val", "X_COLON", HIDDEN),
            g.CurrentQuest.qd.quest.hidden,
            ToggleHidden);

        AddToolkitToggleRow(
            parent,
            new StringKey("val", "X_COLON", new StringKey("val", "DEFAULTMUSICON")),
            g.CurrentQuest.qd.quest.defaultMusicOn,
            ToggleDefaultMusicOff);

        AddToolkitSectionHeader(parent, "STORY & CREDITS");

        AddToolkitFieldLabel(parent, new StringKey("val", "X_COLON", new StringKey("val", "SYNOPSYS")));
        synopsysField = AddMultilineField(parent, g.CurrentQuest.qd.quest.synopsys.Translate(true), 60, 100, UpdateQuestSynopsys);

        AddToolkitFieldLabel(parent, new StringKey("val", "X_COLON", new StringKey("val", "DESCRIPTION")));
        descriptionField = AddMultilineField(parent, g.CurrentQuest.qd.quest.description.Translate(true), 120, -1, UpdateQuestDesc);

        AddToolkitFieldLabel(parent, new StringKey("val", "X_COLON", new StringKey("val", "AUTHORS")));
        authorsField = AddMultilineField(parent, g.CurrentQuest.qd.quest.authors.Translate(true), 76, -1, UpdateQuestAuth);

        AddToolkitFieldLabel(parent, new StringKey("val", "X_COLON", new StringKey("val", "AUTHORS_SHORT")));
        authorsShortField = AddSingleLineField(parent, g.CurrentQuest.qd.quest.authors_short.Translate(true), UpdateQuestShortAuth, 75);

        AddToolkitSectionHeader(parent, "EXPANSIONS");

        VisualElement expHeaderRow = new VisualElement();
        expHeaderRow.style.flexDirection = FlexDirection.Row;
        expHeaderRow.style.alignItems = Align.Center;
        expHeaderRow.style.justifyContent = Justify.SpaceBetween;
        expHeaderRow.style.marginBottom = 8;
        parent.Add(expHeaderRow);

        Label expLbl = new Label(REQUIRED_EXPANSIONS.Translate());
        expLbl.style.fontSize = 13;
        expLbl.style.color = new Color(0.84f, 0.83f, 0.78f);
        expLbl.style.flexShrink = 1;
        expHeaderRow.Add(expLbl);

        Button addPackBtn = new Button(QuestAddPack);
        addPackBtn.text = "+ Add";
        addPackBtn.AddToClassList("valk-btn");
        addPackBtn.AddToClassList("valk-btn-start");
        addPackBtn.style.minWidth = 0;
        addPackBtn.style.width = 88;
        addPackBtn.style.height = 28;
        addPackBtn.style.fontSize = 13;
        expHeaderRow.Add(addPackBtn);

        for (int index = 0; index < g.CurrentQuest.qd.quest.packs.Length; index++)
        {
            int i = index;
            VisualElement packRow = new VisualElement();
            packRow.style.flexDirection = FlexDirection.Row;
            packRow.style.alignItems = Align.Center;
            packRow.style.marginBottom = 4;
            parent.Add(packRow);

            Label packLbl = new Label(new StringKey("val", g.CurrentQuest.qd.quest.packs[index]).Translate());
            packLbl.style.flexGrow = 1;
            packLbl.style.fontSize = 13;
            packLbl.style.color = new Color(0.90f, 0.93f, 0.98f);
            packLbl.style.backgroundColor = theme.Elevated;
            packLbl.style.paddingTop = 4;
            packLbl.style.paddingBottom = 4;
            packLbl.style.paddingLeft = 8;
            packLbl.style.paddingRight = 8;
            packLbl.style.marginRight = 6;
            packRow.Add(packLbl);

            Button remPackBtn = new Button(delegate { QuestRemovePack(i); });
            remPackBtn.text = CommonStringKeys.MINUS.Translate();
            remPackBtn.AddToClassList("valk-btn");
            remPackBtn.AddToClassList("valk-btn-destructive");
            remPackBtn.style.minWidth = 0;
            remPackBtn.style.width = 40;
            remPackBtn.style.height = 28;
            remPackBtn.style.fontSize = 14;
            remPackBtn.style.paddingLeft = 0;
            remPackBtn.style.paddingRight = 0;
            packRow.Add(remPackBtn);
        }

        AddToolkitSectionHeader(parent, "PLAYERS & PACING");

        VisualElement heroRow = new VisualElement();
        heroRow.style.flexDirection = FlexDirection.Row;
        heroRow.style.justifyContent = Justify.SpaceBetween;
        heroRow.style.marginBottom = 8;
        parent.Add(heroRow);

        minHeroField = AddNumericStepper(
            heroRow,
            new StringKey("val", "X_COLON", new StringKey("val", "MIN_X", g.gameType.HeroesName())),
            g.CurrentQuest.qd.quest.minHero.ToString(),
            UpdateMinHero,
            d => { g.CurrentQuest.qd.quest.minHero = Mathf.Clamp(g.CurrentQuest.qd.quest.minHero + d, 1, g.gameType.MaxHeroes()); Update(); },
            marginRight: 8);

        maxHeroField = AddNumericStepper(
            heroRow,
            new StringKey("val", "X_COLON", new StringKey("val", "MAX_X", g.gameType.HeroesName())),
            g.CurrentQuest.qd.quest.maxHero.ToString(),
            UpdateMaxHero,
            d => { g.CurrentQuest.qd.quest.maxHero = Mathf.Clamp(g.CurrentQuest.qd.quest.maxHero + d, 1, g.gameType.MaxHeroes()); Update(); });

        VisualElement lenRow = new VisualElement();
        lenRow.style.flexDirection = FlexDirection.Row;
        lenRow.style.justifyContent = Justify.SpaceBetween;
        lenRow.style.marginBottom = 8;
        parent.Add(lenRow);

        minLengthField = AddNumericStepper(
            lenRow,
            new StringKey("val", "MIN_X", new StringKey("val", "DURATION")),
            g.CurrentQuest.qd.quest.lengthMin.ToString(),
            UpdateMinLength,
            d => { g.CurrentQuest.qd.quest.lengthMin = Mathf.Max(5, g.CurrentQuest.qd.quest.lengthMin + d * 15); Update(); },
            marginRight: 8);

        maxLengthField = AddNumericStepper(
            lenRow,
            new StringKey("val", "MAX_X", new StringKey("val", "DURATION")),
            g.CurrentQuest.qd.quest.lengthMax.ToString(),
            UpdateMaxLength,
            d => { g.CurrentQuest.qd.quest.lengthMax = Mathf.Max(5, g.CurrentQuest.qd.quest.lengthMax + d * 15); Update(); });

        VisualElement diffRow = new VisualElement();
        diffRow.style.flexDirection = FlexDirection.Row;
        diffRow.style.alignItems = Align.Center;
        diffRow.style.justifyContent = Justify.SpaceBetween;
        diffRow.style.marginBottom = 8;
        parent.Add(diffRow);

        Label diffLbl = new Label(new StringKey("val", "DIFFICULTY").Translate());
        diffLbl.style.fontSize = 13;
        diffLbl.style.color = new Color(0.84f, 0.83f, 0.78f);
        diffRow.Add(diffLbl);

        difficultyField = new TextField();
        difficultyField.value = g.CurrentQuest.qd.quest.difficulty.ToString(CultureInfo.InvariantCulture);
        difficultyField.AddToClassList("valk-search-field");
        difficultyField.style.width = 118;
        difficultyField.style.height = 28;
        difficultyField.RegisterCallback<FocusOutEvent>(_ => UpdateDifficulty());
        diffRow.Add(difficultyField);
    }

    private TextField AddSingleLineField(VisualElement parent, string initialValue, System.Action onCommit, int maxLength = -1)
    {
        TextField field = new TextField();
        field.value = initialValue ?? "";
        if (maxLength > 0) field.maxLength = maxLength;
        field.AddToClassList("valk-search-field");
        field.style.width = new Length(100, LengthUnit.Percent);
        field.style.height = 30;
        field.style.marginBottom = 8;
        field.RegisterCallback<FocusOutEvent>(_ => onCommit?.Invoke());
        parent.Add(field);
        return field;
    }

    private TextField AddMultilineField(VisualElement parent, string initialValue, float minHeight, int maxLength, System.Action onCommit)
    {
        TextField field = new TextField();
        field.multiline = true;
        field.value = initialValue ?? "";
        if (maxLength > 0) field.maxLength = maxLength;
        field.AddToClassList("valk-endgame-comments");
        field.style.width = new Length(100, LengthUnit.Percent);
        field.style.minHeight = minHeight;
        field.style.marginBottom = 8;
        field.RegisterCallback<FocusOutEvent>(_ => onCommit?.Invoke());
        parent.Add(field);
        return field;
    }

    private TextField AddNumericStepper(
        VisualElement parentRow,
        StringKey label,
        string initialValue,
        System.Action onCommit,
        System.Action<int> onStep,
        float marginRight = 0f)
    {
        VisualElement cell = new VisualElement();
        cell.style.flexGrow = 1;
        cell.style.flexBasis = 0;
        cell.style.flexDirection = FlexDirection.Column;
        cell.style.marginRight = marginRight;
        parentRow.Add(cell);

        Label lbl = new Label(label.Translate());
        lbl.style.fontSize = 12;
        lbl.style.color = UITheme.Current.MutedInk;
        lbl.style.marginBottom = 3;
        cell.Add(lbl);

        VisualElement row = new VisualElement();
        row.style.flexDirection = FlexDirection.Row;
        row.style.alignItems = Align.Center;
        cell.Add(row);

        Button decBtn = new Button(delegate { onStep(-1); });
        decBtn.text = "-";
        decBtn.AddToClassList("valk-btn");
        decBtn.AddToClassList("valk-btn-secondary");
        decBtn.style.minWidth = 0;
        decBtn.style.width = 28;
        decBtn.style.height = 28;
        decBtn.style.paddingLeft = 0;
        decBtn.style.paddingRight = 0;
        decBtn.style.marginRight = 4;
        row.Add(decBtn);

        TextField field = new TextField();
        field.value = initialValue ?? "";
        field.AddToClassList("valk-search-field");
        field.style.flexGrow = 1;
        field.style.height = 28;
        field.style.marginRight = 4;
        field.RegisterCallback<FocusOutEvent>(_ => onCommit?.Invoke());
        row.Add(field);

        Button incBtn = new Button(delegate { onStep(1); });
        incBtn.text = "+";
        incBtn.AddToClassList("valk-btn");
        incBtn.AddToClassList("valk-btn-secondary");
        incBtn.style.minWidth = 0;
        incBtn.style.width = 28;
        incBtn.style.height = 28;
        incBtn.style.paddingLeft = 0;
        incBtn.style.paddingRight = 0;
        row.Add(incBtn);

        return field;
    }

    public void UpdateQuestName()
    {
        string text = nameField != null ? nameField.value : "";
        if (!string.IsNullOrEmpty(text))
        {
            LocalizationRead.updateScenarioText(game.CurrentQuest.qd.quest.name_key, text);
        }
    }

    public void Image()
    {
        var select = new UIWindowSelectionListImage(SelectImage, new StringKey("val", "SELECT_IMAGE"));
        select.AddItem("{NONE}", "", true);
        var traits = new Dictionary<string, IEnumerable<string>>
        {
            {
                CommonStringKeys.SOURCE.Translate(),
                new string[] { CommonStringKeys.FILE.Translate() }
            }
        };
        string relativePath = new FileInfo(Path.GetDirectoryName(Game.Get().CurrentQuest.qd.questPath.Replace('\\', '/'))).FullName.Replace('\\', '/');
        foreach (string s in Directory.GetFiles(relativePath, "*.png", SearchOption.AllDirectories))
        {
            string file = s.Replace('\\', '/');
            select.AddItem(file.Substring(relativePath.Length + 1), traits);
        }
        foreach (string s in Directory.GetFiles(relativePath, "*.jpg", SearchOption.AllDirectories))
        {
            string file = s.Replace('\\', '/');
            select.AddItem(file.Substring(relativePath.Length + 1), traits);
        }
        select.Draw();
    }

    public void SelectImage(string image)
    {
        game.CurrentQuest.qd.quest.image = image == null ? null : image.Replace('\\', '/');
        Update();
    }

    public void UpdateQuestDesc()
    {
        string text = descriptionField != null ? descriptionField.value : "";
        if (string.IsNullOrEmpty(text))
            LocalizationRead.dicts["qst"].Remove(game.CurrentQuest.qd.quest.description_key);
        else
            LocalizationRead.updateScenarioText(game.CurrentQuest.qd.quest.description_key, text);
    }

    public void UpdateQuestSynopsys()
    {
        string text = synopsysField != null ? synopsysField.value : "";
        if (string.IsNullOrEmpty(text))
            LocalizationRead.dicts["qst"].Remove(game.CurrentQuest.qd.quest.synopsys_key);
        else
            LocalizationRead.updateScenarioText(game.CurrentQuest.qd.quest.synopsys_key, text);
    }

    public void UpdateQuestAuth()
    {
        string text = authorsField != null ? authorsField.value : "";
        if (string.IsNullOrEmpty(text))
            LocalizationRead.dicts["qst"].Remove(game.CurrentQuest.qd.quest.authors_key);
        else
            LocalizationRead.updateScenarioText(game.CurrentQuest.qd.quest.authors_key, text);
    }

    public void UpdateQuestShortAuth()
    {
        string text = authorsShortField != null ? authorsShortField.value : "";
        if (string.IsNullOrEmpty(text))
            LocalizationRead.dicts["qst"].Remove(game.CurrentQuest.qd.quest.authors_short_key);
        else
            LocalizationRead.updateScenarioText(game.CurrentQuest.qd.quest.authors_short_key, text);
    }

    public void ToggleDefaultMusicOff()
    {
        game.CurrentQuest.qd.quest.defaultMusicOn = !game.CurrentQuest.qd.quest.defaultMusicOn;
        Update();
    }

    public void ToggleHidden()
    {
        game.CurrentQuest.qd.quest.hidden = !game.CurrentQuest.qd.quest.hidden;
        Update();
    }

    public void QuestAddPack()
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }

        UIWindowSelectionList select = new UIWindowSelectionList(SelectQuestAddPack, SELECT_PACK);
        var allPacks = Game.Get().cd.allPacks;
        foreach (ContentPack pack in allPacks)
        {
            if (pack.id.Length > 0)
            {
                select.AddItem(new StringKey("val", pack.id));
            }
        }
        select.Draw();
    }

    public void SelectQuestAddPack(string pack)
    {
        string[] packs = new string[game.CurrentQuest.qd.quest.packs.Length + 1];
        int i;
        for (i = 0; i < game.CurrentQuest.qd.quest.packs.Length; i++)
        {
            packs[i] = game.CurrentQuest.qd.quest.packs[i];
        }
        packs[i] = pack;
        game.CurrentQuest.qd.quest.packs = packs;
        Update();
    }

    public void QuestRemovePack(int index)
    {
        string[] packs = new string[game.CurrentQuest.qd.quest.packs.Length - 1];

        int j = 0;
        for (int i = 0; i < game.CurrentQuest.qd.quest.packs.Length; i++)
        {
            if (i != index || i != j)
            {
                packs[j] = game.CurrentQuest.qd.quest.packs[i];
                j++;
            }
        }
        game.CurrentQuest.qd.quest.packs = packs;
        Update();
    }

    public void UpdateMinHero()
    {
        if (minHeroField != null)
        {
            int.TryParse(minHeroField.value, out game.CurrentQuest.qd.quest.minHero);
        }
        if (game.CurrentQuest.qd.quest.minHero < 1)
        {
            game.CurrentQuest.qd.quest.minHero = 1;
        }
        Update();
    }

    public void UpdateMaxHero()
    {
        if (maxHeroField != null)
        {
            int.TryParse(maxHeroField.value, out game.CurrentQuest.qd.quest.maxHero);
        }
        if (game.CurrentQuest.qd.quest.maxHero > game.gameType.MaxHeroes())
        {
            game.CurrentQuest.qd.quest.maxHero = game.gameType.MaxHeroes();
        }
        Update();
    }

    public void UpdateMinLength()
    {
        if (minLengthField != null)
        {
            int.TryParse(minLengthField.value, out game.CurrentQuest.qd.quest.lengthMin);
        }
        Update();
    }

    public void UpdateMaxLength()
    {
        if (maxLengthField != null)
        {
            int.TryParse(maxLengthField.value, out game.CurrentQuest.qd.quest.lengthMax);
        }
        Update();
    }

    public void UpdateDifficulty()
    {
        if (difficultyField != null)
        {
            float.TryParse(difficultyField.value, NumberStyles.Float, CultureInfo.InvariantCulture, out game.CurrentQuest.qd.quest.difficulty);
        }
        if (game.CurrentQuest.qd.quest.difficulty > 1)
        {
            game.CurrentQuest.qd.quest.difficulty = 1;
        }
        if (game.CurrentQuest.qd.quest.difficulty < 0)
        {
            game.CurrentQuest.qd.quest.difficulty = 0;
        }
        Update();
    }
}
