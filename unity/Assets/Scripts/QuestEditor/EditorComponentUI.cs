using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;
using System.IO;
using System.Collections.Generic;
using Assets.Scripts.Content;
using Assets.Scripts.UI;
using TextAlignment = Assets.Scripts.Content.TextAlignment;

public class EditorComponentUI : EditorComponentEvent
{
    QuestData.UI uiComponent;

    TextField locXField;
    TextField locYField;
    TextField sizeField;
    TextField aspectField;
    TextField textSizeField;
    TextField textField;

    private readonly StringKey SELECT_IMAGE = new StringKey("val", "SELECT_IMAGE");

    public EditorComponentUI(string nameIn) : base(nameIn)
    {
    }

    override protected void AddPosition(VisualElement parent)
    {
    }

    override public void Highlight()
    {
    }

    override protected void AddSubEventComponents(VisualElement parent)
    {
        uiComponent = component as QuestData.UI;

        AddToolkitLabeledButtonRow(
            parent,
            new StringKey("val", "X_COLON", new StringKey("val", "IMAGE")),
            string.IsNullOrEmpty(uiComponent.imageName) ? "{NONE}" : Path.GetFileName(uiComponent.imageName),
            SetImage);

        AddToolkitLabeledButtonRow(
            parent,
            new StringKey("val", "X_COLON", new StringKey("val", "FADE")),
            new StringKey("val", "FADE_" + uiComponent.fadeSpeed.ToUpper()).Translate(),
            SetFadeSpeed);

        AddToolkitLabeledButtonRow(
            parent,
            new StringKey("val", "X_COLON", new StringKey("val", "CLICK_BEHAVIOR")),
            new StringKey("val", uiComponent.enableClick ? "CLICK_BLINK" : "CLICK_STATIC").Translate(),
            ToggleClickEffect);

        AddToolkitLabeledButtonRow(
            parent,
            new StringKey("val", "X_COLON", new StringKey("val", "UNITS")),
            new StringKey("val", uiComponent.verticalUnits ? "VERTICAL" : "HORIZONTAL").Translate(),
            ChangeUnits);

        VisualElement alignRow = AddToolkitRow(parent);
        alignRow.style.alignItems = Align.FlexStart;
        AddToolkitRowLabel(alignRow, new StringKey("val", "X_COLON", new StringKey("val", "ALIGN")).Translate());
        VisualElement alignGrid = new VisualElement();
        alignGrid.style.flexDirection = FlexDirection.Column;
        alignRow.Add(alignGrid);

        DrawAlignRow(alignGrid, -1, new[] { "┏", "━", "┓" });
        DrawAlignRow(alignGrid, 0, new[] { "┃", "╋", "┃" });
        DrawAlignRow(alignGrid, 1, new[] { "┗", "━", "┛" });

        VisualElement posRow = AddToolkitRow(parent);
        AddToolkitRowLabel(posRow, "X:", 36f);
        locXField = AddToolkitInlineField(posRow, uiComponent.location.x.ToString(CultureInfo.InvariantCulture), UpdateNumbers, width: 72f);
        AddToolkitRowLabel(posRow, "Y:", 36f);
        locYField = AddToolkitInlineField(posRow, uiComponent.location.y.ToString(CultureInfo.InvariantCulture), UpdateNumbers, width: 72f);

        VisualElement sizeRow = AddToolkitRow(parent);
        AddToolkitRowLabel(sizeRow, new StringKey("val", "X_COLON", new StringKey("val", "SIZE")).Translate(), 72f);
        sizeField = AddToolkitInlineField(sizeRow, uiComponent.size.ToString(CultureInfo.InvariantCulture), UpdateNumbers, width: 72f);
        if (uiComponent.imageName.Length == 0)
        {
            AddToolkitRowLabel(sizeRow, new StringKey("val", "X_COLON", new StringKey("val", "ASPECT")).Translate(), 72f);
            aspectField = AddToolkitInlineField(sizeRow, uiComponent.aspect.ToString(CultureInfo.InvariantCulture), UpdateNumbers, width: 72f, marginRight: 0f);
        }
        else
        {
            aspectField = null;
        }

        if (uiComponent.imageName.Length == 0)
        {
            textField = AddToolkitMultilineField(parent, uiComponent.uiText.Translate(true), 84, UpdateUIText);

            AddToolkitLabeledButtonRow(
                parent,
                new StringKey("val", "X_COLON", new StringKey("val", "RICH_TEXT")),
                new StringKey("val", uiComponent.richText ? "TRUE" : "FALSE").Translate(),
                SetRichText);

            AddToolkitLabeledButtonRow(
                parent,
                new StringKey("val", "X_COLON", new StringKey("val", "TEXT_ALIGNMENT")),
                new StringKey("val", uiComponent.textAlignment.ToString()).Translate(),
                SetTextAlignment);

            VisualElement tsRow = AddToolkitRow(parent);
            AddToolkitRowLabel(tsRow, new StringKey("val", "X_COLON", new StringKey("val", "TEXT_SIZE")).Translate());
            textSizeField = AddToolkitInlineField(tsRow, uiComponent.textSize.ToString(CultureInfo.InvariantCulture), UpdateTextSize, width: 72f);

            AddToolkitLabeledButtonRow(
                parent,
                new StringKey("val", "X_COLON", new StringKey("val", "COLOR")),
                new StringKey("val", uiComponent.textColor).Translate(),
                SetColour);

            AddToolkitLabeledButtonRow(
                parent,
                new StringKey("val", "X_COLON", new StringKey("val", "BACKGROUND_COLOUR")),
                new StringKey("val", uiComponent.textBackgroundColor).Translate(),
                SetBackgroundColour);

            VisualElement bRow = AddToolkitRow(parent);
            AddToolkitButton(bRow, new StringKey("val", uiComponent.border ? "BORDER" : "NO_BORDER").Translate(), ToggleBorder);
        }

        DrawUIComponent();
    }

