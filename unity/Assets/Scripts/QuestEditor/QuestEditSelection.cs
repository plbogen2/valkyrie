using System;
using System.Collections.Generic;
using System.IO;
using Assets.Scripts;
using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;
using ValkyrieTools;
using Object = UnityEngine.Object;

public class QuestEditSelection
{
    public Dictionary<string, QuestData.Quest> questList;

    private static string editSearchFilter = "";
    private string deleteSearchFilter = "";
    private string copySearchFilter = "";
    private static readonly StringKey SEARCH_BY_NAME = new StringKey("val", "SEARCH_BY_NAME");
    private static readonly StringKey CREATE = new StringKey("val", "CREATE");
    private static readonly StringKey FOLDER_NAME = new StringKey("val", "SCENARIO_FOLDER_NAME");
    private static readonly StringKey DISPLAY_NAME = new StringKey("val", "SCENARIO_DISPLAY_NAME");
    private static readonly StringKey NEW_QUEST_FOLDER_EXISTS = new StringKey("val", "NEW_QUEST_FOLDER_EXISTS");
    private static readonly StringKey NEW_QUEST_INVALID_NAME = new StringKey("val", "NEW_QUEST_INVALID_NAME");

    public QuestEditSelection()
    {
        Game game = Game.Get();
        game.questsList.UnloadLocalQuests();
        questList = QuestLoader.GetUserUnpackedQuests();

        Destroyer.Dialog();

        VisualElement root = UIDocumentHost.MountScreen("UI/QuestEditSelectionScreen");
        if (root == null) return;

        SetBackdrop(root, game);

        Label title = root.Q<Label>("TitleLabel");
        if (title != null) title.text = new StringKey("val", "SELECT", game.gameType.QuestName()).Translate();

        TextField searchField = root.Q<TextField>("SearchField");
        ScrollView scroll = root.Q<ScrollView>("QuestsScroll");
        VisualElement footer = root.Q<VisualElement>("Footer");

        void PopulateList()
        {
            if (scroll == null) return;
            scroll.Clear();
            foreach (KeyValuePair<string, QuestData.Quest> q in questList)
            {
                string key = q.Key;
                LocalizationRead.RemoveDictionary("qst");
                LocalizationRead.AddDictionary("qst", q.Value.localizationDict);
                string translation = q.Value.name.Translate();

                if (!string.IsNullOrEmpty(editSearchFilter) && !translation.ToLower().Contains(editSearchFilter.ToLower()))
                    continue;

                Button btn = new Button(() => Selection(key));
                btn.text = new StringKey("val", "INDENT", translation).Translate();
                btn.AddToClassList("valk-btn");
                btn.AddToClassList("valk-ledger-card");
                scroll.Add(btn);
            }
        }

        if (searchField != null)
        {
            searchField.SetValueWithoutNotify(editSearchFilter);
            searchField.RegisterValueChangedCallback(evt =>
            {
                editSearchFilter = (evt.newValue ?? "").Trim();
                PopulateList();
            });
        }

        PopulateList();

        if (footer != null)
        {
            footer.Add(BuildBtn(CommonStringKeys.BACK.Translate(), Cancel, false, false));
            footer.Add(BuildBtn(CommonStringKeys.DELETE.Translate(), Delete, false, true));
            footer.Add(BuildBtn(CommonStringKeys.COPY.Translate(), Copy, false, false));
            footer.Add(BuildBtn(CommonStringKeys.NEW.Translate(), () => NewQuestDialog(), true, false));
        }
    }

    private static void SetBackdrop(VisualElement root, Game game)
    {
        Image bgImage = root.Q<Image>("BgImage");
        Texture2D bgTex = Resources.Load($"sprites/GameBackground{game.gameType.TypeName()}") as Texture2D;
        if (bgImage != null && bgTex != null)
        {
            bgImage.image = bgTex;
            bgImage.scaleMode = ScaleMode.ScaleAndCrop;
        }
    }

    private static Button BuildBtn(string text, Action onClick, bool primary, bool danger)
    {
        Button btn = new Button(onClick);
        btn.text = text;
        btn.AddToClassList("valk-btn");
        if (primary) btn.AddToClassList("valk-btn-primary");
        if (danger) btn.AddToClassList("valk-btn-danger");
        return btn;
    }

