using UnityEngine;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using Assets.Scripts.Content;
using Assets.Scripts.UI;
using System.Globalization;


public partial class EditorComponentCustomMonster : EditorComponent
{

    private readonly StringKey BASE = new StringKey("val", "BASE");
    private readonly StringKey NAME = new StringKey("val", "NAME");
    private readonly StringKey ACTIVATIONS = new StringKey("val","ACTIVATIONS");
    private readonly StringKey INFO = new StringKey("val", "INFO");
    private readonly StringKey HEALTH = new StringKey("val", "HEALTH");
    private readonly StringKey HEALTH_HERO = new StringKey("val", "HEALTH_HERO");
    private readonly StringKey SELECT_IMAGE = new StringKey("val", "SELECT_IMAGE");
    private readonly StringKey PLACE_IMG = new StringKey("val", "PLACE_IMG");
    private readonly StringKey IMAGE = new StringKey("val", "IMAGE");
    private readonly StringKey ORIGINAL = new StringKey("val", "ORIGINAL");
    private readonly StringKey DEFAULT = new StringKey("val", "DEFAULT");

    QuestData.CustomMonster monsterComponent;

    UIElementEditable nameUIE;
    UIElementEditablePaneled infoUIE;
    Dictionary<string, List<UIElementEditablePaneled>> attacksUIE;
    UIElementEditable healthUIE;
    UIElementEditable healthHeroUIE;
    UIElementEditable horrorUIE;
    UIElementEditable awarenessUIE;

    // TODO: Translate expansion traits, translate base monster names.

    public EditorComponentCustomMonster(string nameIn) : base()

    {
        Game game = Game.Get();
        monsterComponent = game.CurrentQuest.qd.components[nameIn] as QuestData.CustomMonster;
        component = monsterComponent;
        name = component.sectionName;
        Update();
    }

    override protected void RefreshReference()
    {
        base.RefreshReference();
        monsterComponent = component as QuestData.CustomMonster;
    }

