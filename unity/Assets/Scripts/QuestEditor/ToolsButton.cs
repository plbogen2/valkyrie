using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;
using Assets.Scripts.Content;
using Assets.Scripts.UI.Screens;
using Assets.Scripts.UI;
using Assets.Scripts.UI.Toolkit;
using Assets.Scripts;

public partial class ToolsButton
{
    private StringKey TOOLS = new StringKey("val", "TOOLS");

    public static void Refresh()
    {
        foreach (GameObject go in GameObject.FindGameObjectsWithTag(Game.QUESTUI))
        {
            Object.Destroy(go);
        }
        VisualElement hud = UIDocumentHost.GetHudLayer();
        if (hud != null)
        {
            hud.Q<VisualElement>("valk-editor-dock")?.RemoveFromHierarchy();
            hud.Q<VisualElement>("valk-editor-coord-hud")?.RemoveFromHierarchy();
        }
        new MenuButton();
        new ToolsButton();
    }

    public ToolsButton()
    {
        Game game = Game.Get();
        if (!game.editMode)
            return;

        VisualElement hud = UIDocumentHost.GetHudLayer();
        if (hud == null)
            return;

        hud.Q<VisualElement>("valk-editor-dock")?.RemoveFromHierarchy();
        hud.Q<VisualElement>("valk-editor-coord-hud")?.RemoveFromHierarchy();

        UIThemePalette theme = UITheme.Current;

        VisualElement topDock = new VisualElement();
        topDock.name = "valk-editor-dock";
        topDock.style.position = Position.Absolute;
        topDock.style.top = 0;
        topDock.style.right = 0;
        topDock.style.left = EditorComponent.IsCollapsed ? 62 : 422;
        topDock.style.height = 46;
        topDock.style.flexDirection = FlexDirection.Row;
        topDock.style.alignItems = Align.Center;
        topDock.style.justifyContent = Justify.SpaceBetween;
        topDock.style.paddingLeft = 8;
        topDock.style.paddingRight = 8;
        topDock.style.backgroundColor = new Color(theme.Surface.r, theme.Surface.g, theme.Surface.b, 0.94f);
        topDock.style.borderBottomWidth = 1;
        topDock.style.borderBottomColor = theme.BorderDefault;
        UIDocumentHost.ApplyThemeClasses(topDock);
        hud.Add(topDock);

        // Left-aligned Component Category Quick-Jump tabs
        VisualElement leftTabs = new VisualElement();
        leftTabs.style.flexDirection = FlexDirection.Row;
        leftTabs.style.alignItems = Align.Center;
        leftTabs.style.flexShrink = 1;
        topDock.Add(leftTabs);

        string[] quickCats = game.gameType is MoMGameType
            ? new[] { "Quest", "Tile", "Token", "Event", "Spawn", "Puzzle", "QItem" }
            : new[] { "Quest", "Tile", "Token", "Event", "Spawn", "Door", "QItem" };
        string activeCat = GetActiveCategoryName(game);
        foreach (string cat in quickCats)
        {
            string captured = cat;
            bool isActive = captured == activeCat;
            Button qbtn = new Button(delegate
            {
                if (captured == "Quest") QuestEditorData.SelectQuest();
                else QuestEditorData.TypeSelect(captured);
            });
            qbtn.text = captured == "QItem" ? "Item" : captured;
            qbtn.AddToClassList("valk-btn");
            qbtn.AddToClassList("valk-btn-secondary");
            qbtn.style.minWidth = 0;
            qbtn.style.height = 34;
            qbtn.style.paddingLeft = 8;
            qbtn.style.paddingRight = 8;
            qbtn.style.marginRight = 4;
            qbtn.style.fontSize = 13;
            qbtn.style.color = isActive ? theme.Accent : theme.MutedInk;
            if (isActive)
            {
                qbtn.style.borderBottomWidth = 2;
                qbtn.style.borderBottomColor = theme.Accent;
            }
            leftTabs.Add(qbtn);
        }

        // Right-aligned action buttons
        VisualElement rightActions = new VisualElement();
        rightActions.style.flexDirection = FlexDirection.Row;
        rightActions.style.alignItems = Align.Center;
        rightActions.style.flexShrink = 0;
        topDock.Add(rightActions);

        AddDockActionButton(rightActions, "?", ShowShortcutsHelp, new Color(0.75f, 0.88f, 1f));
        AddDockActionButton(rightActions, new StringKey("val", "SAVE").Translate(), QuickSave, theme.Accent, theme.Accent);
        AddDockActionButton(rightActions, new StringKey("val", "SAVE_TEST").Translate(), Test);
        AddDockActionButton(rightActions, "Quick Test", QuickTest);
        AddDockActionButton(rightActions, "Graph", delegate { new EditorGraphWindow(); });
        AddDockActionButton(rightActions, TOOLS.Translate(), EditorTools.Create);
        AddDockActionButton(rightActions, new StringKey("val", "COMPONENTS").Translate(), delegate { QuestEditorData.TypeSelect(); }, isLast: true);

        var inputObj = new GameObject("EditorToolbarShortcuts");
        inputObj.tag = Game.QUESTUI;
        inputObj.transform.SetParent(game.uICanvas.transform);
        var handler = inputObj.AddComponent<EditorToolbarInputHandler>();
        handler.onSave = QuickSave;
        handler.onQuickTest = QuickTest;

        // Live cursor coordinate HUD (positioned cleanly to the left of the Menu button)
        Label coordHud = new Label("x: 0.0  y: 0.0");
        coordHud.name = "valk-editor-coord-hud";
        coordHud.pickingMode = PickingMode.Ignore;
        coordHud.style.position = Position.Absolute;
        coordHud.style.right = 166;
        coordHud.style.bottom = 10;
        coordHud.style.height = 40;
        coordHud.style.minWidth = 175;
        coordHud.style.paddingLeft = 10;
        coordHud.style.paddingRight = 10;
        coordHud.style.fontSize = 14;
        coordHud.style.color = new Color(0.75f, 0.82f, 0.9f);
        coordHud.style.unityTextAlign = TextAnchor.MiddleCenter;
        coordHud.style.backgroundColor = new Color(0.03f, 0.04f, 0.06f, 0.88f);
        coordHud.style.borderTopWidth = 1;
        coordHud.style.borderBottomWidth = 1;
        coordHud.style.borderLeftWidth = 1;
        coordHud.style.borderRightWidth = 1;
        coordHud.style.borderTopColor = theme.BorderDefault;
        coordHud.style.borderBottomColor = theme.BorderDefault;
        coordHud.style.borderLeftColor = theme.BorderDefault;
        coordHud.style.borderRightColor = theme.BorderDefault;
        coordHud.style.borderTopLeftRadius = 4;
        coordHud.style.borderTopRightRadius = 4;
        coordHud.style.borderBottomLeftRadius = 4;
        coordHud.style.borderBottomRightRadius = 4;
        hud.Add(coordHud);
        handler.coordHud = coordHud;
    }

