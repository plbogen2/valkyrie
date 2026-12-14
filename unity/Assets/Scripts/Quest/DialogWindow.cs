using System.Collections.Generic;
using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;
using ValkyrieTools;

// Class for creation of a dialog window with buttons and handling button press
// This is used for display of event information
public class DialogWindow
{
    public EventManager.Event eventData;
    public List<Quest.Hero> heroList;
    public int quota = 0;
    public string text = "";

    private VisualElement panel;

    public DialogWindow(EventManager.Event e)
    {
        eventData = e;
        heroList = new List<Quest.Hero>();
        Game game = Game.Get();
        text = eventData.GetText();

        if (!eventData.qEvent.heroListName.Equals(""))
        {
            if (!game.CurrentQuest.heroSelection.ContainsKey(eventData.qEvent.heroListName))
            {
                ValkyrieDebug.Log("Warning: Hero selection in event: " + eventData.qEvent.sectionName + " from event " + eventData.qEvent.heroListName + " with no data.");
                game.CurrentQuest.log.Add(new Quest.LogEntry("Warning: Hero selection in event: " + eventData.qEvent.sectionName + " from event " + eventData.qEvent.heroListName + " with no data.", true));
            }
            else
            {
                foreach (Quest.Hero h in game.CurrentQuest.heroSelection[eventData.qEvent.heroListName])
                {
                    h.selected = true;
                }
            }
        }
        game.heroCanvas.UpdateStatus();

        if (eventData.qEvent.quota > 0 || eventData.qEvent.quotaVar.Length > 0)
        {
            if (eventData.qEvent.quotaVar.Length > 0)
            {
                quota = Mathf.RoundToInt(game.CurrentQuest.vars.GetValue(eventData.qEvent.quotaVar));
            }
            CreateQuotaWindow();
        }
        else
        {
            CreateWindow();
        }

        if (eventData.qEvent.duration > 0f)
        {
            GameObject timerObj = new GameObject("CutsceneTimer");
            timerObj.tag = Game.DIALOG;
            CutsceneAutoAdvance timer = timerObj.AddComponent<CutsceneAutoAdvance>();
            timer.Begin(eventData.qEvent.duration, delegate { onButton(1); });
        }
    }

    private class CutsceneAutoAdvance : MonoBehaviour
    {
        public void Begin(float seconds, System.Action onElapsed)
        {
            StartCoroutine(Run(seconds, onElapsed));
        }

        private System.Collections.IEnumerator Run(float seconds, System.Action onElapsed)
        {
            yield return new WaitForSeconds(seconds);
            onElapsed?.Invoke();
        }
    }

    private VisualElement MountEventPanel()
    {
        UIDocumentHost.ClearModals();
        VisualElement modalLayer = UIDocumentHost.GetModalLayer();
        if (modalLayer == null) return null;

        VisualElement anchor = new VisualElement();
        anchor.pickingMode = PickingMode.Ignore;
        anchor.AddToClassList("valk-dialog-top-anchor");
        modalLayer.Add(anchor);

        panel = new VisualElement();
        panel.AddToClassList("valk-panel");
        panel.AddToClassList("valk-event-dialog");
        UIDocumentHost.ApplyThemeClasses(panel);
        anchor.Add(panel);

        VisualElement headerRow = new VisualElement();
        headerRow.AddToClassList("valk-event-header-row");
        panel.Add(headerRow);

        TryAddItemBox(headerRow);

        ScrollView textScroll = new ScrollView();
        textScroll.AddToClassList("valk-scroll-view");
        textScroll.AddToClassList("valk-event-text-scroll");
        headerRow.Add(textScroll);

        Label textLbl = new Label(text);
        textLbl.AddToClassList("valk-event-text");
        Font font = Game.Get().gameType.GetFont();
        if (font != null) textLbl.style.unityFontDefinition = FontDefinition.FromFont(font);
        textScroll.Add(textLbl);

        if (!string.IsNullOrEmpty(eventData.qEvent.audio))
        {
            Button replayBtn = new Button(ReplayAudio);
            replayBtn.text = "↻";
            replayBtn.AddToClassList("valk-btn");
            replayBtn.AddToClassList("valk-event-audio-btn");
            headerRow.Add(replayBtn);
        }

        return panel;
    }

