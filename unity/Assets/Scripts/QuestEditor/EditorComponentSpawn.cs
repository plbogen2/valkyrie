using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Assets.Scripts.Content;
using Assets.Scripts.UI;

public class EditorComponentSpawn : EditorComponentEvent
{
    private readonly StringKey POSITION_TYPE_UNUSED = new StringKey("val", "POSITION_TYPE_UNUSED");
    private readonly StringKey POSITION_TYPE_HIGHLIGHT = new StringKey("val", "POSITION_TYPE_HIGHLIGHT");
    private readonly StringKey MONSTER_UNIQUE = new StringKey("val", "MONSTER_UNIQUE");
    private readonly StringKey ACTIVATED = new StringKey("val", "ACTIVATED");

    private readonly StringKey UNIQUE_TITLE = new StringKey("val", "UNIQUE_TITLE");
    private readonly StringKey UNIQUE_INFO = new StringKey("val", "UNIQUE_INFO");
    private readonly StringKey HEALTH = new StringKey("val", "HEALTH");
    private readonly StringKey HEALTH_HERO = new StringKey("val", "HEALTH_HERO");
    private readonly StringKey TYPES = new StringKey("val", "TYPES");

    private readonly StringKey REQ_TRAITS = new StringKey("val", "REQ_TRAITS");
    private readonly StringKey POOL_TRAITS = new StringKey("val", "POOL_TRAITS");

    QuestData.Spawn spawnComponent;

    TextField uniqueTitleField;
    TextField uniqueTextField;
    TextField healthField;
    TextField healthHeroField;

    public EditorComponentSpawn(string nameIn) : base(nameIn)
    {
    }

    override protected void AddLocationType(VisualElement row)
    {
        AddToolkitButton(
            row,
            (!component.locationSpecified ? POSITION_TYPE_UNUSED : POSITION_TYPE_HIGHLIGHT).Translate(),
            PositionTypeCycle,
            width: 88f);
    }

