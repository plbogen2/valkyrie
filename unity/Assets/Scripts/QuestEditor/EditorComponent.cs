using System;
using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;
using Assets.Scripts.Content;
using Assets.Scripts.UI;
using Assets.Scripts.UI.Toolkit;
using System.IO;
using Object = UnityEngine.Object;

// Super class for all editor selectable components
// Handles UI and editing
public class EditorComponent {
    
    // Reference to the selected component
    public QuestData.QuestComponent component;
    // These are used to latch if a position button has been pressed
    public bool gettingPosition = false;
    public bool gettingPositionSnap = false;
    // The name of the component
    public string name;

    public Game game;
    // This is used for creating the component rename dialog
    QuestEditorTextEdit rename;
    private readonly StringKey COMPONENT_NAME = new StringKey("val","COMPONENT_NAME");

    QuestEditorTextEdit sourceFileText;
    public QuestEditorTextEdit varText;

    protected ScrollView toolkitScroll;
    private static float savedToolkitScrollY = 0f;
    private static string savedToolkitCompName = "";

    protected virtual bool UsesToolkitInspector => true;
    protected virtual bool ShowToolkitSelectionHeader => true;
    protected virtual bool ShowToolkitSource => true;
    protected virtual bool ShowToolkitComment => true;
    protected virtual void AddSubComponents(VisualElement parent) { }

    public static bool IsCollapsed = false;
    private static bool lastCollapsed = false;

    // Update redraws the selection UI
    virtual public void Update()
    {
        RefreshReference();

        game = Game.Get();

        if (toolkitScroll != null && savedToolkitCompName == name)
        {
            savedToolkitScrollY = toolkitScroll.scrollOffset.y;
        }
        else if (savedToolkitCompName != name)
        {
            savedToolkitScrollY = 0f;
            savedToolkitCompName = name;
        }

        Clean();

        if (IsCollapsed != lastCollapsed)
        {
            lastCollapsed = IsCollapsed;
            ToolsButton.Refresh();
        }

        UpdateToolkit();
    }

    protected virtual void RefreshReference()
    {
        component = Game.Get().CurrentQuest.qd.components[name];
    }

