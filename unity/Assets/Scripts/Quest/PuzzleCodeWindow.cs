using System.Collections.Generic;
using Assets.Scripts.Content;
using UnityEngine;
using UnityEngine.UIElements;

public class PuzzleCodeWindow
{
    private readonly StringKey PUZZLE_GUESS = new StringKey("val", "PUZZLE_GUESS");
    private readonly StringKey ICON_SUCCESS_RESULT = new StringKey("val", "ICON_SUCCESS_RESULT");
    private readonly StringKey ICON_INVESTIGATION_RESULT = new StringKey("val", "ICON_INVESTIGATION_RESULT");

    public EventManager.Event eventData;
    QuestData.Puzzle questPuzzle;
    public PuzzleCode puzzle;
    public List<int> guess;
    public int previousMoves = 0;
    public List<ButtonInfo> buttons;

    public PuzzleCodeWindow(EventManager.Event e)
    {
        eventData = e;
        Game game = Game.Get();

        guess = new List<int>();
        questPuzzle = e.qEvent as QuestData.Puzzle;
        buttons = GetButtons();

        if (game.CurrentQuest.puzzle.ContainsKey(questPuzzle.sectionName))
        {
            puzzle = game.CurrentQuest.puzzle[questPuzzle.sectionName] as PuzzleCode;
            previousMoves = puzzle.guess.Count;
        }
        else
        {
            puzzle = new PuzzleCode(questPuzzle.puzzleLevel, questPuzzle.puzzleAltLevel, questPuzzle.puzzleSolution);
        }

        CreateWindow();
    }

    public void CreateWindow()
    {
        Destroyer.Dialog();
        PuzzleWindowShell.Mount("Cipher Lock", out VisualElement body, out VisualElement footer);
        if (body == null) return;

        Game game = Game.Get();
        Font iconFont = game.gameType is MoMGameType ? game.gameType.GetFont() : null;

        VisualElement topRow = new VisualElement();
        topRow.AddToClassList("valk-puzzle-code-top");
        body.Add(topRow);

        VisualElement symGrid = new VisualElement();
        symGrid.AddToClassList("valk-puzzle-sym-grid");
        topRow.Add(symGrid);

        if (!puzzle.Solved())
        {
            VisualElement availRow = new VisualElement();
            availRow.AddToClassList("valk-puzzle-sym-row");
            symGrid.Add(availRow);

            for (int i = 1; i <= questPuzzle.puzzleAltLevel; i++)
            {
                int tmp = i;
                Button btn = new Button(() => GuessAdd(tmp));
                btn.AddToClassList("valk-puzzle-sym-btn");
                ApplyButtonInfo(btn, buttons[i]);
                availRow.Add(btn);
            }

            VisualElement slotsRow = new VisualElement();
            slotsRow.AddToClassList("valk-puzzle-sym-row");
            symGrid.Add(slotsRow);

            for (int i = 1; i <= questPuzzle.puzzleLevel; i++)
            {
                if (guess.Count >= i)
                {
                    int tmp = i - 1;
                    Button slotBtn = new Button(() => GuessRemove(tmp));
                    slotBtn.AddToClassList("valk-puzzle-sym-btn");
                    ApplyButtonInfo(slotBtn, buttons[guess[tmp]]);
                    slotsRow.Add(slotBtn);
                }
                else
                {
                    VisualElement emptySlot = new VisualElement();
                    emptySlot.AddToClassList("valk-puzzle-slot-empty");
                    slotsRow.Add(emptySlot);
                }
            }
        }

        Button guessBtn = new Button(Guess);
        guessBtn.text = PUZZLE_GUESS.Translate();
        guessBtn.AddToClassList("valk-btn");
        guessBtn.AddToClassList("valk-btn-primary");
        guessBtn.SetEnabled(!puzzle.Solved());
        topRow.Add(guessBtn);

        topRow.Add(PuzzleWindowShell.BuildStatBadge(
            new StringKey("val", "X_COLON", CommonStringKeys.SKILL).Translate(),
            EventManager.OutputSymbolReplace(questPuzzle.skill),
            iconFont));

        ScrollView scroll = new ScrollView();
        scroll.AddToClassList("valk-scroll-view");
        scroll.AddToClassList("valk-puzzle-code-scroll");
        body.Add(scroll);

        if (puzzle.guess.Count == 0)
        {
            Label emptyHint = new Label("Select symbols above to fill the slots, then click Guess");
            emptyHint.AddToClassList("valk-puzzle-hint");
            emptyHint.style.marginTop = 120;
            scroll.Add(emptyHint);
        }

        foreach (PuzzleCode.CodeGuess g in puzzle.guess)
        {
            VisualElement row = new VisualElement();
            row.AddToClassList("valk-puzzle-guess-row");

            foreach (int i in g.guess)
            {
                VisualElement tile = new VisualElement();
                tile.AddToClassList("valk-puzzle-sym-btn");
                ApplyButtonInfo(tile, buttons[i]);
                row.Add(tile);
            }

            VisualElement spacer = new VisualElement();
            spacer.style.width = 24;
            row.Add(spacer);

            for (int i = 0; i < g.CorrectSpot(); i++)
            {
                row.Add(BuildFeedbackBadge(ICON_SUCCESS_RESULT.Translate(), new Color(0.28f, 0.85f, 0.42f, 1f), iconFont));
            }
            for (int i = 0; i < g.CorrectType(); i++)
            {
                row.Add(BuildFeedbackBadge(ICON_INVESTIGATION_RESULT.Translate(), new Color(0.92f, 0.76f, 0.35f, 1f), iconFont));
            }

            scroll.Add(row);
        }

        VisualElement statsRow = new VisualElement();
        statsRow.AddToClassList("valk-puzzle-stats-row");
        statsRow.Add(PuzzleWindowShell.BuildStatBadge(
            new StringKey("val", "X_COLON", CommonStringKeys.MOVES).Translate(),
            (puzzle.guess.Count - previousMoves).ToString()));
        statsRow.Add(PuzzleWindowShell.BuildStatBadge(
            new StringKey("val", "X_COLON", CommonStringKeys.TOTAL_MOVES).Translate(),
            puzzle.guess.Count.ToString()));
        body.Add(statsRow);

        footer.Add(PuzzleWindowShell.BuildFooterButton(CommonStringKeys.CLOSE.Translate(), !puzzle.Solved(), false, true, Close));
        footer.Add(PuzzleWindowShell.BuildFooterButton(CommonStringKeys.FINISHED.Translate(), puzzle.Solved(), puzzle.Solved(), false, Finished));
    }

