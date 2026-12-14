using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

// Window with Investigator attack information
public class InvestigatorAttack
{
    private readonly StringKey ATTACK_PROMPT = new StringKey("val", "ATTACK_PROMPT");

    public Quest.Monster monster;
    public string attackText = "";

    public InvestigatorAttack(Quest.Monster m)
    {
        monster = m;
        AttackOptions();
    }

    public void AttackOptions()
    {
        Destroyer.Dialog();

        VisualElement modalLayer = UIDocumentHost.GetModalLayer();
        if (modalLayer == null) return;

        VisualElement overlay = new VisualElement();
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

        row.Add(MonsterDialogMoM.BuildMonsterCard(monster, true, AttackOptions));

        VisualElement rightCol = new VisualElement();
        rightCol.style.flexGrow = 1;
        rightCol.style.flexDirection = FlexDirection.Column;
        row.Add(rightCol);

        Label titleLbl = new Label(ATTACK_PROMPT.Translate());
        titleLbl.AddToClassList("valk-title");
        rightCol.Add(titleLbl);

        foreach (string type in monster.monsterData.GetAttackTypes())
        {
            string tmpType = type;
            Button btn = new Button(() => Attack(tmpType));
            btn.text = new StringKey("val", tmpType).Translate();
            btn.AddToClassList("valk-btn");
            btn.AddToClassList("valk-setwindow-btn");
            rightCol.Add(btn);
        }

        Button cancelBtn = new Button(Destroyer.Dialog);
        cancelBtn.text = CommonStringKeys.CANCEL.Translate();
        cancelBtn.AddToClassList("valk-btn");
        cancelBtn.AddToClassList("valk-btn-danger");
        cancelBtn.SetEnabled(monster.damage != monster.GetHealth());
        rightCol.Add(cancelBtn);
    }

    public void Attack(string type)
    {
        StringKey text = monster.monsterData.GetRandomAttack(type);
        attackText = EventManager.OutputSymbolReplace(text.Translate().Replace("{0}", monster.monsterData.name.Translate()));
        Game.Get().CurrentQuest.log.Add(new Quest.LogEntry(attackText.Replace("\n", "\\n")));
        Attack();
    }

    public void Attack()
    {
        Destroyer.Dialog();

        VisualElement modalLayer = UIDocumentHost.GetModalLayer();
        if (modalLayer == null) return;

        VisualElement overlay = new VisualElement();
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

        row.Add(MonsterDialogMoM.BuildMonsterCard(monster, true, Attack));

        VisualElement rightCol = new VisualElement();
        rightCol.style.flexGrow = 1;
        rightCol.style.flexDirection = FlexDirection.Column;
        row.Add(rightCol);

        VisualElement box = new VisualElement();
        box.AddToClassList("valk-activate-box");
        Label boxLbl = new Label(attackText);
        boxLbl.AddToClassList("valk-about-body");
        box.Add(boxLbl);
        rightCol.Add(box);

        Button doneBtn = new Button(Destroyer.Dialog);
        doneBtn.text = CommonStringKeys.FINISHED.Translate();
        doneBtn.AddToClassList("valk-btn");
        doneBtn.AddToClassList("valk-btn-primary");
        doneBtn.SetEnabled(monster.damage != monster.GetHealth());
        rightCol.Add(doneBtn);
    }
}