    private void UpdateToolkit()
    {
        VisualElement hud = UIDocumentHost.GetHudLayer();
        if (hud == null) return;

        UIThemePalette theme = UITheme.Current;

        if (IsCollapsed)
        {
            Button expandBtn = new Button(delegate { IsCollapsed = false; Update(); });
            expandBtn.name = "valk-editor-sidebar";
            expandBtn.text = "»";
            expandBtn.AddToClassList("valk-btn");
            expandBtn.AddToClassList("valk-btn-secondary");
            expandBtn.style.minWidth = 0;
            expandBtn.style.position = Position.Absolute;
            expandBtn.style.left = 8;
            expandBtn.style.top = 6;
            expandBtn.style.width = 48;
            expandBtn.style.height = 36;
            expandBtn.style.fontSize = 18;
            expandBtn.style.color = new Color(0.55f, 0.85f, 1f);
            UIDocumentHost.ApplyThemeClasses(expandBtn);
            hud.Add(expandBtn);
            return;
        }

        VisualElement sidebar = new VisualElement();
        sidebar.name = "valk-editor-sidebar";
        sidebar.style.position = Position.Absolute;
        sidebar.style.left = 0;
        sidebar.style.top = 0;
        sidebar.style.bottom = 0;
        sidebar.style.width = 416;
        sidebar.style.flexDirection = FlexDirection.Column;
        sidebar.style.backgroundColor = new Color(theme.Surface.r, theme.Surface.g, theme.Surface.b, 0.96f);
        sidebar.style.borderRightWidth = 1;
        sidebar.style.borderRightColor = theme.BorderDefault;
        UIDocumentHost.ApplyThemeClasses(sidebar);
        hud.Add(sidebar);

        VisualElement headerBar = new VisualElement();
        headerBar.style.height = 46;
        headerBar.style.flexDirection = FlexDirection.Row;
        headerBar.style.alignItems = Align.Center;
        headerBar.style.paddingLeft = 6;
        headerBar.style.paddingRight = 6;
        headerBar.style.borderBottomWidth = 1;
        headerBar.style.borderBottomColor = theme.BorderDefault;
        headerBar.style.flexShrink = 0;
        sidebar.Add(headerBar);

        Button backBtn = new Button(delegate { QuestEditorData.Back(); });
        backBtn.text = "←";
        backBtn.AddToClassList("valk-btn");
        backBtn.AddToClassList("valk-btn-secondary");
        backBtn.style.minWidth = 0;
        backBtn.style.width = 38;
        backBtn.style.height = 34;
        backBtn.style.fontSize = 16;
        backBtn.style.color = theme.Accent;
        backBtn.style.paddingLeft = 0;
        backBtn.style.paddingRight = 0;
        backBtn.style.marginRight = 6;
        headerBar.Add(backBtn);

        Button titleBtn = new Button(OnToolkitTitleClick);
        titleBtn.text = GetToolkitTitle();
        titleBtn.AddToClassList("valk-btn");
        titleBtn.AddToClassList("valk-btn-secondary");
        titleBtn.style.minWidth = 0;
        titleBtn.style.flexGrow = 1;
        titleBtn.style.height = 34;
        titleBtn.style.fontSize = 16;
        titleBtn.style.color = theme.Accent;
        titleBtn.style.marginRight = 6;
        Font headerFont = game.gameType.GetHeaderFont();
        if (headerFont != null) titleBtn.style.unityFontDefinition = FontDefinition.FromFont(headerFont);
        headerBar.Add(titleBtn);

        Button minBtn = new Button(delegate { IsCollapsed = true; Update(); });
        minBtn.text = "«";
        minBtn.AddToClassList("valk-btn");
        minBtn.AddToClassList("valk-btn-secondary");
        minBtn.style.minWidth = 0;
        minBtn.style.width = 38;
        minBtn.style.height = 34;
        minBtn.style.fontSize = 16;
        minBtn.style.color = theme.PrimaryInk;
        minBtn.style.paddingLeft = 0;
        minBtn.style.paddingRight = 0;
        headerBar.Add(minBtn);

        toolkitScroll = new ScrollView(ScrollViewMode.Vertical);
        toolkitScroll.AddToClassList("valk-scroll-view");
        toolkitScroll.style.flexGrow = 1;
        toolkitScroll.style.paddingTop = 10;
        toolkitScroll.style.paddingBottom = 16;
        toolkitScroll.style.paddingLeft = 14;
        toolkitScroll.style.paddingRight = 14;
        sidebar.Add(toolkitScroll);

        VisualElement content = toolkitScroll.contentContainer;
        if (ShowToolkitSelectionHeader)
        {
            DrawToolkitComponentSelection(content);
        }
        AddSubComponents(content);
        if (ShowToolkitSource)
        {
            AddToolkitSource(content);
        }
        if (ShowToolkitComment)
        {
            AddToolkitComment(content);
        }

        float restoreY = savedToolkitScrollY;
        toolkitScroll.schedule.Execute(() => { toolkitScroll.scrollOffset = new Vector2(0f, restoreY); });
    }

    protected VisualElement AddToolkitRow(VisualElement parent, float marginBottom = 8f)
    {
        VisualElement row = new VisualElement();
        row.style.flexDirection = FlexDirection.Row;
        row.style.alignItems = Align.Center;
        row.style.marginBottom = marginBottom;
        parent.Add(row);
        return row;
    }

    protected Label AddToolkitRowLabel(VisualElement row, string text, float width = 112f)
    {
        Label lbl = new Label(text ?? "");
        lbl.style.width = width;
        lbl.style.flexShrink = 0;
        lbl.style.fontSize = 13;
        lbl.style.color = new Color(0.84f, 0.83f, 0.78f);
        row.Add(lbl);
        return lbl;
    }

