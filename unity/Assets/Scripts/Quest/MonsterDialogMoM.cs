using System;
using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

// Class for creation of monster selection options (MoM)
public class MonsterDialogMoM : MonsterDialog
{
    private static readonly StringKey DEFEATED = new StringKey("val", "DEFEATED");
    private readonly StringKey EVADE = new StringKey("val", "EVADE");
    private readonly StringKey ATTACK = new StringKey("val", "ATTACK");
    private readonly StringKey HORROR_CHECK = new StringKey("val", "HORROR_CHECK");

    public MonsterDialogMoM(Quest.Monster m) : base(m)
    {
    }

    public override void CreateWindow()
    {
        Destroyer.Dialog();
        Game game = Game.Get();

        VisualElement modalLayer = UIDocumentHost.GetModalLayer();
        if (modalLayer == null) return;

        VisualElement overlay = new VisualElement();
        overlay.AddToClassList("valk-modal-backdrop");
        modalLayer.Add(overlay);

        VisualElement panel = new VisualElement();
        panel.AddToClassList("valk-panel");
        panel.AddToClassList("valk-dialog-panel");
        UIDocumentHost.ApplyThemeClasses(panel);
        overlay.Add(panel);

        VisualElement row = new VisualElement();
        row.AddToClassList("valk-monster-modal-row");
        panel.Add(row);

        bool showHealth = game.CurrentQuest.phase != Quest.MoMPhase.horror;
        row.Add(BuildMonsterCard(monster, showHealth, CreateWindow));

        VisualElement actionsCol = new VisualElement();
        actionsCol.style.flexDirection = FlexDirection.Column;
        actionsCol.style.minWidth = 260;
        row.Add(actionsCol);

        if (game.CurrentQuest.phase == Quest.MoMPhase.horror)
        {
            actionsCol.Add(BuildActionBtn(HORROR_CHECK.Translate(), true, Horror));
            Button cancelBtn = BuildActionBtn(CommonStringKeys.CANCEL.Translate(), true, OnCancel);
            cancelBtn.AddToClassList("valk-btn-danger");
            actionsCol.Add(cancelBtn);
        }
        else
        {
            bool isAlive = monster.damage < monster.GetHealth();
            actionsCol.Add(BuildActionBtn(new StringKey("val", "ACTION_X", ATTACK).Translate(), isAlive, Attack));
            actionsCol.Add(BuildActionBtn(EVADE.Translate(), isAlive, Evade));
            Button cancelBtn = BuildActionBtn(CommonStringKeys.CANCEL.Translate(), isAlive, OnCancel);
            cancelBtn.AddToClassList("valk-btn-danger");
            actionsCol.Add(cancelBtn);
        }
    }

    private static Button BuildActionBtn(string text, bool enabled, Action onClick)
    {
        Button btn = new Button(onClick);
        btn.text = text;
        btn.AddToClassList("valk-btn");
        btn.AddToClassList("valk-setwindow-btn");
        btn.SetEnabled(enabled);
        return btn;
    }

    public static void DrawMonster(Quest.Monster monster, bool displayHealth = false)
    {
        VisualElement modalLayer = UIDocumentHost.GetModalLayer();
        if (modalLayer == null) return;
        modalLayer.Q<VisualElement>("valk-floating-monster")?.RemoveFromHierarchy();

        VisualElement card = BuildMonsterCard(monster, displayHealth, () => DrawMonster(monster, displayHealth));
        card.name = "valk-floating-monster";
        card.style.position = Position.Absolute;
        card.style.left = 24;
        card.style.top = 24;
        card.style.backgroundColor = new Color(0.06f, 0.08f, 0.12f, 0.92f);
        card.style.paddingLeft = 10;
        card.style.paddingRight = 10;
        card.style.paddingTop = 10;
        card.style.paddingBottom = 10;
        card.style.borderTopWidth = 2;
        card.style.borderBottomWidth = 2;
        card.style.borderLeftWidth = 2;
        card.style.borderRightWidth = 2;
        Color borderCol = new Color(0.55f, 0.43f, 0.2f, 1f);
        card.style.borderTopColor = borderCol;
        card.style.borderBottomColor = borderCol;
        card.style.borderLeftColor = borderCol;
        card.style.borderRightColor = borderCol;
        modalLayer.Add(card);
    }