    private static void AddDockActionButton(VisualElement parent, string text, System.Action onClick, Color? textColor = null, Color? borderColor = null, bool isLast = false)
    {
        Button btn = new Button(() => onClick?.Invoke());
        btn.text = text;
        btn.AddToClassList("valk-btn");
        btn.AddToClassList("valk-btn-secondary");
        btn.style.minWidth = 0;
        btn.style.height = 34;
        btn.style.paddingLeft = 8;
        btn.style.paddingRight = 8;
        btn.style.fontSize = 13;
        btn.style.marginRight = isLast ? 0 : 4;
        if (textColor.HasValue) btn.style.color = textColor.Value;
        if (borderColor.HasValue)
        {
            btn.style.borderTopColor = borderColor.Value;
            btn.style.borderBottomColor = borderColor.Value;
            btn.style.borderLeftColor = borderColor.Value;
            btn.style.borderRightColor = borderColor.Value;
        }
        parent.Add(btn);
    }

    private static string GetActiveCategoryName(Game game)
    {
        if (game == null || game.qed == null || game.qed.selection == null) return "Quest";
        var comp = game.qed.selection.component;
        if (comp == null) return "Quest";
        if (comp is QuestData.Tile) return "Tile";
        if (comp is QuestData.Token) return "Token";
        if (comp is QuestData.Event) return "Event";
        if (comp is QuestData.Spawn) return "Spawn";
        if (comp is QuestData.Puzzle) return "Puzzle";
        if (comp is QuestData.Door) return "Door";
        if (comp is QuestData.QItem) return "QItem";
        return "Quest";
    }

