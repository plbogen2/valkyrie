using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

// Window with Monster activation (MoM)
public class ActivateDialogMoM : ActivateDialog
{
    private readonly StringKey MONSTER_ATTACKS = new StringKey("val", "MONSTER_ATTACKS");

    public ActivateDialogMoM(Quest.Monster m) : base(m, true)
    {
    }

    override public void CreateWindow(bool singleStep = false)
    {
        Destroyer.Dialog();

        VisualElement modalLayer = UIDocumentHost.GetModalLayer();
        if (modalLayer == null) return;

        VisualElement overlay = new VisualElement();
        overlay.name = "valk-activation";
        overlay.AddToClassList("valk-modal-backdrop");
        modalLayer.Add(overlay);

        VisualElement panel = new VisualElement();
        panel.AddToClassList("valk-panel");
        panel.AddToClassList("valk-activate-panel");
        UIDocumentHost.ApplyThemeClasses(panel);
        overlay.Add(panel);

        VisualElement row = new VisualElement();
        row.AddToClassList("valk-monster-modal-row");
        panel.Add(row);

        row.Add(MonsterDialogMoM.BuildMonsterCard(monster, true, () => CreateWindow(singleStep)));

        VisualElement rightCol = new VisualElement();
        rightCol.style.flexGrow = 1;
        rightCol.style.flexDirection = FlexDirection.Column;
        row.Add(rightCol);

        Label titleLbl = new Label(monster.monsterData.name.Translate());
        titleLbl.AddToClassList("valk-title");
        rightCol.Add(titleLbl);

        if (monster.currentActivation.effect.Length > 0)
        {
            string textKey = monster.currentActivation.effect.Replace("\\n", "\n");
            Game.Get().CurrentQuest.log.Add(new Quest.LogEntry(textKey.Replace("\n", "\\n")));

            VisualElement effectBox = new VisualElement();
            effectBox.AddToClassList("valk-activate-box");
            Label effectLbl = new Label(textKey);
            effectLbl.AddToClassList("valk-about-body");
            effectBox.Add(effectLbl);
            rightCol.Add(effectBox);
        }

        Button attackBtn = new Button(CreateAttackWindow);
        attackBtn.text = MONSTER_ATTACKS.Translate();
        attackBtn.AddToClassList("valk-btn");
        attackBtn.AddToClassList("valk-setwindow-btn");
        rightCol.Add(attackBtn);

        Button moveBtn = new Button(CreateMoveWindow);
        moveBtn.text = monster.currentActivation.ad.moveButton.Translate();
        moveBtn.AddToClassList("valk-btn");
        moveBtn.AddToClassList("valk-setwindow-btn");
        rightCol.Add(moveBtn);
    }

    public void CreateAttackWindow()
    {
        ShowActionStep(monster.currentActivation.masterActions.Replace("\\n", "\n"), true);
    }

    public void CreateMoveWindow()
    {
        if (monster.currentActivation.ad.move.fullKey.Length == 0)
        {
            activated();
            return;
        }

        ShowActionStep(monster.currentActivation.move.Replace("\\n", "\n"), false);
    }

    private void ShowActionStep(string actionText, bool displayHealth)
    {
        Destroyer.Dialog();

        VisualElement modalLayer = UIDocumentHost.GetModalLayer();
        if (modalLayer == null) return;

        VisualElement overlay = new VisualElement();
        overlay.name = "valk-activation";
        overlay.AddToClassList("valk-modal-backdrop");
        modalLayer.Add(overlay);

        VisualElement panel = new VisualElement();
        panel.AddToClassList("valk-panel");
        panel.AddToClassList("valk-activate-panel");
        UIDocumentHost.ApplyThemeClasses(panel);
        overlay.Add(panel);

        VisualElement row = new VisualElement();
        row.AddToClassList("valk-monster-modal-row");
        panel.Add(row);

        row.Add(MonsterDialogMoM.BuildMonsterCard(monster, displayHealth, () => ShowActionStep(actionText, displayHealth)));

        VisualElement rightCol = new VisualElement();
        rightCol.style.flexGrow = 1;
        rightCol.style.flexDirection = FlexDirection.Column;
        row.Add(rightCol);

        Label titleLbl = new Label(monster.monsterData.name.Translate());
        titleLbl.AddToClassList("valk-title");
        rightCol.Add(titleLbl);

        VisualElement box = new VisualElement();
        box.AddToClassList("valk-activate-box");
        Label boxLbl = new Label(actionText);
        boxLbl.AddToClassList("valk-about-body");
        box.Add(boxLbl);
        rightCol.Add(box);

        Game.Get().CurrentQuest.log.Add(new Quest.LogEntry(actionText.Replace("\n", "\\n")));

        Button doneBtn = new Button(activated);
        doneBtn.text = CommonStringKeys.FINISHED.Translate();
        doneBtn.AddToClassList("valk-btn");
        doneBtn.AddToClassList("valk-btn-primary");
        rightCol.Add(doneBtn);
    }

    override public void activated()
    {
        Destroyer.Dialog();
        Game.Get().roundControl.MonsterActivated();
    }
}