    public static VisualElement BuildMonsterCard(Quest.Monster monster, bool displayHealth, Action onRefresh)
    {
        VisualElement card = new VisualElement();
        card.AddToClassList("valk-monster-card");

        VisualElement imgWrap = new VisualElement();
        imgWrap.AddToClassList("valk-monster-card-img-wrap");
        card.Add(imgWrap);

        Texture2D newTex = ContentData.FileToTexture(monster.monsterData.image);
        if (newTex != null)
        {
            Image icon = new Image();
            icon.image = newTex;
            icon.scaleMode = ScaleMode.ScaleToFit;
            icon.AddToClassList("valk-monster-card-img");
            imgWrap.Add(icon);
        }

        Texture2D dupeTex = Resources.Load<Texture2D>("sprites/monster_duplicate_" + monster.duplicate);
        if (dupeTex != null)
        {
            Image dupe = new Image();
            dupe.image = dupeTex;
            dupe.scaleMode = ScaleMode.ScaleToFit;
            dupe.AddToClassList("valk-monster-card-dupe");
            imgWrap.Add(dupe);
        }

        if (displayHealth)
        {
            Label hpLbl = new Label(monster.GetHealth().ToString());
            hpLbl.AddToClassList("valk-monster-card-hp");
            imgWrap.Add(hpLbl);

            VisualElement dmgRow = new VisualElement();
            dmgRow.AddToClassList("valk-monster-dmg-row");
            card.Add(dmgRow);

            Button decBtn = new Button(() =>
            {
                monster.damage = Mathf.Max(0, monster.damage - 1);
                onRefresh?.Invoke();
            });
            decBtn.text = CommonStringKeys.MINUS.Translate();
            decBtn.AddToClassList("valk-btn");
            decBtn.AddToClassList("valk-stepper-btn");
            decBtn.SetEnabled(monster.damage > 0);
            dmgRow.Add(decBtn);

            Label dmgLbl = new Label(monster.damage.ToString());
            dmgLbl.AddToClassList("valk-monster-dmg-val");
            dmgRow.Add(dmgLbl);

            Button incBtn = new Button(() =>
            {
                monster.damage = Mathf.Min(monster.GetHealth(), monster.damage + 1);
                onRefresh?.Invoke();
            });
            incBtn.text = CommonStringKeys.PLUS.Translate();
            incBtn.AddToClassList("valk-btn");
            incBtn.AddToClassList("valk-stepper-btn");
            incBtn.SetEnabled(monster.damage < monster.GetHealth());
            dmgRow.Add(incBtn);

            if (monster.damage == monster.GetHealth())
            {
                Button defBtn = new Button(() => Defeated(monster));
                defBtn.text = DEFEATED.Translate();
                defBtn.AddToClassList("valk-btn");
                defBtn.AddToClassList("valk-btn-danger");
                card.Add(defBtn);
            }
        }

        return card;
    }

    public static void Defeated(Quest.Monster monster)
    {
        Destroyer.Dialog();
        Game game = Game.Get();
        game.CurrentQuest.monsters.Remove(monster);
        game.monsterCanvas.UpdateList();

        game.CurrentQuest.vars.SetValue("#monsters", game.CurrentQuest.monsters.Count);
        game.audioControl.PlayTrait("defeated");

        Game.Get().CurrentQuest.eManager.currentEvent = null;
        game.CurrentQuest.eManager.EventTriggerType("Defeated" + monster.monsterData.sectionName);
        game.CurrentQuest.eManager.EventTriggerType("Defeated" + monster.spawnEventName);

        if (game.CurrentQuest.phase == Quest.MoMPhase.monsters && Game.Get().CurrentQuest.eManager.currentEvent == null)
        {
            Game.Get().roundControl.MonsterActivated();
        }
    }

    public void Attack()
    {
        Game game = Game.Get();
        game.CurrentQuest.Save();
        new InvestigatorAttack(monster);
    }

    public void Evade()
    {
        new InvestigatorEvade(monster);
    }

    public void Horror()
    {
        new HorrorCheck(monster);
    }
}
