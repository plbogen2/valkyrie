using UnityEngine;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using Assets.Scripts.Content;
using Assets.Scripts.UI;
using System.Globalization;


public partial class EditorComponentCustomMonster : EditorComponent
{
    public void SetBase()
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }
        Game game = Game.Get();
        UIWindowSelectionListTraits select = new UIWindowSelectionListTraits(SelectSetBase, new StringKey("val", "SELECT", CommonStringKeys.MONSTER));

        select.AddItem(CommonStringKeys.NONE.Translate(), "{NONE}", true);

        foreach (MonsterData monster in game.cd.Values<MonsterData>())
        {
            select.AddItem(monster);
        }
        select.ExcludeExpansions();
        select.Draw();
    }

    public void SelectSetBase(string type)
    {
        if (type.Equals("{NONE}"))
        {
            monsterComponent.baseMonster = "";
            if (!monsterComponent.monsterName.KeyExists())
            {
                SetName();
            }
            if (!monsterComponent.info.KeyExists())
            {
                SetInfo();
            }
            if (!monsterComponent.healthDefined)
            {
                SetHealth();
            }
            if (!monsterComponent.horrorDefined)
            {
                SetHorror();
            }
            if (!monsterComponent.awarenessDefined)
            {
                SetAwareness();
            }
        }
        else
        {
            monsterComponent.baseMonster = type.Split(" ".ToCharArray())[0];
        }
        Update();
    }

    public void UpdateName()
    {
        string text = nameField != null ? nameField.value : "";
        if (!string.IsNullOrEmpty(text))
        {
            LocalizationRead.updateScenarioText(monsterComponent.monstername_key, text);
        }
    }

    public void ClearName()
    {
        LocalizationRead.dicts["qst"].Remove(monsterComponent.monstername_key);
        Update();
    }

    public void SetName()
    {
        LocalizationRead.updateScenarioText(monsterComponent.monstername_key, NAME.Translate());
        Update();
    }

    public void UpdateInfo()
    {
        string text = infoField != null ? infoField.value : "";
        if (!string.IsNullOrEmpty(text))
        {
            LocalizationRead.updateScenarioText(monsterComponent.info_key, text);
        }
    }

    public void ClearInfo()
    {
        LocalizationRead.dicts["qst"].Remove(monsterComponent.info_key);
        Update();
    }

    public void SetInfo()
    {
        LocalizationRead.updateScenarioText(monsterComponent.info_key, INFO.Translate());
        Update();
    }

    public void AddActivation(int index = -1)
    {
        UIWindowSelectionListTraits select = new UIWindowSelectionListTraits(delegate(string s) { SelectAddActivation(index, s); }, new StringKey("val", "SELECT", CommonStringKeys.ACTIVATION));

        select.AddNewComponentItem("Activation");
        foreach (KeyValuePair<string, QuestData.QuestComponent> kv in Game.Get().CurrentQuest.qd.components)
        {
            if (kv.Value is QuestData.Activation)
            {
                select.AddItem(kv.Value);
            }
        }
        select.Draw();
    }

    public void SelectAddActivation(int index, string key)
    {
        int i = 0;
        string toAdd = key;
        if (key.Equals("{NEW:Activation}"))
        {
            toAdd = QuestEditorData.NextComponentName("Activation", monsterComponent.sectionName, game.CurrentQuest.qd.components);
            Game.Get().CurrentQuest.qd.components.Add(toAdd, new QuestData.Activation(toAdd));
        }

        if (index != -1)
        {
            monsterComponent.activations[index] = toAdd.Substring("Activation".Length);
            Update();
            return;
        }

        string[] newA = new string[monsterComponent.activations.Length + 1];
        for (i = 0; i < monsterComponent.activations.Length; i++)
        {
            newA[i] = monsterComponent.activations[i];
        }

        newA[i] = toAdd.Substring("Activation".Length);
        monsterComponent.activations = newA;
        Update();
    }

    public void SetActivation()
    {
        UIWindowSelectionListTraits select = new UIWindowSelectionListTraits(SelectSetActivation, new StringKey("val", "SELECT", CommonStringKeys.ACTIVATION));

        select.AddItem("{NONE}", "", true);
        select.AddNewComponentItem("Event");
        foreach (QuestData.QuestComponent c in Game.Get().CurrentQuest.qd.components.Values)
        {
            if (c.typeDynamic.IndexOf("Event") == 0)
            {
                select.AddItem(c);
            }
        }
        select.Draw();
    }

    public void SelectSetActivation(string key)
    {
        if (key.Length == 0)
        {
            monsterComponent.activations = new string[0];
        }
        else
        {
            string toAdd = key;
            if (toAdd.Equals("{NEW:Event}"))
            {
                toAdd = QuestEditorData.NextComponentName("Event", monsterComponent.sectionName, game.CurrentQuest.qd.components);
                Game.Get().CurrentQuest.qd.components.Add(toAdd, new QuestData.Event(toAdd));
            }
            monsterComponent.activations = new string[1];
            monsterComponent.activations[0] = toAdd;
        }
        Update();
    }

    public void RemoveActivation(int index)
    {
        string[] newA = new string[monsterComponent.activations.Length - 1];

        int j = 0;
        for (int i = 0; i < monsterComponent.activations.Length; i++)
        {
            if (i != index)
            {
                newA[j++] = monsterComponent.activations[i];
            }
        }

        monsterComponent.activations = newA;
        Update();
    }

    public void AddTrait()
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }
        Game game = Game.Get();

        HashSet<string> traits = new HashSet<string>();
        foreach (MonsterData monster in game.cd.Values<MonsterData>())
        {
            foreach (string s in monster.traits)
            {
                traits.Add(s);
            }
        }

        UIWindowSelectionList select = new UIWindowSelectionList(SelectAddTraits, new StringKey("val", "SELECT", CommonStringKeys.TRAITS));

        foreach (string s in traits)
        {
            select.AddItem(s);
        }

        select.Draw();
    }

    public void SelectAddTraits(string trait)
    {
        string[] newT = new string[monsterComponent.traits.Length + 1];
        int i;
        for (i = 0; i < monsterComponent.traits.Length; i++)
        {
            newT[i] = monsterComponent.traits[i];
        }

        newT[i] = trait;
        monsterComponent.traits = newT;
        Update();
    }

    public void RemoveTrait(int index)
    {
        string[] newT = new string[monsterComponent.traits.Length - 1];

        int j = 0;
        for (int i = 0; i < monsterComponent.traits.Length; i++)
        {
            if (i != index)
            {
                newT[j++] = monsterComponent.traits[i];
            }
        }

        monsterComponent.traits = newT;
        Update();
    }

    public void UpdateHealth()
    {
        if (healthField != null)
        {
            float.TryParse(healthField.value, NumberStyles.Float, CultureInfo.InvariantCulture, out monsterComponent.healthBase);
        }
    }

    public void UpdateHealthHero()
    {
        if (healthHeroField != null)
        {
            float.TryParse(healthHeroField.value, NumberStyles.Float, CultureInfo.InvariantCulture, out monsterComponent.healthPerHero);
        }
    }

    public void ClearHealth()
    {
        monsterComponent.healthBase = 0;
        monsterComponent.healthPerHero = 0;
        monsterComponent.healthDefined = false;
        Update();
    }

    public void SetHealth()
    {
        monsterComponent.healthBase = 0;
        monsterComponent.healthPerHero = 0;
        monsterComponent.healthDefined = true;
        Update();
    }

    public void UpdateHorror()
    {
        if (horrorField != null)
        {
            int.TryParse(horrorField.value, out monsterComponent.horror);
        }
    }

    public void ClearHorror()
    {
        monsterComponent.horror = 0;
        monsterComponent.horrorDefined = false;
        Update();
    }

    public void SetHorror()
    {
        monsterComponent.horror = 0;
        monsterComponent.horrorDefined = true;
        Update();
    }

    public void NewAttackType()
    {
        UIWindowSelectionList select = new UIWindowSelectionList(NewInvestigatorAttack, new StringKey("val", "SELECT", CommonStringKeys.TYPE));

        HashSet<string> attackTypes = Game.Get().cd.Values<AttackData>()
            .Select(a => a.attackType)
            .ToSet();

        foreach(string s in attackTypes)
        {
            select.AddItem(new StringKey("val", s));
        }
        select.Draw();
    }

    public void NewInvestigatorAttack(string type)
    {
        if (!monsterComponent.investigatorAttacks.ContainsKey(type))
        {
            monsterComponent.investigatorAttacks.Add(type, new List<StringKey>());
        }
        int position = monsterComponent.investigatorAttacks[type].Count + 1;
        StringKey newAttack = new StringKey("qst", monsterComponent.sectionName + ".Attack_" + type + "_" + position);
        monsterComponent.investigatorAttacks[type].Add(newAttack);
        LocalizationRead.updateScenarioText(newAttack.key, "-");
        Update();
    }

    public void RemoveInvestigatorAttack(string type, StringKey attack)
    {
        monsterComponent.investigatorAttacks[type].Remove(attack);
        Update();
    }

    public void RemoveInvestigatorAttackType(string type)
    {
        monsterComponent.investigatorAttacks.Remove(type);
        Update();
    }

    public void UpdateAttacks()
    {
        foreach (string type in monsterComponent.investigatorAttacks.Keys)
        {
            int index = 0;
            foreach (StringKey entry in monsterComponent.investigatorAttacks[type])
            {
                string text = attacksFields[type][index].value ?? "";
                if (string.IsNullOrEmpty(text))
                {
                    LocalizationRead.dicts["qst"].Remove(entry.key);
                    if (monsterComponent.investigatorAttacks[type].Count == 1)
                    {
                        monsterComponent.investigatorAttacks.Remove(type);
                    }
                    else
                    {
                        monsterComponent.investigatorAttacks[type].RemoveAt(index);
                    }
                    Update();
                    return;
                }
                LocalizationRead.updateScenarioText(entry.key, text);
                index++;
            }
        }
    }

    public void UpdateAwareness()
    {
        if (awarenessField != null)
        {
            int.TryParse(awarenessField.value, out monsterComponent.awareness);
        }
    }

    public void ClearAwareness()
    {
        monsterComponent.awareness = 0;
        monsterComponent.awarenessDefined = false;
        Update();
    }

    public void SetAwareness()
    {
        monsterComponent.awareness = 0;
        monsterComponent.awarenessDefined = true;
        Update();
    }

    public void SetImage()
    {
        base.SetCustomImage(SelectImage);
    }

    public void SelectImage(string image)
    {
        monsterComponent.imagePath = image;
        Update();
    }

    public void ClearImage()
    {
        monsterComponent.imagePath = "";
        Update();
    }

    public void SetImagePlace()
    {
        base.SetCustomImage(SelectImagePlace);
    }

    public void SelectImagePlace(string image)
    {
        monsterComponent.imagePlace = image;
        Update();
    }

    public void ClearImagePlace()
    {
        monsterComponent.imagePlace = "";
        Update();
    }


    public void SetEvade()
    {
        UIWindowSelectionListTraits select = new UIWindowSelectionListTraits(SelectSetEvade, new StringKey("val", "SELECT", new StringKey("val", "EVADE")));
        
        select.AddItem("{NONE}", "", true);
        select.AddNewComponentItem("Event");
        foreach (KeyValuePair<string, QuestData.QuestComponent> kv in Game.Get().CurrentQuest.qd.components)
        {
            if (kv.Value.typeDynamic.Equals("Event"))
            {
                select.AddItem(kv.Value);
            }
        }
        select.Draw();
    }

    public void SelectSetEvade(string evade)
    {
        string toAdd = evade;
        if (toAdd.Equals("{NEW:Event}"))
        {
            toAdd = QuestEditorData.NextComponentName("Event", monsterComponent.sectionName, game.CurrentQuest.qd.components);
            Game.Get().CurrentQuest.qd.components.Add(toAdd, new QuestData.Event(toAdd));
        }
        monsterComponent.evadeEvent = toAdd;
        Update();
    }

    public void SetHorrorEvent()
    {
        UIWindowSelectionListTraits select = new UIWindowSelectionListTraits(SelectSetHorror, new StringKey("val", "SELECT", new StringKey("val", "horror")));

        select.AddItem("{NONE}", "", true);
        select.AddNewComponentItem("Event");
        foreach (KeyValuePair<string, QuestData.QuestComponent> kv in Game.Get().CurrentQuest.qd.components)
        {
            if (kv.Value.typeDynamic.Equals("Event"))
            {
                select.AddItem(kv.Value);
            }
        }
        select.Draw();
    }

    public void SelectSetHorror(string horror)
    {
        string toAdd = horror;
        if (toAdd.Equals("{NEW:Event}"))
        {
            toAdd = QuestEditorData.NextComponentName("Event", monsterComponent.sectionName, game.CurrentQuest.qd.components);
            Game.Get().CurrentQuest.qd.components.Add(toAdd, new QuestData.Event(toAdd));
        }
        monsterComponent.horrorEvent = toAdd;
        Update();
    }
}