    public static string FindBoardComponentAt(
        Vector2 worldPos,
        Dictionary<string, QuestData.QuestComponent> components,
        Dictionary<string, TileSideData> sideMap)
    {
        if (components == null) return "";

        string bestToken = "";
        float bestTokenDist = 1.25f;
        string hitTile = "";

        foreach (KeyValuePair<string, QuestData.QuestComponent> kv in components)
        {
            if (kv.Value is QuestData.Token tok && tok.locationSpecified)
            {
                float d = Vector2.Distance(worldPos, tok.location);
                if (d < bestTokenDist)
                {
                    bestTokenDist = d;
                    bestToken = kv.Key;
                }
            }
            else if (kv.Value is QuestData.Tile tile && tile.locationSpecified)
            {
                Vector2 sz = new Vector2(7f, 7f);
                if (sideMap != null && !string.IsNullOrEmpty(tile.tileSideName) &&
                    sideMap.TryGetValue(tile.tileSideName, out TileSideData side))
                {
                    sz = side.GetWorldSize(tile.rotation);
                }
                int rot = ((tile.rotation % 360) + 360) % 360;
                float minX = tile.location.x;
                float maxX = tile.location.x + sz.x;
                float minY = tile.location.y - sz.y;
                float maxY = tile.location.y;
                if (rot == 90) { minX = tile.location.x; maxX = tile.location.x + sz.x; minY = tile.location.y; maxY = tile.location.y + sz.y; }
                else if (rot == 180) { minX = tile.location.x - sz.x; maxX = tile.location.x; minY = tile.location.y; maxY = tile.location.y + sz.y; }
                else if (rot == 270) { minX = tile.location.x - sz.x; maxX = tile.location.x; minY = tile.location.y - sz.y; maxY = tile.location.y; }

                if (worldPos.x >= minX && worldPos.x <= maxX && worldPos.y >= minY && worldPos.y <= maxY)
                {
                    hitTile = kv.Key;
                }
            }
        }
        return !string.IsNullOrEmpty(bestToken) ? bestToken : hitTile;
    }

    private static bool HasOpenDialog()
    {
        VisualElement modal = UIDocumentHost.GetModalLayer();
        return GameObject.FindGameObjectWithTag(Game.DIALOG) != null || (modal != null && modal.childCount > 0);
    }

    public static void QuickSave()
    {
        if (HasOpenDialog()) return;
        QuestEditor.Save();
        UIToast.Show("Scenario saved");
        ValkyrieTools.ValkyrieDebug.Log("INFO: Scenario saved via quick save");
    }

    public void QuickTest()
    {
        if (HasOpenDialog()) return;
        Game game = Game.Get();
        if (game == null || game.CurrentQuest == null || game.CurrentQuest.qd == null) return;
        int min = game.CurrentQuest.qd.quest.minHero;
        int max = game.CurrentQuest.qd.quest.maxHero;
        string val = "";
        Dictionary<string, string> savedData = game.config.data.Get("Valkyrie");
        if (savedData != null && savedData.ContainsKey("QuestEditorHeroCount"))
        {
            val = savedData["QuestEditorHeroCount"];
        }
        int count = ResolveTestHeroCount(val, min, max);
        QuestEditor.Save();
        LaunchTestRun(game.CurrentQuest.questPath, count);
    }

    public static int StepRotation(int current, int delta)
    {
        return ((current + delta) % 360 + 360) % 360;
    }

    public static Vector2 SnapToGrid(Vector2 pos, float step = 0.25f)
    {
        if (step <= 0f) return pos;
        return new Vector2(
            Mathf.Round(pos.x / step) * step,
            Mathf.Round(pos.y / step) * step);
    }

    public static bool IsEdgeWallOrDoorToken(string tokenName)
    {
        if (string.IsNullOrEmpty(tokenName))
        {
            return false;
        }
        return tokenName.StartsWith("TokenWall", System.StringComparison.OrdinalIgnoreCase) ||
               tokenName.StartsWith("TokenDoor", System.StringComparison.OrdinalIgnoreCase);
    }

