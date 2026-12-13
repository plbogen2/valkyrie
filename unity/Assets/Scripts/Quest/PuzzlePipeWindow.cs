using UnityEngine;
using Assets.Scripts.Content;
using Assets.Scripts.UI;

/// <summary>Interactive dialog window for PuzzlePipe.</summary>
public class PuzzlePipeWindow
{
    public EventManager.Event eventData;
    private readonly QuestData.Puzzle questPuzzle;
    public readonly PuzzlePipe puzzle;

    public PuzzlePipeWindow(EventManager.Event e)
    {
        eventData = e;
        Game game = Game.Get();
        questPuzzle = e.qEvent as QuestData.Puzzle;

        if (game.CurrentQuest.puzzle.ContainsKey(questPuzzle.sectionName))
        {
            puzzle = game.CurrentQuest.puzzle[questPuzzle.sectionName] as PuzzlePipe;
        }
        else
        {
            puzzle = new PuzzlePipe(questPuzzle.puzzleLevel);
            game.CurrentQuest.puzzle.Add(questPuzzle.sectionName, puzzle);
        }

        CreateWindow();
    }

    private static string MaskGlyph(int mask)
    {
        switch (mask)
        {
            case PuzzlePipe.N | PuzzlePipe.S: return "┃";
            case PuzzlePipe.E | PuzzlePipe.W: return "━";
            case PuzzlePipe.S | PuzzlePipe.E: return "┏";
            case PuzzlePipe.S | PuzzlePipe.W: return "┓";
            case PuzzlePipe.N | PuzzlePipe.E: return "┗";
            case PuzzlePipe.N | PuzzlePipe.W: return "┛";
            case PuzzlePipe.N | PuzzlePipe.E | PuzzlePipe.S: return "┣";
            case PuzzlePipe.N | PuzzlePipe.W | PuzzlePipe.S: return "┫";
            case PuzzlePipe.E | PuzzlePipe.S | PuzzlePipe.W: return "┳";
            case PuzzlePipe.N | PuzzlePipe.E | PuzzlePipe.W: return "┻";
            case PuzzlePipe.N | PuzzlePipe.E | PuzzlePipe.S | PuzzlePipe.W: return "╋";
            default: return "┼";
        }
    }

