using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Scripts.Content;
using Assets.Scripts.UI;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

public class EditorWindowQuestButtonEdit
{
    private readonly string title;
    private readonly QuestButtonData newButton;
    private readonly QuestButtonData originalButton;
    private readonly Action<QuestButtonData> okAction;
    private static readonly List<QuestButtonAction> QUEST_BUTTON_ACTIONS = Enum.GetValues(typeof(QuestButtonAction)).Cast<QuestButtonAction>().ToList();

    public EditorWindowQuestButtonEdit(string title, QuestButtonData questButton, Action<QuestButtonData> okAction)
    {
        this.title = title;
        this.originalButton = questButton;
        this.newButton = new QuestButtonData(questButton.Label, questButton.EventNames, new VarTests(questButton.Condition.VarTestsComponents.ToList()), questButton.RawConditionFailedAction);
        this.okAction = okAction;
    }

    public void Draw()
    {
        Update();
    }

    public void Update()
    {
        Destroyer.Dialog();
        VisualElement modalLayer = UIDocumentHost.GetModalLayer();
        if (modalLayer == null) return;

        UIThemePalette theme = UITheme.Current;

        VisualElement overlay = new VisualElement();
        overlay.AddToClassList("valk-modal-backdrop");
        modalLayer.Add(overlay);

        VisualElement panel = new VisualElement();
        panel.AddToClassList("valk-panel");
        panel.style.width = 680;
        panel.style.maxHeight = new Length(86, LengthUnit.Percent);
        UIDocumentHost.ApplyThemeClasses(panel);
        overlay.Add(panel);

        Label titleLbl = new Label(title ?? "");
        titleLbl.AddToClassList("valk-panel-title");
        titleLbl.style.fontSize = 22;
        titleLbl.style.marginBottom = 14;
        panel.Add(titleLbl);

        ScrollView scroll = new ScrollView(ScrollViewMode.Vertical);
        scroll.AddToClassList("valk-scroll-view");
        scroll.style.height = 380;
        scroll.style.marginBottom = 14;
        scroll.style.paddingLeft = 8;
        scroll.style.paddingRight = 8;
        panel.Add(scroll);

        EditorComponentVarTestsUtil.AddEventVarConditionComponents(scroll.contentContainer, newButton, Update);

        VisualElement actionsRow = new VisualElement();
        actionsRow.style.flexDirection = FlexDirection.Row;
        actionsRow.style.justifyContent = Justify.Center;
        actionsRow.style.marginBottom = 16;
        panel.Add(actionsRow);

        for (int i = 0; i < QUEST_BUTTON_ACTIONS.Count; i++)
        {
            var action = QUEST_BUTTON_ACTIONS[i];
            bool selected = newButton.ConditionFailedAction == action;
            Button actBtn = new Button(delegate
            {
                this.newButton.RawConditionFailedAction = action;
                Update();
            });
            actBtn.text = new StringKey("val", action.ToString()).Translate();
            actBtn.AddToClassList("valk-btn");
            actBtn.AddToClassList("valk-btn-secondary");
            actBtn.style.flexGrow = 1;
            actBtn.style.height = 34;
            actBtn.style.fontSize = 13;
            actBtn.style.color = selected ? theme.Accent : theme.MutedInk;
            actBtn.style.marginRight = (i < QUEST_BUTTON_ACTIONS.Count - 1) ? 6 : 0;
            if (selected)
            {
                actBtn.style.borderTopColor = theme.Accent;
                actBtn.style.borderBottomColor = theme.Accent;
                actBtn.style.borderLeftColor = theme.Accent;
                actBtn.style.borderRightColor = theme.Accent;
            }
            actionsRow.Add(actBtn);
        }

        VisualElement footer = new VisualElement();
        footer.AddToClassList("valk-footer");
        panel.Add(footer);

        Button cancelBtn = new Button(delegate
        {
            Destroyer.Dialog();
            okAction.Invoke(originalButton);
        });
        cancelBtn.text = CommonStringKeys.CANCEL.Translate();
        cancelBtn.AddToClassList("valk-btn");
        cancelBtn.AddToClassList("valk-btn-destructive");
        cancelBtn.style.marginRight = 16;
        footer.Add(cancelBtn);

        Button okBtn = new Button(delegate
        {
            if (!newButton.HasCondition)
            {
                this.newButton.RawConditionFailedAction = null;
            }
            Destroyer.Dialog();
            okAction.Invoke(newButton);
        });
        okBtn.text = CommonStringKeys.OK.Translate();
        okBtn.AddToClassList("valk-btn");
        okBtn.AddToClassList("valk-btn-start");
        footer.Add(okBtn);
    }
}
