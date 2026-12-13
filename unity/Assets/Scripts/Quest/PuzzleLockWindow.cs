using UnityEngine;
using Assets.Scripts.Content;
using Assets.Scripts.UI;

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
        UIThemePalette theme = UITheme.Current;
        Assets.Scripts.UI.Widgets.UIWidgets.Panel(UIScaler.GetHCenter(-15.5f), 0.5f, 31f, 26.5f, "Lockbox Puzzle");

        UIElement hint = new UIElement();
        hint.SetLocation(UIScaler.GetHCenter(-13.5f), 2.1f, 27f, 1.4f);
        hint.SetText("Slide tumblers to free the gold key to the ▶ exit", theme.MutedInk);
        hint.SetBGColor(Color.clear);
        hint.SetFontSize(UIScaler.GetSmallFont());

        bool solved = puzzle.Solved();
        float cell = 2.05f;
        float gridSize = PuzzleLock.GridSize * cell;
        float framePad = 1.72f;
        float startX = UIScaler.GetHCenter(-gridSize / 2f);
        float startY = 5.4f;

        // Draw 6x6 lockbox board texture & exit keyhole marker
        UIElement gridBg = new UIElement();
        gridBg.SetLocation(startX - framePad, startY - framePad, gridSize + framePad * 2f, gridSize + framePad * 2f);
        Texture2D boardTex = Resources.Load<Texture2D>("Sprites/PuzzleLock/lock_board");
        if (boardTex != null)
        {
            gridBg.SetImage(boardTex);
        }
        else
        {
            gridBg.SetBGColor(theme.Surface);
            new UIElementBorder(gridBg, theme.BorderDefault);
        }

        UIElement exitMarker = new UIElement();
        exitMarker.SetLocation(startX + gridSize + 0.15f, startY + PuzzleLock.ExitRow * cell + 0.15f, 1.2f, cell - 0.3f);
        exitMarker.SetText("▶", solved ? theme.PositiveInk : theme.Accent);
        exitMarker.SetBGColor(theme.Elevated);
        new UIElementBorder(exitMarker, solved ? theme.PositiveInk : theme.BorderActive);

        Texture2D keyTex = Resources.Load<Texture2D>("Sprites/PuzzleLock/lock_key");
        Texture2D hTex = Resources.Load<Texture2D>("Sprites/PuzzleLock/lock_tumbler_h");
        Texture2D vTex = Resources.Load<Texture2D>("Sprites/PuzzleLock/lock_tumbler_v");
        Sprite keySprite = keyTex != null ? Sprite.Create(keyTex, new Rect(0, 0, keyTex.width, keyTex.height), new Vector2(0.5f, 0.5f), 280f, 0, SpriteMeshType.FullRect, new Vector4(180f, 80f, 180f, 80f)) : null;
        Sprite hSprite = hTex != null ? Sprite.Create(hTex, new Rect(75f, 249f, 1194f, 258f), new Vector2(0.5f, 0.5f), 220f, 0, SpriteMeshType.FullRect, new Vector4(160f, 40f, 160f, 40f)) : null;
        Sprite vSprite = vTex != null ? Sprite.Create(vTex, new Rect(0, 0, vTex.width, vTex.height), new Vector2(0.5f, 0.5f), 280f, 0, SpriteMeshType.FullRect, new Vector4(80f, 180f, 80f, 180f)) : null;

        for (int i = 0; i < puzzle.blocks.Count; i++)
        {
            int idx = i;
            PuzzleLock.Block b = puzzle.blocks[i];
            float pad = 0.08f;
            float bx = startX + b.x * cell + pad;
            float by = startY + b.y * cell + pad;
            float bw = (b.horizontal ? b.len : 1) * cell - pad * 2f;
            float bh = (b.horizontal ? 1 : b.len) * cell - pad * 2f;
            Color col = (i == 0) ? (solved ? Color.green : new Color(0.95f, 0.78f, 0.3f)) : new Color(0.65f, 0.72f, 0.8f);

            UIElement ui = new UIElement();
            ui.SetLocation(bx, by, bw, bh);
            Sprite bSprite = (i == 0) ? keySprite : (b.horizontal ? hSprite : vSprite);
            if (bSprite != null)
            {
                ui.SetImage(bSprite, sliced: true);
                if (i == 0 && solved) ui.SetBGColor(new Color(0.65f, 1f, 0.65f, 1f));
            }
            else
            {
                ui.SetBGColor(new Color(col.r * 0.35f, col.g * 0.35f, col.b * 0.35f, 0.9f));
                ui.SetText(i == 0 ? "KEY" : (b.horizontal ? "◄►" : "▲▼"), col);
                new UIElementBorder(ui, col);
            }

            if (!solved)
            {
                // Left/top half slides -1 (fallback +1); right/bottom half slides +1 (fallback -1)
                UIElement negHalf = new UIElement();
                negHalf.SetLocation(bx, by, b.horizontal ? bw * 0.5f : bw, b.horizontal ? bh : bh * 0.5f);
                negHalf.SetBGColor(Color.clear);
                negHalf.SetButton(delegate
                {
                    if (!puzzle.MoveBlock(idx, -1)) puzzle.MoveBlock(idx, 1);
                    CreateWindow();
                });

                UIElement posHalf = new UIElement();
                posHalf.SetLocation(
                    b.horizontal ? bx + bw * 0.5f : bx,
                    b.horizontal ? by : by + bh * 0.5f,
                    b.horizontal ? bw * 0.5f : bw,
                    b.horizontal ? bh : bh * 0.5f);
                posHalf.SetBGColor(Color.clear);
                posHalf.SetButton(delegate
                {
                    if (!puzzle.MoveBlock(idx, 1)) puzzle.MoveBlock(idx, -1);
                    CreateWindow();
                });
            }
        }

        if (!solved)
        {
            Assets.Scripts.UI.Widgets.UIWidgets.Button(
                UIScaler.GetHCenter(-9.0f),
                21.2f,
                8.0f,
                2.0f,
                CommonStringKeys.RESET.Translate(),
                delegate
                {
                    Game.Get().CurrentQuest.puzzle[questPuzzle.sectionName] = new PuzzleLock(questPuzzle.puzzleLevel);
                    new PuzzleLockWindow(eventData);
                },
                Assets.Scripts.UI.Widgets.UIWidgetButtonStyle.Secondary);
        }

        Assets.Scripts.UI.Widgets.UIWidgets.Button(
            solved ? UIScaler.GetHCenter(-4.5f) : UIScaler.GetHCenter(0.5f),
            21.2f,
            8.5f,
            2.0f,
            solved ? CommonStringKeys.FINISHED.Translate() : CommonStringKeys.CLOSE.Translate(),
            delegate { Finish(solved); },
            solved ? Assets.Scripts.UI.Widgets.UIWidgetButtonStyle.Primary : Assets.Scripts.UI.Widgets.UIWidgetButtonStyle.Destructive);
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