    override public float AddSubComponents(float offset)
    {
        Game game = Game.Get();

        UIElement ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
        ui.SetLocation(0, offset, 4, 1);
        ui.SetText(new StringKey("val", "X_COLON", BASE));

        ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
        ui.SetLocation(4, offset, 15.5f, 1);
        ui.SetText(monsterComponent.baseMonster);
        ui.SetButton(delegate { SetBase(); });
        new UIElementBorder(ui);
        offset += 2;

        ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
        ui.SetLocation(0, offset, 4, 1);
        ui.SetText(new StringKey("val", "X_COLON", NAME));

        if (monsterComponent.baseMonster.Length == 0 || monsterComponent.monsterName.KeyExists())
        {
            nameUIE = new UIElementEditable(Game.EDITOR, scrollArea.GetScrollTransform());
            nameUIE.SetLocation(4, offset, 12.5f, 1);
            nameUIE.SetText(monsterComponent.monsterName.Translate());
            nameUIE.SetSingleLine();
            nameUIE.SetButton(delegate { UpdateName(); });
            new UIElementBorder(nameUIE);
            if (monsterComponent.baseMonster.Length > 0)
            {
                ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
                ui.SetLocation(16.5f, offset, 3, 1);
                ui.SetText(CommonStringKeys.RESET);
                ui.SetButton(delegate { ClearName(); });
                new UIElementBorder(ui);
            }
        }
        else
        {
            ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
            ui.SetLocation(16.5f, offset, 3, 1);
            ui.SetText(CommonStringKeys.SET);
            ui.SetButton(delegate { SetName(); });
            new UIElementBorder(ui);
        }
        offset += 2;

        if (game.gameType is D2EGameType)
        {
            ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
            ui.SetLocation(0.5f, offset, 16, 1);
            ui.SetText(new StringKey("val", "X_COLON", INFO));

            if (monsterComponent.baseMonster.Length == 0 || monsterComponent.info.KeyExists())
            {
                if (monsterComponent.baseMonster.Length > 0)
                {
                    ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
                    ui.SetLocation(16.5f, offset++, 3, 1);
                    ui.SetText(CommonStringKeys.RESET);
                    ui.SetButton(delegate { ClearInfo(); });
                    new UIElementBorder(ui);
                }

                infoUIE = new UIElementEditablePaneled(Game.EDITOR, scrollArea.GetScrollTransform());
                infoUIE.SetLocation(0.5f, offset, 19, 18);
                infoUIE.SetText(monsterComponent.info.Translate());
                offset += infoUIE.HeightToTextPadding(1);
                infoUIE.SetButton(delegate { UpdateInfo(); });
                new UIElementBorder(infoUIE);
            }
            else
            {
                ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
                ui.SetLocation(16.5f, offset++, 3, 1);
                ui.SetText(CommonStringKeys.SET);
                ui.SetButton(delegate { SetInfo(); });
                new UIElementBorder(ui);
            }
            offset ++;

            offset = DrawD2EActivations(offset);
        }
        else
        {
            offset = DrawMoMActivations(offset);
        }

        ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
        ui.SetLocation(0, offset, 4, 1);
        ui.SetText(new StringKey("val", "X_COLON", CommonStringKeys.TRAITS));

        ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
        ui.SetLocation(4, offset++, 1, 1);
        ui.SetText(CommonStringKeys.PLUS, Color.green);
        ui.SetButton(delegate { AddTrait(); });
        new UIElementBorder(ui, Color.green);

        for (int index = 0; index < monsterComponent.traits.Length; index++)
        {
            int i = index;
            ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
            ui.SetLocation(0.5f, offset, 6, 1);
            ui.SetText(new StringKey("val", monsterComponent.traits[index]));
            new UIElementBorder(ui);

            ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
            ui.SetLocation(6.5f, offset++, 1, 1);
            ui.SetText(CommonStringKeys.MINUS, Color.red);
            ui.SetButton(delegate { RemoveTrait(i); });
            new UIElementBorder(ui, Color.red);
        }
        offset += 1;

        ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
        ui.SetLocation(0, offset, 4, 1);
        ui.SetText(new StringKey("val", "X_COLON", HEALTH));

        if (monsterComponent.baseMonster.Length == 0 || monsterComponent.healthDefined)
        {
            healthUIE = new UIElementEditable(Game.EDITOR, scrollArea.GetScrollTransform());
            healthUIE.SetLocation(4, offset, 3, 1);
            healthUIE.SetText(monsterComponent.healthBase.ToString());
            healthUIE.SetSingleLine();
            healthUIE.SetButton(delegate { UpdateHealth(); });
            new UIElementBorder(healthUIE);

            ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
            ui.SetLocation(7, offset, 6, 1);
            ui.SetText(new StringKey("val", "X_COLON", HEALTH_HERO));

            healthHeroUIE = new UIElementEditable(Game.EDITOR, scrollArea.GetScrollTransform());
            healthHeroUIE.SetLocation(13, offset, 2.5f, 1);
            healthHeroUIE.SetText(monsterComponent.healthPerHero.ToString());
            healthHeroUIE.SetSingleLine();
            healthHeroUIE.SetButton(delegate { UpdateHealthHero(); });
            new UIElementBorder(healthHeroUIE);
            if (monsterComponent.baseMonster.Length > 0)
            {
                ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
                ui.SetLocation(16.5f, offset, 3, 1);
                ui.SetText(CommonStringKeys.RESET);
                ui.SetButton(delegate { ClearHealth(); });
                new UIElementBorder(ui);
            }
        }
        else
        {
            ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
            ui.SetLocation(16.5f, offset, 3, 1);
            ui.SetText(CommonStringKeys.SET);
            ui.SetButton(delegate { SetHealth(); });
            new UIElementBorder(ui);
        }
        offset += 2;

        if (game.gameType is MoMGameType)
        {
            ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
            ui.SetLocation(0, offset, 7, 1);
            ui.SetText(new StringKey("val", "X_COLON", new StringKey("val", "horror")));

            if (monsterComponent.baseMonster.Length == 0 || monsterComponent.horrorDefined)
            {
                horrorUIE = new UIElementEditable(Game.EDITOR, scrollArea.GetScrollTransform());
                horrorUIE.SetLocation(7, offset, 3, 1);
                horrorUIE.SetText(monsterComponent.horror.ToString());
                horrorUIE.SetSingleLine();
                horrorUIE.SetButton(delegate { UpdateHorror(); });
                new UIElementBorder(horrorUIE);

                if (monsterComponent.baseMonster.Length > 0)
                {
                    ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
                    ui.SetLocation(10, offset, 3, 1);
                    ui.SetText(CommonStringKeys.RESET);
                    ui.SetButton(delegate { ClearHorror(); });
                    new UIElementBorder(ui);
                }
            }
            else
            {
                ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
                ui.SetLocation(10, offset, 3, 1);
                ui.SetText(CommonStringKeys.SET);
                ui.SetButton(delegate { SetHorror(); });
                new UIElementBorder(ui);
            }
            offset += 2;

            ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
            ui.SetLocation(0, offset, 7, 1);
            ui.SetText(new StringKey("val", "X_COLON", new StringKey("val", "AWARENESS")));

            if (monsterComponent.baseMonster.Length == 0 || monsterComponent.awarenessDefined)
            {
                awarenessUIE = new UIElementEditable(Game.EDITOR, scrollArea.GetScrollTransform());
                awarenessUIE.SetLocation(7, offset, 3, 1);
                awarenessUIE.SetText(monsterComponent.awareness.ToString());
                awarenessUIE.SetSingleLine();
                awarenessUIE.SetButton(delegate { UpdateAwareness(); });
                new UIElementBorder(awarenessUIE);

                if (monsterComponent.baseMonster.Length > 0)
                {
                    ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
                    ui.SetLocation(10, offset, 3, 1);
                    ui.SetText(CommonStringKeys.RESET);
                    ui.SetButton(delegate { ClearAwareness(); });
                    new UIElementBorder(ui);
                }
            }
            else
            {
                ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
                ui.SetLocation(10, offset, 3, 1);
                ui.SetText(CommonStringKeys.SET);
                ui.SetButton(delegate { SetAwareness(); });
                new UIElementBorder(ui);
            }
            offset += 2;
            
            offset = DrawInvestigatorAttacks(offset);
        }

        ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
        ui.SetLocation(0, offset, 4, 1);
        ui.SetText(new StringKey("val", "X_COLON", IMAGE));
        if (monsterComponent.baseMonster.Length == 0 || monsterComponent.imagePath.Length > 0)
        {
            ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
            ui.SetLocation(4, offset, 11, 1);
            ui.SetTextFileName(monsterComponent.imagePath);
            ui.SetButton(delegate { SetImage(); });
            new UIElementBorder(ui);
            if (monsterComponent.baseMonster.Length > 0)
            {
                ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
                ui.SetLocation(16.5f, offset, 3, 1);
                ui.SetText(CommonStringKeys.RESET);
                ui.SetButton(delegate { ClearImage(); });
                new UIElementBorder(ui);
            }
        }
        else
        {
            ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
            ui.SetLocation(16.5f, offset, 3, 1);
            ui.SetText(CommonStringKeys.SET);
            ui.SetButton(delegate { SetImage(); });
            new UIElementBorder(ui);
        }
        offset += 2;

        ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
        ui.SetLocation(0, offset, 4, 1);
        ui.SetText(new StringKey("val", "X_COLON", PLACE_IMG));
        if (monsterComponent.baseMonster.Length == 0 || monsterComponent.imagePlace.Length > 0)
        {
            ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
            ui.SetLocation(4, offset, 12.5f, 1);
            ui.SetTextFileName(monsterComponent.imagePlace);
            ui.SetButton(delegate { SetImagePlace(); });
            new UIElementBorder(ui);
            if (monsterComponent.baseMonster.Length > 0)
            {
                ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
                ui.SetLocation(16.5f, offset, 3, 1);
                ui.SetText(CommonStringKeys.RESET);
                ui.SetButton(delegate { ClearImagePlace(); });
                new UIElementBorder(ui);
            }
        }
        else
        {
            ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
            ui.SetLocation(16.5f, offset, 3, 1);
            ui.SetText(CommonStringKeys.SET);
            ui.SetButton(delegate { SetImagePlace(); });
            new UIElementBorder(ui);
        }
        offset += 2;

        offset += 2;

        if (game.gameType is MoMGameType)
        {
            ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
            ui.SetLocation(0, offset, 5, 1);
            ui.SetText(new StringKey("val", "X_COLON",  new StringKey("val", "EVADE")));

            ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
            ui.SetLocation(5, offset, 13.5f, 1);
            ui.SetText(monsterComponent.evadeEvent);
            ui.SetButton(delegate { SetEvade(); });
            new UIElementBorder(ui);

            if (monsterComponent.evadeEvent.Length > 0)
            {
                ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
                ui.SetLocation(18.5f, offset, 1, 1);
                ui.SetText("<b>⇨</b>", Color.cyan);
                ui.SetTextAlignment(TextAnchor.LowerCenter);
                ui.SetButton(delegate { QuestEditorData.SelectComponent(monsterComponent.evadeEvent); });
                new UIElementBorder(ui, Color.cyan);
            }
            offset += 2;

            ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
            ui.SetLocation(0, offset, 5, 1);
            ui.SetText(new StringKey("val", "X_COLON",  new StringKey("val", "horror")));

            ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
            ui.SetLocation(5, offset, 13.5f, 1);
            ui.SetText(monsterComponent.horrorEvent);
            ui.SetButton(delegate { SetHorrorEvent(); });
            new UIElementBorder(ui);

            if (monsterComponent.horrorEvent.Length > 0)
            {
                ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
                ui.SetLocation(18.5f, offset, 1, 1);
                ui.SetTextAlignment(TextAnchor.LowerCenter);
                ui.SetText("<b>⇨</b>", Color.cyan);
                ui.SetButton(delegate { QuestEditorData.SelectComponent(monsterComponent.horrorEvent); });
                new UIElementBorder(ui, Color.cyan);
            }
            offset += 2;
        }

        return offset;
    }

