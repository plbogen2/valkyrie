using UnityEngine;
using UnityEngine.UIElements;
using System.Text;
using System.Collections.Generic;
using Assets.Scripts.Content;
using Assets.Scripts.UI;

public class EditorComponentItem : EditorComponent
{
    QuestData.QItem itemComponent;

    protected override bool UsesToolkitInspector => true;

    public EditorComponentItem(string nameIn) : base()
    {
        Game game = Game.Get();
        itemComponent = game.CurrentQuest.qd.components[nameIn] as QuestData.QItem;
        component = itemComponent;
        name = component.sectionName;
        Update();
    }

    override protected void RefreshReference()
    {
        base.RefreshReference();
        itemComponent = component as QuestData.QItem;
    }

    protected override void AddSubComponents(VisualElement parent)
    {
        Game game = Game.Get();
        UIThemePalette theme = UITheme.Current;

        if (game.gameType is MoMGameType)
        {
            AddToolkitLabeledButtonRow(
                parent,
                new StringKey("val", "X_COLON", CommonStringKeys.STARTING_ITEM),
                itemComponent.starting.ToString(),
                ToggleStarting);
        }

        VisualElement itemHdr = AddToolkitRow(parent, 6f);
        itemHdr.style.justifyContent = Justify.SpaceBetween;
        Label itemLbl = new Label(new StringKey("val", "X_COLON", CommonStringKeys.ITEM).Translate());
        itemLbl.style.fontSize = 13;
        itemLbl.style.color = new Color(0.84f, 0.83f, 0.78f);
        itemHdr.Add(itemLbl);
        AddToolkitButton(itemHdr, "+ Select", AddItem, width: 96f, textColor: theme.Accent);

        for (int i = 0; i < itemComponent.itemName.Length; i++)
        {
            int tmp = i;
            VisualElement row = AddToolkitRow(parent, 4f);
            AddToolkitButton(row, itemComponent.itemName[i], delegate { SetItem(tmp); }, marginRight: 4f);
            if (game.CurrentQuest.qd.components.ContainsKey(itemComponent.itemName[tmp]))
            {
                AddToolkitButton(row, "⇨", delegate { QuestEditorData.SelectComponent(itemComponent.itemName[tmp]); }, width: 32f, marginRight: 4f, textColor: Color.cyan);
            }
            if (itemComponent.traits.Length > 0 || itemComponent.itemName.Length > 1 || itemComponent.traitpool.Length > 0)
            {
                AddToolkitButton(row, CommonStringKeys.MINUS.Translate(), delegate { RemoveItem(tmp); }, isDestructive: true, width: 28f);
            }
        }

        VisualElement colsRow = new VisualElement();
        colsRow.style.flexDirection = FlexDirection.Row;
        colsRow.style.marginTop = 6;
        colsRow.style.marginBottom = 8;
        parent.Add(colsRow);

        VisualElement col1 = new VisualElement();
        col1.style.flexGrow = 1;
        col1.style.flexBasis = 0;
        col1.style.marginRight = 8;
        colsRow.Add(col1);

        VisualElement col1Hdr = AddToolkitRow(col1, 4f);
        col1Hdr.style.justifyContent = Justify.SpaceBetween;
        Label tLbl = new Label(new StringKey("val", "X_COLON", CommonStringKeys.TRAITS).Translate());
        tLbl.style.fontSize = 13;
        tLbl.style.color = theme.MutedInk;
        col1Hdr.Add(tLbl);
        AddToolkitButton(col1Hdr, CommonStringKeys.PLUS.Translate(), delegate { AddTrait(); }, width: 28f, textColor: theme.Accent);

        for (int i = 0; i < itemComponent.traits.Length; i++)
        {
            int tmp = i;
            VisualElement r = AddToolkitRow(col1, 4f);
            r.style.justifyContent = Justify.SpaceBetween;
            Label l = new Label(new StringKey("val", itemComponent.traits[i]).Translate());
            l.style.fontSize = 13;
            l.style.color = theme.PrimaryInk;
            l.style.flexShrink = 1;
            r.Add(l);
            if (itemComponent.traits.Length > 1 || itemComponent.itemName.Length > 0 || itemComponent.traitpool.Length > 0)
            {
                AddToolkitButton(r, CommonStringKeys.MINUS.Translate(), delegate { RemoveTrait(tmp); }, isDestructive: true, width: 26f);
            }
        }

        VisualElement col2 = new VisualElement();
        col2.style.flexGrow = 1;
        col2.style.flexBasis = 0;
        colsRow.Add(col2);

        VisualElement col2Hdr = AddToolkitRow(col2, 4f);
        col2Hdr.style.justifyContent = Justify.SpaceBetween;
        Label ptLbl = new Label("Pool Traits:");
        ptLbl.style.fontSize = 13;
        ptLbl.style.color = theme.MutedInk;
        col2Hdr.Add(ptLbl);
        AddToolkitButton(col2Hdr, CommonStringKeys.PLUS.Translate(), delegate { AddTrait(true); }, width: 28f, textColor: theme.Accent);

        for (int i = 0; i < itemComponent.traitpool.Length; i++)
        {
            int tmp = i;
            VisualElement r = AddToolkitRow(col2, 4f);
            r.style.justifyContent = Justify.SpaceBetween;
            Label l = new Label(new StringKey("val", itemComponent.traitpool[i]).Translate());
            l.style.fontSize = 13;
            l.style.color = theme.PrimaryInk;
            l.style.flexShrink = 1;
            r.Add(l);
            if (itemComponent.traitpool.Length > 1 || itemComponent.itemName.Length > 0 || itemComponent.traits.Length > 0)
            {
                AddToolkitButton(r, CommonStringKeys.MINUS.Translate(), delegate { RemoveTraitPool(tmp); }, isDestructive: true, width: 26f);
            }
        }

        if ((itemComponent.traits.Length + itemComponent.traitpool.Length) > 0 && game.cd != null)
        {
            int matchCount = Quest.CountMatchingItems(itemComponent, game.cd.GetAll<ItemData>());
            Label matchLbl = new Label(matchCount == 0
                ? "Warning: 0 matching items for selected traits"
                : "Matching items: " + matchCount);
            matchLbl.style.fontSize = 13;
            matchLbl.style.color = matchCount == 0 ? theme.DestructiveInk : theme.MutedInk;
            matchLbl.style.marginBottom = 8;
            parent.Add(matchLbl);
        }

        AddToolkitInspect(parent);

        if (itemComponent.starting)
        {
            if (itemComponent.tests == null)
                itemComponent.tests = new VarTests();

            AddToolkitEventVarConditionComponents(parent);
        }
    }

