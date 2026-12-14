using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

// Inventory window (D2E)
public class InventoryWindow
{
    public InventoryWindow()
    {
        Update();
    }

    public void Update()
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
        panel.AddToClassList("valk-inventory-panel");
        UIDocumentHost.ApplyThemeClasses(panel);
        overlay.Add(panel);

        Label title = new Label(new StringKey("val", "ITEMS").Translate());
        title.AddToClassList("valk-title");
        panel.Add(title);

        ScrollView scroll = new ScrollView(ScrollViewMode.Horizontal);
        scroll.AddToClassList("valk-scroll-view");
        scroll.AddToClassList("valk-inventory-scroll");
        panel.Add(scroll);

        foreach (string s in game.CurrentQuest.items)
        {
            var itemData = game.cd.Get<ItemData>(s);
            VisualElement card = new VisualElement();
            card.AddToClassList("valk-inventory-card");

            Texture2D itemTex = ContentData.FileToTexture(itemData.image);
            if (itemTex != null)
            {
                Image img = new Image();
                img.image = itemTex;
                img.scaleMode = ScaleMode.ScaleToFit;
                img.AddToClassList("valk-inventory-img");
                card.Add(img);
            }

            Label nameLbl = new Label(itemData.name.Translate());
            nameLbl.AddToClassList("valk-inventory-name");
            card.Add(nameLbl);

            scroll.Add(card);
        }

        VisualElement goldPill = new VisualElement();
        goldPill.AddToClassList("valk-gold-pill");
        Label goldLbl = new Label(new StringKey("val", "GOLD").Translate());
        goldLbl.AddToClassList("valk-gold-label");
        goldPill.Add(goldLbl);
        Label goldVal = new Label(Mathf.RoundToInt(game.CurrentQuest.vars.GetValue("$%gold")).ToString());
        goldVal.AddToClassList("valk-gold-val");
        goldPill.Add(goldVal);
        panel.Add(goldPill);

        VisualElement footer = new VisualElement();
        footer.AddToClassList("valk-footer");
        panel.Add(footer);

        Button closeBtn = new Button(Destroyer.Dialog);
        closeBtn.text = CommonStringKeys.CLOSE.Translate();
        closeBtn.AddToClassList("valk-btn");
        closeBtn.AddToClassList("valk-btn-danger");
        footer.Add(closeBtn);
    }
}