    override protected void AddSubEventComponents(VisualElement parent)
    {
        spawnComponent = component as QuestData.Spawn;
        UIThemePalette theme = UITheme.Current;

        AddToolkitLabeledButtonRow(
            parent,
            new StringKey("val", "X_COLON", ACTIVATED),
            (spawnComponent.activated ? CommonStringKeys.TRUE : CommonStringKeys.FALSE).Translate(),
            ActivatedToggle);

        if (game.gameType is D2EGameType)
        {
            AddToolkitLabeledButtonRow(
                parent,
                new StringKey("val", "X_COLON", MONSTER_UNIQUE),
                (spawnComponent.unique ? CommonStringKeys.TRUE : CommonStringKeys.FALSE).Translate(),
                UniqueToggle);

            if (spawnComponent.unique)
            {
                VisualElement titleRow = AddToolkitRow(parent);
                AddToolkitRowLabel(titleRow, new StringKey("val", "X_COLON", UNIQUE_TITLE).Translate());
                uniqueTitleField = AddToolkitInlineField(titleRow, spawnComponent.uniqueTitle.Translate(), UpdateUniqueTitle, marginRight: 0f);

                AddToolkitFieldLabel(parent, new StringKey("val", "X_COLON", UNIQUE_INFO));
                uniqueTextField = AddToolkitMultilineField(parent, spawnComponent.uniqueText.Translate(), 72, UpdateUniqueText);
            }
        }

        VisualElement hRow = AddToolkitRow(parent);
        AddToolkitRowLabel(hRow, new StringKey("val", "X_COLON", HEALTH).Translate(), 72f);
        healthField = AddToolkitInlineField(hRow, spawnComponent.uniqueHealthBase.ToString(CultureInfo.InvariantCulture), UpdateHealth, width: 52f);
        AddToolkitRowLabel(hRow, new StringKey("val", "X_COLON", HEALTH_HERO).Translate(), 96f);
        healthHeroField = AddToolkitInlineField(hRow, spawnComponent.uniqueHealthHero.ToString(CultureInfo.InvariantCulture), UpdateHealthHero, marginRight: 0f);

        VisualElement typesHdr = AddToolkitRow(parent, 4f);
        typesHdr.style.justifyContent = Justify.SpaceBetween;
        Label tLbl = new Label(new StringKey("val", "X_COLON", TYPES).Translate());
        tLbl.style.fontSize = 13;
        tLbl.style.color = theme.MutedInk;
        typesHdr.Add(tLbl);
        AddToolkitButton(typesHdr, CommonStringKeys.PLUS.Translate(), delegate { MonsterTypeAdd(0); }, width: 28f, textColor: theme.PositiveInk);

        for (int i = 0; i < spawnComponent.mTypes.Length; i++)
        {
            int mSlot = i;
            string mName = spawnComponent.mTypes[i];
            if (mName.IndexOf("Monster") == 0) mName = mName.Substring("Monster".Length);

            VisualElement r = AddToolkitRow(parent, 4f);
            if ((spawnComponent.mTypes.Length > 1) || (spawnComponent.mTraitsRequired.Length > 0) || (spawnComponent.mTraitsPool.Length > 0))
            {
                AddToolkitButton(r, CommonStringKeys.MINUS.Translate(), delegate { MonsterTypeRemove(mSlot); }, isDestructive: true, width: 26f, marginRight: 4f);
            }
            AddToolkitButton(r, mName, delegate { MonsterTypeReplace(mSlot); }, marginRight: 4f);
            if (game.CurrentQuest.qd.components.ContainsKey(spawnComponent.mTypes[i]))
            {
                AddToolkitButton(r, "⇨", delegate { QuestEditorData.SelectComponent(spawnComponent.mTypes[mSlot]); }, width: 28f, marginRight: 4f, textColor: Color.cyan);
            }
            AddToolkitButton(r, CommonStringKeys.PLUS.Translate(), delegate { MonsterTypeAdd(mSlot + 1); }, width: 26f, textColor: theme.PositiveInk);
        }

        VisualElement traitsCols = new VisualElement();
        traitsCols.style.flexDirection = FlexDirection.Row;
        traitsCols.style.marginTop = 6;
        traitsCols.style.marginBottom = 8;
        parent.Add(traitsCols);

        VisualElement col1 = new VisualElement();
        col1.style.flexGrow = 1;
        col1.style.flexBasis = 0;
        col1.style.marginRight = 8;
        traitsCols.Add(col1);

        VisualElement c1Hdr = AddToolkitRow(col1, 4f);
        c1Hdr.style.justifyContent = Justify.SpaceBetween;
        Label reqLbl = new Label(REQ_TRAITS.Translate());
        reqLbl.style.fontSize = 13;
        reqLbl.style.color = theme.MutedInk;
        c1Hdr.Add(reqLbl);
        AddToolkitButton(c1Hdr, CommonStringKeys.PLUS.Translate(), delegate { MonsterTraitsAdd(); }, width: 26f, textColor: theme.PositiveInk);

        for (int i = 0; i < spawnComponent.mTraitsRequired.Length; i++)
        {
            int mSlot = i;
            VisualElement r = AddToolkitRow(col1, 4f);
            if ((spawnComponent.mTypes.Length > 0) || (spawnComponent.mTraitsRequired.Length > 1) || (spawnComponent.mTraitsPool.Length > 0))
            {
                AddToolkitButton(r, CommonStringKeys.MINUS.Translate(), delegate { MonsterTraitsRemove(mSlot); }, isDestructive: true, width: 26f, marginRight: 4f);
            }
            AddToolkitButton(r, new StringKey("val", spawnComponent.mTraitsRequired[i]).Translate(), delegate { MonsterTraitReplace(mSlot); });
        }

        VisualElement col2 = new VisualElement();
        col2.style.flexGrow = 1;
        col2.style.flexBasis = 0;
        traitsCols.Add(col2);

        VisualElement c2Hdr = AddToolkitRow(col2, 4f);
        c2Hdr.style.justifyContent = Justify.SpaceBetween;
        Label poolLbl = new Label(POOL_TRAITS.Translate());
        poolLbl.style.fontSize = 13;
        poolLbl.style.color = theme.MutedInk;
        c2Hdr.Add(poolLbl);
        AddToolkitButton(c2Hdr, CommonStringKeys.PLUS.Translate(), delegate { MonsterTraitsAdd(true); }, width: 26f, textColor: theme.PositiveInk);

        for (int j = 0; j < spawnComponent.mTraitsPool.Length; j++)
        {
            int mSlot = j;
            VisualElement r = AddToolkitRow(col2, 4f);
            if ((spawnComponent.mTypes.Length > 0) || (spawnComponent.mTraitsRequired.Length > 0) || (spawnComponent.mTraitsPool.Length > 1))
            {
                AddToolkitButton(r, CommonStringKeys.MINUS.Translate(), delegate { MonsterTraitsRemove(mSlot, true); }, isDestructive: true, width: 26f, marginRight: 4f);
            }
            AddToolkitButton(r, new StringKey("val", spawnComponent.mTraitsPool[j]).Translate(), delegate { MonsterTraitReplace(mSlot, true); });
        }

        if (game.gameType is D2EGameType)
        {
            AddPlacementComponents(parent);
        }
    }

