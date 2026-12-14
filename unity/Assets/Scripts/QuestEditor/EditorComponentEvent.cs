using UnityEngine;
using UnityEngine.UIElements;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using Assets.Scripts.Content;
using Assets.Scripts.UI;


public partial class EditorComponentEvent : EditorComponent
{
    private readonly StringKey VAR = new StringKey("val", "VAR");
    private readonly StringKey VAR_NAME = new StringKey("val", "VAR_NAME");
    private readonly StringKey MIN_CAM = new StringKey("val", "MIN_CAM");
    private readonly StringKey MAX_CAM = new StringKey("val", "MAX_CAM");
    private readonly StringKey UNUSED = new StringKey("val", "UNUSED");
    private readonly StringKey HIGHLIGHT = new StringKey("val", "HIGHLIGHT");
    private readonly StringKey CAMERA = new StringKey("val", "CAMERA");
    private readonly StringKey REMOVE_COMPONENTS = new StringKey("val", "REMOVE_COMPONENTS");
    private readonly StringKey ADD_COMPONENTS = new StringKey("val", "ADD_COMPONENTS");
    private readonly StringKey MAX = new StringKey("val", "MAX");
    private readonly StringKey MIN = new StringKey("val", "MIN");
    private readonly StringKey DIALOG = new StringKey("val", "DIALOG");
    private readonly StringKey SELECTION = new StringKey("val", "SELECTION");
    private readonly StringKey AUDIO = new StringKey("val", "AUDIO");
    private readonly StringKey MUSIC = new StringKey("val", "MUSIC");
    private readonly StringKey CONTINUE = new StringKey("val", "CONTINUE");
    private readonly StringKey QUOTA = new StringKey("val", "QUOTA");
    private readonly StringKey BUTTONS = new StringKey("val", "BUTTONS");
    private readonly StringKey BUTTON = new StringKey("val", "BUTTON");

    QuestData.Event eventComponent;

    TextField eventTextField;
    TextField quotaField;
    List<TextField> buttonFields;

    protected override bool UsesToolkitInspector => true;

    public EditorComponentEvent(string nameIn) : base()
    {
        Game game = Game.Get();
        eventComponent = game.CurrentQuest.qd.components[nameIn] as QuestData.Event;
        component = eventComponent;
        name = component.sectionName;
        Update();
    }

    override protected void RefreshReference()
    {
        base.RefreshReference();
        eventComponent = component as QuestData.Event;
    }

