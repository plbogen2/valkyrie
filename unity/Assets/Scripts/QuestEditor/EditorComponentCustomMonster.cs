using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Assets.Scripts.Content;
using Assets.Scripts.UI;
using UnityEngine;
using UnityEngine.UIElements;

public partial class EditorComponentCustomMonster : EditorComponent
{
    private readonly StringKey BASE = new StringKey("val", "BASE");
    private readonly StringKey NAME = new StringKey("val", "NAME");
    private readonly StringKey ACTIVATIONS = new StringKey("val", "ACTIVATIONS");
    private readonly StringKey INFO = new StringKey("val", "INFO");
    private readonly StringKey HEALTH = new StringKey("val", "HEALTH");
    private readonly StringKey HEALTH_HERO = new StringKey("val", "HEALTH_HERO");
    private readonly StringKey SELECT_IMAGE = new StringKey("val", "SELECT_IMAGE");
    private readonly StringKey PLACE_IMG = new StringKey("val", "PLACE_IMG");
    private readonly StringKey IMAGE = new StringKey("val", "IMAGE");
    private readonly StringKey ORIGINAL = new StringKey("val", "ORIGINAL");
    private readonly StringKey DEFAULT = new StringKey("val", "DEFAULT");

    QuestData.CustomMonster monsterComponent;

    TextField nameField;
    TextField infoField;
    Dictionary<string, List<TextField>> attacksFields;
    TextField healthField;
    TextField healthHeroField;
    TextField horrorField;
    TextField awarenessField;

    protected override bool UsesToolkitInspector => true;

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

