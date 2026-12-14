using UnityEngine;
using UnityEngine.UIElements;
using Assets.Scripts.Content;

public class EditorComponentActivation : EditorComponent
{
    private readonly StringKey ABILITY = new StringKey("val", "ABILITY");
    private readonly StringKey MONSTER_MASTER = new StringKey("val", "MONSTER_MASTER");
    private readonly StringKey MONSTER_MINION = new StringKey("val", "MONSTER_MINION");
    private readonly StringKey FIRST = new StringKey("val", "FIRST");
    private readonly StringKey NOT_FIRST = new StringKey("val", "NOT_FIRST");
    private readonly StringKey INITIAL_MESSAGE = new StringKey("val", "INITIAL_MESSAGE");
    private readonly StringKey UNABLE_BUTTON = new StringKey("val", "UNABLE_BUTTON");
    private readonly StringKey ATTACK_MESSAGE = new StringKey("val", "ATTACK_MESSAGE");
    private readonly StringKey NO_ATTACK_MESSAGE = new StringKey("val", "NO_ATTACK_MESSAGE");

    QuestData.Activation activationComponent;

    TextField abilityField;
    TextField moveButtonField;
    TextField masterActionsField;
    TextField minionActionsField;
    TextField moveField;

    protected override bool UsesToolkitInspector => true;

    public EditorComponentActivation(string nameIn) : base()
    {
        Game game = Game.Get();
        activationComponent = game.CurrentQuest.qd.components[nameIn] as QuestData.Activation;
        component = activationComponent;
        name = component.sectionName;
        Update();
    }

    override protected void RefreshReference()
    {
        base.RefreshReference();
        activationComponent = component as QuestData.Activation;
    }

    protected override void AddSubComponents(VisualElement parent)
    {
        if (game.gameType is MoMGameType)
        {
            MoMActivation(parent);
        }
        else
        {
            D2EActivation(parent);
        }
    }

    private void D2EActivation(VisualElement parent)
    {
        AddToolkitFieldLabel(parent, new StringKey("val", "X_COLON", ABILITY));
        abilityField = AddToolkitMultilineField(parent, activationComponent.ability.Translate(), 76, UpdateAbility);

        AddToolkitLabeledButtonRow(
            parent,
            new StringKey("val", "X_COLON", MONSTER_MASTER),
            (activationComponent.masterFirst ? FIRST : NOT_FIRST).Translate(),
            ToggleMasterFirst);
        masterActionsField = AddToolkitMultilineField(parent, activationComponent.masterActions.Translate(true), 76, UpdateMasterActions);

        AddToolkitLabeledButtonRow(
            parent,
            new StringKey("val", "X_COLON", MONSTER_MINION),
            (activationComponent.minionFirst ? FIRST : NOT_FIRST).Translate(),
            ToggleMinionFirst);
        minionActionsField = AddToolkitMultilineField(parent, activationComponent.minionActions.Translate(true), 76, UpdateMinionActions);

        if (activationComponent.tests == null)
            activationComponent.tests = new VarTests();

        AddToolkitEventVarConditionComponents(parent);
    }

    private void MoMActivation(VisualElement parent)
    {
        AddToolkitFieldLabel(parent, new StringKey("val", "X_COLON", INITIAL_MESSAGE));
        abilityField = AddToolkitMultilineField(parent, activationComponent.ability.Translate(true), 76, UpdateAbility);

        VisualElement mbRow = AddToolkitRow(parent);
        AddToolkitRowLabel(mbRow, UNABLE_BUTTON.Translate(), 148f);
        moveButtonField = AddToolkitInlineField(mbRow, activationComponent.moveButton.Translate(true), UpdateMoveButton, marginRight: 0f);

        AddToolkitFieldLabel(parent, new StringKey("val", "X_COLON", ATTACK_MESSAGE));
        masterActionsField = AddToolkitMultilineField(parent, activationComponent.masterActions.Translate(true), 76, UpdateMasterActions);

        AddToolkitFieldLabel(parent, new StringKey("val", "X_COLON", NO_ATTACK_MESSAGE));
        moveField = AddToolkitMultilineField(parent, activationComponent.move.Translate(true), 64, UpdateMove);
    }

    public void UpdateAbility()
    {
        string text = abilityField != null ? abilityField.value : "";
        if (!string.IsNullOrEmpty(text))
        {
            LocalizationRead.updateScenarioText(activationComponent.ability_key, text);
        }
    }

    public void UpdateMoveButton()
    {
        string text = moveButtonField != null ? moveButtonField.value : "";
        if (string.IsNullOrEmpty(text))
        {
            LocalizationRead.dicts["qst"].Remove(activationComponent.movebutton_key);
        }
        else
        {
            LocalizationRead.updateScenarioText(activationComponent.movebutton_key, text);
        }
    }

    public void UpdateMasterActions()
    {
        string text = masterActionsField != null ? masterActionsField.value : "";
        if (string.IsNullOrEmpty(text))
        {
            LocalizationRead.dicts["qst"].Remove(activationComponent.master_key);
        }
        else
        {
            LocalizationRead.updateScenarioText(activationComponent.master_key, text);
        }
    }

    public void UpdateMinionActions()
    {
        string text = minionActionsField != null ? minionActionsField.value : "";
        if (string.IsNullOrEmpty(text))
        {
            LocalizationRead.dicts["qst"].Remove(activationComponent.minion_key);
        }
        else
        {
            LocalizationRead.updateScenarioText(activationComponent.minion_key, text);
        }
    }

    public void UpdateMove()
    {
        string text = moveField != null ? moveField.value : "";
        if (string.IsNullOrEmpty(text))
        {
            LocalizationRead.dicts["qst"].Remove(activationComponent.move_key);
        }
        else
        {
            LocalizationRead.updateScenarioText(activationComponent.move_key, text);
        }
    }

    public void ToggleMasterFirst()
    {
        activationComponent.masterFirst = !activationComponent.masterFirst;
        Update();
    }

    public void ToggleMinionFirst()
    {
        activationComponent.minionFirst = !activationComponent.minionFirst;
        Update();
    }
}