    protected override void AddSubComponents(VisualElement parent)
    {
        AddPosition(parent);
        AddSubEventComponents(parent);
        AddEventDialog(parent);
        AddEventTrigger(parent);

        UIThemePalette theme = UITheme.Current;

        AddToolkitLabeledButtonRow(
            parent,
            new StringKey("val", "X_COLON", AUDIO),
            string.IsNullOrEmpty(eventComponent.audio) ? "None (Click to Set)" : eventComponent.audio,
            SetAudio,
            string.IsNullOrEmpty(eventComponent.audio) ? theme.MutedInk : (Color?)null);

        VisualElement musicHdr = AddToolkitRow(parent, 4f);
        AddToolkitRowLabel(musicHdr, new StringKey("val", "X_COLON", MUSIC).Translate());
        AddToolkitButton(musicHdr, CommonStringKeys.PLUS.Translate(), delegate { AddMusic(0); }, width: 32f, textColor: theme.Accent);

        for (int index = 0; index < eventComponent.music.Count; index++)
        {
            int i = index;
            VisualElement r = AddToolkitRow(parent, 4f);
            AddToolkitButton(r, CommonStringKeys.MINUS.Translate(), delegate { RemoveMusic(i); }, isDestructive: true, width: 28f, marginRight: 4f);
            Label mLbl = new Label(eventComponent.music[index]);
            mLbl.style.flexGrow = 1;
            mLbl.style.fontSize = 13;
            mLbl.style.color = theme.PrimaryInk;
            mLbl.style.backgroundColor = theme.Elevated;
            mLbl.style.paddingTop = 4;
            mLbl.style.paddingBottom = 4;
            mLbl.style.paddingLeft = 8;
            mLbl.style.marginRight = 4;
            r.Add(mLbl);
            AddToolkitButton(r, CommonStringKeys.PLUS.Translate(), delegate { AddMusic(i + 1); }, width: 28f, textColor: theme.Accent);
        }

        if (game.gameType is D2EGameType)
        {
            AddHeroSelection(parent);
        }

        VisualElement addHdr = AddToolkitRow(parent, 4f);
        addHdr.style.justifyContent = Justify.SpaceBetween;
        Label addLbl = new Label(ADD_COMPONENTS.Translate());
        addLbl.style.fontSize = 13;
        addLbl.style.color = theme.MutedInk;
        addHdr.Add(addLbl);
        AddToolkitButton(addHdr, "+ Select", delegate { AddVisibility(true); }, width: 92f, textColor: theme.Accent);

        for (int index = 0; index < eventComponent.addComponents.Length; index++)
        {
            int i = index;
            VisualElement r = AddToolkitRow(parent, 4f);
            AddToolkitButton(r, eventComponent.addComponents[index], delegate { AddVisibility(true, i); }, marginRight: 4f);
            if (game.CurrentQuest.qd.components.ContainsKey(eventComponent.addComponents[i]))
            {
                AddToolkitButton(r, "⇨", delegate { QuestEditorData.SelectComponent(eventComponent.addComponents[i]); }, width: 30f, marginRight: 4f, textColor: theme.Accent);
            }
            AddToolkitButton(r, CommonStringKeys.MINUS.Translate(), delegate { RemoveVisibility(i, true); }, isDestructive: true, width: 28f);
        }

        VisualElement remHdr = AddToolkitRow(parent, 4f);
        remHdr.style.justifyContent = Justify.SpaceBetween;
        Label remLbl = new Label(REMOVE_COMPONENTS.Translate());
        remLbl.style.fontSize = 13;
        remLbl.style.color = theme.MutedInk;
        remHdr.Add(remLbl);
        AddToolkitButton(remHdr, "+ Select", delegate { AddVisibility(false); }, width: 92f, textColor: theme.Accent);

        for (int index = 0; index < eventComponent.removeComponents.Length; index++)
        {
            int i = index;
            VisualElement r = AddToolkitRow(parent, 4f);
            AddToolkitButton(r, eventComponent.removeComponents[index], delegate { AddVisibility(false, i); }, marginRight: 4f);
            if (game.CurrentQuest.qd.components.ContainsKey(eventComponent.removeComponents[i]))
            {
                AddToolkitButton(r, "⇨", delegate { QuestEditorData.SelectComponent(eventComponent.removeComponents[i]); }, width: 30f, marginRight: 4f, textColor: Color.cyan);
            }
            AddToolkitButton(r, CommonStringKeys.MINUS.Translate(), delegate { RemoveVisibility(i, false); }, isDestructive: true, width: 28f);
        }

        AddNextEventComponents(parent);
        AddToolkitEventVarConditionComponents(parent);
        AddToolkitEventVarOperationComponents(parent);

        Highlight();
    }

    private static bool snapPlacement = true;

    virtual protected void AddPosition(VisualElement parent)
    {
        UIThemePalette theme = UITheme.Current;
        VisualElement row = AddToolkitRow(parent);
        AddToolkitRowLabel(row, new StringKey("val", "X_COLON", CommonStringKeys.POSITION).Translate(), 86f);
        AddToolkitButton(row, "Set Pos", delegate { GetPosition(snapPlacement); }, marginRight: 4f);
        AddToolkitButton(row, snapPlacement ? "Snap" : "Free", delegate { snapPlacement = !snapPlacement; Update(); }, width: 64f, marginRight: 4f, textColor: theme.Accent);
        AddLocationType(row);
    }

    virtual protected void AddLocationType(VisualElement row)
    {
        string text;
        if (eventComponent.minCam) text = MIN_CAM.Translate();
        else if (eventComponent.maxCam) text = MAX_CAM.Translate();
        else if (!eventComponent.locationSpecified) text = UNUSED.Translate();
        else if (eventComponent.highlight) text = HIGHLIGHT.Translate();
        else text = CAMERA.Translate();
        AddToolkitButton(row, text, PositionTypeCycle, width: 88f);
    }

    virtual protected void AddSubEventComponents(VisualElement parent)
    {
    }

    virtual protected void AddEventDialog(VisualElement parent)
    {
        AddToolkitFieldLabel(parent, new StringKey("val", "X_COLON", DIALOG));
        eventTextField = AddToolkitMultilineField(parent, eventComponent.text.Translate(true), 84, UpdateText);
    }

    virtual protected void AddEventTrigger(VisualElement parent)
    {
        AddToolkitLabeledButtonRow(
            parent,
            new StringKey("val", "X_COLON", CommonStringKeys.TRIGGER),
            string.IsNullOrEmpty(eventComponent.trigger) ? "{NONE}" : eventComponent.trigger,
            SetTrigger);
    }

