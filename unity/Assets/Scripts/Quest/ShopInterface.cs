using System.Collections.Generic;
using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

// Shop interface (D2E)
public class ShopInterface : Quest.BoardComponent
{
    QuestData.Event eventData;
    private VisualElement shopPanel;

    public ShopInterface(List<string> items, Game gameObject, string eventName) : base(gameObject)
    {
        game = gameObject;
        if (!game.CurrentQuest.shops.ContainsKey(eventName))
        {
            List<string> contentItems = new List<string>();
            foreach (string s in items)
            {
                if (game.CurrentQuest.itemSelect.ContainsKey(s))
                {
                    contentItems.Add(game.CurrentQuest.itemSelect[s]);
                }
            }
            game.CurrentQuest.shops.Add(eventName, contentItems);
        }
        eventData = game.CurrentQuest.qd.components[eventName] as QuestData.Event;

        Update();
    }

    public override QuestData.Event GetEvent()
    {
        return null;
    }

    public override void Remove()
    {
        shopPanel?.RemoveFromHierarchy();
        shopPanel = null;
        foreach (GameObject go in GameObject.FindGameObjectsWithTag(Game.SHOP))
            Object.Destroy(go);
        game.CurrentQuest.activeShop = "";
    }

    public void Update()
    {
        Remove();
        game.CurrentQuest.activeShop = eventData.sectionName;

        VisualElement hud = UIDocumentHost.GetHudLayer();
        if (hud == null) return;

        shopPanel = new VisualElement();
        shopPanel.name = "valk-shop";
        shopPanel.AddToClassList("valk-shop-panel");
        UIDocumentHost.ApplyThemeClasses(shopPanel);
        hud.Add(shopPanel);

        DrawButtons();
        DrawShopItems();
        DrawPartyItems();
    }

    private void DrawButtons()
    {
        VisualElement col = new VisualElement();
        col.AddToClassList("valk-shop-actions-col");
        shopPanel.Add(col);

        VisualElement btnGroup = new VisualElement();
        col.Add(btnGroup);

        for (int i = 0; i < eventData.buttons.Count; i++)
        {
            StringKey label = new StringKey(null, EventManager.OutputSymbolReplace(eventData.buttons[i].Label.Translate()), false);
            Color32 colour = Color.white;
            string colorRGB = ColorUtil.FromName(eventData.buttons[i].Color);
            if ((colorRGB.Length != 7 && colorRGB.Length != 9) || (colorRGB[0] != '#'))
            {
                Game.Get().CurrentQuest.log.Add(new Quest.LogEntry("Warning: Button color must be in #RRGGBB format or a known name", true));
            }

            colour.r = System.Convert.ToByte(colorRGB.Substring(1, 2), 16);
            colour.g = System.Convert.ToByte(colorRGB.Substring(3, 2), 16);
            colour.b = System.Convert.ToByte(colorRGB.Substring(5, 2), 16);
            colour.a = colorRGB.Length == 9 ? System.Convert.ToByte(colorRGB.Substring(7, 2), 16) : (byte)255;

            int tmp = i;
            Button btn = new Button(() => OnButton(tmp));
            btn.text = label.Translate();
            btn.AddToClassList("valk-btn");
            btn.AddToClassList("valk-setwindow-btn");
            Color c = colour;
            btn.style.color = c;
            btn.style.borderTopColor = c;
            btn.style.borderBottomColor = c;
            btn.style.borderLeftColor = c;
            btn.style.borderRightColor = c;
            btnGroup.Add(btn);
        }

        VisualElement goldPill = new VisualElement();
        goldPill.AddToClassList("valk-gold-pill");
        Label goldLbl = new Label(new StringKey("val", "GOLD").Translate());
        goldLbl.AddToClassList("valk-gold-label");
        goldPill.Add(goldLbl);
        Label goldVal = new Label(Mathf.RoundToInt(game.CurrentQuest.vars.GetValue("$%gold")).ToString());
        goldVal.AddToClassList("valk-gold-val");
        goldPill.Add(goldVal);
        col.Add(goldPill);
    }