    public void Cancel()
    {
        editSearchFilter = "";
        GameStateManager.MainMenu();
    }

    public void Delete()
    {
        questList = QuestLoader.GetUserUnpackedQuests();
        Game game = Game.Get();

        Destroyer.Dialog();
        VisualElement root = UIDocumentHost.MountScreen("UI/QuestEditSelectionScreen");
        if (root == null) return;
        SetBackdrop(root, game);

        Label title = root.Q<Label>("TitleLabel");
        if (title != null) title.text = new StringKey("val", "SELECT_TO_DELETE", game.gameType.QuestName()).Translate();

        TextField searchField = root.Q<TextField>("SearchField");
        ScrollView scroll = root.Q<ScrollView>("QuestsScroll");
        VisualElement footer = root.Q<VisualElement>("Footer");

        void Populate()
        {
            if (scroll == null) return;
            scroll.Clear();
            foreach (KeyValuePair<string, QuestData.Quest> q in questList)
            {
                string key = q.Key;
                LocalizationRead.RemoveDictionary("qst");
                LocalizationRead.AddDictionary("qst", q.Value.localizationDict);
                string translation = q.Value.name.Translate();

                if (!string.IsNullOrEmpty(deleteSearchFilter) && !translation.ToLower().Contains(deleteSearchFilter.ToLower()))
                    continue;

                Button btn = new Button(() => Delete(key));
                btn.text = new StringKey("val", "INDENT", translation).Translate();
                btn.AddToClassList("valk-btn");
                btn.AddToClassList("valk-btn-danger");
                btn.AddToClassList("valk-ledger-card");
                scroll.Add(btn);
            }
        }

        if (searchField != null)
        {
            searchField.SetValueWithoutNotify(deleteSearchFilter);
            searchField.RegisterValueChangedCallback(evt =>
            {
                deleteSearchFilter = (evt.newValue ?? "").Trim();
                Populate();
            });
        }

        Populate();
        footer?.Add(BuildBtn(CommonStringKeys.BACK.Translate(), CancelDelete, false, true));
    }

    public void Delete(string key)
    {
        try
        {
            Directory.Delete(key, true);
        }
        catch (Exception)
        {
            ValkyrieDebug.Log("Failed to delete quest: " + key);
        }
        new QuestEditSelection();
    }

    public void CancelCopy()
    {
        copySearchFilter = "";
        new QuestEditSelection();
    }

    public void CancelDelete()
    {
        deleteSearchFilter = "";
        new QuestEditSelection();
    }

    public void Copy()
    {
        questList = QuestLoader.GetQuests(true);
        Game game = Game.Get();

        Destroyer.Dialog();
        VisualElement root = UIDocumentHost.MountScreen("UI/QuestEditSelectionScreen");
        if (root == null) return;
        SetBackdrop(root, game);

        Label title = root.Q<Label>("TitleLabel");
        if (title != null) title.text = new StringKey("val", "SELECT_TO_COPY", game.gameType.QuestName()).Translate();

        TextField searchField = root.Q<TextField>("SearchField");
        ScrollView scroll = root.Q<ScrollView>("QuestsScroll");
        VisualElement footer = root.Q<VisualElement>("Footer");

        void Populate()
        {
            if (scroll == null) return;
            scroll.Clear();
            foreach (KeyValuePair<string, QuestData.Quest> q in questList)
            {
                string key = q.Key;
                LocalizationRead.RemoveDictionary("qst");
                LocalizationRead.AddDictionary("qst", q.Value.localizationDict);
                string translation = q.Value.name.Translate();

                if (!string.IsNullOrEmpty(copySearchFilter) && !translation.ToLower().Contains(copySearchFilter.ToLower()))
                    continue;

                Button btn = new Button(() => Copy(key));
                btn.text = new StringKey("val", "INDENT", translation).Translate();
                btn.AddToClassList("valk-btn");
                btn.AddToClassList("valk-ledger-card");
                scroll.Add(btn);
            }
        }

        if (searchField != null)
        {
            searchField.SetValueWithoutNotify(copySearchFilter);
            searchField.RegisterValueChangedCallback(evt =>
            {
                copySearchFilter = (evt.newValue ?? "").Trim();
                Populate();
            });
        }

        Populate();
        footer?.Add(BuildBtn(CommonStringKeys.BACK.Translate(), CancelCopy, false, true));
    }