    public float DrawD2EActivations(float offset)
    {
        UIElement ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
        ui.SetLocation(0.5f, offset, 18, 1);
        ui.SetText(new StringKey("val", "X_COLON", ACTIVATIONS));

        ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
        ui.SetLocation(18.5f, offset++, 1, 1);
        ui.SetText(CommonStringKeys.PLUS, Color.green);
        ui.SetButton(delegate { AddActivation(); });
        new UIElementBorder(ui, Color.green);

        int index;
        for (index = 0; index < monsterComponent.activations.Length; index++)
        {
            int i = index;

            ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
            ui.SetLocation(0.5f, offset, 17, 1);
            ui.SetText(monsterComponent.activations[index]);
            ui.SetButton(delegate { AddActivation(i); });
            new UIElementBorder(ui);

            ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
            ui.SetLocation(17.5f, offset, 1, 1);
            ui.SetText("<b>⇨</b>", Color.cyan);
            ui.SetTextAlignment(TextAnchor.LowerCenter);
            ui.SetButton(delegate { QuestEditorData.SelectComponent("Activation" + monsterComponent.activations[i]); });
            new UIElementBorder(ui, Color.cyan);

            ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
            ui.SetLocation(18.5f, offset, 1, 1);
            ui.SetText(CommonStringKeys.MINUS, Color.red);
            ui.SetButton(delegate { RemoveActivation(i); });
            new UIElementBorder(ui, Color.red);
            offset++;
        }
        return offset + 1;
    }

