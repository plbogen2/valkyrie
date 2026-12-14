using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

// Class for creation of hero control button menu
public class HeroDialog
{
    public Quest.Hero hero;
    private readonly StringKey RECOVER = new StringKey("val", "RECOVER");
    private readonly StringKey END_TURN = new StringKey("val", "END_TURN");
    private readonly StringKey KO = new StringKey("val", "KO");

    public HeroDialog(Quest.Hero h)
    {
        hero = h;
        CreateWindow();
    }

    public void CreateWindow()
    {
        UIDocumentHost.ClearModals();
        VisualElement modalLayer = UIDocumentHost.GetModalLayer();
        if (modalLayer == null) return;

        VisualElement overlay = new VisualElement();
        overlay.AddToClassList("valk-modal-backdrop");
        modalLayer.Add(overlay);

        VisualElement panel = new VisualElement();
        panel.AddToClassList("valk-panel");
        panel.AddToClassList("valk-setwindow-panel");
        UIDocumentHost.ApplyThemeClasses(panel);
        overlay.Add(panel);

        Button endTurnBtn = new Button(activated);
        endTurnBtn.text = END_TURN.Translate();
        endTurnBtn.AddToClassList("valk-btn");
        endTurnBtn.AddToClassList("valk-setwindow-btn");
        if (hero.activated || GameObject.FindGameObjectWithTag(Game.ACTIVATION) != null)
        {
            endTurnBtn.SetEnabled(false);
        }
        panel.Add(endTurnBtn);

        Button statusBtn = hero.defeated
            ? new Button(restored) { text = RECOVER.Translate() }
            : new Button(defeated) { text = KO.Translate() };
        statusBtn.AddToClassList("valk-btn");
        statusBtn.AddToClassList("valk-setwindow-btn");
        panel.Add(statusBtn);

        Button cancelBtn = new Button(onCancel);
        cancelBtn.text = CommonStringKeys.CANCEL.Translate();
        cancelBtn.AddToClassList("valk-btn");
        cancelBtn.AddToClassList("valk-btn-danger");
        cancelBtn.AddToClassList("valk-gamemenu-btn-last");
        panel.Add(cancelBtn);
    }

    public void defeated()
    {
        Destroyer.Dialog();
        Game game = Game.Get();
        game.CurrentQuest.Save();
        hero.defeated = true;
        updateDisplay();
        if (GameObject.FindGameObjectWithTag(Game.ACTIVATION) != null)
        {
            game.CurrentQuest.AdjustMorale(-1, true);
        }
        else
        {
            game.CurrentQuest.AdjustMorale(-1);
        }
    }

    public void restored()
    {
        Destroyer.Dialog();
        Game game = Game.Get();
        game.CurrentQuest.Save();
        hero.defeated = false;
        updateDisplay();
    }

    public void activated()
    {
        Destroyer.Dialog();
        Game game = Game.Get();
        game.CurrentQuest.Save();
        hero.activated = true;
        updateDisplay();
    }

    public void updateDisplay()
    {
        Game game = Game.Get();
        game.heroCanvas.UpdateStatus();
    }

    public void onCancel()
    {
        Destroyer.Dialog();
    }
}