    virtual protected void AddHeroSelection(VisualElement parent)
    {
        VisualElement row = AddToolkitRow(parent, 4f);
        AddToolkitRowLabel(row, new StringKey("val", "X_COLON", SELECTION).Translate());
        AddToolkitButton(
            row,
            string.IsNullOrEmpty(eventComponent.heroListName) ? "{NONE}" : eventComponent.heroListName,
            SetHighlight,
            marginRight: game.CurrentQuest.qd.components.ContainsKey(eventComponent.heroListName) ? 4f : 0f);
        if (game.CurrentQuest.qd.components.ContainsKey(eventComponent.heroListName))
        {
            AddToolkitButton(row, "⇨", delegate { QuestEditorData.SelectComponent(eventComponent.heroListName); }, width: 30f, textColor: Color.cyan);
        }

        VisualElement mmRow = AddToolkitRow(parent);
        AddToolkitRowLabel(mmRow, new StringKey("val", "X_COLON", MIN).Translate(), 64f);
        AddToolkitButton(mmRow, eventComponent.minHeroes.ToString(), delegate { SetHeroCount(false); }, width: 52f, marginRight: 12f);
        AddToolkitRowLabel(mmRow, new StringKey("val", "X_COLON", MAX).Translate(), 64f);
        AddToolkitButton(mmRow, eventComponent.maxHeroes.ToString(), delegate { SetHeroCount(true); }, width: 52f);
    }

    virtual protected void AddNextEventComponents(VisualElement parent)
    {
        UIThemePalette theme = UITheme.Current;

        VisualElement quotaRow = AddToolkitRow(parent);
        AddToolkitRowLabel(quotaRow, new StringKey("val", "X_COLON", QUOTA).Translate());
        if (eventComponent.quotaVar.Length == 0)
        {
            AddToolkitButton(quotaRow, new StringKey("val", "NUMBER").Translate(), SetQuotaVar, width: 88f, marginRight: 6f);
            quotaField = AddToolkitInlineField(quotaRow, eventComponent.quota.ToString(), SetQuota, marginRight: 0f);
        }
        else
        {
            AddToolkitButton(quotaRow, new StringKey("val", "VAR").Translate(), SetQuotaInt, width: 88f, marginRight: 6f);
            AddToolkitButton(quotaRow, eventComponent.quotaVar, SetQuotaVar);
        }

        string randomButton = eventComponent.randomEvents ? "Random" : "Ordered";
        AddToolkitLabeledButtonRow(
            parent,
            new StringKey("val", "X_COLON", new StringKey("val", "NEXT_EVENTS")),
            new StringKey("val", randomButton).Translate(),
            ToggleRandom);

        VisualElement btnHdr = AddToolkitRow(parent, 4f);
        btnHdr.style.justifyContent = Justify.SpaceBetween;
        Label btnLbl = new Label(new StringKey("val", "X_COLON", BUTTONS).Translate());
        btnLbl.style.fontSize = 13;
        btnLbl.style.color = theme.MutedInk;
        btnHdr.Add(btnLbl);
        AddToolkitButton(btnHdr, CommonStringKeys.PLUS.Translate(), AddButton, width: 28f, textColor: theme.Accent);

        int button = 1;
        buttonFields = new List<TextField>();
        for (int bIdx = 0; bIdx < eventComponent.buttons.Count; bIdx++)
        {
            QuestButtonData nextEvent = eventComponent.buttons[bIdx];
            int buttonTmp = button++;
            bool isLastBtn = (bIdx == eventComponent.buttons.Count - 1);

            StringKey buttonLabel = nextEvent.Label;
            string colorRGB = ColorUtil.FromName(nextEvent.Color);
            Color32 c = Color.white;
            c.r = System.Convert.ToByte(colorRGB.Substring(1, 2), 16);
            c.g = System.Convert.ToByte(colorRGB.Substring(3, 2), 16);
            c.b = System.Convert.ToByte(colorRGB.Substring(5, 2), 16);
            c.a = colorRGB.Length == 9 ? System.Convert.ToByte(colorRGB.Substring(7, 2), 16) : (byte)255;

            VisualElement bRow = AddToolkitRow(parent, 4f);
            AddToolkitButton(bRow, new StringKey("val", "COLOR").Translate(), delegate { SetButtonColor(buttonTmp); }, width: 64f, marginRight: 4f, textColor: c);
            TextField bEdit = AddToolkitInlineField(bRow, buttonLabel.Translate(), delegate { UpdateButtonLabel(buttonTmp); }, marginRight: 4f);
            buttonFields.Add(bEdit);

            Color condColor = Color.white;
            if (nextEvent.HasCondition && nextEvent.ConditionFailedAction == QuestButtonAction.DISABLE) condColor = Color.yellow;
            else if (nextEvent.HasCondition && nextEvent.ConditionFailedAction == QuestButtonAction.HIDE) condColor = new Color(1f, 0.5215686f, 0.01568628f, 1f);
            AddToolkitButton(bRow, CommonStringKeys.CONDITION.Translate(), delegate { EditCondition(nextEvent); }, width: 32f, marginRight: isLastBtn ? 4f : 0f, textColor: condColor);

            if (isLastBtn)
            {
                AddToolkitButton(bRow, CommonStringKeys.MINUS.Translate(), RemoveButton, isDestructive: true, width: 28f);
            }

            int index = 0;
            foreach (string s in nextEvent.EventNames)
            {
                int i = index++;
                string tmpName = s;
                VisualElement evRow = AddToolkitRow(parent, 4f);
                AddToolkitButton(evRow, CommonStringKeys.PLUS.Translate(), delegate { AddEvent(i, buttonTmp); }, width: 26f, marginRight: 4f, textColor: theme.Accent);
                AddToolkitButton(evRow, s, delegate { SetEvent(i, buttonTmp); }, marginRight: 4f);
                if (game.CurrentQuest.qd.components.ContainsKey(tmpName))
                {
                    AddToolkitButton(evRow, "⇨", delegate { QuestEditorData.SelectComponent(tmpName); }, width: 28f, marginRight: 4f, textColor: theme.Accent);
                }
                AddToolkitButton(evRow, CommonStringKeys.MINUS.Translate(), delegate { RemoveEvent(i, buttonTmp); }, isDestructive: true, width: 26f);
            }

            int tmp = index;
            VisualElement addEvRow = AddToolkitRow(parent, 8f);
            AddToolkitButton(addEvRow, "+ Add Next Event", delegate { AddEvent(tmp, buttonTmp); }, textColor: theme.Accent);
        }
    }

