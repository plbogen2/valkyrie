using System.Collections.Generic;
using System.Globalization;
using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

public class LogWindow
{
    public Dictionary<string, TextField> valueFields;
    public bool developerToggle = false;

    public LogWindow()
    {
        developerToggle = Game.Get().testMode;
        Update();
    }

    public void Update(bool toggle = false)
    {
        developerToggle ^= toggle;

        Game game = Game.Get();
        game.logWindow = this;

        UIDocumentHost.ClearLogs();
        VisualElement logsLayer = UIDocumentHost.GetLogsLayer();
        if (logsLayer == null) return;

        VisualElement overlay = new VisualElement();
        overlay.AddToClassList("valk-modal-backdrop");
        logsLayer.Add(overlay);

        VisualElement panel = new VisualElement();
        panel.AddToClassList("valk-panel");
        panel.AddToClassList("valk-log-panel");
        UIDocumentHost.ApplyThemeClasses(panel);
        overlay.Add(panel);

        VisualElement columns = new VisualElement();
        columns.AddToClassList("valk-log-columns");
        panel.Add(columns);

        ScrollView logScroll = new ScrollView();
        logScroll.AddToClassList("valk-log-scroll");
        columns.Add(logScroll);

        foreach (Quest.LogEntry e in game.CurrentQuest.log)
        {
            string entry = e.GetEntry(developerToggle).Trim('\n');
            if (entry.Length == 0) continue;
            Label lbl = new Label(entry);
            lbl.AddToClassList("valk-log-entry");
            logScroll.Add(lbl);
        }

        if (developerToggle)
        {
            DrawVarList(columns);
        }

        VisualElement footer = new VisualElement();
        footer.AddToClassList("valk-footer");
        panel.Add(footer);

        Button closeBtn = new Button(Destroyer.Logs);
        closeBtn.text = CommonStringKeys.CLOSE.Translate();
        closeBtn.AddToClassList("valk-btn");
        closeBtn.AddToClassList("valk-btn-danger");
        footer.Add(closeBtn);
    }

    public void DrawVarList(VisualElement columns)
    {
        ScrollView varScroll = new ScrollView();
        varScroll.AddToClassList("valk-log-vars-scroll");
        columns.Add(varScroll);

        valueFields = new Dictionary<string, TextField>();
        foreach (KeyValuePair<string, float> kv in Game.Get().CurrentQuest.vars.vars)
        {
            string key = kv.Key;

            VisualElement row = new VisualElement();
            row.AddToClassList("valk-log-var-row");

            Button keyBtn = new Button(() => UpdateValue(key));
            keyBtn.text = key;
            keyBtn.AddToClassList("valk-btn");
            keyBtn.AddToClassList("valk-log-var-btn");
            row.Add(keyBtn);

            TextField field = new TextField();
            field.SetValueWithoutNotify(kv.Value.ToString(CultureInfo.InvariantCulture));
            field.AddToClassList("valk-log-var-input");
            field.RegisterCallback<FocusOutEvent>(_ => UpdateValue(key));
            row.Add(field);

            valueFields.Add(key, field);
            varScroll.Add(row);
        }
    }

    public void UpdateValue(string key)
    {
        if (valueFields == null || !valueFields.TryGetValue(key, out TextField field)) return;
        float.TryParse(field.value, NumberStyles.Float, CultureInfo.InvariantCulture, out float value);
        Game.Get().CurrentQuest.vars.SetValue(key, value);
        Destroyer.Dialog();
        Update();
    }
}