    private void AddPlacementComponents(VisualElement parent)
    {
        UIThemePalette theme = UITheme.Current;
        for (int heroes = 2; heroes < 5; heroes++)
        {
            int h = heroes;
            VisualElement hdr = AddToolkitRow(parent, 4f);
            hdr.style.justifyContent = Justify.SpaceBetween;
            Label lbl = new Label(new StringKey("val", "NUMBER_HEROS", heroes).Translate());
            lbl.style.fontSize = 13;
            lbl.style.color = theme.MutedInk;
            hdr.Add(lbl);
            AddToolkitButton(hdr, CommonStringKeys.PLUS.Translate(), delegate { MonsterPlaceAdd(h); }, width: 28f, textColor: theme.PositiveInk);

            for (int i = 0; i < spawnComponent.placement[heroes].Length; i++)
            {
                int mSlot = i;
                string place = spawnComponent.placement[heroes][i];
                VisualElement r = AddToolkitRow(parent, 4f);
                AddToolkitButton(r, CommonStringKeys.MINUS.Translate(), delegate { MonsterPlaceRemove(h, mSlot); }, isDestructive: true, width: 26f, marginRight: 4f);
                AddToolkitButton(r, place, delegate { MonsterPlaceAdd(h, mSlot); }, marginRight: 4f);
                AddToolkitButton(r, "⇨", delegate { QuestEditorData.SelectComponent(place); }, width: 28f, textColor: Color.cyan);
            }
        }
    }

    override public void PositionTypeCycle()
    {
        spawnComponent.locationSpecified = !spawnComponent.locationSpecified;
        Update();
    }

    public void ActivatedToggle()
    {
        spawnComponent.activated = !spawnComponent.activated;
        Update();
    }

    public void UniqueToggle()
    {
        spawnComponent.unique = !spawnComponent.unique;
        if (!spawnComponent.unique)
        {
            LocalizationRead.dicts["qst"].Remove(spawnComponent.uniquetitle_key);
            LocalizationRead.dicts["qst"].Remove(spawnComponent.uniquetext_key);
        }
        else
        {
            LocalizationRead.updateScenarioText(spawnComponent.uniquetitle_key, spawnComponent.sectionName);
            LocalizationRead.updateScenarioText(spawnComponent.uniquetext_key, "-");
        }
        Update();
    }

    public void UpdateHealth()
    {
        if (healthField != null)
        {
            float.TryParse(healthField.value, NumberStyles.Float, CultureInfo.InvariantCulture, out spawnComponent.uniqueHealthBase);
        }
        Update();
    }

    public void UpdateHealthHero()
    {
        if (healthHeroField != null)
        {
            float.TryParse(healthHeroField.value, NumberStyles.Float, CultureInfo.InvariantCulture, out spawnComponent.uniqueHealthHero);
        }
        Update();
    }

    public void UpdateUniqueTitle()
    {
        string text = uniqueTitleField != null ? uniqueTitleField.value : "";
        if (!string.IsNullOrEmpty(text))
        {
            LocalizationRead.updateScenarioText(spawnComponent.uniquetitle_key, text);
        }
    }

    public void UpdateUniqueText()
    {
        string text = uniqueTextField != null ? uniqueTextField.value : "";
        if (!string.IsNullOrEmpty(text))
        {
            LocalizationRead.updateScenarioText(spawnComponent.uniquetext_key, text);
        }
    }