    public void Copy(string key)
    {
        Game game = Game.Get();
        string dataLocation = Game.AppData() + Path.DirectorySeparatorChar + Game.Get().gameType.TypeName() + "/Editor";
        if (!Directory.Exists(dataLocation))
        {
            Directory.CreateDirectory(dataLocation);
        }

        int uniqueDirectoryValue = 1;
        while (Directory.Exists(dataLocation + "/Editor" + game.gameType.QuestName().Translate() + uniqueDirectoryValue))
        {
            uniqueDirectoryValue++;
        }
        string targetLocation = dataLocation + "/Editor" + game.gameType.QuestName().Translate() + uniqueDirectoryValue;

        if (Path.GetExtension(Path.GetFileName(key)) == ValkyrieConstants.ScenarioDownloadContainerExtension)
        {
            ExtractManager.ExtractSinglePackageFull(ContentData.DownloadPath() + Path.DirectorySeparatorChar + Path.GetFileName(key));
        }

        CopyFiles(key, targetLocation, uniqueDirectoryValue);
        new QuestEditSelection();
    }

    private void CopyFiles(string key, string targetLocation, int uniqueDirectoryValue)
    {
        try
        {
            DirectoryCopy(key, targetLocation, true);
            string[] questData = File.ReadAllLines(targetLocation + ValkyrieConstants.QuestIniFilePath);

            bool questFound = false;
            for (uniqueDirectoryValue = 0; uniqueDirectoryValue < questData.Length; uniqueDirectoryValue++)
            {
                if (questData[uniqueDirectoryValue].Equals("[Quest]"))
                {
                    questFound = true;
                }
                if (questFound && questData[uniqueDirectoryValue].IndexOf("name=") == 0)
                {
                    questFound = false;
                    questData[uniqueDirectoryValue] = questData[uniqueDirectoryValue] + " (Copy)";
                }
            }
            File.WriteAllLines(targetLocation + ValkyrieConstants.QuestIniFilePath, questData);
        }
        catch (Exception)
        {
            ValkyrieDebug.Log("Error: Failed to copy quest.");
            Application.Quit();
        }
    }

    private static void DirectoryCopy(string sourceDirName, string destDirName, bool copySubDirs)
    {
        DirectoryInfo dir = new DirectoryInfo(sourceDirName);
        if (!dir.Exists)
        {
            throw new DirectoryNotFoundException("Source directory does not exist or could not be found: " + sourceDirName);
        }

        DirectoryInfo[] dirs = dir.GetDirectories();
        if (!Directory.Exists(destDirName))
        {
            Directory.CreateDirectory(destDirName);
        }

        foreach (FileInfo file in dir.GetFiles())
        {
            file.CopyTo(Path.Combine(destDirName, file.Name), false);
        }

        if (copySubDirs)
        {
            foreach (DirectoryInfo subdir in dirs)
            {
                DirectoryCopy(subdir.FullName, Path.Combine(destDirName, subdir.Name), copySubDirs);
            }
        }
    }

