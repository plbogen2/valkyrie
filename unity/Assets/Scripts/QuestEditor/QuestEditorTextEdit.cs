using UnityEngine;
using UnityEngine.UIElements;
using Assets.Scripts.Content;
using Assets.Scripts.UI;
using Assets.Scripts.UI.Toolkit;
using UnityEngine.Events;

// Editable text box for use in quest editor
public class QuestEditorTextEdit
{
    public string value = "";
    public StringKey title;
    public UnityAction<string> returnCall;
    public UnityAction cancelCall;

    private TextField textField;
    private bool decimalOnly = false;

    // Create a new text box with title, initial value and call back
    public QuestEditorTextEdit(StringKey t, string initial, UnityAction<string> call)
    {
        value = initial ?? "";
        title = t;
        returnCall = call;
    }

    public void SetDecimalOnly(bool enabled)
    {
        decimalOnly = enabled;
    }

    // Create window, remove if cancelled
    public void EditText()
    {
        EditText(delegate { Destroyer.Dialog(); });
    }

    // Create window, call event on cancel
    public void EditText(UnityAction call)
    {
        Destroyer.Dialog();
        cancelCall = call;

        VisualElement modalLayer = UIDocumentHost.GetModalLayer();
        if (modalLayer == null) return;

        VisualElement overlay = new VisualElement();
        overlay.AddToClassList("valk-modal-backdrop");
        modalLayer.Add(overlay);

        VisualElement panel = new VisualElement();
        panel.AddToClassList("valk-panel");
        panel.style.width = 620;
        UIDocumentHost.ApplyThemeClasses(panel);
        overlay.Add(panel);

        Label titleLabel = new Label(title != null ? title.Translate() : "");
        titleLabel.AddToClassList("valk-panel-title");
        titleLabel.style.fontSize = 24;
        titleLabel.style.marginBottom = 16;
        panel.Add(titleLabel);

        textField = new TextField();
        textField.value = value ?? "";
        textField.AddToClassList("valk-search-field");
        textField.style.width = new Length(100, LengthUnit.Percent);
        textField.style.height = 42;
        textField.style.marginBottom = 20;
        if (decimalOnly)
        {
            textField.RegisterValueChangedCallback(evt =>
            {
                string filtered = FilterDecimal(evt.newValue);
                if (filtered != evt.newValue)
                {
                    textField.SetValueWithoutNotify(filtered);
                }
            });
        }
        panel.Add(textField);

        VisualElement footer = new VisualElement();
        footer.AddToClassList("valk-footer");
        panel.Add(footer);

        Button okBtn = new Button(OKButton);
        okBtn.text = CommonStringKeys.OK.Translate();
        okBtn.AddToClassList("valk-btn");
        okBtn.AddToClassList("valk-btn-start");
        okBtn.style.marginRight = 16;
        footer.Add(okBtn);

        Button cancelBtn = new Button(() => cancelCall?.Invoke());
        cancelBtn.text = CommonStringKeys.CANCEL.Translate();
        cancelBtn.AddToClassList("valk-btn");
        cancelBtn.AddToClassList("valk-btn-destructive");
        footer.Add(cancelBtn);

        textField.schedule.Execute(() => textField.Focus());
    }

    public void OKButton()
    {
        value = textField != null ? textField.value : value;
        Destroyer.Dialog();
        returnCall?.Invoke(value);
    }

    private static string FilterDecimal(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return "";
        System.Text.StringBuilder sb = new System.Text.StringBuilder(raw.Length);
        bool seenDot = false;
        for (int i = 0; i < raw.Length; i++)
        {
            char c = raw[i];
            if (char.IsDigit(c))
            {
                sb.Append(c);
            }
            else if (c == '-' && sb.Length == 0)
            {
                sb.Append(c);
            }
            else if ((c == '.' || c == ',') && !seenDot)
            {
                sb.Append('.');
                seenDot = true;
            }
        }
        return sb.ToString();
    }
}