    public void MonsterTypeAdd(int pos)
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }
        Game game = Game.Get();
        UIWindowSelectionListTraits select = new UIWindowSelectionListTraits(delegate(string s) { SelectMonsterType(s, pos); }, new StringKey("val", "SELECT", CommonStringKeys.MONSTER));

        foreach (KeyValuePair<string, QuestData.QuestComponent> kv in game.CurrentQuest.qd.components)
        {
            if (kv.Value is QuestData.CustomMonster)
            {
                select.AddItem(kv.Value);
            }
            if (kv.Value is QuestData.Spawn)
            {
                select.AddItem(kv.Value);
            }
        }

        foreach (MonsterData monsterData in game.cd.Values<MonsterData>())
        {
            select.AddItem(monsterData);
        }
        select.ExcludeExpansions();
        select.Draw();
    }

    public void MonsterTypeReplace(int pos)
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }
        Game game = Game.Get();
        UIWindowSelectionListTraits select = new UIWindowSelectionListTraits(delegate (string s) { SelectMonsterType(s, pos, true); }, new StringKey("val", "SELECT", CommonStringKeys.MONSTER));

        foreach (KeyValuePair<string, QuestData.QuestComponent> kv in game.CurrentQuest.qd.components)
        {
            if (kv.Value is QuestData.CustomMonster)
            {
                select.AddItem(kv.Value);
            }
            if (kv.Value is QuestData.Spawn)
            {
                select.AddItem(kv.Value);
            }
        }

        foreach (MonsterData monsterData in game.cd.Values<MonsterData>())
        {
            select.AddItem(monsterData);
        }
        select.ExcludeExpansions();
        select.Draw();
    }

    public void SelectMonsterType(string type, int pos, bool replace = false)
    {
        if (replace)
        {
            spawnComponent.mTypes[pos] = type.Split(" ".ToCharArray())[0];
        }
        else
        {
            string[] newM = new string[spawnComponent.mTypes.Length + 1];

            int j = 0;
            for (int i = 0; i < newM.Length; i++)
            {
                if (j == pos && i == j)
                {
                    newM[i] = type.Split(" ".ToCharArray())[0];
                }
                else
                {
                    newM[i] = spawnComponent.mTypes[j];
                    j++;
                }
            }
            spawnComponent.mTypes = newM;
        }
        Update();
    }

    public void MonsterTypeRemove(int pos)
    {
        if ((spawnComponent.mTypes.Length == 1) && (spawnComponent.mTraitsRequired.Length == 0) && (spawnComponent.mTraitsPool.Length == 0))
        {
            return;
        }

        string[] newM = new string[spawnComponent.mTypes.Length - 1];

        int j = 0;
        for (int i = 0; i < spawnComponent.mTypes.Length; i++)
        {
            if (i != pos || i != j)
            {
                newM[j] = spawnComponent.mTypes[i];
                j++;
            }
        }
        spawnComponent.mTypes = newM;
        Update();
    }

    public void MonsterTraitReplace(int pos, bool pool = false)
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }
        Game game = Game.Get();
        
        HashSet<string> traits = game.cd.Values<MonsterData>()
            .SelectMany(m => m.traits)
            .ToSet();

        UIWindowSelectionList select = new UIWindowSelectionList(delegate(string s) { SelectMonsterTraitReplace(pos, pool, s); }, new StringKey("val", "SELECT", CommonStringKeys.TRAITS));
        foreach (string s in traits)
        {
            select.AddItem(new StringKey("val", s));
        }
        select.Draw();
    }

    public void SelectMonsterTraitReplace(int pos, bool pool, string trait)
    {
        if (pool)
        {
            spawnComponent.mTraitsPool[pos] = trait;
        }
        else
        {
            spawnComponent.mTraitsRequired[pos] = trait;
        }
        Update();
    }

    public void MonsterTraitsAdd(bool pool = false)
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }
        Game game = Game.Get();
        
        HashSet<string> traits = game.cd.Values<MonsterData>()
            .SelectMany(m => m.traits)
            .ToSet();
        
        UIWindowSelectionList select = new UIWindowSelectionList(delegate(string s) { SelectMonsterTrait(pool, s); }, new StringKey("val", "SELECT", CommonStringKeys.TRAITS));
        foreach (string s in traits)
        {
            select.AddItem(new StringKey("val", s));
        }
        select.Draw();
    }

    public void SelectMonsterTrait(bool pool, string trait)
    {
        if (pool)
        {
            string[] newM = new string[spawnComponent.mTraitsPool.Length + 1];

            int i;
            for (i = 0; i < spawnComponent.mTraitsPool.Length; i++)
            {
                newM[i] = spawnComponent.mTraitsPool[i];
            }

            newM[i] = trait;
            spawnComponent.mTraitsPool = newM;
        }
        else
        {
            string[] newM = new string[spawnComponent.mTraitsRequired.Length + 1];

            int i;
            for (i = 0; i < spawnComponent.mTraitsRequired.Length; i++)
            {
                newM[i] = spawnComponent.mTraitsRequired[i];
            }

            newM[i] = trait;
            spawnComponent.mTraitsRequired = newM;
        }
        Update();
    }

    public void MonsterTraitsRemove(int pos, bool pool = false)
    {
        if ((spawnComponent.mTypes.Length + spawnComponent.mTraitsPool.Length + spawnComponent.mTraitsRequired.Length) <= 1)
        {
            return;
        }
        if (pool)
        {
            string[] newM = new string[spawnComponent.mTraitsPool.Length - 1];

            int j = 0;
            for (int i = 0; i < spawnComponent.mTraitsPool.Length; i++)
            {
                if (i != pos || i != j)
                {
                    newM[j] = spawnComponent.mTraitsPool[i];
                    j++;
                }
            }
            spawnComponent.mTraitsPool = newM;
        }
        else
        {
            string[] newM = new string[spawnComponent.mTraitsRequired.Length - 1];

            int j = 0;
            for (int i = 0; i < spawnComponent.mTraitsRequired.Length; i++)
            {
                if (i != pos || i != j)
                {
                    newM[j] = spawnComponent.mTraitsRequired[i];
                    j++;
                }
            }
            spawnComponent.mTraitsRequired = newM;
        }
        Update();
    }

    public void MonsterPlaceAdd(int heroes, int slot = -1)
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }
        Game game = Game.Get();
        UIWindowSelectionListTraits select = new UIWindowSelectionListTraits(delegate (string s) { MonsterPlaceAddSelection(heroes, slot, s); }, CommonStringKeys.SELECT_ITEM);

        select.AddNewComponentItem("MPlace");

        foreach (KeyValuePair<string, QuestData.QuestComponent> kv in game.CurrentQuest.qd.components)
        {
            if (kv.Value is QuestData.MPlace)
            {
                select.AddItem(kv.Value);
            }
        }
        select.Draw();
    }

    public void MonsterPlaceAddSelection(int heroes, int slot, string name)
    {
        if (name.Equals("{NEW:MPlace}"))
        {
            Game game = Game.Get();
            int index = 0;

            while (game.CurrentQuest.qd.components.ContainsKey("MPlace" + index))
            {
                index++;
            }
            game.CurrentQuest.qd.components.Add("MPlace" + index, new QuestData.MPlace("MPlace" + index));
            name = "MPlace" + index;
        }

        if (slot == -1)
        {
            string[] newM = new string[spawnComponent.placement[heroes].Length + 1];
            int i;
            for (i = 0; i < spawnComponent.placement[heroes].Length; i++)
            {
                newM[i] = spawnComponent.placement[heroes][i];
            }

            newM[i] = name;
            spawnComponent.placement[heroes] = newM;
        }
        else
        {
            spawnComponent.placement[heroes][slot] = name;
        }
        Update();
    }

    public void MonsterPlaceRemove(int heroes, int pos)
    {
        string[] newM = new string[spawnComponent.placement[heroes].Length - 1];

        int j = 0;
        for (int i = 0; i < spawnComponent.placement[heroes].Length; i++)
        {
            if (i != pos || i != j)
            {
                newM[j] = spawnComponent.placement[heroes][i];
                j++;
            }
        }
        spawnComponent.placement[heroes] = newM;
        Update();
    }
}