    public void NewQuestDialog(string errorMessage = "", string folderValue = "", string nameValue = "")
    {
        Game game = Game.Get();
        Destroyer.Dialog();

        VisualElement modalLayer = UIDocumentHost.GetModalLayer();
        if (modalLayer == null) return;

        VisualElement overlay = new VisualElement();
        overlay.AddToClassList("valk-modal-backdrop");
        modalLayer.Add(overlay);

        VisualElement panel = new VisualElement();
        panel.AddToClassList("valk-panel");
        panel.AddToClassList("valk-dialog-panel");
        UIDocumentHost.ApplyThemeClasses(panel);
        overlay.Add(panel);

        Label title = new Label(CommonStringKeys.NEW.Translate() + " " + game.gameType.QuestName().Translate());
        title.AddToClassList("valk-title");
        panel.Add(title);

        Label folderLbl = new Label(FOLDER_NAME.Translate());
        folderLbl.AddToClassList("valk-field-label");
        panel.Add(folderLbl);

        TextField folderField = new TextField();
        folderField.SetValueWithoutNotify(folderValue);
        folderField.AddToClassList("valk-qsel-search");
        folderField.style.width = Length.Percent(100);
        folderField.style.marginBottom = 14;
        panel.Add(folderField);

        Label nameLbl = new Label(DISPLAY_NAME.Translate());
        nameLbl.AddToClassList("valk-field-label");
        panel.Add(nameLbl);

        TextField nameField = new TextField();
        nameField.SetValueWithoutNotify(nameValue);
        nameField.AddToClassList("valk-qsel-search");
        nameField.style.width = Length.Percent(100);
        nameField.style.marginBottom = 14;
        panel.Add(nameField);

        if (!string.IsNullOrEmpty(errorMessage))
        {
            Label errLbl = new Label(errorMessage);
            errLbl.AddToClassList("valk-endgame-error");
            panel.Add(errLbl);
        }

        VisualElement footer = new VisualElement();
        footer.AddToClassList("valk-footer");
        panel.Add(footer);

        footer.Add(BuildBtn(CommonStringKeys.BACK.Translate(), () => new QuestEditSelection(), false, true));
        footer.Add(BuildBtn(CREATE.Translate(), () => TryCreateQuest(folderField.value, nameField.value), true, false));
    }

    private void TryCreateQuest(string folderRaw, string nameRaw)
    {
        string folderName = (folderRaw ?? "").Trim();
        string displayName = (nameRaw ?? "").Trim();

        if (string.IsNullOrEmpty(folderName) || folderName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            NewQuestDialog(NEW_QUEST_INVALID_NAME.Translate(), folderName, displayName);
            return;
        }

        string dataLocation = Game.AppData() + Path.DirectorySeparatorChar + Game.Get().gameType.TypeName() + "/Editor";
        if (Directory.Exists(dataLocation + "/" + folderName))
        {
            NewQuestDialog(NEW_QUEST_FOLDER_EXISTS.Translate(), folderName, displayName);
            return;
        }

        if (string.IsNullOrEmpty(displayName))
            displayName = folderName;

        NewQuest(folderName, displayName);
    }

    private void NewQuest(string folderName, string displayName)
    {
        editSearchFilter = "";
        Game game = Game.Get();
        string dataLocation = Game.AppData() + Path.DirectorySeparatorChar + Game.Get().gameType.TypeName() + "/Editor";
        if (!Directory.Exists(dataLocation))
        {
            Directory.CreateDirectory(dataLocation);
        }

        string targetLocation = dataLocation + "/" + folderName;

        try
        {
            Directory.CreateDirectory(targetLocation);

            List<string> questData = new List<string>();
            questData.Add("[Quest]");
            questData.Add("type=" + game.gameType.TypeName());
            questData.Add("format=" + (int)QuestFormat.Versions.RELEASE_3_2_0);
            questData.Add("defaultlanguage=" + game.currentLang);
            questData.Add("");
            questData.Add("[QuestText]");
            questData.Add("Localization." + game.currentLang + ".txt");

            File.WriteAllLines(targetLocation + ValkyrieConstants.QuestIniFilePath, questData.ToArray());

            DictionaryI18n newScenarioDict = new DictionaryI18n(new string[1] { ".," + game.currentLang }, game.currentLang);
            newScenarioDict.AddEntry("quest.name", displayName);
            newScenarioDict.AddEntry("quest.description", displayName + "...");

            Dictionary<string, List<string>> localization_files = newScenarioDict.SerializeMultiple();
            foreach (string oneLang in localization_files.Keys)
            {
                File.WriteAllText(
                    targetLocation + "/Localization." + oneLang + ".txt",
                    string.Join(Environment.NewLine, localization_files[oneLang].ToArray()));
            }
        }
        catch (Exception e)
        {
            ValkyrieDebug.Log("Error: Failed to create new quest: " + e.Message);
            Application.Quit();
        }
        new QuestEditSelection();
    }

    public void Selection(string key)
    {
        ValkyrieDebug.Log("INFO: Select quest " + key + " for editing");

        Game game = Game.Get();
        Destroyer.Dialog();

        if (game.CurrentQuest != null) game.CurrentQuest.RemoveAll();

        ValkyrieDebug.Log("Selecting Quest: " + key + Environment.NewLine);
        GameStateManager.Editor.EditQuest(questList[key].path);
    }
}
