using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

// Class for creation of monster selection options
public class MonsterDialog
{
    public Quest.Monster monster;

    private readonly StringKey DEFEATED = new StringKey("val", "DEFEATED");
    private readonly StringKey FORCE_ACTIVATE = new StringKey("val", "FORCE_ACTIVATE");
    private readonly StringKey INFORMATION = new StringKey("val", "INFORMATION");
    private readonly StringKey UNIQUE_DEFEATED = new StringKey("val", "UNIQUE_DEFEATED");

    public MonsterDialog(Quest.Monster m)
    {
        monster = m;
        CreateWindow();
    }

    public virtual void CreateWindow()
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

        panel.Add(BuildBtn(INFORMATION.Translate(), Info));

        if (GameObject.FindGameObjectWithTag(Game.ACTIVATION) == null)
        {
            panel.Add(BuildBtn(FORCE_ACTIVATE.Translate(), Activate));
            panel.Add(BuildBtn(DEFEATED.Translate(), Defeated));
            if (monster.unique)
            {
                panel.Add(BuildBtn(UNIQUE_DEFEATED.Translate(), UniqueDefeated));
            }
        }

        Button cancelBtn = BuildBtn(CommonStringKeys.CANCEL.Translate(), OnCancel);
        cancelBtn.AddToClassList("valk-btn-danger");
        cancelBtn.AddToClassList("valk-gamemenu-btn-last");
        panel.Add(cancelBtn);
    }

    private static Button BuildBtn(string text, System.Action onClick)
    {
        Button btn = new Button(onClick);
        btn.text = text;
        btn.AddToClassList("valk-btn");
        btn.AddToClassList("valk-setwindow-btn");
        return btn;
    }

    public void Info()
    {
        Destroyer.Dialog();
        new InfoDialog(monster);
    }

    public void Activate()
    {
        Game game = Game.Get();
        Destroyer.Dialog();
        game.CurrentQuest.Save();
        game.roundControl.ActivateMonster(monster);
    }

    public void Defeated()
    {
        Destroyer.Dialog();
        Game game = Game.Get();
        game.CurrentQuest.Save();
        game.CurrentQuest.monsters.Remove(monster);
        updateDisplay();

        game.CurrentQuest.vars.SetValue("#monsters", game.CurrentQuest.monsters.Count);
        game.audioControl.PlayTrait("defeated");

        TriggerDefeatedEvents(game, "Defeated");
        if (monster.unique)
        {
            TriggerDefeatedEvents(game, "DefeatedUnique");
        }
    }

    public void UniqueDefeated()
    {
        Game game = Game.Get();
        Destroyer.Dialog();
        game.CurrentQuest.Save();
        monster.unique = false;
        monster.healthMod = 0;
        game.monsterCanvas.UpdateList();
        TriggerDefeatedEvents(game, "DefeatedUnique");
    }

    private void TriggerDefeatedEvents(Game game, string eventType)
    {
        game.CurrentQuest.eManager.EventTriggerType(eventType + monster.monsterData.sectionName);
        game.CurrentQuest.eManager.EventTriggerType(eventType + monster.spawnEventName);
    }

    public void OnCancel()
    {
        Destroyer.Dialog();
    }

    public void updateDisplay()
    {
        Game game = Game.Get();
        game.monsterCanvas.UpdateList();
    }
}
