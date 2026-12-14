using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

// Next stage button is used by MoM to move between investigators and monsters
public class NextStageButton
{
    private readonly StringKey PHASE_INVESTIGATOR = new StringKey("val", "PHASE_INVESTIGATOR");
    private readonly StringKey PHASE_MYTHOS = new StringKey("val", "PHASE_MYTHOS");
    private readonly StringKey MONSTER_STEP = new StringKey("val", "MONSTER_STEP");
    private readonly StringKey HORROR_STEP = new StringKey("val", "HORROR_STEP");

    // Construct and display
    public NextStageButton()
    {
        if (Game.Get().gameType.DisplayHeroes()) return;

        Update();
    }

    public void Update()
    {
        Game game = Game.Get();
        if (game.CurrentQuest.questHasEnded) return;
        if (!game.CurrentQuest.firstTileDisplayed) return;
        if (game.editMode) return;

        bool reopenMinimap = BoardMinimap.IsOpen;
        if (reopenMinimap)
        {
            BoardMinimap.Close();
        }

        foreach (GameObject go in GameObject.FindGameObjectsWithTag(Game.UIPHASE))
            Object.Destroy(go);

        VisualElement hud = UIDocumentHost.GetHudLayer();
        if (hud == null) return;
        hud.Q<VisualElement>("valk-hud-phase-bar")?.RemoveFromHierarchy();

        bool isMythos = false;
        StringKey phase;
        if (game.CurrentQuest.phase == Quest.MoMPhase.horror)
        {
            phase = HORROR_STEP;
            isMythos = true;
        }
        else if (game.CurrentQuest.phase == Quest.MoMPhase.mythos)
        {
            phase = PHASE_MYTHOS;
            isMythos = true;
        }
        else if (game.CurrentQuest.phase == Quest.MoMPhase.monsters)
        {
            phase = MONSTER_STEP;
            isMythos = true;
        }
        else
        {
            phase = PHASE_INVESTIGATOR;
        }

        Font headerFont = game.gameType.GetHeaderFont();

        VisualElement bar = new VisualElement();
        bar.name = "valk-hud-phase-bar";
        bar.pickingMode = PickingMode.Ignore;
        bar.AddToClassList("valk-hud-phase-bar");
        UIDocumentHost.ApplyThemeClasses(bar);

        VisualElement leftGroup = new VisualElement();
        leftGroup.pickingMode = PickingMode.Ignore;
        leftGroup.AddToClassList("valk-hud-phase-left");
        bar.Add(leftGroup);

        leftGroup.Add(BuildPhaseButton(new StringKey("val", "ITEMS_SMALL").Translate(), Items, isMythos, headerFont));
        leftGroup.Add(BuildPhaseButton(CommonStringKeys.SET.Translate(), Set, isMythos, headerFont));
        leftGroup.Add(BuildPhaseButton(CommonStringKeys.LOG.Translate(), Log, isMythos, headerFont));
        leftGroup.Add(BuildPhaseButton("Map", BoardMinimap.Toggle, isMythos, headerFont));
        leftGroup.Add(BuildPhaseButton("⌖", CameraController.JumpToLastEvent, isMythos, headerFont));

        Label phaseLabel = new Label(phase.Translate());
        phaseLabel.pickingMode = PickingMode.Ignore;
        phaseLabel.AddToClassList("valk-hud-phase-label");
        if (isMythos) phaseLabel.AddToClassList("valk-hud-phase-label--mythos");
        if (headerFont != null) phaseLabel.style.unityFontDefinition = FontDefinition.FromFont(headerFont);
        bar.Add(phaseLabel);

        Button nextBtn = new Button(Next);
        nextBtn.text = CommonStringKeys.TAB.Translate();
        nextBtn.AddToClassList("valk-btn");
        nextBtn.AddToClassList("valk-hud-phase-next-btn");
        if (isMythos) nextBtn.AddToClassList("valk-hud-phase-btn--mythos");
        if (headerFont != null) nextBtn.style.unityFontDefinition = FontDefinition.FromFont(headerFont);
        bar.Add(nextBtn);

        hud.Add(bar);

        if (reopenMinimap)
        {
            BoardMinimap.Open();
        }
    }

    private static Button BuildPhaseButton(string text, System.Action onClick, bool isMythos, Font headerFont)
    {
        Button btn = new Button(onClick);
        btn.text = text;
        btn.AddToClassList("valk-btn");
        btn.AddToClassList("valk-hud-phase-btn");
        if (isMythos) btn.AddToClassList("valk-hud-phase-btn--mythos");
        if (headerFont != null) btn.style.unityFontDefinition = FontDefinition.FromFont(headerFont);
        return btn;
    }

    public void Next()
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null || UIDocumentHost.GetModalLayer().childCount > 0)
        {
            return;
        }

        Game game = Game.Get();
        if (game.CurrentQuest.UIItemsPresent()) return;

        game.CurrentQuest.Save();

        if (game.CurrentQuest.phase == Quest.MoMPhase.monsters)
        {
            game.audioControl.PlayTrait("horror");
            game.CurrentQuest.phase = Quest.MoMPhase.horror;
            return;
        }

        if (game.CurrentQuest.phase == Quest.MoMPhase.horror)
        {
            game.roundControl.EndRound();
        }
        else
        {
            game.CurrentQuest.log.Add(new Quest.LogEntry(new StringKey("val", "PHASE_MYTHOS").Translate()));
            game.roundControl.HeroActivated();
        }
    }

    public void Items()
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null || UIDocumentHost.GetModalLayer().childCount > 0)
        {
            return;
        }
        new InventoryWindowMoM();
    }

    public void Log()
    {
        new LogWindow();
    }

    public void Set()
    {
        if (GameObject.FindGameObjectWithTag(Game.SETWINDOW) != null || UIDocumentHost.GetModalLayer().childCount > 0)
        {
            return;
        }
        new SetWindow();
    }
}
