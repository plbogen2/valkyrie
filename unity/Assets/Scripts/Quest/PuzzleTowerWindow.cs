using System.Collections.Generic;
using Assets.Scripts.Content;
using UnityEngine;
using UnityEngine.UIElements;

public class PuzzleTowerWindow
{
    public EventManager.Event eventData;
    QuestData.Puzzle questPuzzle;
    public PuzzleTower puzzle;
    public int lastMoves = 0;
    private int selectedTower = -1;

    public PuzzleTowerWindow(EventManager.Event e)
    {
        eventData = e;
        Game game = Game.Get();

        questPuzzle = e.qEvent as QuestData.Puzzle;

        if (game.CurrentQuest.puzzle.ContainsKey(questPuzzle.sectionName))
        {
            puzzle = game.CurrentQuest.puzzle[questPuzzle.sectionName] as PuzzleTower;
            lastMoves = puzzle.moves;
        }
        else
        {
            puzzle = new PuzzleTower(questPuzzle.puzzleLevel);
        }

        CreateWindow();
    }

    public void CreateWindow()
    {
        Destroyer.Dialog();
        PuzzleWindowShell.Mount("Tower of Hanoi", out VisualElement body, out VisualElement footer);
        if (body == null) return;

        Game game = Game.Get();
        Font iconFont = game.gameType is MoMGameType ? game.gameType.GetFont() : null;
        bool solved = puzzle.Solved();

        VisualElement towersRow = new VisualElement();
        towersRow.AddToClassList("valk-puzzle-center-row");
        body.Add(towersRow);

        Sprite stoneSprite = PuzzleTextures.GetStoneTileSprite();
        Sprite diskSprite = PuzzleTextures.GetBrassDiskSprite();

        for (int i = 0; i < puzzle.puzzle.Count; i++)
        {
            int towerIdx = i;
            VisualElement col = new VisualElement();
            col.AddToClassList("valk-puzzle-tower-col");
            if (selectedTower == towerIdx) col.AddToClassList("valk-puzzle-tower-col--active");
            if (stoneSprite != null) col.style.backgroundImage = new StyleBackground(stoneSprite);

            foreach (int size in puzzle.puzzle[i])
            {
                VisualElement disk = new VisualElement();
                disk.pickingMode = PickingMode.Ignore;
                disk.AddToClassList("valk-puzzle-tower-disk");
                disk.style.width = 48f + size * 28f;
                if (diskSprite != null) disk.style.backgroundImage = new StyleBackground(diskSprite);
                else disk.style.backgroundColor = new Color(0.75f, 0.58f, 0.22f, 1f);
                col.Add(disk);
            }

            if (!solved)
            {
                col.RegisterCallback<ClickEvent>(_ => OnTowerClicked(towerIdx));
            }

            towersRow.Add(col);
        }

        VisualElement statsRow = new VisualElement();
        statsRow.AddToClassList("valk-puzzle-stats-row");
        statsRow.Add(PuzzleWindowShell.BuildStatBadge(
            new StringKey("val", "X_COLON", CommonStringKeys.SKILL).Translate(),
            EventManager.OutputSymbolReplace(questPuzzle.skill),
            iconFont));
        statsRow.Add(PuzzleWindowShell.BuildStatBadge(
            new StringKey("val", "X_COLON", CommonStringKeys.MOVES).Translate(),
            (puzzle.moves - lastMoves).ToString()));
        statsRow.Add(PuzzleWindowShell.BuildStatBadge(
            new StringKey("val", "X_COLON", CommonStringKeys.TOTAL_MOVES).Translate(),
            puzzle.moves.ToString()));
        body.Add(statsRow);

        footer.Add(PuzzleWindowShell.BuildFooterButton(CommonStringKeys.CLOSE.Translate(), !solved, false, true, Close));
        footer.Add(PuzzleWindowShell.BuildFooterButton(
            eventData.GetButtons()[0].GetLabel().Translate(),
            solved,
            solved,
            false,
            Finished));
    }

    private void OnTowerClicked(int towerIdx)
    {
        if (selectedTower < 0)
        {
            if (puzzle.puzzle[towerIdx].Count > 0)
            {
                selectedTower = towerIdx;
                CreateWindow();
            }
            return;
        }

        if (selectedTower == towerIdx)
        {
            selectedTower = -1;
            CreateWindow();
            return;
        }

        if (puzzle.MoveOK(selectedTower, towerIdx))
        {
            puzzle.moves++;
            puzzle.Move(selectedTower, towerIdx);
        }
        selectedTower = -1;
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
