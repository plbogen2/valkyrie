using System.Collections.Generic;
using System.IO;
using Assets.Scripts.Content;
using UnityEngine;
using UnityEngine.UIElements;

public class PuzzleImageWindow
{
    public EventManager.Event eventData;
    QuestData.Puzzle questPuzzle;
    public PuzzleImage puzzle;
    public int previousMoves = 0;
    public Sprite[][] imageSprite;
    public float widthPx = 100f;
    public float heightPx = 100f;

    public PuzzleImageWindow(EventManager.Event e)
    {
        eventData = e;
        Game game = Game.Get();

        questPuzzle = e.qEvent as QuestData.Puzzle;

        if (game.CurrentQuest.puzzle.ContainsKey(questPuzzle.sectionName))
        {
            puzzle = game.CurrentQuest.puzzle[questPuzzle.sectionName] as PuzzleImage;
            previousMoves = puzzle.moves;
        }
        else
        {
            puzzle = new PuzzleImage(questPuzzle.puzzleLevel, questPuzzle.puzzleAltLevel);
        }

        heightPx = 460f / questPuzzle.puzzleAltLevel;
        widthPx = 460f / questPuzzle.puzzleLevel;

        Texture2D newTex;
        if (game.cd.TryGet(questPuzzle.imageType, out PuzzleData puzzleData))
        {
            newTex = ContentData.FileToTexture(puzzleData.image);
        }
        else
        {
            newTex = ContentData.FileToTexture(Path.GetDirectoryName(game.CurrentQuest.qd.questPath) + Path.DirectorySeparatorChar + questPuzzle.imageType);
        }
        if (newTex.width > newTex.height)
        {
            heightPx = heightPx * newTex.height / newTex.width;
        }
        else
        {
            widthPx = widthPx * newTex.width / newTex.height;
        }

        imageSprite = new Sprite[questPuzzle.puzzleLevel][];
        for (int i = 0; i < questPuzzle.puzzleLevel; i++)
        {
            imageSprite[i] = new Sprite[questPuzzle.puzzleAltLevel];
            for (int j = 0; j < questPuzzle.puzzleAltLevel; j++)
            {
                imageSprite[i][j] = Sprite.Create(
                    newTex,
                    new Rect(
                        i * newTex.width / questPuzzle.puzzleLevel,
                        (questPuzzle.puzzleAltLevel - (j + 1)) * newTex.height / questPuzzle.puzzleAltLevel,
                        newTex.width / questPuzzle.puzzleLevel,
                        newTex.height / questPuzzle.puzzleAltLevel),
                    Vector2.zero,
                    1,
                    0,
                    SpriteMeshType.FullRect);
            }
        }

        CreateWindow();
    }

    public void CreateWindow()
    {
        Destroyer.Dialog();
        PuzzleWindowShell.Mount("Tile Jigsaw", out VisualElement body, out VisualElement footer);
        if (body == null) return;

        Game game = Game.Get();
        Font iconFont = game.gameType is MoMGameType ? game.gameType.GetFont() : null;
        bool solved = puzzle.Solved();

        VisualElement centerRow = new VisualElement();
        centerRow.AddToClassList("valk-puzzle-center-row");
        body.Add(centerRow);

        VisualElement board = new VisualElement();
        board.style.width = questPuzzle.puzzleLevel * widthPx;
        board.style.height = questPuzzle.puzzleAltLevel * heightPx;
        board.style.backgroundColor = new Color(0.08f, 0.10f, 0.14f, 1f);
        centerRow.Add(board);

        foreach (KeyValuePair<PuzzleImage.TilePosition, PuzzleImage.TilePosition> kv in puzzle.state)
        {
            DrawTile(board, kv.Key, kv.Value, solved);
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
            (puzzle.moves - previousMoves).ToString()));
        sidebar.Add(PuzzleWindowShell.BuildStatBadge(
            new StringKey("val", "X_COLON", CommonStringKeys.TOTAL_MOVES).Translate(),
            puzzle.moves.ToString()));