    protected Button AddToolkitButton(
        VisualElement parent,
        string text,
        Action onClick,
        bool isDestructive = false,
        bool isPrimary = false,
        float width = -1f,
        float height = 28f,
        float marginRight = 0f,
        Color? textColor = null)
    {
        Button btn = new Button(() => onClick?.Invoke());
        btn.text = text ?? "";
        btn.AddToClassList("valk-btn");
        btn.AddToClassList(isDestructive ? "valk-btn-destructive" : (isPrimary ? "valk-btn-start" : "valk-btn-secondary"));
        btn.style.minWidth = 0;
        btn.style.height = height;
        btn.style.fontSize = 13;
        btn.style.paddingLeft = 6;
        btn.style.paddingRight = 6;
        btn.style.marginRight = marginRight;
        if (width >= 0f)
        {
            btn.style.width = width;
            btn.style.flexShrink = 0;
        }
        else
        {
            btn.style.flexGrow = 1;
            btn.style.flexShrink = 1;
        }
        if (textColor.HasValue) btn.style.color = textColor.Value;
        parent.Add(btn);
        return btn;
    }

    protected Button AddToolkitLabeledButtonRow(VisualElement parent, StringKey label, string buttonText, Action onClick, Color? textColor = null)
    {
        VisualElement row = AddToolkitRow(parent);
        AddToolkitRowLabel(row, label.Translate());
        return AddToolkitButton(row, buttonText, onClick, textColor: textColor);
    }

    protected TextField AddToolkitSingleField(VisualElement parent, string initialValue, Action onCommit, int maxLength = -1, float marginBottom = 8f)
    {
        TextField field = new TextField();
        field.value = initialValue ?? "";
        if (maxLength > 0) field.maxLength = maxLength;
        field.AddToClassList("valk-search-field");
        field.style.width = new Length(100, LengthUnit.Percent);
        field.style.height = 30;
        field.style.marginBottom = marginBottom;
        field.RegisterCallback<FocusOutEvent>(_ => onCommit?.Invoke());
        parent.Add(field);
        return field;
    }

    protected TextField AddToolkitInlineField(VisualElement row, string initialValue, Action onCommit, float width = -1f, float marginRight = 6f)
    {
        TextField field = new TextField();
        field.value = initialValue ?? "";
        field.AddToClassList("valk-search-field");
        field.style.height = 28;
        field.style.marginRight = marginRight;
        if (width >= 0f)
        {
            field.style.width = width;
            field.style.flexShrink = 0;
        }
        else
        {
            field.style.flexGrow = 1;
            field.style.flexShrink = 1;
        }
        field.RegisterCallback<FocusOutEvent>(_ => onCommit?.Invoke());
        row.Add(field);
        return field;
    }

    protected TextField AddToolkitMultilineField(VisualElement parent, string initialValue, float minHeight, Action onCommit, int maxLength = -1)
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

    protected virtual void AddToolkitEventVarConditionComponents(VisualElement parent)
    {
        EditorComponentVarTestsUtil.AddEventVarConditionComponents(parent, component, Update);
    }

