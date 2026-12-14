using UnityEngine;
using UnityEngine.UIElements;
using Assets.Scripts.Content;
using Assets.Scripts.UI;

public class EditorComponentDoor : EditorComponentEvent
{
    private readonly StringKey COLOR = new StringKey("val", "COLOR");

    QuestData.Door doorComponent;

    public EditorComponentDoor(string nameIn) : base(nameIn)
    {
    }

    override protected void AddPosition(VisualElement parent)
    {
        AddToolkitLabeledButtonRow(
            parent,
            new StringKey("val", "X_COLON", CommonStringKeys.POSITION),
            CommonStringKeys.POSITION_SNAP.Translate(),
            delegate { GetPosition(); });
    }

    override protected void AddSubEventComponents(VisualElement parent)
    {
        doorComponent = component as QuestData.Door;

        AddToolkitLabeledButtonRow(
            parent,
            new StringKey("val", "X_COLON", new StringKey("val", "ROTATION")),
            doorComponent.rotation.ToString() + "˚",
            Rotate);

        VisualElement colRow = AddToolkitRow(parent);
        AddToolkitButton(colRow, COLOR.Translate(), Colour);

        game.CurrentQuest.ChangeAlpha(doorComponent.sectionName, 1f);
    }

    override protected void AddEventTrigger(VisualElement parent)
    {
    }

    public void Rotate()
    {
        if (doorComponent.rotation == 0)
        {
            doorComponent.rotation = 90;
        }
        else
        {
            doorComponent.rotation = 0;
        }
        Game.Get().CurrentQuest.Remove(doorComponent.sectionName);
        Game.Get().CurrentQuest.Add(doorComponent.sectionName);
        Update();
    }

    public void Colour()
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }

        UIWindowSelectionList select = new UIWindowSelectionList(SelectColour, CommonStringKeys.SELECT_ITEM);

        foreach (string s in ColorUtil.LookUp().Keys)
        {
            select.AddItem(s);
        }

        select.Draw();
    }

    public void SelectColour(string color)
    {
        doorComponent.colourName = color;
        Game.Get().CurrentQuest.Remove(doorComponent.sectionName);
        Game.Get().CurrentQuest.Add(doorComponent.sectionName);
        Update();
    }

}
