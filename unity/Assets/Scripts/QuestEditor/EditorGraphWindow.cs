using System.Collections.Generic;
using Assets.Scripts.Content;
using Assets.Scripts.UI;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Modal Quest Editor overlay displaying the scenario event flow graph and validation status.
/// </summary>
public class EditorGraphWindow
{
    private const float UnitPx = 30f;
    private string selectedNodeId;

    public EditorGraphWindow(string initialSelected = null)
    {
        Destroyer.Dialog();

        Game game = Game.Get();
        if (game == null || game.CurrentQuest == null || game.CurrentQuest.qd == null) return;

        VisualElement modalLayer = UIDocumentHost.GetModalLayer();
        if (modalLayer == null) return;

        selectedNodeId = initialSelected;
        ScenarioGraphModel model = ScenarioGraphModel.Build(game.CurrentQuest.qd);
        UIThemePalette theme = UITheme.Current;

        VisualElement overlay = new VisualElement();
        overlay.AddToClassList("valk-modal-backdrop");
        modalLayer.Add(overlay);

        VisualElement panel = new VisualElement();
        panel.AddToClassList("valk-panel");
        panel.style.width = new Length(92, LengthUnit.Percent);
        panel.style.maxWidth = new Length(96, LengthUnit.Percent);
        panel.style.height = new Length(88, LengthUnit.Percent);
        panel.style.paddingTop = 20;
        panel.style.paddingBottom = 20;
        panel.style.paddingLeft = 24;
        panel.style.paddingRight = 24;
        UIDocumentHost.ApplyThemeClasses(panel);
        overlay.Add(panel);

        Label title = new Label("Scenario Node Graph");
        title.AddToClassList("valk-panel-title");
        title.style.marginBottom = 10;
        panel.Add(title);

        VisualElement topBar = new VisualElement();
        topBar.style.flexDirection = FlexDirection.Row;
        topBar.style.justifyContent = Justify.SpaceBetween;
        topBar.style.alignItems = Align.Center;
        topBar.style.marginBottom = 6;
        topBar.style.flexShrink = 0;
        panel.Add(topBar);

        VisualElement infoCol = new VisualElement();
        infoCol.style.flexDirection = FlexDirection.Column;
        infoCol.style.flexShrink = 1;
        topBar.Add(infoCol);

        string summary = string.Format(
            "{0} events   |   {1} unreachable   |   {2} broken links",
            model.orderedNodes.Count,
            model.unreachableCount,
            model.brokenLinkCount);
        Label header = new Label(summary);
        header.style.fontSize = 17;
        header.style.unityFontStyleAndWeight = FontStyle.Bold;
        header.style.color = model.brokenLinkCount > 0 || model.unreachableCount > 0 ? theme.Accent : theme.PositiveInk;
        header.style.marginBottom = 4;
        infoCol.Add(header);

        Label legend = new Label("Green: Connected   |   Blue: Leaf / End   |   Amber: Warning   |   Red: Unreachable   (Click node to select, click again to inspect)");
        legend.style.fontSize = 13;
        legend.style.color = theme.MutedInk;
        legend.style.whiteSpace = WhiteSpace.Normal;
        infoCol.Add(legend);

        VisualElement actionsRow = new VisualElement();
        actionsRow.style.flexDirection = FlexDirection.Row;
        actionsRow.style.flexShrink = 0;
        topBar.Add(actionsRow);

        Button newEventBtn = new Button(delegate
        {
            string baseName = "EventGraphNew";
            int n = 1;
            while (game.CurrentQuest.qd.components.ContainsKey(baseName + n)) n++;
            string newId = baseName + n;
            game.CurrentQuest.qd.components[newId] = new QuestData.Event(newId);
            new EditorGraphWindow(newId);
        });
        newEventBtn.text = "+ New Event";
        newEventBtn.AddToClassList("valk-btn");
        newEventBtn.AddToClassList("valk-btn-secondary");
        newEventBtn.style.marginRight = 8;
        actionsRow.Add(newEventBtn);

        Button inspectBtn = new Button(delegate
        {
            if (!string.IsNullOrEmpty(selectedNodeId))
            {
                Destroyer.Dialog();
                QuestEditorData.SelectComponent(selectedNodeId);
            }
        });
        inspectBtn.text = "Inspect";
        inspectBtn.AddToClassList("valk-btn");
        inspectBtn.AddToClassList("valk-btn-start");
        inspectBtn.style.marginRight = 8;
        actionsRow.Add(inspectBtn);

        Button closeBtn = new Button(Destroyer.Dialog);
        closeBtn.text = CommonStringKeys.CLOSE.Translate();
        closeBtn.AddToClassList("valk-btn");
        closeBtn.AddToClassList("valk-btn-destructive");
        actionsRow.Add(closeBtn);

        ScrollView scroll = new ScrollView(ScrollViewMode.VerticalAndHorizontal);
        scroll.AddToClassList("valk-scroll-view");
        scroll.style.flexGrow = 1;
        scroll.style.backgroundColor = theme.Surface;
        scroll.style.borderTopWidth = 1;
        scroll.style.borderBottomWidth = 1;
        scroll.style.borderLeftWidth = 1;
        scroll.style.borderRightWidth = 1;
        scroll.style.borderTopColor = theme.BorderDefault;
        scroll.style.borderBottomColor = theme.BorderDefault;
        scroll.style.borderLeftColor = theme.BorderDefault;
        scroll.style.borderRightColor = theme.BorderDefault;
        panel.Add(scroll);

        float colW = 9.2f;
        float nodeW = 8.3f;
        float nodeH = 3.2f;
        float rowH = 3.9f;
        float maxX = 10f;
        float maxY = 4f;

        var nodeRects = new Dictionary<string, Rect>();
        foreach (ScenarioGraphModel.Node node in model.orderedNodes)
        {
            int col = node.depth >= 0 ? node.depth : model.maxDepth + 1;
            float x = 0.5f + col * colW;
            float y = 0.6f + node.row * rowH;
            nodeRects[node.id] = new Rect(x, y, nodeW, nodeH);
            if (x + nodeW + 1f > maxX) maxX = x + nodeW + 1f;
            if (y + rowH > maxY) maxY = y + rowH;
        }

        VisualElement canvas = new VisualElement();
        canvas.style.position = Position.Relative;
        canvas.style.width = (maxX + 1f) * UnitPx;
        canvas.style.height = (maxY + 1f) * UnitPx;
        scroll.Add(canvas);

        // Draw orthogonal connector lines + arrowheads behind node cards
        foreach (ScenarioGraphModel.Node node in model.orderedNodes)
        {
            if (!nodeRects.TryGetValue(node.id, out Rect src)) continue;
            Color edgeColor = new Color(theme.Accent.r, theme.Accent.g, theme.Accent.b, 0.55f);
            if (node.health == ScenarioGraphModel.NodeHealth.Unreachable)
                edgeColor = new Color(theme.DestructiveInk.r, theme.DestructiveInk.g, theme.DestructiveInk.b, 0.45f);

            float sx = src.xMax;
            float sy = src.y + src.height * 0.5f;

            foreach (string targetId in node.targets)
            {
                if (!nodeRects.TryGetValue(targetId, out Rect dst)) continue;
                float dx = dst.xMin;
                float dy = dst.y + dst.height * 0.5f;

                if (dx > sx + 0.2f)
                {
                    float midX = sx + (dx - sx) * 0.5f;
                    DrawLineSegment(canvas, sx, sy, midX, sy, edgeColor);
                    DrawLineSegment(canvas, midX, sy, midX, dy, edgeColor);
                    DrawLineSegment(canvas, midX, dy, dx - 0.15f, dy, edgeColor);
                    DrawArrowHead(canvas, dx - 0.55f, dy - 0.45f, edgeColor);
                }
                else
                {
                    DrawAngledLine(
                        canvas,
                        sx - src.width * 0.5f,
                        src.yMax,
                        dst.xMin + dst.width * 0.5f,
                        dst.yMin,
                        new Color(theme.MutedInk.r, theme.MutedInk.g, theme.MutedInk.b, 0.35f));
                }
            }
        }

        foreach (ScenarioGraphModel.Node node in model.orderedNodes)
        {
            Rect rect = nodeRects[node.id];

            Color borderColor = theme.PositiveInk;
            if (node.health == ScenarioGraphModel.NodeHealth.DeadEnd) borderColor = new Color(0.45f, 0.72f, 0.98f);
            else if (node.health == ScenarioGraphModel.NodeHealth.Warning) borderColor = new Color(0.98f, 0.68f, 0.18f);
            else if (node.health == ScenarioGraphModel.NodeHealth.Unreachable) borderColor = theme.DestructiveInk;
            if (node.id == selectedNodeId) borderColor = theme.Accent;

            string labelId = node.id.Length > 20 ? node.id.Substring(0, 17) + "..." : node.id;
            string targetsPreview = node.targets.Count > 0 ? string.Join(", ", node.targets.ToArray()) : "(end)";
            if (targetsPreview.Length > 22) targetsPreview = targetsPreview.Substring(0, 19) + "...";

            string capturedId = node.id;
            VisualElement card = new VisualElement();
            card.style.position = Position.Absolute;
            card.style.left = rect.x * UnitPx;
            card.style.top = rect.y * UnitPx;
            card.style.width = rect.width * UnitPx;
            card.style.height = rect.height * UnitPx;
            card.style.backgroundColor = node.id == selectedNodeId ? theme.Surface : theme.Elevated;
            card.style.borderTopWidth = 2;
            card.style.borderBottomWidth = 2;
            card.style.borderLeftWidth = 2;
            card.style.borderRightWidth = 2;
            card.style.borderTopColor = borderColor;
            card.style.borderBottomColor = borderColor;
            card.style.borderLeftColor = borderColor;
            card.style.borderRightColor = borderColor;
            card.style.borderTopLeftRadius = 4;
            card.style.borderTopRightRadius = 4;
            card.style.borderBottomLeftRadius = 4;
            card.style.borderBottomRightRadius = 4;
            card.style.paddingTop = 6;
            card.style.paddingBottom = 6;
            card.style.paddingLeft = 10;
            card.style.paddingRight = 10;
            card.style.justifyContent = Justify.Center;
            card.style.overflow = Overflow.Hidden;
            card.RegisterCallback<ClickEvent>(_ =>
            {
                if (selectedNodeId == capturedId)
                {
                    Destroyer.Dialog();
                    QuestEditorData.SelectComponent(capturedId);
                }
                else
                {
                    new EditorGraphWindow(capturedId);
                }
            });

            Label cardText = new Label(labelId + "\n-> " + targetsPreview);
            cardText.style.color = theme.PrimaryInk;
            cardText.style.fontSize = 13;
            cardText.style.whiteSpace = WhiteSpace.Normal;
            cardText.style.unityTextAlign = TextAnchor.MiddleCenter;
            cardText.pickingMode = PickingMode.Ignore;
            card.Add(cardText);

            canvas.Add(card);
        }
    }

