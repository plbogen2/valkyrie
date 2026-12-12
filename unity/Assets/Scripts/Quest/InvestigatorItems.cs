using System;
using System.Collections.Generic;
using Assets.Scripts.Content;
using Assets.Scripts.UI;
using Assets.Scripts.UI.Widgets;
using UnityEngine;
using Object = UnityEngine.Object;

// Window with starting Investigator items
public class InvestigatorItems
{
    private const int LARGE_FONT_LIMIT = 16;
    private const int MAX_COLUMNS = 5;

    private readonly StringKey STARTING_ITEMS = new StringKey("val", "STARTING_ITEMS");

    public InvestigatorItems()
    {
        Game game = Game.Get();

        // Items from heroes
        foreach (Quest.Hero h in game.CurrentQuest.heroes)
        {
            if (h.heroData != null)
            {
                if (game.cd.ContainsKey<ItemData>(h.heroData.item))
                {
                    game.CurrentQuest.items.Add(h.heroData.item);
                }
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

        // If a dialog window is open we force it closed (this shouldn't happen)
        foreach (GameObject go in GameObject.FindGameObjectsWithTag(Game.DIALOG))
        {
            Object.Destroy(go);
        }

        UIThemeSprites.AddScreenBackdrop();
        UIThemePalette theme = UITheme.Current;

        float totalW = UIScaler.GetWidthUnits();
        float panelW = Mathf.Min(42.0f, totalW - 3.0f);
        float panelH = 25.0f;
        float panelX = (totalW - panelW) * 0.5f;
        float panelY = 1.8f;

        UIWidgets.Panel(panelX, panelY, panelW, panelH, STARTING_ITEMS.Translate());

        SortedList<string, SortedList<string, string>> itemSort = new SortedList<string, SortedList<string, string>>();

        foreach (string item in game.CurrentQuest.items)
        {
            // Ignore "ItemX", find next capital letter
            int charIndex = 5;
            while (charIndex < item.Length - 1)
            {
                if (Char.IsUpper(item[charIndex++]))
                {
                    break;
                }
            }
            string typeString = item.Substring(0, charIndex);
            string translationString = game.cd.Get<ItemData>(item).name.Translate();

            if (!itemSort.ContainsKey(typeString))
            {
                itemSort.Add(typeString, new SortedList<string, string>());
            }

            // Duplicate names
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

        float padX = 2.2f;
        float frameTop = 2.1f;
        float frameBottom = 1.5f;
        float innerX = panelX + padX;
        float innerY = panelY + frameTop;
        float innerW = panelW - padX * 2f;
        float innerH = panelH - frameTop - frameBottom;

        float footerH = 2.2f;
        float footerGap = 1.0f;
        float maxContentH = innerH - footerH - footerGap;

        float colGap = 0.9f;
        float labelGap = 0.35f;
        float labelH = 1.8f;
        float rowGap = 0.7f;

        int rowCount = orderedItems.Count > 0 ? Mathf.CeilToInt(orderedItems.Count / (float)MAX_COLUMNS) : 0;
        float baseColW = (innerW - colGap * (MAX_COLUMNS - 1)) / MAX_COLUMNS;
        float imgSize = Mathf.Min(5.4f, baseColW - 0.4f);
        float rowH = imgSize + labelGap + labelH;
        float contentH = rowCount > 0 ? (rowCount * rowH + (rowCount - 1) * rowGap) : 0f;

        bool useScroll = contentH > maxContentH;
        Transform itemParent = null;
        UIElementScrollVertical scrollArea = null;
        float availW = innerW;
        float baseX = innerX;
        float startY;
        float footerY;

        if (useScroll)
        {
            scrollArea = new UIElementScrollVertical();
            scrollArea.SetLocation(innerX, innerY, innerW, maxContentH);
            scrollArea.SetBGColor(Color.clear);
            itemParent = scrollArea.GetScrollTransform();
            availW = innerW - 1.2f;
            baseX = 0f;
            startY = 0.2f;
            footerY = innerY + maxContentH + footerGap;
        }
        else
        {
            float totalBlock = contentH + footerGap + footerH;
            float slack = Mathf.Max(0f, innerH - totalBlock);
            startY = innerY + slack * 0.5f;
            footerY = startY + contentH + footerGap;
        }

        float colW = (availW - colGap * (MAX_COLUMNS - 1)) / MAX_COLUMNS;
        imgSize = Mathf.Min(5.4f, colW - 0.4f);

        for (int i = 0; i < orderedItems.Count; i++)
        {
            int row = i / MAX_COLUMNS;
            int col = i % MAX_COLUMNS;

            float rowStartX = baseX;
            if (rowCount == 1)
            {
                float singleRowW = orderedItems.Count * colW + (orderedItems.Count - 1) * colGap;
                rowStartX = baseX + (availW - singleRowW) * 0.5f;
            }

            float cellX = rowStartX + col * (colW + colGap);
            float cellY = startY + row * (rowH + rowGap);
            float imgX = cellX + (colW - imgSize) * 0.5f;

            ItemData itemData = game.cd.Get<ItemData>(orderedItems[i]);
            Texture2D tex = ContentData.FileToTexture(itemData.image);
            Sprite sprite = null;
            if (tex != null)
            {
                sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.zero, 1, 0, SpriteMeshType.FullRect);
            }

            UIElement imgEl = new UIElement(itemParent);
            imgEl.SetLocation(imgX, cellY, imgSize, imgSize);
            if (sprite != null)
            {
                imgEl.SetImage(sprite);
                new UIElementBorder(imgEl, theme.BorderDefault);
            }
            else
            {
                imgEl.SetBGColor(Color.clear);
            }

            UIElement labelEl = new UIElement(itemParent);
            labelEl.SetLocation(cellX, cellY + imgSize + labelGap, colW, labelH);
            labelEl.SetText(itemData.name, theme.PrimaryInk);
            labelEl.SetTextAlignment(TextAnchor.UpperCenter);
            labelEl.SetFontSize(labelEl.GetText().Length > LARGE_FONT_LIMIT ? UIScaler.GetSmallerFont() : UIScaler.GetSmallFont());
            labelEl.SetBGColor(Color.clear);
        }

        if (scrollArea != null)
        {
            scrollArea.SetScrollSize(contentH + 0.4f);
        }

        float btnW = 12.0f;
        UIWidgets.Button(
            panelX + (panelW - btnW) * 0.5f,
            footerY,
            btnW,
            footerH,
            CommonStringKeys.FINISHED.Translate(),
            game.QuestStartEvent,
            UIWidgetButtonStyle.Primary);
    }
}
