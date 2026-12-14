using System;
using System.Collections.Generic;
using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

// Window with starting Investigator items
public class InvestigatorItems
{
    private readonly StringKey STARTING_ITEMS = new StringKey("val", "STARTING_ITEMS");

    public InvestigatorItems()
    {
        Game game = Game.Get();

        foreach (Quest.Hero h in game.CurrentQuest.heroes)
        {
            if (h.heroData != null && game.cd.ContainsKey<ItemData>(h.heroData.item))
            {
                game.CurrentQuest.items.Add(h.heroData.item);
            }
        }

        foreach (KeyValuePair<string, QuestData.QuestComponent> kv in game.CurrentQuest.qd.components)
        {
            QuestData.QItem item = kv.Value as QuestData.QItem;
            if (item != null && item.starting && game.CurrentQuest.itemSelect.ContainsKey(kv.Key)
                && item.tests != null && game.CurrentQuest.vars.Test(item.tests))
            {
                game.CurrentQuest.items.Add(game.CurrentQuest.itemSelect[kv.Key]);
                if (item.inspect.Length > 0)
                {
                    if (game.CurrentQuest.itemInspect.ContainsKey(game.CurrentQuest.itemSelect[kv.Key]))
                    {
                        game.CurrentQuest.itemInspect.Remove(game.CurrentQuest.itemSelect[kv.Key]);
                    }
                    game.CurrentQuest.itemInspect.Add(game.CurrentQuest.itemSelect[kv.Key], item.inspect);
                }
            }
        }

        foreach (GameObject go in GameObject.FindGameObjectsWithTag(Game.DIALOG))
        {
            Object.Destroy(go);
        }

        SortedList<string, SortedList<string, string>> itemSort = new SortedList<string, SortedList<string, string>>();
        foreach (string item in game.CurrentQuest.items)
        {
            int charIndex = 5;
            while (charIndex < item.Length - 1)
            {
                if (Char.IsUpper(item[charIndex++])) break;
            }
            string typeString = item.Substring(0, charIndex);
            string translationString = game.cd.Get<ItemData>(item).name.Translate();

            if (!itemSort.ContainsKey(typeString))
            {
                itemSort.Add(typeString, new SortedList<string, string>());
            }

            while (itemSort[typeString].ContainsKey(translationString))
            {
                translationString += "D";
            }

            itemSort[typeString].Add(translationString, item);
        }

        List<string> orderedItems = new List<string>();
        foreach (string category in itemSort.Keys)
        {
            foreach (string item in itemSort[category].Values)
            {
                orderedItems.Add(item);
            }
        }

        UIDocumentHost.ClearModals();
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

        Label title = new Label(STARTING_ITEMS.Translate());
        title.AddToClassList("valk-title");
        panel.Add(title);

        ScrollView scroll = new ScrollView();
        scroll.AddToClassList("valk-scroll-view");
        scroll.style.flexGrow = 1;
        scroll.style.marginBottom = 14;
        panel.Add(scroll);

        VisualElement grid = new VisualElement();
        grid.AddToClassList("valk-startitems-grid");
        scroll.Add(grid);

        foreach (string itemId in orderedItems)
        {
            ItemData itemData = game.cd.Get<ItemData>(itemId);
            VisualElement card = new VisualElement();
            card.AddToClassList("valk-startitems-card");

            Texture2D tex = ContentData.FileToTexture(itemData.image);
            if (tex != null)
            {
                Image img = new Image();
                img.image = tex;
                img.scaleMode = ScaleMode.ScaleToFit;
                img.AddToClassList("valk-startitems-img");
                card.Add(img);
            }

            Label lbl = new Label(itemData.name.Translate());
            lbl.AddToClassList("valk-inventory-name");
            card.Add(lbl);

            grid.Add(card);
        }

        VisualElement footer = new VisualElement();
        footer.AddToClassList("valk-footer");
        panel.Add(footer);

        Button doneBtn = new Button(game.QuestStartEvent);
        doneBtn.text = CommonStringKeys.FINISHED.Translate();
        doneBtn.AddToClassList("valk-btn");
        doneBtn.AddToClassList("valk-btn-primary");
        footer.Add(doneBtn);
    }
}