    private void TryAddItemBox(VisualElement headerRow)
    {
        if (eventData.qEvent.highlight) return;

        string item = "";
        int items = 0;
        foreach (string s in eventData.qEvent.addComponents)
        {
            if (s.IndexOf("QItem") == 0)
            {
                item = s;
                items++;
            }
        }
        if (items != 1) return;

        Game game = Game.Get();
        if (!game.CurrentQuest.itemSelect.ContainsKey(item)) return;

        var selectedItemData = game.cd.Get<ItemData>(game.CurrentQuest.itemSelect[item]);
        Texture2D tex = ContentData.FileToTexture(selectedItemData.image);

        VisualElement itemBox = new VisualElement();
        itemBox.AddToClassList("valk-event-item-box");

        if (tex != null)
        {
            Image img = new Image();
            img.image = tex;
            img.scaleMode = ScaleMode.ScaleToFit;
            img.AddToClassList("valk-event-item-img");
            itemBox.Add(img);
        }

        Label itemName = new Label(selectedItemData.name.Translate());
        itemName.AddToClassList("valk-event-item-name");
        itemBox.Add(itemName);

        headerRow.Add(itemBox);
    }

    public void CreateWindow()
    {
        VisualElement root = MountEventPanel();
        if (root == null) return;

        VisualElement btnRow = new VisualElement();
        btnRow.AddToClassList("valk-event-buttons");
        root.Add(btnRow);

        var varManager = Game.Get().CurrentQuest.vars;
        List<EventButton> buttons = eventData.GetButtons();

        int num = 0;
        foreach (EventButton eb in buttons)
        {
            int numTmp = num++;
            bool buttonConditionFailed = eb.condition != null && !varManager.Test(eb.condition);
            if (buttonConditionFailed && eb.action == QuestButtonAction.HIDE)
            {
                continue;
            }

            Button btn = new Button();
            btn.text = eb.GetLabel().Translate();
            btn.AddToClassList("valk-btn");
            btn.AddToClassList("valk-event-btn");

            if (buttonConditionFailed && eb.action == QuestButtonAction.DISABLE)
            {
                btn.SetEnabled(false);
            }
            else
            {
                Color c = eb.colour;
                btn.style.color = c;
                btn.style.borderTopColor = c;
                btn.style.borderBottomColor = c;
                btn.style.borderLeftColor = c;
                btn.style.borderRightColor = c;
                btn.clicked += () => onButton(numTmp);
            }
            btnRow.Add(btn);
        }

        if (eventData.qEvent.cancelable)
        {
            Button cancelBtn = new Button(onCancel);
            cancelBtn.text = CommonStringKeys.CANCEL.Translate();
            cancelBtn.AddToClassList("valk-btn");
            cancelBtn.AddToClassList("valk-btn-danger");
            cancelBtn.AddToClassList("valk-event-btn");
            btnRow.Add(cancelBtn);
        }
    }

    public void CreateQuotaWindow()
    {
        VisualElement root = MountEventPanel();
        if (root == null) return;

        VisualElement quotaRow = new VisualElement();
        quotaRow.AddToClassList("valk-event-quota-row");
        root.Add(quotaRow);

        Button decBtn = new Button(quotaDec);
        decBtn.text = CommonStringKeys.MINUS.Translate();
        decBtn.AddToClassList("valk-btn");
        decBtn.AddToClassList("valk-stepper-btn");
        decBtn.SetEnabled(quota > 0);
        quotaRow.Add(decBtn);

        Label quotaLbl = new Label(quota.ToString());
        quotaLbl.AddToClassList("valk-event-quota-val");
        quotaRow.Add(quotaLbl);

        Button incBtn = new Button(quotaInc);
        incBtn.text = CommonStringKeys.PLUS.Translate();
        incBtn.AddToClassList("valk-btn");
        incBtn.AddToClassList("valk-stepper-btn");
        incBtn.SetEnabled(quota < 10);
        quotaRow.Add(incBtn);

        VisualElement btnRow = new VisualElement();
        btnRow.AddToClassList("valk-event-buttons");
        root.Add(btnRow);

        Button confirmBtn = new Button(onQuota);
        confirmBtn.text = eventData.GetButtons()[0].GetLabel().Translate();
        confirmBtn.AddToClassList("valk-btn");
        confirmBtn.AddToClassList("valk-btn-primary");
        confirmBtn.AddToClassList("valk-event-btn");
        btnRow.Add(confirmBtn);

        if (eventData.qEvent.cancelable)
        {
            Button cancelBtn = new Button(onCancel);
            cancelBtn.text = CommonStringKeys.CANCEL.Translate();
            cancelBtn.AddToClassList("valk-btn");
            cancelBtn.AddToClassList("valk-btn-danger");
            cancelBtn.AddToClassList("valk-event-btn");
            btnRow.Add(cancelBtn);
        }
    }