    public void OnButton(int i)
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null || UIDocumentHost.GetModalLayer().childCount > 0) return;
        game.CurrentQuest.Save();
        game.CurrentQuest.eManager.EndEvent(eventData, i);
    }

    private void DrawShopItems()
    {
        VisualElement col = new VisualElement();
        col.AddToClassList("valk-shop-list-col");
        shopPanel.Add(col);

        Label hdr = new Label(new StringKey("val", "BUY").Translate());
        hdr.AddToClassList("valk-title");
        col.Add(hdr);

        ScrollView scroll = new ScrollView();
        scroll.AddToClassList("valk-scroll-view");
        scroll.style.flexGrow = 1;
        col.Add(scroll);

        foreach (string itemName in game.CurrentQuest.shops[eventData.sectionName])
        {
            string captured = itemName;
            ItemData itemData = game.cd.Get<ItemData>(itemName);
            scroll.Add(BuildShopItemRow(itemData, GetPurchasePrice(itemData), () => Buy(captured)));
        }
    }

    private void DrawPartyItems()
    {
        VisualElement col = new VisualElement();
        col.AddToClassList("valk-shop-list-col");
        shopPanel.Add(col);

        Label hdr = new Label(new StringKey("val", "SELL").Translate());
        hdr.AddToClassList("valk-title");
        col.Add(hdr);

        ScrollView scroll = new ScrollView();
        scroll.AddToClassList("valk-scroll-view");
        scroll.style.flexGrow = 1;
        col.Add(scroll);

        foreach (string itemName in game.CurrentQuest.items)
        {
            ItemData itemData = game.cd.Get<ItemData>(itemName);
            if (itemData.ContainsTrait("relic")) continue;
            string captured = itemName;
            scroll.Add(BuildShopItemRow(itemData, GetSellPrice(itemData), () => Sell(captured)));
        }
    }

    private static VisualElement BuildShopItemRow(ItemData itemData, int price, System.Action onClick)
    {
        Button row = new Button(onClick);
        row.AddToClassList("valk-shop-item-card");

        Texture2D itemTex = ContentData.FileToTexture(itemData.image);
        if (itemTex != null)
        {
            Image img = new Image();
            img.pickingMode = PickingMode.Ignore;
            img.image = itemTex;
            img.scaleMode = ScaleMode.ScaleToFit;
            img.AddToClassList("valk-shop-item-img");
            row.Add(img);
        }

        VisualElement meta = new VisualElement();
        meta.pickingMode = PickingMode.Ignore;
        meta.AddToClassList("valk-shop-item-meta");

        Label nameLbl = new Label(itemData.name.Translate());
        nameLbl.pickingMode = PickingMode.Ignore;
        nameLbl.AddToClassList("valk-heroselect-name");
        meta.Add(nameLbl);

        StringKey act = new StringKey(null, "-", false);
        if (itemData.ContainsTrait("class")) act = new StringKey("val", "CLASS");
        if (itemData.ContainsTrait("act1")) act = new StringKey("val", "ACT_1");
        if (itemData.ContainsTrait("act2")) act = new StringKey("val", "ACT_2");

        Label actLbl = new Label($"{act.Translate()}  •  {price}");
        actLbl.pickingMode = PickingMode.Ignore;
        actLbl.AddToClassList("valk-shop-price");
        meta.Add(actLbl);

        row.Add(meta);
        return row;
    }

    public int GetPurchasePrice(ItemData item)
    {
        if (item.ContainsTrait("class")) return 25;
        return item.price;
    }

    public int GetSellPrice(ItemData item)
    {
        if (item.ContainsTrait("class")) return 25;
        if (game.CurrentQuest.vars.GetValue("$%sellratio") == 0) return GetPurchasePrice(item);
        return Mathf.RoundToInt(GetPurchasePrice(item) * game.CurrentQuest.vars.GetValue("$%sellratio"));
    }

    public void Buy(string item)
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null || UIDocumentHost.GetModalLayer().childCount > 0) return;

        ItemData itemData = game.cd.Get<ItemData>(item);
        if (game.CurrentQuest.vars.GetValue("$%gold") < GetPurchasePrice(itemData)) return;

        game.CurrentQuest.vars.SetValue("$%gold", game.CurrentQuest.vars.GetValue("$%gold") - GetPurchasePrice(itemData));
        game.CurrentQuest.shops[eventData.sectionName].Remove(item);
        game.CurrentQuest.items.Add(item);
        Update();
    }

    public void Sell(string item)
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null || UIDocumentHost.GetModalLayer().childCount > 0) return;

        ItemData itemData = game.cd.Get<ItemData>(item);
        game.CurrentQuest.vars.SetValue("$%gold", game.CurrentQuest.vars.GetValue("$%gold") + GetSellPrice(itemData));
        game.CurrentQuest.shops[eventData.sectionName].Add(item);
        game.CurrentQuest.items.Remove(item);
        Update();
    }
}