    public void CreateWindow()
    {
        Destroyer.Dialog();
        UIThemePalette theme = UITheme.Current;
        Assets.Scripts.UI.Widgets.UIWidgets.Panel(UIScaler.GetHCenter(-15.5f), 0.5f, 31f, 26.5f, "Runic Conduit");

        bool solved = puzzle.Solved();
        bool[] connected = puzzle.GetConnectedCells();

        UIElement hint = new UIElement();
        hint.SetLocation(UIScaler.GetHCenter(-13.5f), 2.1f, 27f, 1.4f);
        hint.SetText(
            solved ? "Conduit complete! Power flows from IN to OUT." : "Click tiles to rotate conduits and connect IN to OUT",
            solved ? theme.PositiveInk : theme.MutedInk);
        hint.SetBGColor(Color.clear);
        hint.SetFontSize(UIScaler.GetSmallFont());

        float cellSize = puzzle.size <= 3 ? 4.2f : 3.4f;
        float gridSpan = puzzle.size * cellSize;
        float startX = UIScaler.GetHCenter(-gridSpan / 2f);
        float startY = 4.8f;

        // Outer frame around conduit board
        UIElement boardFrame = new UIElement();
        boardFrame.SetLocation(startX - 0.5f, startY - 0.5f, gridSpan + 1.0f, gridSpan + 1.0f);
        boardFrame.SetBGColor(theme.Surface);
        new UIElementBorder(boardFrame, solved ? theme.PositiveInk : theme.BorderDefault);

        // Source (IN) and Sink (OUT) markers
        UIElement inBadge = new UIElement();
        inBadge.SetLocation(startX - 3.6f, startY + cellSize * 0.5f - 0.8f, 3.0f, 1.6f);
        inBadge.SetText("IN ▶", theme.Accent);
        inBadge.SetBGColor(theme.Elevated);
        inBadge.SetFontSize(UIScaler.GetSmallFont());
        new UIElementBorder(inBadge, theme.Accent);

        UIElement outBadge = new UIElement();
        outBadge.SetLocation(startX + gridSpan + 0.6f, startY + (puzzle.size - 0.5f) * cellSize - 0.8f, 3.4f, 1.6f);
        outBadge.SetText("▶ OUT", solved ? theme.PositiveInk : theme.MutedInk);
        outBadge.SetBGColor(theme.Elevated);
        outBadge.SetFontSize(UIScaler.GetSmallFont());
        new UIElementBorder(outBadge, solved ? theme.PositiveInk : theme.BorderDefault);

        Color unlitConduit = new Color(0.42f, 0.40f, 0.36f, 0.95f);
        float armThick = cellSize * 0.22f;
        float hubSize = cellSize * 0.34f;
        float halfCell = cellSize * 0.5f;

        for (int r = 0; r < puzzle.size; r++)
        {
            for (int c = 0; c < puzzle.size; c++)
            {
                int rr = r;
                int cc = c;
                int idx = r * puzzle.size + c;
                int mask = puzzle.GetEffectiveMask(r, c);
                bool lit = connected[idx];
                Color col = solved ? theme.PositiveInk : (lit ? theme.Accent : unlitConduit);
                float tx = startX + c * cellSize;
                float ty = startY + r * cellSize;

                UIElement tileBg = new UIElement();
                tileBg.SetLocation(tx + 0.06f, ty + 0.06f, cellSize - 0.12f, cellSize - 0.12f);
                tileBg.SetImage(PuzzleTextures.GetStoneTileSprite(), sliced: true);
                tileBg.SetBGColor(lit ? theme.Elevated : new Color(theme.Surface.r * 0.85f, theme.Surface.g * 0.85f, theme.Surface.b * 0.85f, 0.98f));
                new UIElementBorder(tileBg, lit ? col : theme.BorderDefault);

                // Draw conduit arms + center node
                if ((mask & PuzzlePipe.N) != 0) DrawBar(tx + halfCell - armThick * 0.5f, ty + 0.06f, armThick, halfCell - 0.06f, col);
                if ((mask & PuzzlePipe.S) != 0) DrawBar(tx + halfCell - armThick * 0.5f, ty + halfCell, armThick, halfCell - 0.06f, col);
                if ((mask & PuzzlePipe.W) != 0) DrawBar(tx + 0.06f, ty + halfCell - armThick * 0.5f, halfCell - 0.06f, armThick, col);
                if ((mask & PuzzlePipe.E) != 0) DrawBar(tx + halfCell, ty + halfCell - armThick * 0.5f, halfCell - 0.06f, armThick, col);
                DrawBar(tx + halfCell - hubSize * 0.5f, ty + halfCell - hubSize * 0.5f, hubSize, hubSize, col);

                if (!solved)
                {
                    UIElement hit = new UIElement();
                    hit.SetLocation(tx, ty, cellSize, cellSize);
                    hit.SetBGColor(Color.clear);
                    hit.SetButton(delegate { puzzle.Rotate(rr, cc); CreateWindow(); });
                }
            }
        }

        if (!solved)
        {
            Assets.Scripts.UI.Widgets.UIWidgets.Button(
                UIScaler.GetHCenter(-9.0f),
                22.8f,
                8.0f,
                2.0f,
                CommonStringKeys.RESET.Translate(),
                delegate
                {
                    Game.Get().CurrentQuest.puzzle[questPuzzle.sectionName] = new PuzzlePipe(questPuzzle.puzzleLevel);
                    new PuzzlePipeWindow(eventData);
                },
                Assets.Scripts.UI.Widgets.UIWidgetButtonStyle.Secondary);
        }

        Assets.Scripts.UI.Widgets.UIWidgets.Button(
            solved ? UIScaler.GetHCenter(-4.5f) : UIScaler.GetHCenter(0.5f),
            22.8f,
            8.5f,
            2.0f,
            solved ? CommonStringKeys.FINISHED.Translate() : CommonStringKeys.CLOSE.Translate(),
            delegate { Finish(solved); },
            solved ? Assets.Scripts.UI.Widgets.UIWidgetButtonStyle.Primary : Assets.Scripts.UI.Widgets.UIWidgetButtonStyle.Destructive);
    }

    private static void DrawBar(float x, float y, float w, float h, Color col)
    {
        UIElement bar = new UIElement();
        bar.SetLocation(x, y, w, h);
        bar.SetImage(PuzzleTextures.GetBevelBarSprite(), sliced: true);
        bar.SetBGColor(col);
    }

    private void Finish(bool solved)
    {
        Destroyer.Dialog();
        Game game = Game.Get();
        if (solved)
        {
            game.CurrentQuest.puzzle.Remove(questPuzzle.sectionName);
            game.CurrentQuest.eManager.EndEvent();
        }
        else
        {
            game.CurrentQuest.eManager.currentEvent = null;
            game.CurrentQuest.eManager.TriggerEvent();
        }
    }
}
