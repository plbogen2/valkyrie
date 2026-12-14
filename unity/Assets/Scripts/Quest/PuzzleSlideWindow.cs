using Assets.Scripts.Content;
using UnityEngine;
using UnityEngine.UIElements;

public class PuzzleSlideWindow
{
    public EventManager.Event eventData;
    QuestData.Puzzle questPuzzle;
    public PuzzleSlide puzzle;
    public int lastMoves = 0;

    public PuzzleSlideWindow(EventManager.Event e)
    {
        eventData = e;
        Game game = Game.Get();

        questPuzzle = e.qEvent as QuestData.Puzzle;

        if (game.CurrentQuest.puzzle.ContainsKey(questPuzzle.sectionName))
        {
            puzzle = game.CurrentQuest.puzzle[questPuzzle.sectionName] as PuzzleSlide;
            lastMoves = puzzle.moves;
        }
        else
        {
            puzzle = new PuzzleSlide(questPuzzle.puzzleLevel);
        }

        CreateWindow();
    }

    public void CreateWindow()
    {
        Destroyer.Dialog();
        PuzzleWindowShell.Mount("Sliding Block", out VisualElement body, out VisualElement footer);
        if (body == null) return;

        Game game = Game.Get();
        Font iconFont = game.gameType is MoMGameType ? game.gameType.GetFont() : null;

        VisualElement centerRow = new VisualElement();
        centerRow.AddToClassList("valk-puzzle-center-row");
        body.Add(centerRow);

        const float cell = 84f;
        const float boardSize = cell * 6f;

        VisualElement board = new VisualElement();
        board.style.width = boardSize;
        board.style.height = boardSize;
        board.style.backgroundColor = new Color(0.08f, 0.10f, 0.14f, 1f);
        DrawSlideFrame(board, cell);
        centerRow.Add(board);

        foreach (PuzzleSlide.Block b in puzzle.puzzle)
        {
            CreateBlock(b, board, cell);
        }

        VisualElement sidebar = new VisualElement();
        sidebar.AddToClassList("valk-puzzle-sidebar");
        centerRow.Add(sidebar);

        sidebar.Add(PuzzleWindowShell.BuildStatBadge(
            new StringKey("val", "X_COLON", CommonStringKeys.SKILL).Translate(),
            EventManager.OutputSymbolReplace(questPuzzle.skill),
            iconFont));
        sidebar.Add(PuzzleWindowShell.BuildStatBadge(
            new StringKey("val", "X_COLON", CommonStringKeys.MOVES).Translate(),
            (puzzle.moves - lastMoves).ToString()));
        sidebar.Add(PuzzleWindowShell.BuildStatBadge(
            new StringKey("val", "X_COLON", CommonStringKeys.TOTAL_MOVES).Translate(),
            puzzle.moves.ToString()));

        footer.Add(PuzzleWindowShell.BuildFooterButton(CommonStringKeys.CLOSE.Translate(), !puzzle.Solved(), false, true, Close));
        footer.Add(PuzzleWindowShell.BuildFooterButton(
            eventData.GetButtons()[0].GetLabel().Translate(),
            puzzle.Solved(),
            puzzle.Solved(),
            false,
            Finished));
    }

    private static void DrawSlideFrame(VisualElement board, float cell)
    {
        Color borderCol = new Color(0.55f, 0.43f, 0.20f, 1f);
        const float thick = 3f;

        AddFrameLine(board, -thick, -thick, cell * 6f + thick * 2f, thick, borderCol); // top
        AddFrameLine(board, -thick, cell * 6f, cell * 6f + thick * 2f, thick, borderCol); // bottom
        AddFrameLine(board, -thick, -thick, thick, cell * 6f + thick * 2f, borderCol); // left
        // Right side with exit gap at row 2..3
        AddFrameLine(board, cell * 6f, -thick, thick, cell * 2f + thick, borderCol);
        AddFrameLine(board, cell * 6f, cell * 3f, thick, cell * 3f + thick, borderCol);
    }

    private static void AddFrameLine(VisualElement parent, float x, float y, float w, float h, Color col)
    {
        VisualElement line = new VisualElement();
        line.pickingMode = PickingMode.Ignore;
        line.style.position = Position.Absolute;
        line.style.left = x;
        line.style.top = y;
        line.style.width = w;
        line.style.height = h;
        line.style.backgroundColor = col;
        parent.Add(line);
    }