    protected override void AddSubComponents(VisualElement parent)
    {
        Game game = Game.Get();
        UIThemePalette theme = UITheme.Current;

        AddToolkitLabeledButtonRow(
            parent,
            new StringKey("val", "X_COLON", BASE),
            string.IsNullOrEmpty(monsterComponent.baseMonster) ? "{NONE}" : monsterComponent.baseMonster,
            SetBase);

        VisualElement nameRow = AddToolkitRow(parent);
        AddToolkitRowLabel(nameRow, new StringKey("val", "X_COLON", NAME).Translate());
        if (monsterComponent.baseMonster.Length == 0 || monsterComponent.monsterName.KeyExists())
        {
            nameField = AddToolkitInlineField(nameRow, monsterComponent.monsterName.Translate(), UpdateName, marginRight: monsterComponent.baseMonster.Length > 0 ? 6f : 0f);
            if (monsterComponent.baseMonster.Length > 0)
            {
                AddToolkitButton(nameRow, CommonStringKeys.RESET.Translate(), ClearName, width: 68f);
            }
        }
        else
        {
            AddToolkitButton(nameRow, CommonStringKeys.SET.Translate(), SetName);
        }

        if (game.gameType is D2EGameType)
        {
            VisualElement infoHdr = AddToolkitRow(parent, 4f);
            infoHdr.style.justifyContent = Justify.SpaceBetween;
            Label infoLbl = new Label(new StringKey("val", "X_COLON", INFO).Translate());
            infoLbl.style.fontSize = 13;
            infoLbl.style.color = theme.MutedInk;
            infoHdr.Add(infoLbl);
            if (monsterComponent.baseMonster.Length == 0 || monsterComponent.info.KeyExists())
            {
                if (monsterComponent.baseMonster.Length > 0)
                {
                    AddToolkitButton(infoHdr, CommonStringKeys.RESET.Translate(), ClearInfo, width: 68f);
                }
                infoField = AddToolkitMultilineField(parent, monsterComponent.info.Translate(), 72, UpdateInfo);
            }
            else
            {
                AddToolkitButton(infoHdr, CommonStringKeys.SET.Translate(), SetInfo, width: 68f);
            }

            DrawD2EActivations(parent);
        }
        else
        {
            DrawMoMActivations(parent);
        }

        VisualElement traitHdr = AddToolkitRow(parent, 4f);
        traitHdr.style.justifyContent = Justify.SpaceBetween;
        Label traitLbl = new Label(new StringKey("val", "X_COLON", CommonStringKeys.TRAITS).Translate());
        traitLbl.style.fontSize = 13;
        traitLbl.style.color = theme.MutedInk;
        traitHdr.Add(traitLbl);
        AddToolkitButton(traitHdr, CommonStringKeys.PLUS.Translate(), AddTrait, width: 28f, textColor: theme.PositiveInk);

        for (int index = 0; index < monsterComponent.traits.Length; index++)
        {
            int i = index;
            VisualElement r = AddToolkitRow(parent, 4f);
            Label l = new Label(new StringKey("val", monsterComponent.traits[index]).Translate());
            l.style.flexGrow = 1;
            l.style.fontSize = 13;
            l.style.color = theme.PrimaryInk;
            l.style.backgroundColor = theme.Elevated;
            l.style.paddingTop = 4;
            l.style.paddingBottom = 4;
            l.style.paddingLeft = 8;
            l.style.marginRight = 6;
            r.Add(l);
            AddToolkitButton(r, CommonStringKeys.MINUS.Translate(), delegate { RemoveTrait(i); }, isDestructive: true, width: 28f);
        }

        VisualElement healthRow = AddToolkitRow(parent);
        AddToolkitRowLabel(healthRow, new StringKey("val", "X_COLON", HEALTH).Translate(), 72f);
        if (monsterComponent.baseMonster.Length == 0 || monsterComponent.healthDefined)
        {
            healthField = AddToolkitInlineField(healthRow, monsterComponent.healthBase.ToString(CultureInfo.InvariantCulture), UpdateHealth, width: 52f);
            AddToolkitRowLabel(healthRow, new StringKey("val", "X_COLON", HEALTH_HERO).Translate(), 72f);
            healthHeroField = AddToolkitInlineField(healthRow, monsterComponent.healthPerHero.ToString(CultureInfo.InvariantCulture), UpdateHealthHero, width: 52f);
            if (monsterComponent.baseMonster.Length > 0)
            {
                AddToolkitButton(healthRow, CommonStringKeys.RESET.Translate(), ClearHealth, width: 64f);
            }
        }
        else
        {
            AddToolkitButton(healthRow, CommonStringKeys.SET.Translate(), SetHealth);
        }

        if (game.gameType is MoMGameType)
        {
            VisualElement horrorRow = AddToolkitRow(parent);
            AddToolkitRowLabel(horrorRow, new StringKey("val", "X_COLON", new StringKey("val", "horror")).Translate());
            if (monsterComponent.baseMonster.Length == 0 || monsterComponent.horrorDefined)
            {
                horrorField = AddToolkitInlineField(horrorRow, monsterComponent.horror.ToString(), UpdateHorror, width: 64f);
                if (monsterComponent.baseMonster.Length > 0)
                {
                    AddToolkitButton(horrorRow, CommonStringKeys.RESET.Translate(), ClearHorror, width: 68f);
                }
            }
            else
            {
                AddToolkitButton(horrorRow, CommonStringKeys.SET.Translate(), SetHorror);
            }

            VisualElement awareRow = AddToolkitRow(parent);
            AddToolkitRowLabel(awareRow, new StringKey("val", "X_COLON", new StringKey("val", "AWARENESS")).Translate());
            if (monsterComponent.baseMonster.Length == 0 || monsterComponent.awarenessDefined)
            {
                awarenessField = AddToolkitInlineField(awareRow, monsterComponent.awareness.ToString(), UpdateAwareness, width: 64f);
                if (monsterComponent.baseMonster.Length > 0)
                {
                    AddToolkitButton(awareRow, CommonStringKeys.RESET.Translate(), ClearAwareness, width: 68f);
                }
            }
            else
            {
                AddToolkitButton(awareRow, CommonStringKeys.SET.Translate(), SetAwareness);
            }

            DrawInvestigatorAttacks(parent);
        }

        VisualElement imgRow = AddToolkitRow(parent);
        AddToolkitRowLabel(imgRow, new StringKey("val", "X_COLON", IMAGE).Translate());
        if (monsterComponent.baseMonster.Length == 0 || monsterComponent.imagePath.Length > 0)
        {
            AddToolkitButton(imgRow, string.IsNullOrEmpty(monsterComponent.imagePath) ? "{NONE}" : Path.GetFileName(monsterComponent.imagePath), SetImage, marginRight: monsterComponent.baseMonster.Length > 0 ? 6f : 0f);
            if (monsterComponent.baseMonster.Length > 0)
            {
                AddToolkitButton(imgRow, CommonStringKeys.RESET.Translate(), ClearImage, width: 68f);
            }
        }
        else
        {
            AddToolkitButton(imgRow, CommonStringKeys.SET.Translate(), SetImage);
        }

        VisualElement placeRow = AddToolkitRow(parent);
        AddToolkitRowLabel(placeRow, new StringKey("val", "X_COLON", PLACE_IMG).Translate());
        if (monsterComponent.baseMonster.Length == 0 || monsterComponent.imagePlace.Length > 0)
        {
            AddToolkitButton(placeRow, string.IsNullOrEmpty(monsterComponent.imagePlace) ? "{NONE}" : Path.GetFileName(monsterComponent.imagePlace), SetImagePlace, marginRight: monsterComponent.baseMonster.Length > 0 ? 6f : 0f);
            if (monsterComponent.baseMonster.Length > 0)
            {
                AddToolkitButton(placeRow, CommonStringKeys.RESET.Translate(), ClearImagePlace, width: 68f);
            }
        }
        else
        {
            AddToolkitButton(placeRow, CommonStringKeys.SET.Translate(), SetImagePlace);
        }

        if (game.gameType is MoMGameType)
        {
            VisualElement evadeRow = AddToolkitRow(parent);
            AddToolkitRowLabel(evadeRow, new StringKey("val", "X_COLON", new StringKey("val", "EVADE")).Translate());
            AddToolkitButton(evadeRow, string.IsNullOrEmpty(monsterComponent.evadeEvent) ? "{NONE}" : monsterComponent.evadeEvent, SetEvade, marginRight: monsterComponent.evadeEvent.Length > 0 ? 4f : 0f);
            if (monsterComponent.evadeEvent.Length > 0)
            {
                AddToolkitButton(evadeRow, "⇨", delegate { QuestEditorData.SelectComponent(monsterComponent.evadeEvent); }, width: 32f, textColor: Color.cyan);
            }

            VisualElement horrorEvRow = AddToolkitRow(parent);
            AddToolkitRowLabel(horrorEvRow, new StringKey("val", "X_COLON", new StringKey("val", "horror")).Translate());
            AddToolkitButton(horrorEvRow, string.IsNullOrEmpty(monsterComponent.horrorEvent) ? "{NONE}" : monsterComponent.horrorEvent, SetHorrorEvent, marginRight: monsterComponent.horrorEvent.Length > 0 ? 4f : 0f);
            if (monsterComponent.horrorEvent.Length > 0)
            {
                AddToolkitButton(horrorEvRow, "⇨", delegate { QuestEditorData.SelectComponent(monsterComponent.horrorEvent); }, width: 32f, textColor: Color.cyan);
            }
        }
    }

