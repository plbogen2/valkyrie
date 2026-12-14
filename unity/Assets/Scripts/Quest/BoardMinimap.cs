using System.Collections.Generic;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>Toggleable corner minimap showing revealed tiles and tokens.</summary>
public static class BoardMinimap
{
    public static bool IsOpen
    {
        get { return isOpen && minimapRoot != null; }
    }

    private static bool isOpen;
    private static VisualElement minimapRoot;

    public static void Toggle()
    {
        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    public static void Close()
    {
        if (minimapRoot != null)
        {
            minimapRoot.RemoveFromHierarchy();
            minimapRoot = null;
        }
        isOpen = false;
    }

    /// <summary>Configures the minimap root RectTransform to stretch across the parent canvas.</summary>
    public static void ConfigureRootRectTransform(RectTransform rootRt, Transform canvasTransform)
    {
        if (rootRt == null)
        {
            return;
        }
        if (canvasTransform != null)
        {
            rootRt.SetParent(canvasTransform, false);
        }
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;
    }

    public static void Open()
    {
        Close();
        Game game = Game.Get();
        if (game == null || game.CurrentQuest == null || game.CurrentQuest.boardItems == null)
        {
            return;
        }

        List<Quest.Tile> tiles = new List<Quest.Tile>();
        List<Quest.Token> tokens = new List<Quest.Token>();
        foreach (Quest.BoardComponent bc in game.CurrentQuest.boardItems.Values)
        {
            if (bc is Quest.Tile qt)
            {
                tiles.Add(qt);
            }
            else if (bc is Quest.Token tok)
            {
                tokens.Add(tok);
            }
        }
        if (tiles.Count == 0)
        {
            return;
        }

        VisualElement hud = UIDocumentHost.GetHudLayer();
        if (hud == null) return;

        minimapRoot = new VisualElement();
        minimapRoot.name = "valk-minimap";
        minimapRoot.AddToClassList("valk-minimap");
        UIDocumentHost.ApplyThemeClasses(minimapRoot);
        hud.Add(minimapRoot);

        Rect worldBounds = ComputeWorldBounds(tiles);
        const float miniW = 320f;
        const float miniH = 250f;
        Rect miniRect = new Rect(10f, 10f, miniW, miniH);

        foreach (Quest.Tile t in tiles)
        {
            Vector2 pos = WorldToMinimap(t.qTile.location, worldBounds, miniRect);
            float w = (7f / worldBounds.width) * miniRect.width;
            float h = (7f / worldBounds.height) * miniRect.height;

            Vector2 center = t.qTile.location + new Vector2(3.5f, -3.5f);
            Button tileBox = new Button(() => CameraController.SetCamera(center));
            tileBox.style.position = Position.Absolute;
            tileBox.style.left = pos.x;
            tileBox.style.top = pos.y;
            tileBox.style.width = Mathf.Max(12f, w);
            tileBox.style.height = Mathf.Max(12f, h);
            tileBox.style.backgroundColor = new Color(0.25f, 0.35f, 0.45f, 0.85f);
            tileBox.style.borderTopWidth = 1;
            tileBox.style.borderBottomWidth = 1;
            tileBox.style.borderLeftWidth = 1;
            tileBox.style.borderRightWidth = 1;
            tileBox.style.borderTopColor = Color.white;
            tileBox.style.borderBottomColor = Color.white;
            tileBox.style.borderLeftColor = Color.white;
            tileBox.style.borderRightColor = Color.white;
            tileBox.style.paddingLeft = 0;
            tileBox.style.paddingRight = 0;
            tileBox.style.paddingTop = 0;
            tileBox.style.paddingBottom = 0;
            minimapRoot.Add(tileBox);
        }

        foreach (Quest.Token tok in tokens)
        {
            Vector2 pos = WorldToMinimap(tok.qToken.location, worldBounds, miniRect);
            bool isInvestigator = tok.qToken.tokenName != null && tok.qToken.tokenName.Contains("Investigator");
            VisualElement dot = new VisualElement();
            dot.pickingMode = PickingMode.Ignore;
            dot.style.position = Position.Absolute;
            dot.style.left = pos.x - 4f;
            dot.style.top = pos.y - 4f;
            dot.style.width = 8f;
            dot.style.height = 8f;
            dot.style.borderTopLeftRadius = 4f;
            dot.style.borderTopRightRadius = 4f;
            dot.style.borderBottomLeftRadius = 4f;
            dot.style.borderBottomRightRadius = 4f;
            dot.style.backgroundColor = isInvestigator ? Color.cyan : Color.yellow;
            minimapRoot.Add(dot);
        }

        isOpen = true;
    }

    /// <summary>Computes the world-space bounding rectangle enclosing all placed tiles.</summary>
    public static Rect ComputeWorldBounds(IEnumerable<Quest.Tile> tiles)
    {
        float minX = float.MaxValue, maxX = float.MinValue;
        float minY = float.MaxValue, maxY = float.MinValue;
        bool any = false;
        foreach (Quest.Tile t in tiles)
        {
            any = true;
            float tx = t.qTile.location.x;
            float ty = t.qTile.location.y;
            if (tx < minX) minX = tx;
            if (tx + 7f > maxX) maxX = tx + 7f;
            if (ty - 7f < minY) minY = ty - 7f;
            if (ty > maxY) maxY = ty;
        }
        if (!any) return new Rect(0, 0, 7, 7);
        return new Rect(minX, minY, Mathf.Max(7f, maxX - minX), Mathf.Max(7f, maxY - minY));
    }

    /// <summary>Maps a world-space coordinate (Y-up) into minimap UI units (Y-down).</summary>
    public static Vector2 WorldToMinimap(Vector2 worldPos, Rect worldBounds, Rect miniRect)
    {
        float nx = (worldPos.x - worldBounds.xMin) / worldBounds.width;
        float ny = (worldBounds.yMax - worldPos.y) / worldBounds.height;
        return new Vector2(miniRect.x + nx * miniRect.width, miniRect.y + ny * miniRect.height);
    }
}
