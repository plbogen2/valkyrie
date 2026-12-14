using UnityEngine;
using UnityEngine.UIElements;
using System.IO;
using Assets.Scripts.Content;
using Assets.Scripts.UI;
using System.Globalization;

public class EditorComponentToken : EditorComponentEvent
{
    QuestData.Token tokenComponent;

    public EditorComponentToken(string nameIn) : base(nameIn)
    {
    }

    override public void Highlight()
    {
        CameraController.SetCamera(component.location);
    }

    override protected void AddLocationType(VisualElement row)
    {
    }

    override protected void AddSubEventComponents(VisualElement parent)
    {
        tokenComponent = component as QuestData.Token;
        UIThemePalette theme = UITheme.Current;

        AddToolkitLabeledButtonRow(
            parent,
            new StringKey("val", "X_COLON", new StringKey("val", "ROTATION")),
            tokenComponent.rotation + "°",
            Rotate);

        StringKey sizeKey = new StringKey("val", "ORIGINAL");
        if (!tokenComponent.tokenSize.Equals(""))
        {
            if (float.TryParse(tokenComponent.tokenSize, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
            {
                sizeKey = new StringKey(null, tokenComponent.tokenSize, false);
            }
            else
            {
                sizeKey = new StringKey("val", tokenComponent.tokenSize.ToUpper());
            }
        }
        AddToolkitLabeledButtonRow(
            parent,
            new StringKey("val", "X_COLON", new StringKey("val", "SIZE")),
            sizeKey.Translate(),
            ClickSize);

        if (tokenComponent.customImage.Length > 0)
        {
            AddToolkitLabeledButtonRow(
                parent,
                new StringKey("val", "X_COLON", CommonStringKeys.TYPE),
                CommonStringKeys.NONE.Translate(),
                delegate { },
                theme.MutedInk);

            VisualElement customRow = AddToolkitRow(parent);
            AddToolkitRowLabel(customRow, new StringKey("val", "X_COLON", new StringKey("val", "CUSTOM_IMAGE")).Translate());
            AddToolkitButton(customRow, Path.GetFileName(tokenComponent.customImage), SetCustomImage, marginRight: 6f);
            AddToolkitButton(customRow, CommonStringKeys.RESET.Translate(), ClearCustomImage, width: 68f);
        }
        else
        {
            AddToolkitLabeledButtonRow(
                parent,
                new StringKey("val", "X_COLON", CommonStringKeys.TYPE),
                tokenComponent.tokenName,
                Type);

            AddToolkitLabeledButtonRow(
                parent,
                new StringKey("val", "X_COLON", new StringKey("val", "CUSTOM_IMAGE")),
                "None (Click to Set)",
                SetCustomImage,
                theme.MutedInk);
        }

        AddToolkitLabeledButtonRow(
            parent,
            new StringKey("val", "X_COLON", new StringKey("val", "CLICK_BEHAVIOR")),
            new StringKey("val", tokenComponent.enableClick ? "CLICK_BLINK" : "CLICK_STATIC").Translate(),
            ToggleClickEffect);

        game.CurrentQuest.ChangeAlpha(tokenComponent.sectionName, 1f);
    }

    override protected void AddEventTrigger(VisualElement parent)
    {
    }

    override protected void AddToolkitEventVarConditionComponents(VisualElement parent)
    {
    }

    public void Rotate()
    {
        tokenComponent.rotation += 90;
        if (tokenComponent.rotation > 300)
        {
            tokenComponent.rotation = 0;
        }
        Game.Get().CurrentQuest.Remove(tokenComponent.sectionName);
        Game.Get().CurrentQuest.Add(tokenComponent.sectionName);
        Update();
    }

    public void Type()
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }
        Game game = Game.Get();
        UIWindowSelectionListTraits select = new UIWindowSelectionListImage(SelectType, new StringKey("val", "SELECT", CommonStringKeys.TOKEN));

        select.AddItem(CommonStringKeys.NONE.Translate(), "{NONE}", true);

        foreach (TokenData kv in game.cd.Values<TokenData>())
        {
            select.AddItem(kv);
        }
        foreach (MonsterData kv in game.cd.Values<MonsterData>())
        {
            select.AddItem(kv);
        }
        select.ExcludeExpansions();
        select.Draw();

        // Auto selection of source
        GenericData currentTokenData = null;
        if (game.cd.ContainsKey<TokenData>(tokenComponent.tokenName))
        {
            currentTokenData = game.cd.Get<TokenData>(tokenComponent.tokenName);
        }
        else if (game.cd.ContainsKey<MonsterData>(tokenComponent.tokenName))
        {
            currentTokenData = game.cd.Get<MonsterData>(tokenComponent.tokenName);
        }
        if (currentTokenData != null)
        {
            string setID = "";
            if (currentTokenData.sets.Count > 0)
            {
                setID = currentTokenData.sets[0];
            }
            if (setID.Equals(""))
            {
                setID = "base";
            }
            select.SelectTrait(CommonStringKeys.SOURCE.Translate(), new StringKey("val", setID).Translate());
        }
    }

