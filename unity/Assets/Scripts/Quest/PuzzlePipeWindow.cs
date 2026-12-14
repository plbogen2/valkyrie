using Assets.Scripts.Content;
using UnityEngine;
using UnityEngine.UIElements;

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

    public void CreateWindow()
    {
        Destroyer.Dialog();
        PuzzleWindowShell.Mount("Runic Conduit", out VisualElement body, out VisualElement footer);
        if (body == null) return;

        bool solved = puzzle.Solved();
        bool[] connected = puzzle.GetConnectedCells();

        Label hint = new Label(solved ? "Conduit complete! Power flows from IN to OUT." : "Click tiles to rotate conduits and connect IN to OUT");
        hint.AddToClassList("valk-puzzle-hint");
        if (solved) hint.AddToClassList("valk-puzzle-hint--solved");
        body.Add(hint);

        VisualElement boardRow = new VisualElement();
        boardRow.AddToClassList("valk-puzzle-center-row");
        body.Add(boardRow);

        Label inBadge = new Label("IN ▶");
        inBadge.AddToClassList("valk-puzzle-badge");
        inBadge.style.alignSelf = Align.FlexStart;
        inBadge.style.marginTop = 28;
        inBadge.style.marginRight = 14;
        boardRow.Add(inBadge);

        float cellSize = puzzle.size <= 3 ? 128f : 104f;
        float gridSpan = puzzle.size * cellSize;

        VisualElement boardFrame = new VisualElement();
        boardFrame.style.width = gridSpan + 12f;
        boardFrame.style.height = gridSpan + 12f;
        boardFrame.style.paddingLeft = 4f;
        boardFrame.style.paddingTop = 4f;
        boardFrame.style.backgroundColor = new Color(0.08f, 0.10f, 0.14f, 1f);
        boardFrame.style.borderTopWidth = 2;
        boardFrame.style.borderBottomWidth = 2;
        boardFrame.style.borderLeftWidth = 2;
        boardFrame.style.borderRightWidth = 2;
        Color frameCol = solved ? new Color(0.28f, 0.85f, 0.42f, 1f) : new Color(0.42f, 0.35f, 0.21f, 1f);
        boardFrame.style.borderTopColor = frameCol;
        boardFrame.style.borderBottomColor = frameCol;
        boardFrame.style.borderLeftColor = frameCol;
        boardFrame.style.borderRightColor = frameCol;
        boardRow.Add(boardFrame);

        Color unlitConduit = new Color(0.42f, 0.40f, 0.36f, 0.95f);
        Color accentCol = new Color(0.90f, 0.78f, 0.48f, 1f);
        Color solvedCol = new Color(0.28f, 0.85f, 0.42f, 1f);
        float armThick = cellSize * 0.22f;
        float hubSize = cellSize * 0.34f;
        float halfCell = cellSize * 0.5f;
        Sprite stoneSprite = PuzzleTextures.GetStoneTileSprite();
        Sprite barSprite = PuzzleTextures.GetBevelBarSprite();

        for (int r = 0; r < puzzle.size; r++)
        {
            VisualElement rowEl = new VisualElement();
            rowEl.style.flexDirection = FlexDirection.Row;
            boardFrame.Add(rowEl);

            for (int c = 0; c < puzzle.size; c++)
            {
                int rr = r;
                int cc = c;
                int idx = r * puzzle.size + c;
                int mask = puzzle.GetEffectiveMask(r, c);
                bool lit = connected[idx];
                Color col = solved ? solvedCol : (lit ? accentCol : unlitConduit);

                Button tile = new Button(() =>
                {
                    if (solved) return;
                    puzzle.Rotate(rr, cc);
                    CreateWindow();
                });
                tile.style.width = cellSize - 4f;
                tile.style.height = cellSize - 4f;
                tile.style.marginRight = 4f;
                tile.style.marginBottom = 4f;
                tile.style.paddingLeft = 0;
                tile.style.paddingRight = 0;
                tile.style.paddingTop = 0;
                tile.style.paddingBottom = 0;
                if (stoneSprite != null) tile.style.backgroundImage = new StyleBackground(stoneSprite);
                tile.style.unityBackgroundImageTintColor = lit ? Color.white : new Color(0.75f, 0.75f, 0.75f, 1f);
                tile.style.borderTopWidth = 2;
                tile.style.borderBottomWidth = 2;
                tile.style.borderLeftWidth = 2;
                tile.style.borderRightWidth = 2;
                Color tileBorder = lit ? col : new Color(0.35f, 0.32f, 0.26f, 1f);
                tile.style.borderTopColor = tileBorder;
                tile.style.borderBottomColor = tileBorder;
                tile.style.borderLeftColor = tileBorder;
                tile.style.borderRightColor = tileBorder;

                if ((mask & PuzzlePipe.N) != 0) AddBar(tile, halfCell - armThick * 0.5f - 2f, 0f, armThick, halfCell, col, barSprite);
                if ((mask & PuzzlePipe.S) != 0) AddBar(tile, halfCell - armThick * 0.5f - 2f, halfCell - 2f, armThick, halfCell, col, barSprite);
                if ((mask & PuzzlePipe.W) != 0) AddBar(tile, 0f, halfCell - armThick * 0.5f - 2f, halfCell, armThick, col, barSprite);
                if ((mask & PuzzlePipe.E) != 0) AddBar(tile, halfCell - 2f, halfCell - armThick * 0.5f - 2f, halfCell, armThick, col, barSprite);
                AddBar(tile, halfCell - hubSize * 0.5f - 2f, halfCell - hubSize * 0.5f - 2f, hubSize, hubSize, col, barSprite);

                rowEl.Add(tile);
            }
        }

        Label outBadge = new Label("▶ OUT");
        outBadge.AddToClassList("valk-puzzle-badge");
        outBadge.style.alignSelf = Align.FlexEnd;
        outBadge.style.marginBottom = 28;
        outBadge.style.marginLeft = 14;
        if (solved) outBadge.style.color = solvedCol;
        boardRow.Add(outBadge);

        if (!solved)
        {
            footer.Add(PuzzleWindowShell.BuildFooterButton(CommonStringKeys.RESET.Translate(), true, false, false, () =>
            {
                Game.Get().CurrentQuest.puzzle[questPuzzle.sectionName] = new PuzzlePipe(questPuzzle.puzzleLevel);
                new PuzzlePipeWindow(eventData);
            }));
        }

        footer.Add(PuzzleWindowShell.BuildFooterButton(
            solved ? CommonStringKeys.FINISHED.Translate() : CommonStringKeys.CLOSE.Translate(),
            true,
            solved,
            !solved,
            () => Finish(solved)));
    }

    private static void AddBar(VisualElement parent, float x, float y, float w, float h, Color col, Sprite barSprite)
    {
        VisualElement bar = new VisualElement();
        bar.pickingMode = PickingMode.Ignore;
        bar.style.position = Position.Absolute;
        bar.style.left = x;
        bar.style.top = y;
        bar.style.width = w;
        bar.style.height = h;
        if (barSprite != null)
        {
            bar.style.backgroundImage = new StyleBackground(barSprite);
            bar.style.unityBackgroundImageTintColor = col;
        }
        else
        {
            bar.style.backgroundColor = col;
        }
        parent.Add(bar);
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
