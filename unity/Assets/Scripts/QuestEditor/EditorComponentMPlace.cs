using UnityEngine;
using UnityEngine.UIElements;
using Assets.Scripts.Content;
using Assets.Scripts.UI;
using System.Collections.Generic;
using System.Globalization;

public class EditorComponentMPlace : EditorComponent
{
    QuestData.MPlace mPlaceComponent;

    protected override bool UsesToolkitInspector => true;

    public EditorComponentMPlace(string nameIn) : base()
    {
        Game game = Game.Get();
        mPlaceComponent = game.CurrentQuest.qd.components[nameIn] as QuestData.MPlace;
        component = mPlaceComponent;
        name = component.sectionName;
        Update();
    }

    override protected void RefreshReference()
    {
        base.RefreshReference();
        mPlaceComponent = component as QuestData.MPlace;
    }

    protected override void AddSubComponents(VisualElement parent)
    {
        CameraController.SetCamera(mPlaceComponent.location);
        Game game = Game.Get();

        AddToolkitLabeledButtonRow(
            parent,
            new StringKey("val", "X_COLON", CommonStringKeys.POSITION),
            CommonStringKeys.POSITION_SNAP.Translate(),
            delegate { GetPosition(); });

        StringKey rotateKey = mPlaceComponent.rotate ? new StringKey("val", "DOWN") : new StringKey("val", "RIGHT");
        AddToolkitLabeledButtonRow(
            parent,
            new StringKey("val", "X_COLON", new StringKey("val", "ROTATION")),
            rotateKey.Translate(),
            Rotate);

        StringKey mast = mPlaceComponent.master ? new StringKey("val", "MONSTER_MASTER") : new StringKey("val", "MONSTER_MINION");
        VisualElement mastRow = AddToolkitRow(parent);
        AddToolkitButton(mastRow, mast.Translate(), MasterToggle);

        StringKey sizeKey = new StringKey("val", "DEFAULT");
        if (!mPlaceComponent.tokenSize.Equals(""))
        {
            if (float.TryParse(mPlaceComponent.tokenSize, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
            {
                sizeKey = new StringKey(null, mPlaceComponent.tokenSize, false);
            }
            else
            {
                sizeKey = new StringKey("val", mPlaceComponent.tokenSize.ToUpper());
            }
        }
        AddToolkitLabeledButtonRow(
            parent,
            new StringKey("val", "X_COLON", new StringKey("val", "SIZE")),
            sizeKey.Translate(),
            ClickSize);

        game.tokenBoard.AddHighlight(mPlaceComponent.location, "MonsterLoc", Game.EDITOR);
    }

    public void Rotate()
    {
        mPlaceComponent.rotate = !mPlaceComponent.rotate;
        Update();
    }

    public void MasterToggle()
    {
        mPlaceComponent.master = !mPlaceComponent.master;
        Update();
    }

    public void ClickSize()
    {
        UIWindowSelectionList select = new UIWindowSelectionList(SelectSize, new StringKey("val", "SELECT", new StringKey("val", "SIZE")));
        
        select.AddItem(CommonStringKeys.DEFAULT.Translate(), "");
        select.AddItem(new StringKey("val", "SMALL").Translate(), "small");
        select.AddItem(new StringKey("val", "MEDIUM").Translate(), "medium");
        select.AddItem(new StringKey("val", "HUGE").Translate(), "huge");
        select.AddItem(new StringKey("val", "MASSIVE").Translate(), "massive");
        select.AddItem(new StringKey("val", "ORIGINAL").Translate(), "Original");

        select.Draw();
    }

    public void SelectSize(string size)
    {
        mPlaceComponent.tokenSize = size;
        Update();
    }
}