    private static void ApplyButtonInfo(VisualElement el, ButtonInfo info)
    {
        if (info.image != null)
        {
            el.style.backgroundImage = new StyleBackground(info.image);
        }
        else if (el is Button b)
        {
            b.text = info.label.Translate();
        }
        else
        {
            Label lbl = new Label(info.label.Translate());
            lbl.style.unityTextAlign = TextAnchor.MiddleCenter;
            lbl.style.color = Color.black;
            el.Add(lbl);
        }
    }

    private static Label BuildFeedbackBadge(string glyph, Color color, Font font)
    {
        Label lbl = new Label(glyph);
        lbl.AddToClassList("valk-puzzle-feedback-badge");
        lbl.style.color = color;
        lbl.style.borderTopColor = color;
        lbl.style.borderBottomColor = color;
        lbl.style.borderLeftColor = color;
        lbl.style.borderRightColor = color;
        if (font != null) lbl.style.unityFontDefinition = FontDefinition.FromFont(font);
        return lbl;
    }

    public void GuessAdd(int symbolType)
    {
        if (guess.Count >= questPuzzle.puzzleLevel) return;
        guess.Add(symbolType);
        CreateWindow();
    }

    public void GuessRemove(int symbolPos)
    {
        guess.RemoveAt(symbolPos);
        CreateWindow();
    }

    public List<ButtonInfo> GetButtons()
    {
        List<ButtonInfo> list = new List<ButtonInfo>();
        for (int i = 0; i <= questPuzzle.puzzleAltLevel; i++)
        {
            if (questPuzzle.imageType.Equals("symbol"))
            {
                Texture2D dupeTex = Resources.Load("sprites/monster_duplicate_" + i) as Texture2D;
                if (dupeTex != null)
                {
                    list.Add(new ButtonInfo(Sprite.Create(dupeTex, new Rect(0, 0, dupeTex.width, dupeTex.height), Vector2.zero, 1, 0, SpriteMeshType.FullRect)));
                }
                else
                {
                    list.Add(new ButtonInfo(new StringKey(null, i.ToString(), false)));
                }
            }
            else if (questPuzzle.imageType.Equals("element"))
            {
                Texture2D dupeTex = Resources.Load("sprites/element" + i) as Texture2D;
                if (dupeTex != null)
                {
                    list.Add(new ButtonInfo(Sprite.Create(dupeTex, new Rect(0, 0, dupeTex.width, dupeTex.height), Vector2.zero, 1, 0, SpriteMeshType.FullRect)));
                }
                else
                {
                    list.Add(new ButtonInfo(new StringKey(null, i.ToString(), false)));
                }
            }
            else
            {
                list.Add(new ButtonInfo(new StringKey(null, i.ToString(), false)));
            }
        }
        return list;
    }

    public class ButtonInfo
    {
        public Sprite image = null;
        public StringKey label = StringKey.NULL;

        public ButtonInfo(Sprite s) { image = s; }
        public ButtonInfo(StringKey l) { label = l; }
    }

    public void Guess()
    {
        if (guess.Count < questPuzzle.puzzleLevel) return;
        puzzle.AddGuess(guess);
        guess = new List<int>();
        CreateWindow();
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