    public float DrawMoMActivations(float offset)
    {
        if (monsterComponent.activations.Length > 1)
        {
            return DepreciatedMoMActivations(offset);
        }
        if (monsterComponent.activations.Length == 1 && !game.CurrentQuest.qd.components.ContainsKey(monsterComponent.activations[0]))
        {
            return DepreciatedMoMActivations(offset);
        }

        UIElement ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
        ui.SetLocation(0, offset, 5, 1);
        ui.SetText(new StringKey("val", "X_COLON", ACTIVATIONS));

        ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
        ui.SetLocation(5, offset, 13.5f, 1);
        ui.SetButton(delegate { SetActivation(); });
        new UIElementBorder(ui);
        if (monsterComponent.activations.Length > 0)
        {
            ui.SetText(monsterComponent.activations[0]);
            ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
            ui.SetLocation(18.5f, offset, 1, 1);
            ui.SetText("<b>⇨</b>", Color.cyan);
            ui.SetTextAlignment(TextAnchor.LowerCenter);
            ui.SetButton(delegate { QuestEditorData.SelectComponent(monsterComponent.activations[0]); });
            new UIElementBorder(ui, Color.cyan);
        }

        return offset + 2;
    }

    public float DepreciatedMoMActivations(float offset)
    {
        UIElement ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
        ui.SetLocation(0, offset, 11.5f, 1);
        ui.SetText("DEPRECIATED Activations", Color.red);

        offset += 1;
        int index;
        for (index = 0; index < monsterComponent.activations.Length; index++)
        {
            int i = index;

            ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
            ui.SetLocation(0, offset, 11.5f, 1);
            ui.SetText(monsterComponent.activations[index]);
            ui.SetButton(delegate { QuestEditorData.SelectComponent(monsterComponent.activations[i]); });
            new UIElementBorder(ui);

            ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
            ui.SetLocation(11.5f, offset, 1, 1);
            ui.SetText(CommonStringKeys.MINUS, Color.red);
            ui.SetButton(delegate { RemoveActivation(i); });
            new UIElementBorder(ui, Color.red);
            offset += 1;
        }
        return offset + 1;
    }

