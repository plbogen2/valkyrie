using System;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>Shared UI Toolkit modal shell for all 7 Valkyrie puzzle windows.</summary>
public static class PuzzleWindowShell
{
    public static VisualElement Mount(string titleText, out VisualElement body, out VisualElement footer)
    {
        UIDocumentHost.ClearModals();
        VisualElement modalLayer = UIDocumentHost.GetModalLayer();
        body = null;
        footer = null;
        if (modalLayer == null) return null;

        VisualElement overlay = new VisualElement();
        overlay.AddToClassList("valk-modal-backdrop");
        modalLayer.Add(overlay);

        VisualElement panel = new VisualElement();
        panel.AddToClassList("valk-panel");
        panel.AddToClassList("valk-puzzle-panel");
        UIDocumentHost.ApplyThemeClasses(panel);
        overlay.Add(panel);

        Label title = new Label(titleText);
        title.AddToClassList("valk-title");
        panel.Add(title);

        body = new VisualElement();
        body.style.flexDirection = FlexDirection.Column;
        panel.Add(body);

        footer = new VisualElement();
        footer.AddToClassList("valk-footer");
        panel.Add(footer);

        return panel;
    }

    public static VisualElement BuildStatBadge(string labelText, string valueText, Font valueFont = null)
    {
        VisualElement wrap = new VisualElement();
        wrap.AddToClassList("valk-puzzle-stat");

        Label lbl = new Label(labelText);
        lbl.AddToClassList("valk-puzzle-stat-lbl");
        wrap.Add(lbl);

        Label val = new Label(valueText);
        val.AddToClassList("valk-puzzle-stat-val");
        if (valueFont != null)
        {
            val.style.unityFontDefinition = FontDefinition.FromFont(valueFont);
        }
        wrap.Add(val);

        return wrap;
    }

    public static Button BuildFooterButton(string text, bool enabled, bool primary, bool danger, Action onClick)
    {
        Button btn = new Button(onClick);
        btn.text = text;
        btn.AddToClassList("valk-btn");
        if (primary) btn.AddToClassList("valk-btn-primary");
        if (danger) btn.AddToClassList("valk-btn-danger");
        btn.SetEnabled(enabled);
        return btn;
    }
}