    private void EditCondition(QuestButtonData nextEvent)
    {
        var editorWindowVarTestsEdit = new EditorWindowQuestButtonEdit(CommonStringKeys.TRIGGER.Translate() +  " - " + nextEvent.Label.Translate(), nextEvent, 
            button =>
        {
            nextEvent.Condition = button.Condition;
            nextEvent.RawConditionFailedAction = button.RawConditionFailedAction;
            Update();
        });
        editorWindowVarTestsEdit.Draw();
    }


    virtual public void Highlight()
    {
        if (eventComponent.locationSpecified || eventComponent.maxCam || eventComponent.minCam)
        {
            CameraController.SetCamera(eventComponent.location);
            game.tokenBoard.AddHighlight(eventComponent.location, "EventLoc", Game.EDITOR);
        }
    }

    virtual public void PositionTypeCycle()
    {
        if (eventComponent.minCam)
        {
            eventComponent.locationSpecified = false;
            eventComponent.highlight = false;
            eventComponent.maxCam = true;
            eventComponent.minCam = false;
        }
        else if (eventComponent.maxCam)
        {
            eventComponent.locationSpecified = false;
            eventComponent.highlight = false;
            eventComponent.maxCam = false;
            eventComponent.minCam = false;
        }
        else if (eventComponent.highlight)
        {
            eventComponent.locationSpecified = false;
            eventComponent.highlight = false;
            eventComponent.maxCam = false;
            eventComponent.minCam = true;
        }
        else if (eventComponent.locationSpecified)
        {
            eventComponent.locationSpecified = true;
            eventComponent.highlight = true;
            eventComponent.maxCam = false;
            eventComponent.minCam = false;
        }
        else
        {
            eventComponent.locationSpecified = true;
            eventComponent.highlight = false;
            eventComponent.maxCam = false;
            eventComponent.minCam = false;
        }
        Update();
    }

    public void UpdateText()
    {
        string text = eventTextField != null ? eventTextField.value : "";
        if (string.IsNullOrEmpty(text))
        {
            LocalizationRead.dicts["qst"].Remove(eventComponent.text_key);
            eventComponent.display = false;
        }
        else
        {
            LocalizationRead.updateScenarioText(eventComponent.text_key, text);
            if (eventComponent.buttons.Count == 0)
            {
                var buttonLabel = eventComponent.genQuery("button1");
                eventComponent.buttons.Add(new QuestButtonData(buttonLabel));
                LocalizationRead.updateScenarioText(eventComponent.genKey("button1"),
                    CONTINUE.Translate());
                Update();
                return;
            }
            if (!eventComponent.display)
            {
                eventComponent.display = true;
                Update();
            }
        }
    }