        footer.Add(PuzzleWindowShell.BuildFooterButton(CommonStringKeys.CLOSE.Translate(), !solved, false, true, Close));
        footer.Add(PuzzleWindowShell.BuildFooterButton(
            eventData.GetButtons()[0].GetLabel().Translate(),
            solved,
            solved,
            false,
            Finished));
    }

    private void DrawTile(VisualElement board, PuzzleImage.TilePosition screenPos, PuzzleImage.TilePosition imgPos, bool solved)
    {
        VisualElement tile = new VisualElement();
        tile.style.position = Position.Absolute;
        float baseLeft = screenPos.x * widthPx;
        float baseTop = screenPos.y * heightPx;
        tile.style.left = baseLeft;
        tile.style.top = baseTop;
        tile.style.width = widthPx;
        tile.style.height = heightPx;
        tile.style.backgroundImage = new StyleBackground(imageSprite[imgPos.x][imgPos.y]);

        if (questPuzzle.imageType.Length > 0 && !solved && !questPuzzle.fadeSpeed.Equals("instant"))
        {
            float speed = questPuzzle.fadeSpeed.Equals("slow") ? 0.5f : 1f;
            float alpha = 0f;
            tile.style.opacity = 0f;
            tile.schedule.Execute(() =>
            {
                alpha = Mathf.Min(1f, alpha + 0.04f * speed);
                tile.style.opacity = alpha;
            }).Every(30).Until(() => alpha >= 1f);
        }

        if (!solved)
        {
            bool dragging = false;
            Vector2 pointerStart = Vector2.zero;

            tile.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button != 0) return;
                dragging = true;
                pointerStart = evt.position;
                tile.BringToFront();
                tile.CapturePointer(evt.pointerId);
                evt.StopPropagation();
            });

            tile.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (!dragging) return;
                float xDiff = evt.position.x - pointerStart.x;
                float yDiff = evt.position.y - pointerStart.y;

                if (screenPos.x == 0 && xDiff < 0) xDiff = 0;
                if (screenPos.y == 0 && yDiff < 0) yDiff = 0;
                if (screenPos.x == questPuzzle.puzzleLevel - 1 && xDiff > 0) xDiff = 0;
                if (screenPos.y == questPuzzle.puzzleAltLevel - 1 && yDiff > 0) yDiff = 0;

                xDiff = Mathf.Clamp(xDiff, -widthPx, widthPx);
                yDiff = Mathf.Clamp(yDiff, -heightPx, heightPx);

                if (Mathf.Abs(yDiff) > Mathf.Abs(xDiff)) xDiff = 0;
                else yDiff = 0;

                tile.style.left = baseLeft + xDiff;
                tile.style.top = baseTop + yDiff;
            });

            tile.RegisterCallback<PointerUpEvent>(evt =>
            {
                if (!dragging) return;
                dragging = false;
                if (tile.HasPointerCapture(evt.pointerId)) tile.ReleasePointer(evt.pointerId);

                float xDiff = tile.resolvedStyle.left - baseLeft;
                float yDiff = tile.resolvedStyle.top - baseTop;
                int xShift = Mathf.RoundToInt(xDiff / widthPx);
                int yShift = Mathf.RoundToInt(yDiff / heightPx);

                if (xShift != 0 || yShift != 0)
                {
                    puzzle.moves++;
                    PuzzleImage.TilePosition swap = null;
                    foreach (KeyValuePair<PuzzleImage.TilePosition, PuzzleImage.TilePosition> kv in puzzle.state)
                    {
                        if (kv.Key.x == screenPos.x + xShift && kv.Key.y == screenPos.y + yShift)
                        {
                            swap = kv.Key;
                            break;
                        }
                    }
                    if (swap != null)
                    {
                        swap.x = screenPos.x;
                        swap.y = screenPos.y;
                        screenPos.x += xShift;
                        screenPos.y += yShift;
                    }
                    CreateWindow();
                }
                else
                {
                    tile.style.left = baseLeft;
                    tile.style.top = baseTop;
                }
            });
        }

        board.Add(tile);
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