    protected void AddToolkitEventVarOperationComponents(VisualElement parent)
    {
        UIThemePalette theme = UITheme.Current;
        VisualElement hdr = AddToolkitRow(parent, 6f);
        hdr.style.justifyContent = Justify.SpaceBetween;

        Label lbl = new Label(new StringKey("val", "X_COLON", CommonStringKeys.ASSIGN).Translate());
        lbl.style.fontSize = 14;
        lbl.style.color = theme.MutedInk;
        hdr.Add(lbl);

        AddToolkitButton(hdr, CommonStringKeys.PLUS.Translate(), AddAssignOp, width: 30f, height: 28f, textColor: theme.PositiveInk);

        foreach (VarOperation op in component.operations)
        {
            VarOperation tmp = op;
            VisualElement row = AddToolkitRow(parent, 4f);

            Label varLbl = new Label(op.var);
            varLbl.style.flexGrow = 1;
            varLbl.style.flexShrink = 1;
            varLbl.style.fontSize = 13;
            varLbl.style.color = theme.PrimaryInk;
            varLbl.style.backgroundColor = theme.Elevated;
            varLbl.style.paddingTop = 4;
            varLbl.style.paddingBottom = 4;
            varLbl.style.paddingLeft = 6;
            varLbl.style.paddingRight = 6;
            varLbl.style.marginRight = 4;
            row.Add(varLbl);

            AddToolkitButton(row, op.operation, delegate { SetAssignOpp(tmp); }, width: 40f, height: 28f, marginRight: 4f);
            AddToolkitButton(row, op.value, delegate { EditorComponentVarTestsUtil.SetValue(tmp, Update); }, width: 92f, height: 28f, marginRight: 4f);
            AddToolkitButton(row, CommonStringKeys.MINUS.Translate(), delegate { RemoveOp(tmp); }, isDestructive: true, width: 28f, height: 28f);
        }
    }

    protected virtual string GetToolkitTitle()
    {
        return name ?? "";
    }

    protected virtual void OnToolkitTitleClick()
    {
        if (component != null)
        {
            QuestEditorData.TypeSelect(component.typeDynamic);
        }
    }

    protected void DrawToolkitComponentSelection(VisualElement parent)
    {
        VisualElement row = new VisualElement();
        row.style.flexDirection = FlexDirection.Row;
        row.style.marginBottom = 12;
        parent.Add(row);

        Button renameBtn = new Button(Rename);
        renameBtn.text = CommonStringKeys.RENAME.Translate();
        renameBtn.AddToClassList("valk-btn");
        renameBtn.AddToClassList("valk-btn-secondary");
        renameBtn.style.minWidth = 0;
        renameBtn.style.flexGrow = 1;
        renameBtn.style.height = 32;
        renameBtn.style.fontSize = 14;
        renameBtn.style.marginRight = 8;
        row.Add(renameBtn);

        Button delBtn = new Button(Delete);
        delBtn.text = CommonStringKeys.DELETE.Translate();
        delBtn.AddToClassList("valk-btn");
        delBtn.AddToClassList("valk-btn-destructive");
        delBtn.style.minWidth = 0;
        delBtn.style.flexGrow = 1;
        delBtn.style.height = 32;
        delBtn.style.fontSize = 14;
        row.Add(delBtn);
    }

    protected void AddToolkitSectionHeader(VisualElement parent, string title)
    {
        UIThemePalette theme = UITheme.Current;
        Label header = new Label(theme.SectionGlyph + title);
        header.style.fontSize = 14;
        header.style.unityFontStyleAndWeight = FontStyle.Bold;
        header.style.color = theme.Accent;
        header.style.marginTop = 8;
        header.style.marginBottom = 6;
        header.style.paddingBottom = 4;
        header.style.borderBottomWidth = 1;
        header.style.borderBottomColor = theme.BorderDefault;
        parent.Add(header);
    }

    protected Label AddToolkitFieldLabel(VisualElement parent, StringKey label)
    {
        Label lbl = new Label(label.Translate());
        lbl.style.fontSize = 13;
        lbl.style.color = UITheme.Current.MutedInk;
        lbl.style.marginBottom = 4;
        parent.Add(lbl);
        return lbl;
    }