    private void DrawD2EActivations(VisualElement parent)
    {
        UIThemePalette theme = UITheme.Current;
        VisualElement hdr = AddToolkitRow(parent, 4f);
        hdr.style.justifyContent = Justify.SpaceBetween;
        Label lbl = new Label(new StringKey("val", "X_COLON", ACTIVATIONS).Translate());
        lbl.style.fontSize = 13;
        lbl.style.color = theme.MutedInk;
        hdr.Add(lbl);
        AddToolkitButton(hdr, CommonStringKeys.PLUS.Translate(), delegate { AddActivation(); }, width: 28f, textColor: theme.PositiveInk);

        for (int index = 0; index < monsterComponent.activations.Length; index++)
        {
            int i = index;
            VisualElement r = AddToolkitRow(parent, 4f);
            AddToolkitButton(r, monsterComponent.activations[index], delegate { AddActivation(i); }, marginRight: 4f);
            AddToolkitButton(r, "⇨", delegate { QuestEditorData.SelectComponent("Activation" + monsterComponent.activations[i]); }, width: 32f, marginRight: 4f, textColor: Color.cyan);
            AddToolkitButton(r, CommonStringKeys.MINUS.Translate(), delegate { RemoveActivation(i); }, isDestructive: true, width: 28f);
        }
    }