    private static void DrawLineSegment(VisualElement parent, float x1, float y1, float x2, float y2, Color color)
    {
        float minX = Mathf.Min(x1, x2);
        float minY = Mathf.Min(y1, y2);
        float w = Mathf.Max(0.12f, Mathf.Abs(x2 - x1));
        float h = Mathf.Max(0.12f, Mathf.Abs(y2 - y1));

        VisualElement seg = new VisualElement();
        seg.pickingMode = PickingMode.Ignore;
        seg.style.position = Position.Absolute;
        seg.style.left = (minX - 0.06f) * UnitPx;
        seg.style.top = (minY - 0.06f) * UnitPx;
        seg.style.width = w * UnitPx;
        seg.style.height = h * UnitPx;
        seg.style.backgroundColor = color;
        parent.Add(seg);
    }

    private static void DrawArrowHead(VisualElement parent, float x, float y, Color color)
    {
        Label arrow = new Label("▶");
        arrow.pickingMode = PickingMode.Ignore;
        arrow.style.position = Position.Absolute;
        arrow.style.left = x * UnitPx;
        arrow.style.top = y * UnitPx;
        arrow.style.width = 0.7f * UnitPx;
        arrow.style.height = 0.9f * UnitPx;
        arrow.style.fontSize = 13;
        arrow.style.color = color;
        arrow.style.unityTextAlign = TextAnchor.MiddleCenter;
        parent.Add(arrow);
    }

    private static void DrawAngledLine(VisualElement parent, float x1, float y1, float x2, float y2, Color color)
    {
        Vector2 p1 = new Vector2(x1 * UnitPx, y1 * UnitPx);
        Vector2 p2 = new Vector2(x2 * UnitPx, y2 * UnitPx);
        Vector2 diff = p2 - p1;
        float len = diff.magnitude;
        if (len < 1f) return;

        VisualElement line = new VisualElement();
        line.pickingMode = PickingMode.Ignore;
        line.style.position = Position.Absolute;
        line.style.left = p1.x;
        line.style.top = p1.y;
        line.style.width = len;
        line.style.height = 3f;
        line.style.backgroundColor = color;
        line.style.transformOrigin = new TransformOrigin(Length.Percent(0), Length.Percent(50));
        line.style.rotate = new Rotate(Angle.Degrees(Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg));
        parent.Add(line);
    }
}