    protected void AddToolkitToggleRow(VisualElement parent, StringKey label, bool state, Action onClick)
    {
        UIThemePalette theme = UITheme.Current;
        VisualElement row = new VisualElement();
        row.style.flexDirection = FlexDirection.Row;
        row.style.alignItems = Align.Center;
        row.style.justifyContent = Justify.SpaceBetween;
        row.style.marginBottom = 8;
        parent.Add(row);

        Label lbl = new Label(label.Translate());
        lbl.style.fontSize = 13;
        lbl.style.color = new Color(0.84f, 0.83f, 0.78f);
        lbl.style.flexShrink = 1;
        row.Add(lbl);

        Button toggle = new Button(() => onClick?.Invoke());
        toggle.text = state ? ("● " + CommonStringKeys.TRUE.Translate()) : ("○ " + CommonStringKeys.FALSE.Translate());
        toggle.AddToClassList("valk-btn");
        toggle.AddToClassList("valk-btn-secondary");
        toggle.style.minWidth = 0;
        toggle.style.width = 118;
        toggle.style.height = 28;
        toggle.style.fontSize = 13;
        toggle.style.color = state ? theme.PositiveInk : theme.MutedInk;
        if (state)
        {
            toggle.style.backgroundColor = theme.PositiveBg;
            toggle.style.borderTopColor = theme.PositiveInk;
            toggle.style.borderBottomColor = theme.PositiveInk;
            toggle.style.borderLeftColor = theme.PositiveInk;
            toggle.style.borderRightColor = theme.PositiveInk;
        }
        row.Add(toggle);
    }

    protected void AddToolkitSource(VisualElement parent)
    {
        VisualElement row = new VisualElement();
        row.style.flexDirection = FlexDirection.Row;
        row.style.alignItems = Align.Center;
        row.style.marginTop = 8;
        row.style.marginBottom = 8;
        parent.Add(row);

        Label lbl = new Label(new StringKey("val", "X_COLON", CommonStringKeys.SOURCE).Translate());
        lbl.style.width = 88;
        lbl.style.fontSize = 13;
        lbl.style.color = UITheme.Current.MutedInk;
        row.Add(lbl);

        Button btn = new Button(ChangeSource);
        btn.text = component.source.Replace("\\n", "\n");
        btn.AddToClassList("valk-btn");
        btn.AddToClassList("valk-btn-secondary");
        btn.style.minWidth = 0;
        btn.style.flexGrow = 1;
        btn.style.height = 28;
        btn.style.fontSize = 13;
        row.Add(btn);
    }

    protected void AddToolkitComment(VisualElement parent)
    {
        AddToolkitSectionHeader(parent, "NOTES");
        TextField field = new TextField();
        field.multiline = true;
        field.value = component.comment.Replace("\\n", "\n");
        field.AddToClassList("valk-endgame-comments");
        field.style.width = new Length(100, LengthUnit.Percent);
        field.style.minHeight = 64;
        field.RegisterCallback<FocusOutEvent>(_ =>
        {
            string normalized = (field.value ?? "").Replace("\n", "\\n").Replace("\r", "\\n");
            if (normalized != component.comment)
            {
                component.comment = normalized;
            }
        });
        parent.Add(field);
    }

    public void Clean()
    {
        UIDocumentHost.GetHudLayer()?.Q<VisualElement>("valk-editor-sidebar")?.RemoveFromHierarchy();

        // Clean up everything marked as 'dialog'
        foreach (GameObject go in GameObject.FindGameObjectsWithTag(Game.DIALOG))
            Object.Destroy(go);

        // Clean up everything marked as 'editor'
        foreach (GameObject go in GameObject.FindGameObjectsWithTag(Game.EDITOR))
            Object.Destroy(go);

        // Dim all components, this component will be made solid later
        Game.Get().CurrentQuest.ChangeAlphaAll();
    }