    public static Dictionary<string, TileSideData> BuildSideMap(Game game)
    {
        Dictionary<string, TileSideData> sideMap = new Dictionary<string, TileSideData>();
        if (game == null || game.cd == null)
        {
            return sideMap;
        }
        foreach (TileSideData ts in game.cd.Values<TileSideData>())
        {
            sideMap[ts.sectionName] = ts;
        }
        return sideMap;
    }

    public static Rect GetTileWorldRect(
        QuestData.Tile tile,
        Dictionary<string, TileSideData> sideMap,
        Dictionary<string, Quest.BoardComponent> boardItems = null)
    {
        Vector2 unrot = new Vector2(7f, 7f);
        if (boardItems != null &&
            boardItems.TryGetValue(tile.sectionName, out Quest.BoardComponent bc) &&
            bc != null && bc.image != null)
        {
            Vector2 delta = bc.image.rectTransform.sizeDelta;
            if (delta.x > 0f && delta.y > 0f)
            {
                unrot = delta;
            }
        }
        else if (sideMap != null &&
                 !string.IsNullOrEmpty(tile.tileSideName) &&
                 sideMap.TryGetValue(tile.tileSideName, out TileSideData side))
        {
            if (side.gridSize.x > 0f && side.gridSize.y > 0f)
            {
                unrot = side.gridSize;
            }
            else if (Mathf.Approximately(side.aspect, 1.5f))
            {
                unrot = new Vector2(10.5f, 7f);
            }
        }

        int rot = ((tile.rotation % 360) + 360) % 360;
        if (rot == 90)
        {
            return new Rect(tile.location.x, tile.location.y, unrot.y, unrot.x);
        }
        if (rot == 180)
        {
            return new Rect(tile.location.x - unrot.x, tile.location.y, unrot.x, unrot.y);
        }
        if (rot == 270)
        {
            return new Rect(tile.location.x - unrot.y, tile.location.y - unrot.x, unrot.y, unrot.x);
        }
        return new Rect(tile.location.x, tile.location.y - unrot.y, unrot.x, unrot.y);
    }

    public static bool SnapEdgeWallOrDoorToken(
        Vector2 targetPos,
        string tokenName,
        Dictionary<string, QuestData.QuestComponent> components,
        Dictionary<string, TileSideData> sideMap,
        Dictionary<string, Quest.BoardComponent> boardItems,
        out Vector2 snappedPos,
        out int snappedRotation,
        float squareSize = 3.5f)
    {
        snappedPos = targetPos;
        snappedRotation = 0;

        if (components == null || squareSize <= 0f)
        {
            return false;
        }

        float halfSquare = squareSize * 0.5f;
        float bestDist = float.MaxValue;
        float bestDot = float.MinValue;
        Vector2 bestSlot = targetPos;
        int bestInwardRot = 0;
        bool found = false;

        foreach (QuestData.QuestComponent qc in components.Values)
        {
            if (!(qc is QuestData.Tile tile) || !tile.locationSpecified)
            {
                continue;
            }

            Rect rect = GetTileWorldRect(tile, sideMap, boardItems);

            for (float x = rect.xMin + halfSquare; x < rect.xMax - 0.1f; x += squareSize)
            {
                ConsiderEdgeSlot(targetPos, new Vector2(x, rect.yMax), new Vector2(0f, -1f), 0, ref found, ref bestDist, ref bestDot, ref bestSlot, ref bestInwardRot);
                ConsiderEdgeSlot(targetPos, new Vector2(x, rect.yMin), new Vector2(0f, 1f), 180, ref found, ref bestDist, ref bestDot, ref bestSlot, ref bestInwardRot);
            }

            for (float y = rect.yMax - halfSquare; y > rect.yMin + 0.1f; y -= squareSize)
            {
                ConsiderEdgeSlot(targetPos, new Vector2(rect.xMin, y), new Vector2(1f, 0f), 90, ref found, ref bestDist, ref bestDot, ref bestSlot, ref bestInwardRot);
                ConsiderEdgeSlot(targetPos, new Vector2(rect.xMax, y), new Vector2(-1f, 0f), 270, ref found, ref bestDist, ref bestDot, ref bestSlot, ref bestInwardRot);
            }
        }

        if (!found)
        {
            return false;
        }

        snappedPos = bestSlot;
        bool isOutsideToken = !string.IsNullOrEmpty(tokenName) &&
                              tokenName.IndexOf("Outside", System.StringComparison.OrdinalIgnoreCase) >= 0;
        if (isOutsideToken && bestDot < -0.01f)
        {
            snappedRotation = (bestInwardRot + 180) % 360;
        }
        else
        {
            snappedRotation = bestInwardRot;
        }
        return true;
    }