    private void DrawAlignRow(VisualElement grid, int y, string[] glyphs)
    {
        VisualElement row = new VisualElement();
        row.style.flexDirection = FlexDirection.Row;
        row.style.marginBottom = 2;
        grid.Add(row);

        for (int i = 0; i < 3; i++)
        {
            int x = i - 1;
            bool selected = uiComponent.hAlign == x && uiComponent.vAlign == y;
            AddToolkitButton(
                row,
                glyphs[i],
                delegate { SetAlign(x, y); },
                width: 28f,
                height: 26f,
                marginRight: i < 2 ? 2f : 0f,
                textColor: selected ? Color.white : new Color(0.45f, 0.45f, 0.45f));
        }
    }

    public void DrawUIComponent()
    {
        game.CurrentQuest.ChangeAlpha(uiComponent.sectionName, 1f);

        // Create a grey zone outside of the 16x9 boundary
        // Find quest UI panel
        GameObject panel = GameObject.Find("QuestUICanvas");
        if (panel == null)
        {
            // Create UI Panel
            panel = new GameObject("QuestUICanvas");
            panel.tag = Game.BOARD;
            panel.transform.SetParent(game.uICanvas.transform);
            panel.transform.SetAsFirstSibling();
            panel.AddComponent<RectTransform>();
            panel.GetComponent<RectTransform>().SetInsetAndSizeFromParentEdge(RectTransform.Edge.Top, 0, Screen.height);
            panel.GetComponent<RectTransform>().SetInsetAndSizeFromParentEdge(RectTransform.Edge.Right, 0, Screen.width);
        }

        // Create objects
        GameObject unityObject = new GameObject("greyzonea");
        unityObject.tag = Game.EDITOR;
        unityObject.transform.SetParent(panel.transform);
        UnityEngine.UI.Image panela = unityObject.AddComponent<UnityEngine.UI.Image>();
        panela.color = new Color(1f, 1f, 1f, 0.3f);
        unityObject = new GameObject("greyzoneb");
        unityObject.tag = Game.EDITOR;
        unityObject.transform.SetParent(panel.transform);
        UnityEngine.UI.Image panelb = unityObject.AddComponent<UnityEngine.UI.Image>();
        panelb.color = new Color(1f, 1f, 1f, 0.3f);
        panelb.rectTransform.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Top, 0, 0);
        panelb.rectTransform.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, 0, 0);

        if (uiComponent.verticalUnits)
        {
            // Size bars for wider screens
            // Position and Scale assume a 16x9 aspect
            float templateWidth = (float)Screen.height * 16f / 10f;
            float hOffset = (float)Screen.width - templateWidth;
            panela.rectTransform.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Top, 0, Screen.height);

            if (uiComponent.hAlign < 0)
            {
                panela.rectTransform.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Right, 0, hOffset);
            }
            else if (uiComponent.hAlign > 0)
            {
                panela.rectTransform.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, 0, hOffset);
            }
            else
            {
                panela.rectTransform.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, 0, hOffset / 2);
                panelb.rectTransform.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Right, 0, hOffset / 2);
                panelb.rectTransform.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Top, 0, Screen.height);
            }
        }
        else
        {
            // letterboxing for taller screens
            // Position and Scale assume a 16x9 aspect
            float templateHeight = (float)Screen.width * 9f / 16f;
            float vOffset = (float)Screen.height - templateHeight;
            panela.rectTransform.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, 0, Screen.width);

            if (uiComponent.vAlign < 0)
            {
                panela.rectTransform.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Bottom, 0, vOffset);
            }
            else if (uiComponent.vAlign > 0)
            {
                panela.rectTransform.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Top, 0, vOffset);
            }
            else
            {
                panela.rectTransform.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Top, 0, vOffset / 2);
                panelb.rectTransform.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Bottom, 0, vOffset / 2);
                panelb.rectTransform.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, 0, Screen.width);
            }
        }
    }

    override protected void AddEventTrigger(VisualElement parent)
    {
    }

    public void SetImage()
    {
        UIWindowSelectionListImage select = new UIWindowSelectionListImage(SelectImage, SELECT_IMAGE.Translate());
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

    public void SelectImage(string image)
    {
        uiComponent.imageName = image;
        Game.Get().CurrentQuest.Remove(uiComponent.sectionName);
        Game.Get().CurrentQuest.Add(uiComponent.sectionName);
        if (uiComponent.imageName.Length > 0)
        {
            LocalizationRead.dicts["qst"].Remove(uiComponent.uitext_key);
            uiComponent.border = false;
            uiComponent.aspect = 1;
        }
        else
        {
            LocalizationRead.updateScenarioText(uiComponent.uitext_key, "");
        }
        Update();
    }

    public void ChangeUnits()
    {
        uiComponent.verticalUnits = !uiComponent.verticalUnits;
        Game.Get().CurrentQuest.Remove(uiComponent.sectionName);
        Game.Get().CurrentQuest.Add(uiComponent.sectionName);
        Update();
    }

    public void SetAlign(int x, int y)
    {
        uiComponent.hAlign = x;
        uiComponent.vAlign = y;
        Game.Get().CurrentQuest.Remove(uiComponent.sectionName);
        Game.Get().CurrentQuest.Add(uiComponent.sectionName);
        Update();
    }

    public void UpdateNumbers()
    {
        if (locXField != null && !string.IsNullOrEmpty(locXField.value))
        {
            float.TryParse(locXField.value, NumberStyles.Float, CultureInfo.InvariantCulture, out uiComponent.location.x);
        }
        if (locYField != null && !string.IsNullOrEmpty(locYField.value))
        {
            float.TryParse(locYField.value, NumberStyles.Float, CultureInfo.InvariantCulture, out uiComponent.location.y);
        }
        if (sizeField != null && !string.IsNullOrEmpty(sizeField.value))
        {
            float.TryParse(sizeField.value, NumberStyles.Float, CultureInfo.InvariantCulture, out uiComponent.size);
        }
        if (aspectField != null && !string.IsNullOrEmpty(aspectField.value))
        {
            float.TryParse(aspectField.value, NumberStyles.Float, CultureInfo.InvariantCulture, out uiComponent.aspect);
        }
        Game.Get().CurrentQuest.Remove(uiComponent.sectionName);
        Game.Get().CurrentQuest.Add(uiComponent.sectionName);
        Update();
    }

    public void UpdateUIText()
    {
        Game game = Game.Get();
        string text = textField != null ? textField.value : "";
        if (!string.IsNullOrEmpty(text))
        {
            LocalizationRead.updateScenarioText(uiComponent.uitext_key, text);
        }
        game.CurrentQuest.Remove(uiComponent.sectionName);
        game.CurrentQuest.Add(uiComponent.sectionName);
        Update();
    }

    public void UpdateTextSize()
    {
        if (textSizeField != null)
        {
            float.TryParse(textSizeField.value, NumberStyles.Float, CultureInfo.InvariantCulture, out uiComponent.textSize);
        }
        Game.Get().CurrentQuest.Remove(uiComponent.sectionName);
        Game.Get().CurrentQuest.Add(uiComponent.sectionName);
        Update();
    }

    private void SetRichText()
    {
        uiComponent.richText = !uiComponent.richText;
        Game.Get().CurrentQuest.Remove(uiComponent.sectionName);
        Game.Get().CurrentQuest.Add(uiComponent.sectionName);
        Update();
    }
    
    private void SetTextAlignment()
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }

        UIWindowSelectionList select = new UIWindowSelectionList(SelectTextAlignment, CommonStringKeys.SELECT_ITEM);
        foreach (TextAlignment alignment in Enum.GetValues(typeof(TextAlignment)))
        {
            select.AddItem(new StringKey("val", alignment.ToString()));
        }
        select.Draw();
    }

    public void SelectTextAlignment(string alignment)
    {
        uiComponent.textAlignment = TextAlignmentUtils.ParseAlignment(alignment);
        Game.Get().CurrentQuest.Remove(uiComponent.sectionName);
        Game.Get().CurrentQuest.Add(uiComponent.sectionName);
        Update();
    }

    public void SetColour()
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }

        UIWindowSelectionList select = new UIWindowSelectionList(SelectColour, CommonStringKeys.SELECT_ITEM);
        foreach (KeyValuePair<string, string> kv in ColorUtil.LookUp())
        {
            select.AddItem(new StringKey("val", kv.Key));
        }
        select.Draw();
    }

    public void SelectColour(string color)
    {
        uiComponent.textColor = color;
        Game.Get().CurrentQuest.Remove(uiComponent.sectionName);
        Game.Get().CurrentQuest.Add(uiComponent.sectionName);
        Update();
    }

    public void SetBackgroundColour()
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }

        UIWindowSelectionList select = new UIWindowSelectionList(SelectBackgroundColour, CommonStringKeys.SELECT_ITEM);
        foreach (KeyValuePair<string, string> kv in ColorUtil.LookUp())
        {
            select.AddItem(new StringKey("val", kv.Key));
        }
        select.Draw();
    }

    public void SelectBackgroundColour(string color)
    {
        uiComponent.textBackgroundColor = color;
        Game.Get().CurrentQuest.Remove(uiComponent.sectionName);
        Game.Get().CurrentQuest.Add(uiComponent.sectionName);
        Update();
    }

    public void ToggleBorder()
    {
        uiComponent.border = !uiComponent.border;
        Update();
    }

    public void SetFadeSpeed()
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null) return;

        UIWindowSelectionList select = new UIWindowSelectionList(SelectFadeSpeed, CommonStringKeys.SELECT_ITEM);
        select.AddItem(new StringKey("val", "FADE_INSTANT").Translate(), "instant");
        select.AddItem(new StringKey("val", "FADE_FAST").Translate(), "fast");
        select.AddItem(new StringKey("val", "FADE_SLOW").Translate(), "slow");
        select.Draw();
    }

    public void SelectFadeSpeed(string speed)
    {
        uiComponent.fadeSpeed = speed;
        Update();
    }

    public void ToggleClickEffect()
    {
        uiComponent.enableClick = !uiComponent.enableClick;
        Update();
    }
}
