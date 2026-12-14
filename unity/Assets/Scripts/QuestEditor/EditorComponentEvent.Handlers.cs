using UnityEngine;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using Assets.Scripts.Content;
using Assets.Scripts.UI;


public partial class EditorComponentEvent : EditorComponent
{
    public void SetAudio()
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }
        Game game = Game.Get();

        UIWindowSelectionListTraits select = new UIWindowSelectionListAudio(SelectEventAudio, new StringKey("val", "SELECT", new StringKey("val", "AUDIO")));

        string relativePath = new FileInfo(Path.GetDirectoryName(Game.Get().CurrentQuest.qd.questPath)).FullName;

        select.AddItem("{NONE}", "", true);

        Dictionary<string, IEnumerable<string>> traits = new Dictionary<string, IEnumerable<string>>();
        traits.Add(CommonStringKeys.TYPE.Translate(), new string[] { CommonStringKeys.FILE.Translate() });

        foreach (string s in Directory.GetFiles(relativePath, "*.ogg", SearchOption.AllDirectories))
        {
            select.AddItem(s.Substring(relativePath.Length + 1), traits);
        }

        foreach (KeyValuePair<string, AudioData> kv in game.cd.GetAll<AudioData>())
        {
            traits = new Dictionary<string, IEnumerable<string>>();
            traits.Add(CommonStringKeys.TYPE.Translate(), new string[] { "FFG" });
            traits.Add(CommonStringKeys.TRAITS.Translate(), kv.Value.traits);

            select.AddItem(kv.Key, traits);
        }
        select.ExcludeExpansions();
        select.Draw();
    }

    public void SelectEventAudio(string audio)
    {
        Game game = Game.Get();
        eventComponent.audio = audio;
        if (game.cd.TryGet(eventComponent.audio, out AudioData audioData))
        {
            game.audioControl.Play(audioData.file);
        }
        else
        {
            string path = Path.GetDirectoryName(Game.Get().CurrentQuest.qd.questPath) + Path.DirectorySeparatorChar + eventComponent.audio;
            game.audioControl.Play(path);
        }
        Update();
    }

    public void AddMusic(int index)
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }
        Game game = Game.Get();

        UIWindowSelectionListTraits select = new UIWindowSelectionListAudio(delegate(string s) { SelectMusic(index, s); }, new StringKey("val", "SELECT", new StringKey("val", "AUDIO")));

        string relativePath = new FileInfo(Path.GetDirectoryName(Game.Get().CurrentQuest.qd.questPath)).FullName;

        select.AddItem("{NONE}", "", true);

        Dictionary<string, IEnumerable<string>> traits = new Dictionary<string, IEnumerable<string>>();
        traits.Add(CommonStringKeys.TYPE.Translate(), new string[] { CommonStringKeys.FILE.Translate() });

        foreach (string s in Directory.GetFiles(relativePath, "*.ogg", SearchOption.AllDirectories))
        {
            select.AddItem(s.Substring(relativePath.Length + 1), traits);
        }

        foreach (KeyValuePair<string, AudioData> kv in game.cd.GetAll<AudioData>())
        {
            traits = new Dictionary<string, IEnumerable<string>>();
            traits.Add(CommonStringKeys.TYPE.Translate(), new string[] { "FFG" });
            traits.Add(CommonStringKeys.TRAITS.Translate(), kv.Value.traits);

            select.AddItem(kv.Key, traits);
        }
        select.ExcludeExpansions();
        select.Draw();
    }

    public void SelectMusic(int index, string music)
    {
        eventComponent.music.Insert(index, music);
        Update();
    }

    public void RemoveMusic(int index)
    {
        eventComponent.music.RemoveAt(index);
        Update();
    }

    public void SetHighlight()
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }
        Game game = Game.Get();

        UIWindowSelectionListTraits select = new UIWindowSelectionListTraits(SelectEventHighlight, new StringKey("val", "SELECT", CommonStringKeys.EVENT));

        select.AddItem("{NONE}", "", true);

        foreach (KeyValuePair<string, QuestData.QuestComponent> kv in game.CurrentQuest.qd.components)
        {
            if (kv.Value is QuestData.Event)
            {
                select.AddItem(kv.Value);
            }
        }
        select.Draw();
    }

    public void SelectEventHighlight(string eventName)
    {
        eventComponent.heroListName = eventName;
        Update();
    }

    public void SetHeroCount(bool max)
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }
        Game game = Game.Get();

        UIWindowSelectionList select = new UIWindowSelectionList(delegate(string s) { SelectEventHeroCount(max, s); }, new StringKey("val", "SELECT", CommonStringKeys.NUMBER));
        for (int i = 0; i <= game.gameType.MaxHeroes(); i++)
        {
            select.AddItem(i.ToString());
        }
        select.Draw();
    }

    public void SelectEventHeroCount(bool max, string number)
    {
        if (max)
        {
            int.TryParse(number, out eventComponent.maxHeroes);
        }
        else
        {
            int.TryParse(number, out eventComponent.minHeroes);
        }
        Update();
    }

    public void AddVisibility(bool add, int index = -1)
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }
        Game game = Game.Get();

        UIWindowSelectionListTraits select = new UIWindowSelectionListTraits(delegate (string s) { SelectAddVisibility(add, index, s); }, new StringKey("val", "SELECT", new StringKey("val", "COMPONENT")));

        Dictionary<string, IEnumerable<string>> traits = new Dictionary<string, IEnumerable<string>>();
        traits.Add(CommonStringKeys.TYPE.Translate(), new string[] { "Special" });
        traits.Add(CommonStringKeys.SOURCE.Translate(), new string[] { "Special" });

        if (!add)
        {
            select.AddItem("#boardcomponents", traits);
            select.AddItem("#monsters", traits);
            select.AddItem("#shop", traits);
            select.AddItem("#uicomponents", traits);
            select.AddItem("#doors", traits);
            select.AddItem("#tiles", traits);
            select.AddItem("#qitems", traits);
            select.AddItem("#tokens", traits);
        }

        if (game.gameType is D2EGameType)
        {
            select.AddNewComponentItem("Door");
        }
        select.AddNewComponentItem("Tile");
        select.AddNewComponentItem("Token");
        select.AddNewComponentItem("UI");
        select.AddNewComponentItem("QItem");

        foreach (KeyValuePair<string, QuestData.QuestComponent> kv in game.CurrentQuest.qd.components)
        {
            if (kv.Value is QuestData.Door || kv.Value is QuestData.Tile || kv.Value is QuestData.Token || kv.Value is QuestData.UI)
            {
                select.AddItem(kv.Value);
            }
            if (kv.Value is QuestData.Spawn)
            {
                select.AddItem(kv.Value);
            }
            if (kv.Value is QuestData.QItem)
            {
                select.AddItem(kv.Value);
            }
        }
        select.Draw();
    }

    public void SelectAddVisibility(bool add, int index, string component)
    {
        string target = component;
        int i;
        if (component.Equals("{NEW:Door}"))
        {
            target = QuestEditorData.NextComponentName("Door", eventComponent.sectionName, game.CurrentQuest.qd.components);
            QuestData.Door door = new QuestData.Door(target);
            Game.Get().CurrentQuest.qd.components.Add(target, door);

#if UNITY_2022_2_OR_NEWER
            CameraController cc = Object.FindAnyObjectByType<CameraController>();
#else
            CameraController cc = GameObject.FindObjectOfType<CameraController>();
#endif
            door.location.x = game.gameType.TileRound() * Mathf.Round(cc.gameObject.transform.position.x / game.gameType.TileRound());
            door.location.y = game.gameType.TileRound() * Mathf.Round(cc.gameObject.transform.position.y / game.gameType.TileRound());

            game.CurrentQuest.Add(target);
        }
        if (component.Equals("{NEW:Tile}"))
        {
            target = QuestEditorData.NextComponentName("Tile", eventComponent.sectionName, game.CurrentQuest.qd.components);
            QuestData.Tile tile = new QuestData.Tile(target);
            Game.Get().CurrentQuest.qd.components.Add(target, tile);

#if UNITY_2022_2_OR_NEWER
            CameraController cc = Object.FindAnyObjectByType<CameraController>();
#else
            CameraController cc = GameObject.FindObjectOfType<CameraController>();
#endif
            tile.location.x = game.gameType.TileRound() * Mathf.Round(cc.gameObject.transform.position.x / game.gameType.TileRound());
            tile.location.y = game.gameType.TileRound() * Mathf.Round(cc.gameObject.transform.position.y / game.gameType.TileRound());

            game.CurrentQuest.Add(target);
        }
        if (component.Equals("{NEW:Token}"))
        {
            target = QuestEditorData.NextComponentName("Token", eventComponent.sectionName, game.CurrentQuest.qd.components);
            QuestData.Token token = new QuestData.Token(target);
            Game.Get().CurrentQuest.qd.components.Add(target, token);

#if UNITY_2022_2_OR_NEWER
            CameraController cc = Object.FindAnyObjectByType<CameraController>();
#else
            CameraController cc = GameObject.FindObjectOfType<CameraController>();
#endif
            token.location.x = game.gameType.TileRound() * Mathf.Round(cc.gameObject.transform.position.x / game.gameType.TileRound());
            token.location.y = game.gameType.TileRound() * Mathf.Round(cc.gameObject.transform.position.y / game.gameType.TileRound());

            game.CurrentQuest.Add(target);
        }
        if (component.Equals("{NEW:UI}"))
        {
            target = QuestEditorData.NextComponentName("UI", eventComponent.sectionName, game.CurrentQuest.qd.components);
            Game.Get().CurrentQuest.qd.components.Add(target, new QuestData.UI(target));
        }
        if (component.Equals("{NEW:QItem}"))
        {
            target = QuestEditorData.NextComponentName("QItem", eventComponent.sectionName, game.CurrentQuest.qd.components);
            Game.Get().CurrentQuest.qd.components.Add(target, new QuestData.QItem(target));
        }

        if (index != -1)
        {
            if (add)
            {
                eventComponent.addComponents[index] = target;
            }
            else
            {
                eventComponent.removeComponents[index] = target;
            }
            Update();
            return;
        }
        string[] oldC = null;

        if(add)
        {
            oldC = eventComponent.addComponents;
        }
        else
        {
            oldC = eventComponent.removeComponents;
        }
        string[] newC = new string[oldC.Length + 1];
        for (i = 0; i < oldC.Length; i++)
        {
            newC[i] = oldC[i];
        }

        newC[i] = target;

        if (add)
        {
            eventComponent.addComponents = newC;
        }
        else
        {
            eventComponent.removeComponents = newC;
        }
        Update();
    }

    public void RemoveVisibility(int index, bool add)
    {
        string[] oldC = null;

        if (add)
        {
            oldC = eventComponent.addComponents;
        }
        else
        {
            oldC = eventComponent.removeComponents;
        }

        string[] newC = new string[oldC.Length - 1];

        int j = 0;
        for (int i = 0; i < oldC.Length; i++)
        {
            if (i != index)
            {
                newC[j++] = oldC[i];
            }
        }

        if (add)
        {
            eventComponent.addComponents = newC;
        }
        else
        {
            eventComponent.removeComponents = newC;
        }
        Update();
    }

    public void ToggleRandom()
    {
        eventComponent.randomEvents = !eventComponent.randomEvents;
        Update();
    }

    public void SetQuota()
    {
        if (quotaField != null)
        {
            int.TryParse(quotaField.value, out eventComponent.quota);
        }
        Update();
    }

    public void SetQuotaInt()
    {
        eventComponent.quotaVar = "";
        Update();
    }

    public void SetQuotaVar()
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }

        UIWindowSelectionListTraits select = new UIWindowSelectionListTraits(SelectQuotaVar, new StringKey("val", "SELECT", VAR));

        Dictionary<string, IEnumerable<string>> traits = new Dictionary<string, IEnumerable<string>>();
        traits.Add(CommonStringKeys.TYPE.Translate(), new string[] { "Quest" });
        select.AddItem("{" + CommonStringKeys.NEW.Translate() + "}", "{NEW}", traits, true);

        EditorComponentVarTestsUtil.AddQuestVars(select);

        select.Draw();
    }

    public void SelectQuotaVar(string var)
    {
        if (var.Equals("{NEW}"))
        {
            varText = new QuestEditorTextEdit(VAR_NAME, "", s => NewQuotaVar());
            varText.EditText();
        }
        else
        {
            eventComponent.quotaVar = var;
            eventComponent.quota = 0;
            Update();
        }
    }

    public void NewQuotaVar()
    {
        string var = System.Text.RegularExpressions.Regex.Replace(varText.value, "[^A-Za-z0-9_]", "");
        if (var.Length > 0)
        {
            if (varText.value[0] == '%')
            {
                var = '%' + var;
            }
            if (varText.value[0] == '@')
            {
                var = '@' + var;
            }
            if (char.IsNumber(var[0]) || var[0] == '-' || var[0] == '.')
            {
                var = "var" + var;
            }
            eventComponent.quotaVar = var;
            eventComponent.quota = 0;
        }
        Update();
    }

    public void AddButton()
    {
        int count = eventComponent.buttons.Count + 1;
        var butonLabelKey = eventComponent.genQuery("button" + count);
        eventComponent.buttons.Add(new QuestButtonData(butonLabelKey));
        LocalizationRead.updateScenarioText(eventComponent.genKey("button" + count), BUTTON.Translate() + count);
        Update();
    }

    public void RemoveButton()
    {
        int count = eventComponent.buttons.Count;
        eventComponent.buttons.RemoveAt(count - 1);
        LocalizationRead.dicts["qst"].Remove(eventComponent.genKey("button" + count));
        Update();
    }

    public void SetButtonColor(int number)
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }

        UIWindowSelectionList select = new UIWindowSelectionList(delegate(string s) { SelectButtonColour(number, s); }, CommonStringKeys.SELECT_ITEM);

        foreach (string s in ColorUtil.LookUp().Keys)
        {
            select.AddItem(s);
        }

        select.Draw();
    }

    public void SelectButtonColour(int number, string color)
    {
        eventComponent.buttons[number - 1].Color = color;
        Update();
    }

    public void UpdateButtonLabel(int number)
    {
        string text = buttonFields != null && number - 1 < buttonFields.Count ? buttonFields[number - 1].value : "";
        if (!string.IsNullOrEmpty(text))
        {
            LocalizationRead.updateScenarioText(eventComponent.genKey("button" + number), text);
        }
    }

    public void SetEvent(int index, int button)
    {
        AddEvent(index, button, true);
    }

    public void AddEvent(int index, int button, bool replace = false)
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }
        Game game = Game.Get();

        UIWindowSelectionListTraits select = new UIWindowSelectionListTraits(delegate(string s) { SelectAddEvent(index, button, replace, s); }, new StringKey("val", "SELECT", CommonStringKeys.EVENT));

        select.AddNewComponentItem("Event");
        select.AddNewComponentItem("Spawn");
        if (game.gameType is MoMGameType)
        {
            select.AddNewComponentItem("Puzzle");
        }

        foreach (KeyValuePair<string, QuestData.QuestComponent> kv in game.CurrentQuest.qd.components)
        {
            if (kv.Value is QuestData.Event)
            {
                select.AddItem(kv.Value);
            }
        }

        select.Draw();
    }

    public void SelectAddEvent(int index, int button, bool replace, string eventName)
    {
        string toAdd = eventName;
        Game game = Game.Get();
        if (eventName.Equals("{NEW:Event}"))
        {
            toAdd = QuestEditorData.NextComponentName("Event", eventComponent.sectionName, game.CurrentQuest.qd.components);
            Game.Get().CurrentQuest.qd.components.Add(toAdd, new QuestData.Event(toAdd));
        }

        if (eventName.Equals("{NEW:Spawn}"))
        {
            toAdd = QuestEditorData.NextComponentName("Spawn", eventComponent.sectionName, game.CurrentQuest.qd.components);
            Game.Get().CurrentQuest.qd.components.Add(toAdd, new QuestData.Spawn(toAdd));
        }

        if (eventName.Equals("{NEW:Puzzle}"))
        {
            toAdd = QuestEditorData.NextComponentName("Puzzle", eventComponent.sectionName, game.CurrentQuest.qd.components);
            Game.Get().CurrentQuest.qd.components.Add(toAdd, new QuestData.Puzzle(toAdd));
        }

        if (replace)
        {
            eventComponent.buttons[button - 1].EventNames[index] = toAdd;
        }
        else
        {
            eventComponent.buttons[button - 1].EventNames.Insert(index, toAdd);
        }
        Update();
    }

    public void RemoveEvent(int index, int button)
    {
        eventComponent.buttons[button - 1].EventNames.RemoveAt(index);
        Update();
    }


}