    private void AddToolkitInspect(VisualElement parent)
    {
        if (!(game.gameType is MoMGameType)) return;

        UIThemePalette theme = UITheme.Current;
        VisualElement row = AddToolkitRow(parent);
        AddToolkitRowLabel(row, new StringKey("val", "X_COLON", new StringKey("val", "INSPECT")).Translate());
        AddToolkitButton(
            row,
            string.IsNullOrEmpty(itemComponent.inspect) ? "None (Click to Set)" : itemComponent.inspect,
            PickInpsect,
            marginRight: itemComponent.inspect.Length > 0 ? 4f : 0f,
            textColor: string.IsNullOrEmpty(itemComponent.inspect) ? theme.MutedInk : (Color?)null);

        if (itemComponent.inspect.Length > 0)
        {
            AddToolkitButton(row, "⇨", delegate { QuestEditorData.SelectComponent(itemComponent.inspect); }, width: 32f, textColor: theme.Accent);
        }
    }

    public void ToggleStarting()
    {
        itemComponent.starting = !itemComponent.starting;
        Update();
    }

    public void AddItem()
    {
        SetItem(-1);
    }

    public void SetItem(int index)
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }
        Game game = Game.Get();
        UIWindowSelectionListTraits select = new UIWindowSelectionListTraits(delegate(string s) { SelectAddItem(index, s); }, CommonStringKeys.SELECT_ITEM);

        Dictionary<string, IEnumerable<string>> traits = new Dictionary<string, IEnumerable<string>>();
        traits.Add(CommonStringKeys.SOURCE.Translate(), new string[] { "Quest" });

        HashSet<string> usedItems = new HashSet<string>();
        foreach (KeyValuePair<string, QuestData.QuestComponent> kv in game.CurrentQuest.qd.components)
        {
            QuestData.QItem i = kv.Value as QuestData.QItem;
            if (i != null)
            {
                select.AddItem(i.sectionName, traits);
                if (i.traits.Length == 0 && i.traitpool.Length == 0)
                {
                    usedItems.Add(i.itemName[0]);
                }
            }
        }

        foreach (KeyValuePair<string, ItemData> kv in game.cd.GetAll<ItemData>())
        {
            if (usedItems.Contains(kv.Key))
            {
                select.AddItem(kv.Value, Color.grey);
            }
            else
            {
                select.AddItem(kv.Value);
            }
        }
        select.ExcludeExpansions();
        select.Draw();
    }

    public void SelectAddItem(int pos, string item)
    {
        if (pos == -1)
        {
            string[] newArray = new string[itemComponent.itemName.Length + 1];

            for (int i = 0; i < itemComponent.itemName.Length; i++)
            {
                newArray[i] = itemComponent.itemName[i];
            }
            newArray[itemComponent.itemName.Length] = item;
            itemComponent.itemName = newArray;
        }
        else
        {
            itemComponent.itemName[pos] = item;
        }
        Update();
    }

    public void RemoveItem(int index)
    {
        string[] newArray = new string[itemComponent.itemName.Length - 1];

        int j = 0;
        for (int i = 0; i < itemComponent.itemName.Length; i++)
        {
            if (i != index)
            {
                newArray[j++] = itemComponent.itemName[i];
            }
        }
        itemComponent.itemName = newArray;
        Update();
    }

    public void AddTrait(bool pool = false)
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }
        Game game = Game.Get();
        HashSet<string> traits = new HashSet<string>();

        foreach (ItemData id in game.cd.Values<ItemData>())
        {
            foreach (string s in id.traits)
            {
                traits.Add(s);
            }
        }

        UIWindowSelectionList select = new UIWindowSelectionList(delegate(string s) { SelectAddTrait(pool, s); }, new StringKey("val", "SELECT", CommonStringKeys.TRAITS));
        foreach (string s in traits)
        {
            select.AddItem(new StringKey("val", s));
        }
        select.Draw();
    }

    public void SelectAddTrait(bool pool, string trait)
    {
        if (pool)
        {
            string[] newArray = new string[itemComponent.traitpool.Length + 1];

            for (int i = 0; i < itemComponent.traitpool.Length; i++)
            {
                newArray[i] = itemComponent.traitpool[i];
            }
            newArray[itemComponent.traitpool.Length] = trait;
            itemComponent.traitpool = newArray;
        }
        else
        {
            string[] newArray = new string[itemComponent.traits.Length + 1];

            for (int i = 0; i < itemComponent.traits.Length; i++)
            {
                newArray[i] = itemComponent.traits[i];
            }
            newArray[itemComponent.traits.Length] = trait;
            itemComponent.traits = newArray;
        }
        Update();
    }

    public void RemoveTrait(int index)
    {
        string[] newArray = new string[itemComponent.traits.Length - 1];

        int j = 0;
        for (int i = 0; i < itemComponent.traits.Length; i++)
        {
            if (i != index)
            {
                newArray[j++] = itemComponent.traits[i];
            }
        }
        itemComponent.traits = newArray;
        Update();
    }

    public void RemoveTraitPool(int index)
    {
        string[] newArray = new string[itemComponent.traitpool.Length - 1];

        int j = 0;
        for (int i = 0; i < itemComponent.traitpool.Length; i++)
        {
            if (i != index)
            {
                newArray[j++] = itemComponent.traitpool[i];
            }
        }
        itemComponent.traitpool = newArray;
        Update();
    }

    public void PickInpsect()
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }
        Game game = Game.Get();

        UIWindowSelectionListTraits select = new UIWindowSelectionListTraits(SelectInspectEvent, new StringKey("val", "SELECT", CommonStringKeys.SELECT_ITEM));

        select.AddItem("{NONE}", "", true);
        select.AddNewComponentItem("Event");

        foreach (KeyValuePair<string, QuestData.QuestComponent> kv in game.CurrentQuest.qd.components)
        {
            if(kv.Value.typeDynamic.Equals("Event"))
            {
                select.AddItem(kv.Value);
            }
        }
        select.Draw();
    }

    public void SelectInspectEvent(string eventName)
    {
        string toAdd = eventName;
        if (eventName.Equals("{NEW:Event}"))
        {
            toAdd = QuestEditorData.NextComponentName("Event", itemComponent.sectionName, game.CurrentQuest.qd.components);
            Game.Get().CurrentQuest.qd.components.Add(toAdd, new QuestData.Event(toAdd));
        }

        itemComponent.inspect = toAdd;
        Update();
    }
}