    private void DrawMoMActivations(VisualElement parent)
    {
        if (monsterComponent.activations.Length > 1 ||
            (monsterComponent.activations.Length == 1 && !game.CurrentQuest.qd.components.ContainsKey(monsterComponent.activations[0])))
        {
            Label depLbl = new Label("DEPRECIATED Activations");
            depLbl.style.fontSize = 13;
            depLbl.style.color = Color.red;
            depLbl.style.marginBottom = 4;
            parent.Add(depLbl);

            for (int index = 0; index < monsterComponent.activations.Length; index++)
            {
                int i = index;
                VisualElement r = AddToolkitRow(parent, 4f);
                AddToolkitButton(r, monsterComponent.activations[index], delegate { QuestEditorData.SelectComponent(monsterComponent.activations[i]); }, marginRight: 4f);
                AddToolkitButton(r, CommonStringKeys.MINUS.Translate(), delegate { RemoveActivation(i); }, isDestructive: true, width: 28f);
            }
            return;
        }

        VisualElement row = AddToolkitRow(parent);
        AddToolkitRowLabel(row, new StringKey("val", "X_COLON", ACTIVATIONS).Translate());
        AddToolkitButton(row, monsterComponent.activations.Length > 0 ? monsterComponent.activations[0] : "{NONE}", SetActivation, marginRight: monsterComponent.activations.Length > 0 ? 4f : 0f);
        if (monsterComponent.activations.Length > 0)
        {
            AddToolkitButton(row, "⇨", delegate { QuestEditorData.SelectComponent(monsterComponent.activations[0]); }, width: 32f, textColor: Color.cyan);
        }
    }

    private void DrawInvestigatorAttacks(VisualElement parent)
    {
        UIThemePalette theme = UITheme.Current;
        VisualElement hdr = AddToolkitRow(parent, 4f);
        hdr.style.justifyContent = Justify.SpaceBetween;
        Label lbl = new Label(new StringKey("val", "INVESTIGATOR_ATTACKS").Translate());
        lbl.style.fontSize = 13;
        lbl.style.color = theme.MutedInk;
        hdr.Add(lbl);
        AddToolkitButton(hdr, CommonStringKeys.PLUS.Translate(), NewAttackType, width: 28f, textColor: theme.PositiveInk);

        attacksFields = new Dictionary<string, List<TextField>>();
        foreach (string attackType in monsterComponent.investigatorAttacks.Keys)
        {
            string aType = attackType;
            attacksFields.Add(attackType, new List<TextField>());

            VisualElement typeHdr = AddToolkitRow(parent, 4f);
            Label tLbl = new Label(new StringKey("val", attackType).Translate());
            tLbl.style.flexGrow = 1;
            tLbl.style.fontSize = 13;
            tLbl.style.color = theme.PrimaryInk;
            typeHdr.Add(tLbl);
            AddToolkitButton(typeHdr, CommonStringKeys.PLUS.Translate(), delegate { NewInvestigatorAttack(aType); }, width: 28f, marginRight: 4f, textColor: theme.PositiveInk);
            AddToolkitButton(typeHdr, CommonStringKeys.MINUS.Translate(), delegate { RemoveInvestigatorAttackType(aType); }, isDestructive: true, width: 28f);

            foreach (StringKey attack in monsterComponent.investigatorAttacks[attackType])
            {
                VisualElement atkHdr = AddToolkitRow(parent, 2f);
                atkHdr.style.justifyContent = Justify.FlexEnd;
                AddToolkitButton(atkHdr, CommonStringKeys.MINUS.Translate(), delegate { RemoveInvestigatorAttack(aType, attack); }, isDestructive: true, width: 28f);
                TextField tf = AddToolkitMultilineField(parent, attack.Translate(), 60, UpdateAttacks);
                attacksFields[attackType].Add(tf);
            }
        }
    }
}