    public void SelectType(string token)
    {
        tokenComponent.tokenName = token.Split(" ".ToCharArray())[0];
        Game game = Game.Get();
        if (ToolsButton.IsEdgeWallOrDoorToken(tokenComponent.tokenName) &&
            game != null &&
            game.gameType is MoMGameType &&
            game.CurrentQuest != null &&
            game.CurrentQuest.qd != null &&
            ToolsButton.SnapEdgeWallOrDoorToken(
                tokenComponent.location,
                tokenComponent.tokenName,
                game.CurrentQuest.qd.components,
                ToolsButton.BuildSideMap(game),
                game.CurrentQuest.boardItems,
                out Vector2 snappedPos,
                out int snappedRot))
        {
            tokenComponent.location = snappedPos;
            tokenComponent.locationSpecified = true;
            tokenComponent.rotation = snappedRot;
        }
        game.CurrentQuest.Remove(tokenComponent.sectionName);
        game.CurrentQuest.Add(tokenComponent.sectionName);
        Update();
    }

    public void ClickSize()
    {
        UIWindowSelectionList select = new UIWindowSelectionList(SelectSize, new StringKey("val", "SELECT", new StringKey("val", "SIZE")));
        
        select.AddItem(new StringKey("val", "SMALL").Translate(), "small");
        select.AddItem(new StringKey("val", "MEDIUM").Translate(), "medium");
        select.AddItem(new StringKey("val", "HUGE").Translate(), "huge");
        select.AddItem(new StringKey("val", "MASSIVE").Translate(), "massive");
        select.AddItem(new StringKey("val", "ORIGINAL").Translate(), "Original");

        select.Draw();
    }

    public void SelectSize(string size)
    {
        tokenComponent.tokenSize = size;
        Game.Get().CurrentQuest.Remove(tokenComponent.sectionName);
        Game.Get().CurrentQuest.Add(tokenComponent.sectionName);
        Update();
    }

    public void ToggleClickEffect()
    {
        tokenComponent.enableClick = !tokenComponent.enableClick;
        Update();
    }

    public void SetCustomImage()
    {
        base.SetCustomImage(SelectCustomImage);
    }

    public void SelectCustomImage(string image)
    {
        if (image.Equals("{NONE}"))
        {
            tokenComponent.customImage = "";
        }
        else
        {
            tokenComponent.customImage = image;
            tokenComponent.tokenName = "TokenSearch";
            tokenComponent.tokenSize = "Original";
        }
        Game.Get().CurrentQuest.Remove(tokenComponent.sectionName);
        Game.Get().CurrentQuest.Add(tokenComponent.sectionName);
        Update();
    }

    public void ClearCustomImage()
    {
        tokenComponent.customImage = "";
        tokenComponent.tokenName = "TokenSearch";
        Game.Get().CurrentQuest.Remove(tokenComponent.sectionName);
        Game.Get().CurrentQuest.Add(tokenComponent.sectionName);
        Update();
    }
}