    private static void ConsiderEdgeSlot(
        Vector2 targetPos,
        Vector2 slotPos,
        Vector2 inwardNormal,
        int inwardRot,
        ref bool found,
        ref float bestDist,
        ref float bestDot,
        ref Vector2 bestSlot,
        ref int bestInwardRot)
    {
        float dist = Vector2.Distance(targetPos, slotPos);
        float dot = Vector2.Dot(targetPos - slotPos, inwardNormal);

        if (!found || dist < bestDist - 0.01f || (Mathf.Abs(dist - bestDist) <= 0.01f && dot > bestDot))
        {
            found = true;
            bestDist = dist;
            bestDot = dot;
            bestSlot = slotPos;
            bestInwardRot = inwardRot;
        }
    }

    public static void RotateSelected(int deltaDeg)
    {
        Game game = Game.Get();
        if (game == null || game.qed == null || game.qed.selection == null) return;
        var sel = game.qed.selection;
        if (sel.component is QuestData.Tile tile)
        {
            tile.rotation = StepRotation(tile.rotation, deltaDeg);
            game.CurrentQuest.Remove(tile.sectionName);
            game.CurrentQuest.Add(tile.sectionName);
            sel.Update();
            UIToast.Show("Rotation: " + tile.rotation + "°");
        }
        else if (sel.component is QuestData.Token tok)
        {
            tok.rotation = StepRotation(tok.rotation, deltaDeg);
            game.CurrentQuest.Remove(tok.sectionName);
            game.CurrentQuest.Add(tok.sectionName);
            sel.Update();
            UIToast.Show("Rotation: " + tok.rotation + "°");
        }
    }

    public static void ShowShortcutsHelp()
    {
        VisualElement modalLayer = UIDocumentHost.GetModalLayer();
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null || (modalLayer != null && modalLayer.childCount > 0))
        {
            Destroyer.Dialog();
            return;
        }
        if (modalLayer == null) return;

        UIThemePalette theme = UITheme.Current;

        VisualElement overlay = new VisualElement();
        overlay.AddToClassList("valk-modal-backdrop");
        modalLayer.Add(overlay);

        VisualElement panel = new VisualElement();
        panel.AddToClassList("valk-panel");
        panel.style.width = 740;
        UIDocumentHost.ApplyThemeClasses(panel);
        overlay.Add(panel);

        Label title = new Label("Editor Shortcuts & Controls");
        title.AddToClassList("valk-panel-title");
        title.style.marginBottom = 16;
        panel.Add(title);

        string[,] rows =
        {
            { "Click Board", "Select Tile / Token directly" },
            { "Right-Drag", "Move selected Tile / Token (0.25 grid)" },
            { "Shift + R-Drag", "Free-move selected Tile / Token" },
            { "R / Shift + R", "Rotate selected Tile / Token ±90°" },
            { "Tab", "Collapse / Expand left inspector" },
            { "Ctrl + F", "Open Component Browser" },
            { "Ctrl + S", "Quick Save scenario" },
            { "F5", "Quick Test scenario" },
            { "Delete", "Delete selected component" },
            { "H / ?", "Toggle this shortcuts overlay" },
            { "Esc", "Close dialog / Cancel placement" },
        };

        VisualElement list = new VisualElement();
        list.style.marginBottom = 18;
        panel.Add(list);

        for (int i = 0; i < rows.GetLength(0); i++)
        {
            VisualElement row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.paddingTop = 6;
            row.style.paddingBottom = 6;
            row.style.paddingLeft = 12;
            row.style.paddingRight = 12;
            row.style.backgroundColor = (i % 2 == 0) ? theme.Elevated : theme.Surface;
            list.Add(row);

            Label keyEl = new Label(rows[i, 0]);
            keyEl.style.width = 210;
            keyEl.style.fontSize = 14;
            keyEl.style.unityFontStyleAndWeight = FontStyle.Bold;
            keyEl.style.color = theme.Accent;
            row.Add(keyEl);

            Label descEl = new Label(rows[i, 1]);
            descEl.style.flexGrow = 1;
            descEl.style.fontSize = 14;
            descEl.style.color = theme.PrimaryInk;
            row.Add(descEl);
        }