    private void CreateBlock(PuzzleSlide.Block block, VisualElement board, float cell)
    {
        VisualElement el = new VisualElement();
        el.style.position = Position.Absolute;
        el.style.left = block.xpos * cell + 2f;
        el.style.top = block.ypos * cell + 2f;
        el.style.width = (block.xlen + 1) * cell - 4f;
        el.style.height = (block.ylen + 1) * cell - 4f;

        Color borderCol = block.target ? new Color(0.90f, 0.35f, 0.35f, 1f) : new Color(0.83f, 0.69f, 0.22f, 1f);
        el.style.borderTopWidth = 2;
        el.style.borderBottomWidth = 2;
        el.style.borderLeftWidth = 2;
        el.style.borderRightWidth = 2;
        el.style.borderTopColor = borderCol;
        el.style.borderBottomColor = borderCol;
        el.style.borderLeftColor = borderCol;
        el.style.borderRightColor = borderCol;

        Sprite woodSprite = PuzzleTextures.GetWoodBlockSprite(block.target);
        if (woodSprite != null)
        {
            el.style.backgroundImage = new StyleBackground(woodSprite);
        }
        else
        {
            el.style.backgroundColor = block.target ? new Color(0.55f, 0.16f, 0.16f, 1f) : new Color(0.32f, 0.24f, 0.16f, 1f);
        }

        if (!puzzle.Solved())
        {
            bool dragging = false;
            Vector2 pointerStart = Vector2.zero;
            float baseLeft = block.xpos * cell + 2f;
            float baseTop = block.ypos * cell + 2f;

            el.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button != 0) return;
                dragging = true;
                pointerStart = evt.position;
                el.CapturePointer(evt.pointerId);
                evt.StopPropagation();
            });

            el.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (!dragging) return;
                if (block.rotation)
                {
                    float minY = GetNegativeLimit(block) * cell + 2f;
                    float maxY = GetPositiveLimit(block) * cell + 2f;
                    float nextY = Mathf.Clamp(baseTop + (evt.position.y - pointerStart.y), minY, maxY);
                    el.style.top = nextY;
                }
                else
                {
                    float minX = GetNegativeLimit(block) * cell + 2f;
                    float maxX = GetPositiveLimit(block) * cell + 2f;
                    float nextX = Mathf.Clamp(baseLeft + (evt.position.x - pointerStart.x), minX, maxX);
                    el.style.left = nextX;
                }
            });

            el.RegisterCallback<PointerUpEvent>(evt =>
            {
                if (!dragging) return;
                dragging = false;
                if (el.HasPointerCapture(evt.pointerId)) el.ReleasePointer(evt.pointerId);

                int newX = Mathf.RoundToInt((el.resolvedStyle.left - 2f) / cell);
                int newY = Mathf.RoundToInt((el.resolvedStyle.top - 2f) / cell);
                if (newX != block.xpos || newY != block.ypos)
                {
                    puzzle.moves++;
                    block.xpos = newX;
                    block.ypos = newY;
                }
                CreateWindow();
            });
        }

        board.Add(el);
    }

    private int GetNegativeLimit(PuzzleSlide.Block block)
    {
        int posx = block.xpos;
        int posy = block.ypos;

        do
        {
            if (block.rotation) posy--;
            else posx--;
        } while (PuzzleSlide.Empty(puzzle.puzzle, posx, posy));

        if (block.rotation) return posy + 1;
        if (block.target && posx == 4) return 6;
        return posx + 1;
    }

    private int GetPositiveLimit(PuzzleSlide.Block block)
    {
        int posx = block.xpos;
        int posy = block.ypos;

        if (block.rotation) posy += block.ylen + 1;
        else posx += block.xlen + 1;

        while (PuzzleSlide.Empty(puzzle.puzzle, posx, posy))
        {
            if (block.rotation) posy++;
            else posx++;
        }

        if (block.rotation) return posy - (1 + block.ylen);
        return posx - (1 + block.xlen);
    }

    public void Close()
    {
        Destroyer.Dialog();
        Game game = Game.Get();
        if (game.CurrentQuest.puzzle.ContainsKey(questPuzzle.sectionName))
        {
            game.CurrentQuest.puzzle.Remove(questPuzzle.sectionName);
        }
        game.CurrentQuest.puzzle.Add(questPuzzle.sectionName, puzzle);

        game.CurrentQuest.eManager.currentEvent = null;
        game.CurrentQuest.eManager.TriggerEvent();
    }

    public void Finished()
    {
        Destroyer.Dialog();
        Game game = Game.Get();
        if (game.CurrentQuest.puzzle.ContainsKey(questPuzzle.sectionName))
        {
            game.CurrentQuest.puzzle.Remove(questPuzzle.sectionName);
        }

        game.CurrentQuest.eManager.EndEvent();
    }
}
