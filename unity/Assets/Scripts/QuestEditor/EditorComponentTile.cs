using UnityEngine;
using UnityEngine.UIElements;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using Assets.Scripts.Content;
using Assets.Scripts.UI;
using System.Globalization;

public class EditorComponentTile : EditorComponent
{
    QuestData.Tile tileComponent;

    protected override bool UsesToolkitInspector => true;

    public EditorComponentTile(string nameIn) : base()
    {
        Game game = Game.Get();
        tileComponent = game.CurrentQuest.qd.components[nameIn] as QuestData.Tile;
        component = tileComponent;
        name = component.sectionName;
        Update();
    }

    override protected void RefreshReference()
    {
        base.RefreshReference();
        tileComponent = component as QuestData.Tile;
    }

    protected override void AddSubComponents(VisualElement parent)
    {
        Game game = Game.Get();
        CameraController.SetCamera(tileComponent.location);

        AddToolkitLabeledButtonRow(
            parent,
            new StringKey("val", "X_COLON", new StringKey("val", "IMAGE")),
            tileComponent.tileSideName.Length == 0 ? "{NONE}" : tileComponent.tileSideName,
            ChangeTileSide);

        VisualElement customRow = AddToolkitRow(parent);
        AddToolkitRowLabel(customRow, new StringKey("val", "X_COLON", new StringKey("val", "CUSTOM_IMAGE")).Translate());
        if (tileComponent.customImage.Length > 0)
        {
            AddToolkitButton(customRow, System.IO.Path.GetFileName(tileComponent.customImage), SetCustomImage, marginRight: 6f);
            AddToolkitButton(customRow, CommonStringKeys.RESET.Translate(), ClearCustomImage, width: 72f);

            VisualElement posImgRow = AddToolkitRow(parent);
            AddToolkitRowLabel(posImgRow, new StringKey("val", "X_COLON", CommonStringKeys.TOP).Translate(), 64f);
            AddToolkitButton(posImgRow, tileComponent.top.ToString(CultureInfo.InvariantCulture), SetTop, marginRight: 8f);
            AddToolkitRowLabel(posImgRow, new StringKey("val", "X_COLON", CommonStringKeys.LEFT).Translate(), 64f);
            AddToolkitButton(posImgRow, tileComponent.left.ToString(CultureInfo.InvariantCulture), SetLeft);
        }
        else
        {
            AddToolkitButton(customRow, CommonStringKeys.SET.Translate(), SetCustomImage);
        }

        VisualElement posRow = AddToolkitRow(parent);
        AddToolkitRowLabel(posRow, new StringKey("val", "X_COLON", CommonStringKeys.POSITION).Translate());
        AddToolkitButton(posRow, CommonStringKeys.POSITION_SNAP.Translate(), delegate { GetPosition(); }, marginRight: 6f);
        AddToolkitButton(posRow, CommonStringKeys.POSITION_FREE.Translate(), delegate { GetPosition(false); });

        VisualElement rotRow = AddToolkitRow(parent);
        AddToolkitRowLabel(rotRow, new StringKey("val", "X_COLON", new StringKey("val", "ROTATION")).Translate());
        AddToolkitButton(rotRow, tileComponent.rotation.ToString(), TileRotate, marginRight: 6f);
        AddToolkitButton(rotRow, "-90°", delegate { ToolsButton.RotateSelected(-90); }, width: 64f, marginRight: 6f, textColor: new Color(0.85f, 0.92f, 1f));
        AddToolkitButton(rotRow, "+90°", delegate { ToolsButton.RotateSelected(90); }, width: 64f, textColor: new Color(0.85f, 0.92f, 1f));

        game.tokenBoard.AddHighlight(tileComponent.location, "TileAnchor", Game.EDITOR);
        game.CurrentQuest.ChangeAlpha(tileComponent.sectionName, 1f);
    }