    public float DrawInvestigatorAttacks(float offset)
    {
        UIElement ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
        ui.SetLocation(0.5f, offset, 18, 1);
        ui.SetText(new StringKey("val", "INVESTIGATOR_ATTACKS"));

        ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
        ui.SetLocation(18.5f, offset, 1, 1);
        ui.SetText(CommonStringKeys.PLUS, Color.green);
        ui.SetButton(NewAttackType);
        new UIElementBorder(ui, Color.green);
        offset += 1;

        attacksUIE = new Dictionary<string, List<UIElementEditablePaneled>>();
        foreach (string attackType in monsterComponent.investigatorAttacks.Keys)
        {
            string aType = attackType;
            attacksUIE.Add(attackType, new List<UIElementEditablePaneled>());
            ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
            ui.SetLocation(0.5f, offset, 18, 1);
            ui.SetText(new StringKey("val", attackType));

            ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
            ui.SetLocation(17.5f, offset, 1, 1);
            ui.SetText(CommonStringKeys.PLUS, Color.green);
            ui.SetButton(delegate { NewInvestigatorAttack(aType); });
            new UIElementBorder(ui, Color.green);

            ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
            ui.SetLocation(18.5f, offset, 1, 1);
            ui.SetText(CommonStringKeys.MINUS, Color.red);
            ui.SetButton(delegate { RemoveInvestigatorAttackType(aType); });
            new UIElementBorder(ui, Color.red);
            offset += 1;

            foreach (StringKey attack in monsterComponent.investigatorAttacks[attackType])
            {
                ui = new UIElement(Game.EDITOR, scrollArea.GetScrollTransform());
                ui.SetLocation(18.5f, offset, 1, 1);
                ui.SetText(CommonStringKeys.MINUS, Color.red);
                ui.SetButton(delegate { RemoveInvestigatorAttack(attackType, attack); });
                new UIElementBorder(ui, Color.red);
                offset += 1;

                UIElementEditablePaneled uie = new UIElementEditablePaneled(Game.EDITOR, scrollArea.GetScrollTransform());
                uie.SetLocation(0.5f, offset, 19, 18);
                uie.SetText(attack.Translate());
                offset += uie.HeightToTextPadding(1);
                uie.SetButton(UpdateAttacks);
                new UIElementBorder(uie);
                attacksUIE[attackType].Add(uie);
            }
        }
        return offset + 1;
    }
}
