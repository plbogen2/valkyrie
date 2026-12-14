using System.Collections.Generic;
using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

// Window with Investigator horror check information
public class HorrorCheck
{
    public HorrorCheck(Quest.Monster m)
    {
        Game game = Game.Get();

        QuestMonster qm = m.monsterData as QuestMonster;
        if (qm != null && game.CurrentQuest.qd.components.ContainsKey(qm.cMonster.horrorEvent))
        {
            game.CurrentQuest.eManager.monsterImage = m;
            game.CurrentQuest.eManager.QueueEvent(qm.cMonster.horrorEvent);
        }
        else
        {
            PickHorror(m);
        }
    }

    public void PickHorror(Quest.Monster m)
    {
        Game game = Game.Get();
        List<HorrorData> horrors = new List<HorrorData>();
        foreach (HorrorData hd in game.cd.Values<HorrorData>())
        {
            if (m.monsterData.sectionName.Equals(MonsterData.type + hd.monster))
            {
                horrors.Add(hd);
            }
        }

        QuestMonster qm = m.monsterData as QuestMonster;
        if (horrors.Count == 0 && qm != null && !string.IsNullOrWhiteSpace(qm.derivedType))
        {
            foreach (HorrorData horrorData in game.cd.Values<HorrorData>())
            {
                if (qm.derivedType.Equals("Monster" + horrorData.monster))
                {
                    horrors.Add(horrorData);
                }
            }
        }

        if (horrors.Count != 0) Draw(horrors[Random.Range(0, horrors.Count)], m);
    }

    protected void Draw(HorrorData horror, Quest.Monster m)
    {
        Game game = Game.Get();
        Destroyer.Dialog();

        string text = horror.text.Translate().Replace("{0}", m.monsterData.name.Translate());
        game.CurrentQuest.log.Add(new Quest.LogEntry(text.Replace("\n", "\\n")));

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

        row.Add(MonsterDialogMoM.BuildMonsterCard(m, true, () => Draw(horror, m)));

        VisualElement rightCol = new VisualElement();
        rightCol.style.flexGrow = 1;
        rightCol.style.flexDirection = FlexDirection.Column;
        row.Add(rightCol);

        VisualElement box = new VisualElement();
        box.AddToClassList("valk-activate-box");
        Label boxLbl = new Label(text);
        boxLbl.AddToClassList("valk-about-body");
        box.Add(boxLbl);
        rightCol.Add(box);

        Button doneBtn = new Button(Destroyer.Dialog);
        doneBtn.text = CommonStringKeys.FINISHED.Translate();
        doneBtn.AddToClassList("valk-btn");
        doneBtn.AddToClassList("valk-btn-primary");
        rightCol.Add(doneBtn);
    }
}