    public void Delete()
    {
        Destroyer.Dialog();
        VisualElement modalLayer = UIDocumentHost.GetModalLayer();
        if (modalLayer == null) return;

        VisualElement overlay = new VisualElement();
        overlay.AddToClassList("valk-modal-backdrop");
        modalLayer.Add(overlay);

        VisualElement panel = new VisualElement();
        panel.AddToClassList("valk-panel");
        panel.style.width = 420;
        UIDocumentHost.ApplyThemeClasses(panel);
        overlay.Add(panel);

        Label title = new Label(CommonStringKeys.CONFIRM.Translate());
        title.AddToClassList("valk-panel-title");
        title.style.fontSize = 22;
        title.style.marginBottom = 18;
        panel.Add(title);

        VisualElement footer = new VisualElement();
        footer.AddToClassList("valk-footer");
        panel.Add(footer);

        Button delBtn = new Button(ConfirmDelete);
        delBtn.text = CommonStringKeys.DELETE.Translate();
        delBtn.AddToClassList("valk-btn");
        delBtn.AddToClassList("valk-btn-destructive");
        delBtn.style.marginRight = 14;
        footer.Add(delBtn);

        Button cancelBtn = new Button(Destroyer.Dialog);
        cancelBtn.text = CommonStringKeys.CANCEL.Translate();
        cancelBtn.AddToClassList("valk-btn");
        cancelBtn.AddToClassList("valk-btn-secondary");
        footer.Add(cancelBtn);
    }

    public void ConfirmDelete()
    {
        QuestEditorData.DeleteCurrentComponent();
    }

    // This is called by the editor
    virtual public void MouseDown()
    {
        Game game = Game.Get();
        // Are we looking for a position?
        if (!gettingPosition) return;

        // Get the location
        component.location = game.cc.GetMouseBoardPlane();
        if (gettingPositionSnap)
        {
            if (component is QuestData.Tile)
            {
                // Tiles have special rounding
                component.location = game.cc.GetMouseBoardRounded(game.gameType.TileRound());
            }
            else if (component is QuestData.Token tok &&
                     ToolsButton.IsEdgeWallOrDoorToken(tok.tokenName) &&
                     game.gameType is MoMGameType &&
                     ToolsButton.SnapEdgeWallOrDoorToken(
                         component.location,
                         tok.tokenName,
                         game.CurrentQuest.qd.components,
                         ToolsButton.BuildSideMap(game),
                         game.CurrentQuest.boardItems,
                         out Vector2 snappedPos,
                         out int snappedRot))
            {
                component.location = snappedPos;
                tok.rotation = snappedRot;
            }
            else
            {
                // Get a rounded location
                component.location = game.cc.GetMouseBoardRounded(game.gameType.SelectionRound());
            }
        }
        // Unlatch
        gettingPosition = false;
        // Redraw component
        Game.Get().CurrentQuest.Remove(component.sectionName);
        Game.Get().CurrentQuest.Add(component.sectionName);
        // Update UI
        Update();
    }

    virtual public void GetPosition(bool snap=true)
    {
        // Set latch, wait for button press
        gettingPosition = true;
        gettingPositionSnap = snap;
    }

    // Open a dialog to rename this component
    public void Rename()
    {
        string name = component.sectionName.Substring(component.typeDynamic.Length);
        //The component name wont be translated but all name relative keys need to be updated
        rename =  new QuestEditorTextEdit(COMPONENT_NAME, name,s => RenameFinished());
        rename.EditText();
    }

    // Item renamed
    public void RenameFinished()
    {
        // Remove all not allowed characters from name
        string newName = System.Text.RegularExpressions.Regex.Replace(rename.value, "[^A-Za-z0-9_]", "");
        // Must have a name
        if (newName == string.Empty) return;
        // Add type
        string baseName = component.typeDynamic + newName;
        // Find first available unique name
        string name = baseName;
        // If nothing has changed, skip renaming
        if (component.sectionName.Equals(baseName, System.StringComparison.Ordinal)) return;
        Game game = Game.Get();
        int i = 0;
        while (game.CurrentQuest.qd.components.ContainsKey(name))
        {
            name = baseName + i++;
        }

        // Update all references to this component
        foreach (KeyValuePair<string, QuestData.QuestComponent> kv in game.CurrentQuest.qd.components)
        {
            kv.Value.ChangeReference(component.sectionName, name);
        }

        LocalizationRead.dicts["qst"].RenamePrefix(component.sectionName + ".", name + ".");

        // Old Localization Entryes need to be renamed? Maybe not
        // Change all entrys related with old name to key new name
        //LocalizationRead.dicts["qst"].ChangeReference(component.sectionName, name);

        // Remove component by old name
        game.CurrentQuest.qd.components.Remove(component.sectionName);
        game.CurrentQuest.Remove(component.sectionName);
        component.sectionName = name;
        // Add component with new name
        game.CurrentQuest.qd.components.Add(component.sectionName, component);
        game.CurrentQuest.Add(component.sectionName);
        // Reselect with new name
        QuestEditorData.SelectComponent(component.sectionName);
    }