    public void SetTrigger()
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }
        Game game = Game.Get();

        UIWindowSelectionListTraits select = new UIWindowSelectionListTraits(SelectEventTrigger, new StringKey("val", "SELECT", CommonStringKeys.TRIGGER));


        Dictionary<string, IEnumerable<string>> traits = new Dictionary<string, IEnumerable<string>>();
        traits.Add(CommonStringKeys.TYPE.Translate(), new string[] { new StringKey("val", "GENERAL").Translate() });
        select.AddItem("{NONE}", "", traits, true);

        bool startPresent = false;
        bool noMorale = false;
        bool eliminated = false;
        foreach (KeyValuePair<string, QuestData.QuestComponent> kv in game.CurrentQuest.qd.components)
        {
            QuestData.Event e = kv.Value as QuestData.Event;
            if (e != null)
            {
                if (e.trigger.Equals("EventStart"))
                {
                    startPresent = true;
                }
                if (e.trigger.Equals("NoMorale"))
                {
                    noMorale = true;
                }
                if (e.trigger.Equals("Eliminated"))
                {
                    eliminated = true;
                }
            }
        }

        if (startPresent)
        {
            select.AddItem("EventStart", traits, Color.gray);
        }
        else
        {
            select.AddItem("EventStart", traits);
        }

        if (noMorale)
        {
            select.AddItem("NoMorale", traits, Color.gray);
        }
        else
        {
           select.AddItem("NoMorale", traits);
        }

        if (eliminated)
        {
            select.AddItem("Eliminated", traits, Color.gray);
        }
        else
        {
           select.AddItem("Eliminated", traits);
        }

        select.AddItem("EndRound", traits);
        select.AddItem("StartRound", traits);
        
        if (game.gameType is MoMGameType)
        {
            select.AddItem("Mythos", traits);
            select.AddItem("EndInvestigatorTurn", traits);
            select.AddItem("BeforeMonsterActivation", traits);
            select.AddItem("StartFinalRound", traits);
        }

        traits = new Dictionary<string, IEnumerable<string>>();
        traits.Add(CommonStringKeys.TYPE.Translate(), new[] { CommonStringKeys.MONSTER.Translate() });

        foreach (string monsterKey in game.cd.Keys<MonsterData>())
        {
            select.AddItem("Defeated" + monsterKey, traits);
            if (game.gameType is D2EGameType)
            {
                select.AddItem("DefeatedUnique" + monsterKey, traits);
            }
        }

        HashSet<string> vars = new HashSet<string>();
        foreach (KeyValuePair<string, QuestData.QuestComponent> kv in game.CurrentQuest.qd.components)
        {
            if (kv.Value is QuestData.Event)
            {
                QuestData.Event e = kv.Value as QuestData.Event;
                foreach (string s in EditorComponentVarTestsUtil.ExtractVarsFromEvent(e))
                {
                    if (s[0] == '@')
                    {
                        vars.Add(s);
                    }
                }
            }
        }

        traits = new Dictionary<string, IEnumerable<string>>();
        traits.Add(CommonStringKeys.TYPE.Translate(), new string[] { CommonStringKeys.CUSTOMMONSTER.Translate() });
        foreach (KeyValuePair<string, QuestData.QuestComponent> kv in game.CurrentQuest.qd.components)
        {
            if (kv.Value is QuestData.CustomMonster)
            {
                select.AddItem("Defeated" + kv.Key, traits);
                if (game.gameType is D2EGameType)
                {
                    select.AddItem("DefeatedUnique" + kv.Key, traits);
                }
            }
        }

        traits = new Dictionary<string, IEnumerable<string>>();
        traits.Add(CommonStringKeys.TYPE.Translate(), new string[] { CommonStringKeys.SPAWN.Translate() });

        foreach (KeyValuePair<string, QuestData.QuestComponent> kv in game.CurrentQuest.qd.components)
        {
            if (kv.Value is QuestData.Spawn)
            {
                select.AddItem("Defeated" + kv.Key, traits);
                if (game.gameType is D2EGameType)
                {
                    select.AddItem("DefeatedUnique" + kv.Key, traits);
                }
                
            }
        }

        traits = new Dictionary<string, IEnumerable<string>>();
        traits.Add(CommonStringKeys.TYPE.Translate(), new string[] { new StringKey("val", "VARS").Translate() });

        foreach (string s in vars)
        {
            select.AddItem("Var" + s.Substring(1), traits);
        }

        select.Draw();
    }

    public void SelectEventTrigger(string trigger)
    {
        eventComponent.trigger = trigger;
        Update();
    }
}
