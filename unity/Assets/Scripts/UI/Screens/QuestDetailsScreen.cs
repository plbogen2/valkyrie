using System.IO;
using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;
using ValkyrieTools;

namespace Assets.Scripts.UI.Screens
{
    public class QuestDetailsScreen
    {
        public QuestDetailsScreen(QuestData.Quest q)
        {
            if (q == null)
            {
                ValkyrieDebug.Log("ERROR: QuestDetailsScreen received null quest, returning to quest list");
                GameStateManager.Quest.List();
                return;
            }

            Game game = Game.Get();
            LocalizationRead.RemoveDictionary("qst");
            LocalizationRead.AddDictionary("qst", q.localizationDict);
            Destroyer.Dialog();

            VisualElement root = UIDocumentHost.MountScreen("UI/QuestDetailsScreen");
            if (root == null) return;

            Label titleLabel = root.Q<Label>("title-label");
            if (titleLabel != null) titleLabel.text = q.name.Translate();

            Image questImg = root.Q<Image>("quest-image");
            if (questImg != null && q.image.Length > 0)
            {
                Texture2D tex = ContentData.FileToTexture(Path.Combine(q.path, q.image));
                if (tex != null)
                {
                    questImg.image = tex;
                    questImg.scaleMode = ScaleMode.ScaleToFit;
                    questImg.style.display = DisplayStyle.Flex;
                }
            }

            Label descLabel = root.Q<Label>("desc-label");
            if (descLabel != null) descLabel.text = q.description.Translate();

            Label authorsLabel = root.Q<Label>("authors-label");
            if (authorsLabel != null) authorsLabel.text = q.authors.Translate();

            VisualElement diffBox = root.Q<VisualElement>("difficulty-box");
            if (diffBox != null && q.difficulty != 0)
            {
                diffBox.style.display = DisplayStyle.Flex;
                Label diffTitle = root.Q<Label>("difficulty-title");
                if (diffTitle != null) diffTitle.text = new StringKey("val", "DIFFICULTY").Translate();

                int filled = Mathf.Clamp(Mathf.RoundToInt(q.difficulty * 5f), 1, 5);
                bool isMoM = game.gameType is MoMGameType;
                string symbol = isMoM
                    ? new StringKey("val", "ICON_SUCCESS_RESULT").Translate()
                    : "★";
                string stars = "";
                for (int i = 0; i < filled; i++) stars += symbol;
                Label diffStars = root.Q<Label>("difficulty-stars");
                if (diffStars != null)
                {
                    if (isMoM && game.gameType.GetFont() != null)
                    {
                        diffStars.style.unityFontDefinition = FontDefinition.FromFont(game.gameType.GetFont());
                    }
                    diffStars.text = stars;
                }
            }

            VisualElement durBox = root.Q<VisualElement>("duration-box");
            if (durBox != null && q.lengthMax != 0)
            {
                durBox.style.display = DisplayStyle.Flex;
                Label durTitle = root.Q<Label>("duration-title");
                if (durTitle != null) durTitle.text = new StringKey("val", "DURATION").Translate();
                Label durVal = root.Q<Label>("duration-value");
                if (durVal != null) durVal.text = $"{q.lengthMin} - {q.lengthMax}";
            }

            Button deleteBtn = root.Q<Button>("delete-btn");
            if (deleteBtn != null && Path.GetExtension(Path.GetFileName(q.path)) == ValkyrieConstants.ScenarioDownloadContainerExtension)
            {
                deleteBtn.style.display = DisplayStyle.Flex;
                deleteBtn.text = CommonStringKeys.DELETE.Translate();
                deleteBtn.clicked += () => Delete(q);
            }

            Button reportBtn = root.Q<Button>("report-btn");
            if (reportBtn != null && !string.IsNullOrEmpty(q.package_url) && q.package_url.Contains("github"))
            {
                reportBtn.style.display = DisplayStyle.Flex;
                reportBtn.text = new StringKey("val", "REPORT_ISSUE").Translate();
                reportBtn.clicked += () => ReportIssue(q);
            }

            Button backBtn = root.Q<Button>("back-btn");
            if (backBtn != null)
            {
                backBtn.text = CommonStringKeys.BACK.Translate();
                backBtn.clicked += Cancel;
            }

            Button startBtn = root.Q<Button>("start-btn");
            if (startBtn != null)
            {
                startBtn.text = new StringKey("val", "START").Translate();
                startBtn.clicked += () => Start(q);
            }
        }

        /// <summary>
        /// Select to delete
        /// </summary>
        /// <param file="file">File name to delete</param>
        public void Delete(QuestData.Quest q)
        {
            ValkyrieDebug.Log("INFO: Delete quest");

            string toDelete = "";

            if (Path.GetExtension(Path.GetFileName(q.path)) == ValkyrieConstants.ScenarioDownloadContainerExtension)
            {
                toDelete = ContentData.DownloadPath() + Path.DirectorySeparatorChar + Path.GetFileName(q.path);
                File.Delete(toDelete);

                // update quest status : downloaded/updated
                Game.Get().questsList.SetQuestAvailability(Path.GetFileNameWithoutExtension(q.path), false);
            }
            else
            {
                // this is not an archive, it is a local quest within a directory
                Directory.Delete(q.path, true);

                Game.Get().questsList.UnloadLocalQuests();
            }

            Destroyer.Dialog();

            // Pull up the quest selection page
            Game.Get().questSelectionScreen.Show();
        }

        // Return to quest selection
        public void Cancel()
        {
            ValkyrieDebug.Log("INFO: Return to quest list from details screen");

            // Pull up the quest selection page
            GameStateManager.Quest.List();
        }

        // Select a quest
        public void Start(QuestData.Quest q)
        {
            ValkyrieDebug.Log("INFO: Start quest from details screen");
            GameStateManager.Quest.Start(q);
        }

        public void ReportIssue(QuestData.Quest q)
        {
            if (q == null) return;
            string url = QuestSelectionScreen.BuildGitHubIssueUrl(q.package_url);
            if (!string.IsNullOrEmpty(url))
            {
                Application.OpenURL(url);
            }
        }
    }
}