    public void ChangeSource()
    {
        UIWindowSelectionList select = new UIWindowSelectionList(SelectSource, CommonStringKeys.SELECT_FILE);

        select.AddItem("{NEW:File}", true);
        string relativePath = new FileInfo(Path.GetDirectoryName(Game.Get().CurrentQuest.qd.questPath)).FullName;
        foreach(string s in Directory.GetFiles(relativePath, "*.ini", SearchOption.AllDirectories))
        {
            select.AddItem(s.Substring(relativePath.Length + 1));
        }
        select.Draw();
    }

    public void SelectSource(string source)
    {
        if (source.Equals("{NEW:File}"))
        {
            sourceFileText = new QuestEditorTextEdit(CommonStringKeys.FILE, "", s => NewSource());
            sourceFileText.EditText();
        }
        else
        {
            SetSource(source);
        }
    }

    public void NewSource()
    {
        string s = sourceFileText.value;
        if (!s.Substring(s.Length - 4, 4).Equals(".ini"))
        {
            s += ".ini";
        }
        SetSource(s);
    }

    public void SetSource(string source)
    {
        component.source = source;
        Update();
    }

    public void AddAssignOp()
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }

        UIWindowSelectionListTraits select = new UIWindowSelectionListTraits(delegate (string s)
        {
            EditorComponentVarTestsUtil.SelectAddOp(s, component, () => Update(), false); }, CommonStringKeys.SELECT_VAR);
        Dictionary<string, IEnumerable<string>> traits = new Dictionary<string, IEnumerable<string>>();
        traits.Add(CommonStringKeys.TYPE.Translate(), new string[] { "Quest" });
        select.AddItem("{" + CommonStringKeys.NEW.Translate() + "}", "{NEW}", traits, true);

        EditorComponentVarTestsUtil.AddQuestVars(select);

        select.Draw();
    }

    public void SetAssignOpp(VarOperation op)
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }

        UIWindowSelectionList select = new UIWindowSelectionList(delegate (string s) { EditorComponentVarTestsUtil.SelectSetOp(op, s, Update); }, new StringKey("val", "SELECT", CommonStringKeys.OP));

        select.AddItem("=");
        select.AddItem("+");
        select.AddItem("-");
        select.AddItem("*");
        select.AddItem("/");
        select.AddItem("%");

        select.Draw();
    }


    // only tests element are removed by index

    // only operations element are removed by operation
    public void RemoveOp(VarOperation op)
    {
        if (component.operations.Contains(op))
            component.operations.Remove(op);
        Update();
    }


    
    // Helper for selecting custom images
    protected void SetCustomImage(System.Action<string> onSelect)
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }

        UIWindowSelectionListImage select = new UIWindowSelectionListImage(new UnityEngine.Events.UnityAction<string>(onSelect), new StringKey("val", "SELECT", new StringKey("val", "CUSTOM_IMAGE")));
        select.AddItem("{NONE}", "", true);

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



        foreach (ImageData imageData in Game.Get().cd.Values<ImageData>())
        {
            select.AddItem(imageData);
        }
        select.ExcludeExpansions();
        select.Draw();
    }
}