    public void ChangeTileSide()
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }
        Game game = Game.Get();
        UIWindowSelectionListTraits select = new UIWindowSelectionListImage(SelectTileSide, new StringKey("val", "SELECT", CommonStringKeys.TILE));

        // Work out what sides are used
        HashSet<string> usedSides = new HashSet<string>();
        foreach (KeyValuePair<string, QuestData.QuestComponent> kv in game.CurrentQuest.qd.components)
        {
            QuestData.Tile t = kv.Value as QuestData.Tile;
            if (t != null && t.tileSideName.Length > 0)
            {
                usedSides.Add(t.tileSideName);
                if (game.cd.ContainsKey<TileSideData>(t.tileSideName))
                {
                    usedSides.Add(game.cd.Get<TileSideData>(t.tileSideName).reverse);
                }
            }
        }

        foreach (KeyValuePair<string, TileSideData> kv in game.cd.GetAll<TileSideData>())
        {
            if (usedSides.Contains(kv.Key))
            {
                select.AddItem(kv.Value, new Color(0.4f, 0.4f, 1));
            }
            else
            {
                select.AddItem(kv.Value);
            }
        }
        select.ExcludeExpansions();
        select.Draw();

        // Auto selection of source
        TileSideData currentTileData = null;
        if (game.cd.ContainsKey<TileSideData>(tileComponent.tileSideName))
        {
            currentTileData = game.cd.Get<TileSideData>(tileComponent.tileSideName);
        }
        if (currentTileData != null)
        {
            string setID = "";
            if (currentTileData.sets.Count > 0)
            {
                setID = currentTileData.sets[0];
            }
            if (setID.Equals(""))
            {
                setID = "base";
            }
            select.SelectTrait(CommonStringKeys.SOURCE.Translate(), new StringKey("val", setID).Translate());
        }
    }

    public void SelectTileSide(string tile)
    {
        Game game = Game.Get();
        tileComponent.tileSideName = tile.Split(" ".ToCharArray())[0];
        tileComponent.tileSideNames = string.IsNullOrEmpty(tileComponent.tileSideName)
            ? new string[0]
            : new string[] { tileComponent.tileSideName };
        tileComponent.customImage = "";
        tileComponent.top = 0;
        tileComponent.left = 0;
        game.CurrentQuest.Remove(tileComponent.sectionName);
        game.CurrentQuest.Add(tileComponent.sectionName);
        Update();
    }

    public void TileRotate()
    {
        if (tileComponent.rotation == 0)
        {
            tileComponent.rotation = 90;
        }
        else if (tileComponent.rotation > 0 && tileComponent.rotation <= 100)
        {
            tileComponent.rotation = 180;
        }
        else if (tileComponent.rotation > 100 && tileComponent.rotation <= 190)
        {
            tileComponent.rotation = 270;
        }
        else
        {
            tileComponent.rotation = 0;
        }

        Game game = Game.Get();
        game.CurrentQuest.Remove(tileComponent.sectionName);
        game.CurrentQuest.Add(tileComponent.sectionName);

        game.CurrentQuest.Remove(tileComponent.sectionName);
        game.CurrentQuest.Add(tileComponent.sectionName);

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
            tileComponent.customImage = "";
            tileComponent.top = 0;
            tileComponent.left = 0;
        }
        else
        {
            tileComponent.customImage = image;
            tileComponent.tileSideName = "";
        }
        Game.Get().CurrentQuest.Remove(tileComponent.sectionName);
        Game.Get().CurrentQuest.Add(tileComponent.sectionName);
        Update();
    }

    public void ClearCustomImage()
    {
        tileComponent.customImage = "";
        tileComponent.tileSideName = Game.Get().cd.Keys<TileSideData>().FirstOrDefault();
        if (tileComponent.tileSideName == null) tileComponent.tileSideName = "";
        tileComponent.top = 0;
        tileComponent.left = 0;
        Game.Get().CurrentQuest.Remove(tileComponent.sectionName);
        Game.Get().CurrentQuest.Add(tileComponent.sectionName);
        Update();
    }

    public void SetTop()
    {
        Game game = Game.Get();
        string initial = tileComponent.top.ToString();
        // Allow negative numbers
        initial = initial.Replace(",", ".");
        QuestEditorTextEdit db = new QuestEditorTextEdit(
            new StringKey("val", "X_COLON", CommonStringKeys.TOP), 
            initial,
            delegate(string s)
            {
                 float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out tileComponent.top); 
                 Update(); 
            });
        db.SetDecimalOnly(true);
        db.EditText();
    }

    public void SetLeft()
    {
        Game game = Game.Get();
        string initial = tileComponent.left.ToString();
        // Allow negative numbers
        initial = initial.Replace(",", ".");
        QuestEditorTextEdit db = new QuestEditorTextEdit(
            new StringKey("val", "X_COLON", CommonStringKeys.LEFT), 
            initial,
            delegate(string s)
            {
                 float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out tileComponent.left); 
                 Update(); 
            });
        db.SetDecimalOnly(true);
        db.EditText();
    }
}
