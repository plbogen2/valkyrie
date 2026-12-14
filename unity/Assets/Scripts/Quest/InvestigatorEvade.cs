using System.Collections.Generic;
using System.Linq;
using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

// Window with Investigator evade information
public class InvestigatorEvade
{
    Quest.Monster m;
    string text;

    public InvestigatorEvade(Quest.Monster monster)
    {
        m = monster;
        Game game = Game.Get();

        QuestMonster qm = m.monsterData as QuestMonster;
        if (qm != null && game.CurrentQuest.qd.components.ContainsKey(qm.cMonster.evadeEvent))
        {
            game.CurrentQuest.eManager.monsterImage = m;
            game.CurrentQuest.eManager.QueueEvent(qm.cMonster.evadeEvent);
        }
        else
        {
            PickEvade(m);
        }
    }

    public void PickEvade(Quest.Monster m)
    {
        Game game = Game.Get();
        List<EvadeData> evades = game.cd.Values<EvadeData>()
            .Where(md => m.monsterData.sectionName.Equals(MonsterData.type + md.monster))
            .ToList();

        QuestMonster qm = m.monsterData as QuestMonster;
        if (evades.Count == 0 && qm != null && !string.IsNullOrWhiteSpace(qm.derivedType))
        {
            var derivedEvades = game.cd.Values<EvadeData>()
                .Where(kv => qm.derivedType.Equals(MonsterData.type + kv.monster));
            evades.AddRange(derivedEvades);
        }

        if (evades.Count > 0)
        {
            text = evades[Random.Range(0, evades.Count)].text.Translate().Replace("{0}", m.monsterData.name.Translate());
            game.CurrentQuest.log.Add(new Quest.LogEntry(text.Replace("\n", "\\n")));
            Draw();
        }
    }

    public void Draw()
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

        row.Add(MonsterDialogMoM.BuildMonsterCard(m, true, Draw));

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
        doneBtn.SetEnabled(m.damage != m.GetHealth());
        rightCol.Add(doneBtn);
    }
}
