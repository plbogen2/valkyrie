using Assets.Scripts.Content;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>Interactive dialog window for PuzzleLock.</summary>
public class PuzzleLockWindow
{
    public EventManager.Event eventData;
    private readonly QuestData.Puzzle questPuzzle;
    public readonly PuzzleLock puzzle;

    public PuzzleLockWindow(EventManager.Event e)
    {
        eventData = e;
        Game game = Game.Get();
        questPuzzle = e.qEvent as QuestData.Puzzle;

        if (game.CurrentQuest.puzzle.ContainsKey(questPuzzle.sectionName))
        {
            puzzle = game.CurrentQuest.puzzle[questPuzzle.sectionName] as PuzzleLock;
        }
        else
        {
            puzzle = new PuzzleLock(questPuzzle.puzzleLevel);
            game.CurrentQuest.puzzle.Add(questPuzzle.sectionName, puzzle);
        }

        CreateWindow();
    }

    public void CreateWindow()
    {
        Destroyer.Dialog();
        PuzzleWindowShell.Mount("Lockbox Puzzle", out VisualElement body, out VisualElement footer);
        if (body == null) return;

        bool solved = puzzle.Solved();
        Label hint = new Label("Slide tumblers to free the gold key to the ▶ exit");
        hint.AddToClassList("valk-puzzle-hint");
        if (solved) hint.AddToClassList("valk-puzzle-hint--solved");
        body.Add(hint);

        const float cell = 64f;
        const float gridSize = PuzzleLock.GridSize * cell;
        const float framePad = 48f;

        VisualElement boardRow = new VisualElement();
        boardRow.AddToClassList("valk-puzzle-center-row");
        body.Add(boardRow);

        VisualElement boardWrap = new VisualElement();
        boardWrap.style.width = gridSize + framePad * 2f;
        boardWrap.style.height = gridSize + framePad * 2f;
        boardWrap.style.backgroundColor = new Color(0.08f, 0.10f, 0.14f, 1f);
        boardWrap.style.borderTopWidth = 2;
        boardWrap.style.borderBottomWidth = 2;
        boardWrap.style.borderLeftWidth = 2;
        boardWrap.style.borderRightWidth = 2;
        Color borderCol = new Color(0.42f, 0.35f, 0.21f, 1f);
        boardWrap.style.borderTopColor = borderCol;
        boardWrap.style.borderBottomColor = borderCol;
        boardWrap.style.borderLeftColor = borderCol;
        boardWrap.style.borderRightColor = borderCol;
        Texture2D boardTex = Resources.Load<Texture2D>("Sprites/PuzzleLock/lock_board");
        if (boardTex != null) boardWrap.style.backgroundImage = new StyleBackground(boardTex);
        boardRow.Add(boardWrap);

        Label exitMarker = new Label("▶");
        exitMarker.AddToClassList("valk-puzzle-badge");
        exitMarker.style.position = Position.Absolute;
        exitMarker.style.left = framePad + gridSize + 6f;
        exitMarker.style.top = framePad + PuzzleLock.ExitRow * cell + 6f;
        exitMarker.style.width = 36f;
        exitMarker.style.height = cell - 12f;
        if (solved) exitMarker.style.color = new Color(0.28f, 0.85f, 0.42f, 1f);
        boardWrap.Add(exitMarker);

        Texture2D keyTex = Resources.Load<Texture2D>("Sprites/PuzzleLock/lock_key");
        Texture2D hTex = Resources.Load<Texture2D>("Sprites/PuzzleLock/lock_tumbler_h");
        Texture2D vTex = Resources.Load<Texture2D>("Sprites/PuzzleLock/lock_tumbler_v");
        Sprite hSprite = hTex != null ? Sprite.Create(hTex, new Rect(75f, 249f, 1194f, 258f), new Vector2(0.5f, 0.5f), 220f) : null;

        for (int i = 0; i < puzzle.blocks.Count; i++)
        {
            int idx = i;
            PuzzleLock.Block b = puzzle.blocks[i];
            const float pad = 2f;
            float bx = framePad + b.x * cell + pad;
            float by = framePad + b.y * cell + pad;
            float bw = (b.horizontal ? b.len : 1) * cell - pad * 2f;
            float bh = (b.horizontal ? 1 : b.len) * cell - pad * 2f;

            VisualElement blockEl = new VisualElement();
            blockEl.style.position = Position.Absolute;
            blockEl.style.left = bx;
            blockEl.style.top = by;
            blockEl.style.width = bw;
            blockEl.style.height = bh;
            blockEl.style.flexDirection = b.horizontal ? FlexDirection.Row : FlexDirection.Column;

            if (i == 0 && keyTex != null)
            {
                blockEl.style.backgroundImage = new StyleBackground(keyTex);
                if (solved) blockEl.style.unityBackgroundImageTintColor = new Color(0.65f, 1f, 0.65f, 1f);
            }
            else if (b.horizontal && hSprite != null)
            {
                blockEl.style.backgroundImage = new StyleBackground(hSprite);
            }
            else if (!b.horizontal && vTex != null)
            {
                blockEl.style.backgroundImage = new StyleBackground(vTex);
            }
            else
            {
                Color col = (i == 0) ? (solved ? Color.green : new Color(0.95f, 0.78f, 0.3f)) : new Color(0.65f, 0.72f, 0.8f);
                blockEl.style.backgroundColor = new Color(col.r * 0.35f, col.g * 0.35f, col.b * 0.35f, 0.9f);
            }

            if (!solved)
            {
                Button negHalf = new Button(() =>
                {
                    if (!puzzle.MoveBlock(idx, -1)) puzzle.MoveBlock(idx, 1);
                    CreateWindow();
                });
                negHalf.style.flexGrow = 1;
                negHalf.style.backgroundColor = Color.clear;
                negHalf.style.borderTopWidth = 0;
                negHalf.style.borderBottomWidth = 0;
                negHalf.style.borderLeftWidth = 0;
                negHalf.style.borderRightWidth = 0;
                blockEl.Add(negHalf);

                Button posHalf = new Button(() =>
                {
                    if (!puzzle.MoveBlock(idx, 1)) puzzle.MoveBlock(idx, -1);
                    CreateWindow();
                });
                posHalf.style.flexGrow = 1;
                posHalf.style.backgroundColor = Color.clear;
                posHalf.style.borderTopWidth = 0;
                posHalf.style.borderBottomWidth = 0;
                posHalf.style.borderLeftWidth = 0;
                posHalf.style.borderRightWidth = 0;
                blockEl.Add(posHalf);
            }

            boardWrap.Add(blockEl);
        }

        if (!solved)
        {
            footer.Add(PuzzleWindowShell.BuildFooterButton(CommonStringKeys.RESET.Translate(), true, false, false, () =>
            {
                Game.Get().CurrentQuest.puzzle[questPuzzle.sectionName] = new PuzzleLock(questPuzzle.puzzleLevel);
                new PuzzleLockWindow(eventData);
            }));
        }

        footer.Add(PuzzleWindowShell.BuildFooterButton(
            solved ? CommonStringKeys.FINISHED.Translate() : CommonStringKeys.CLOSE.Translate(),
            true,
            solved,
            !solved,
            () => Finish(solved)));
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