    private void ReplayAudio()
    {
        Game game = Game.Get();
        game.audioControl.StopAudioEffect();
        if (game.cd.TryGet(eventData.qEvent.audio, out AudioData audioData))
        {
            game.audioControl.Play(audioData.file, true);
        }
        else if (!string.IsNullOrEmpty(eventData.qEvent.audio))
        {
            string path = Quest.FindLocalisedMultimediaFile(eventData.qEvent.audio, System.IO.Path.GetDirectoryName(game.CurrentQuest.qd.questPath));
            game.audioControl.Play(path, true);
        }
    }

    public void quotaDec()
    {
        quota--;
        Destroyer.Dialog();
        CreateQuotaWindow();
    }

    public void quotaInc()
    {
        quota++;
        Destroyer.Dialog();
        CreateQuotaWindow();
    }

    public void onQuota()
    {
        Game game = Game.Get();
        if (eventData.qEvent.quotaVar.Length > 0)
        {
            game.CurrentQuest.vars.SetValue(eventData.qEvent.quotaVar, quota);
            onButton(0);
            return;
        }

        if (game.CurrentQuest.eventQuota.ContainsKey(eventData.qEvent.sectionName))
        {
            game.CurrentQuest.eventQuota[eventData.qEvent.sectionName] += quota;
        }
        else
        {
            game.CurrentQuest.eventQuota.Add(eventData.qEvent.sectionName, quota);
        }
        if (game.CurrentQuest.eventQuota[eventData.qEvent.sectionName] >= eventData.qEvent.quota)
        {
            game.CurrentQuest.eventQuota.Remove(eventData.qEvent.sectionName);
            onButton(0);
        }
        else
        {
            onButton(1);
        }
    }

    public void onCancel()
    {
        Destroyer.Dialog();
        Game.Get().CurrentQuest.eManager.currentEvent = null;
        Game.Get().CurrentQuest.eManager.TriggerEvent();
    }

    public void onButton(int num)
    {
        if (!checkHeroes()) return;

        Game game = Game.Get();
        Destroyer.Dialog();

        if (eventData.qEvent.cancelable)
        {
            game.CurrentQuest.Save();
        }

        game.CurrentQuest.log.Add(new Quest.LogEntry(text.Replace("\n", "\\n")));
        game.CurrentQuest.eventList.Add(eventData.qEvent.sectionName);
        game.CurrentQuest.eManager.EndEvent(num);
    }

    public bool checkHeroes()
    {
        Game game = Game.Get();

        heroList = new List<Quest.Hero>();

        foreach (Quest.Hero h in game.CurrentQuest.heroes)
        {
            if (h.selected)
            {
                heroList.Add(h);
            }
        }

        if (eventData.qEvent.maxHeroes < heroList.Count && eventData.qEvent.maxHeroes != 0) return false;
        if (eventData.qEvent.minHeroes > heroList.Count) return false;

        foreach (Quest.Hero h in game.CurrentQuest.heroes)
        {
            h.selected = false;
        }

        if (game.CurrentQuest.heroSelection.ContainsKey(eventData.qEvent.sectionName))
        {
            game.CurrentQuest.heroSelection.Remove(eventData.qEvent.sectionName);
        }
        game.CurrentQuest.heroSelection.Add(eventData.qEvent.sectionName, heroList);

        game.heroCanvas.UpdateStatus();

        return true;
    }

    public class EventButton
    {
        StringKey label = StringKey.NULL;
        public Color32 colour = Color.white;
        public VarTests condition = null;
        public QuestButtonAction action = QuestButtonAction.NONE;

        public EventButton(QuestButtonData buttonData)
        {
            label = buttonData.Label;
            string colorRGB = ColorUtil.FromName(buttonData.Color);

            if ((colorRGB.Length != 7 && colorRGB.Length != 9) || (colorRGB[0] != '#'))
            {
                Game.Get().CurrentQuest.log.Add(new Quest.LogEntry("Warning: Button color must be in #RRGGBB format or a known name", true));
            }

            colour.r = System.Convert.ToByte(colorRGB.Substring(1, 2), 16);
            colour.g = System.Convert.ToByte(colorRGB.Substring(3, 2), 16);
            colour.b = System.Convert.ToByte(colorRGB.Substring(5, 2), 16);

            if (colorRGB.Length == 9)
                colour.a = System.Convert.ToByte(colorRGB.Substring(7, 2), 16);
            else
                colour.a = 255;

            this.condition = buttonData.Condition;
            this.action = buttonData.ConditionFailedAction;
        }

        public StringKey GetLabel()
        {
            return new StringKey(null, EventManager.OutputSymbolReplace(EventManager.Event.ReplaceComponentText(label.Translate())), false);
        }
    }
}