        VisualElement footer = new VisualElement();
        footer.AddToClassList("valk-footer");
        panel.Add(footer);

        Button closeBtn = new Button(Destroyer.Dialog);
        closeBtn.text = CommonStringKeys.CLOSE.Translate();
        closeBtn.AddToClassList("valk-btn");
        closeBtn.AddToClassList("valk-btn-destructive");
        footer.Add(closeBtn);
    }

    private int heroCount = 0;
    public static int lastTestHeroCount = 0;

    public static int ResolveTestHeroCount(string savedValue, int min, int max)
    {
        int count;
        if (!int.TryParse(savedValue, out count))
        {
            count = min;
        }
        if (count < min) count = min;
        if (count > max) count = max;
        return count;
    }

    public static void HotReloadTest()
    {
        Game game = Game.Get();
        if (game == null || game.CurrentQuest == null || string.IsNullOrEmpty(game.CurrentQuest.questPath))
        {
            return;
        }
        int min = game.CurrentQuest.qd != null ? game.CurrentQuest.qd.quest.minHero : 1;
        int max = game.CurrentQuest.qd != null ? game.CurrentQuest.qd.quest.maxHero : 4;
        int count = lastTestHeroCount > 0 ? Mathf.Clamp(lastTestHeroCount, min, max) : min;
        LaunchTestRun(game.CurrentQuest.questPath, count);
    }

    public void Test()
    {
        if (HasOpenDialog())
            return;

        Game game = Game.Get();
        int min = game.CurrentQuest.qd.quest.minHero;
        int max = game.CurrentQuest.qd.quest.maxHero;

        string val = "";
        Dictionary<string, string> savedData = game.config.data.Get("Valkyrie");
        if (savedData != null && savedData.ContainsKey("QuestEditorHeroCount"))
        {
            val = savedData["QuestEditorHeroCount"];
        }

        if (!int.TryParse(val, out heroCount))
        {
            heroCount = min;
        }

        if (heroCount < min)
            heroCount = min;
        if (heroCount > max)
            heroCount = max;

        DrawHeroSelection();
    }

    public void DrawHeroSelection()
    {
        Game game = Game.Get();
        int min = game.CurrentQuest.qd.quest.minHero;
        int max = game.CurrentQuest.qd.quest.maxHero;

        VisualElement modalLayer = UIDocumentHost.GetModalLayer();
        if (modalLayer == null) return;

        VisualElement overlay = new VisualElement();
        overlay.AddToClassList("valk-modal-backdrop");
        modalLayer.Add(overlay);

        VisualElement panel = new VisualElement();
        panel.AddToClassList("valk-panel");
        panel.style.width = 520;
        UIDocumentHost.ApplyThemeClasses(panel);
        overlay.Add(panel);

        string prompt = game.gameType is MoMGameType
            ? new StringKey("val", "QUEST_EDITOR_INVESTIGATOR_COUNT_LABEL").Translate()
            : new StringKey("val", "QUEST_EDITOR_HERO_COUNT_LABEL").Translate();
        Label label = new Label(prompt);
        label.AddToClassList("valk-panel-title");
        label.style.fontSize = 22;
        label.style.marginBottom = 18;
        panel.Add(label);

        VisualElement stepperRow = new VisualElement();
        stepperRow.style.flexDirection = FlexDirection.Row;
        stepperRow.style.justifyContent = Justify.Center;
        stepperRow.style.alignItems = Align.Center;
        stepperRow.style.marginBottom = 24;
        panel.Add(stepperRow);

        Button decBtn = new Button(HeroCountDec);
        decBtn.text = CommonStringKeys.MINUS.Translate();
        decBtn.AddToClassList("valk-btn");
        decBtn.AddToClassList("valk-btn-secondary");
        decBtn.SetEnabled(heroCount > min);
        decBtn.style.width = 54;
        decBtn.style.height = 46;
        stepperRow.Add(decBtn);

        Label countLabel = new Label(heroCount.ToString());
        countLabel.style.width = 96;
        countLabel.style.height = 46;
        countLabel.style.fontSize = 22;
        countLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
        countLabel.style.color = Color.white;
        countLabel.style.marginLeft = 14;
        countLabel.style.marginRight = 14;
        countLabel.style.backgroundColor = new Color(0.08f, 0.10f, 0.15f, 0.95f);
        stepperRow.Add(countLabel);

        Button incBtn = new Button(HeroCountInc);
        incBtn.text = CommonStringKeys.PLUS.Translate();
        incBtn.AddToClassList("valk-btn");
        incBtn.AddToClassList("valk-btn-secondary");
        incBtn.SetEnabled(heroCount < max);
        incBtn.style.width = 54;
        incBtn.style.height = 46;
        stepperRow.Add(incBtn);

        VisualElement footer = new VisualElement();
        footer.AddToClassList("valk-footer");
        panel.Add(footer);

        Button startBtn = new Button(StartTest);
        startBtn.text = new StringKey("val", "START").Translate();
        startBtn.AddToClassList("valk-btn");
        startBtn.AddToClassList("valk-btn-start");
        startBtn.style.marginRight = 16;
        footer.Add(startBtn);

        Button cancelBtn = new Button(CancelTest);
        cancelBtn.text = CommonStringKeys.CANCEL.Translate();
        cancelBtn.AddToClassList("valk-btn");
        cancelBtn.AddToClassList("valk-btn-destructive");
        footer.Add(cancelBtn);
    }

    public void HeroCountInc()
    {
        heroCount++;
        Destroyer.Dialog();
        DrawHeroSelection();
    }

    public void HeroCountDec()
    {
        heroCount--;
        Destroyer.Dialog();
        DrawHeroSelection();
    }

    public void CancelTest()
    {
        Destroyer.Dialog();
    }

    public void StartTest()
    {
        Game game = Game.Get();
        Destroyer.Dialog();

        game.config.data.Add("Valkyrie", "QuestEditorHeroCount", heroCount.ToString());
        game.config.Save();

        QuestEditor.Save();

        string path = game.CurrentQuest.questPath;
        lastTestHeroCount = heroCount;
        LaunchTestRun(path, heroCount);
    }

    private static void LaunchTestRun(string path, int heroCount)
    {
        Game game = Game.Get();
        lastTestHeroCount = heroCount;
        Destroyer.Destroy();

        // All content data has been loaded by editor, cleanup everything
        game.cd = new ContentData(game.gameType.DataDirectory());
        // Load the base content
        string basecontentPackId = game.gameType.BaseContentPackId();
        game.ContentLoader.LoadContentID(basecontentPackId);

        // Load current configuration
        Dictionary<string, string> packs = game.config.data.Get(game.gameType.TypeName() + "Packs");
        if (packs != null)
        {
            foreach (KeyValuePair<string, string> kv in packs)
            {
                game.ContentLoader.LoadContentID(kv.Key);
            }
        }

        game.testMode = true;
        // Fetch all of the quest data and initialise the quest
        game.CurrentQuest = new Quest(new QuestData.Quest(path));
        game.heroCanvas.SetupUI();

        // int heroCount = Random.Range(game.CurrentQuest.qd.quest.minHero, game.CurrentQuest.qd.quest.maxHero + 1);

        List<HeroData> hOptions = new List<HeroData>(game.cd.Values<HeroData>());
        for (int i = 0; i < heroCount; i++)
        {
            game.CurrentQuest.heroes[i].heroData = hOptions[Random.Range(0, hOptions.Count)];
            game.CurrentQuest.vars.SetValue("#" + game.CurrentQuest.heroes[i].heroData.sectionName, 1);
            hOptions.Remove(game.CurrentQuest.heroes[i].heroData);
        }

        // Starting morale is number of heros
        game.CurrentQuest.vars.SetValue("$%morale", heroCount);
        // Set quest flag based on hero count
        game.CurrentQuest.vars.SetValue("#heroes", heroCount);
        game.CurrentQuest.heroesSelected = true;

        // Clear off heros if not required
        if (!game.gameType.DisplayHeroes())
        {
            game.heroCanvas.Clean();
        }
        else
        {
            game.heroCanvas.UpdateImages();
            game.heroCanvas.UpdateStatus();
        }

        // Draw morale if required
        if (game.gameType is D2EGameType)
        {
            new ClassSelectionScreen();
        }
        else
        {
            new InvestigatorItems();
        }
    }
}
