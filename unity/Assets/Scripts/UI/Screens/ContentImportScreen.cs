// unity/Assets/Scripts/UI/Screens/ContentImportScreen.cs
using System.IO;
using Assets.Scripts.Content;
using Assets.Scripts.UI;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;
using ValkyrieTools;

namespace Assets.Scripts.UI.Screens
{
    public class ContentImportScreen
    {
        private readonly string gameType;
        private readonly bool needImport;

        private static readonly StringKey IMPORT_SCREEN_TITLE    = new StringKey("val", "IMPORT_SCREEN_TITLE");
        private static readonly StringKey IMPORT_SCREEN_SUBTITLE = new StringKey("val", "IMPORT_SCREEN_SUBTITLE");
        private static readonly StringKey IMPORT_FROM_APP        = new StringKey("val", "IMPORT_FROM_APP");
        private static readonly StringKey IMPORT_FROM_APP_DESC   = new StringKey("val", "IMPORT_FROM_APP_DESC");
        private static readonly StringKey IMPORT_LINUX_UNAVAILABLE = new StringKey("val", "IMPORT_LINUX_UNAVAILABLE");
        private static readonly StringKey IMPORT_FROM_ZIP        = new StringKey("val", "IMPORT_FROM_ZIP");
        private static readonly StringKey IMPORT_FROM_ZIP_DESC   = new StringKey("val", "IMPORT_FROM_ZIP_DESC");
        private static readonly StringKey D2E_NAME               = new StringKey("val", "D2E_NAME");
        private static readonly StringKey MOM_NAME               = new StringKey("val", "MOM_NAME");

        private VisualElement root;

        public ContentImportScreen(string gameType, bool needImport)
        {
            this.gameType = gameType;
            this.needImport = needImport;
            Game.Get().contentImport = this;
            Draw();
        }

        private void Draw()
        {
            Destroyer.Destroy();
            root = UIDocumentHost.MountScreen("UI/ContentImportScreen");
            if (root == null) return;

            bool appFound = ImportManager.ImportAvailable(gameType);
            bool isAndroid = Application.platform == RuntimePlatform.Android;
            bool isLinux   = Application.platform == RuntimePlatform.LinuxPlayer;
            string gameName = GetGameName();

            Label title = root.Q<Label>("title-label");
            if (title != null) title.text = IMPORT_SCREEN_TITLE.Translate().ToUpperInvariant();

            Label subtitle = root.Q<Label>("subtitle-label");
            if (subtitle != null) subtitle.text = string.Format(IMPORT_SCREEN_SUBTITLE.Translate(), gameName);

            Button appCard = root.Q<Button>("app-card");
            if (appCard != null)
            {
                if (isAndroid)
                {
                    appCard.style.display = DisplayStyle.None;
                }
                else
                {
                    bool active = !isLinux;
                    string desc = isLinux ? IMPORT_LINUX_UNAVAILABLE.Translate() : IMPORT_FROM_APP_DESC.Translate();
                    appCard.text = IMPORT_FROM_APP.Translate() + System.Environment.NewLine + desc;
                    appCard.EnableInClassList("valk-import-card--disabled", !active);
                    appCard.SetEnabled(active);
                    if (active) appCard.clicked += OnImportFromApp;
                }
            }

            Button zipCard = root.Q<Button>("zip-card");
            if (zipCard != null)
            {
                zipCard.text = IMPORT_FROM_ZIP.Translate() + System.Environment.NewLine + IMPORT_FROM_ZIP_DESC.Translate();
                zipCard.clicked += OnImportFromZip;
            }

            Button backBtn = root.Q<Button>("back-btn");
            if (backBtn != null)
            {
                backBtn.text = CommonStringKeys.BACK.Translate();
                backBtn.clicked += OnBack;
            }
        }

        private void OnBack()
        {
            Game.Get().contentImport = null;
            Game.Get().gameSelect.Draw();
        }

        private void OnImportFromApp()
        {
            bool appFound = ImportManager.ImportAvailable(gameType);

            if (appFound)
            {
                // Auto-import: AppFinder already located the install directory
                ImportManager.Import(gameType, null, OnImportComplete);
                return;
            }

            // App not found — open file picker pre-populated at Steam/Applications hint
            string appFilename = gameType.Equals(ValkyrieConstants.typeDescent)
                ? "Road to Legend"
                : "Mansions of Madness";

#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            string extension = "app";
#else
            string extension = "exe";
#endif

            string hintPath = ImportManager.GetInstallHintPath();
            bool allowFolders = Application.platform == RuntimePlatform.OSXPlayer || Application.platform == RuntimePlatform.OSXEditor;
            FileSelector.PickDesktopFile("Locate " + appFilename, hintPath, appFilename, extension, pickedPath =>
            {
                string dataPath;
                if (Application.platform == RuntimePlatform.OSXPlayer)
                    dataPath = Path.Combine(pickedPath, "Contents/Resources/Data");
                else
                    dataPath = Path.Combine(Path.GetDirectoryName(pickedPath), appFilename + "_Data");

                ValkyrieDebug.Log("Using path: " + dataPath);
                if (!Directory.Exists(dataPath)) return;

                ImportManager.Import(gameType, dataPath, OnImportComplete);
            }, allowFolders);
        }

        private void OnImportFromZip()
        {
            ImportManager.ImportZip(gameType, OnImportComplete);
        }

        private void OnImportComplete()
        {
            if (!string.IsNullOrEmpty(ImportManager.importError))
            {
                Destroyer.Dialog(); // Destroy LoadingScreen if any
                ShowImportError(ImportManager.importError);
            }
            else
            {
                ShowImportSuccess();
            }
        }

        private void ShowImportError(string error)
        {
            root = UIDocumentHost.MountScreen("UI/ContentImportScreen");
            if (root == null) return;

            Button appCard = root.Q<Button>("app-card");
            if (appCard != null) appCard.style.display = DisplayStyle.None;
            Button zipCard = root.Q<Button>("zip-card");
            if (zipCard != null) zipCard.style.display = DisplayStyle.None;

            VisualElement errorBox = root.Q<VisualElement>("error-box");
            if (errorBox != null) errorBox.style.display = DisplayStyle.Flex;
            Label errTitle = root.Q<Label>("error-title");
            if (errTitle != null) errTitle.text = new StringKey("val", "ERROR").Translate();
            Label errDetail = root.Q<Label>("error-detail");
            if (errDetail != null) errDetail.text = error ?? "";

            Button backBtn = root.Q<Button>("back-btn");
            if (backBtn != null)
            {
                backBtn.text = CommonStringKeys.BACK.Translate();
                backBtn.clicked += () =>
                {
                    ImportManager.importError = null;
                    Game.Get().contentImport = null;
                    Game.Get().gameSelect.Draw();
                };
            }
        }

        private void ShowImportSuccess()
        {
            if (ImportManager.loadingScreen != null)
            {
                string successMessage = new StringKey("val", "IMPORT_SUCCESS").Translate();
                ImportManager.loadingScreen.UpdateDisplay($"<color=#008800><b>{successMessage}</b></color>");
            }

            VisualElement modalLayer = UIDocumentHost.GetModalLayer();
            if (modalLayer == null) return;

            Button contBtn = new Button();
            contBtn.AddToClassList("valk-btn");
            contBtn.style.position = Position.Absolute;
            contBtn.style.bottom = 48f;
            contBtn.style.alignSelf = Align.Center;
            contBtn.text = CommonStringKeys.CONTINUE.Translate();
            contBtn.clicked += () =>
            {
                Destroyer.Dialog();
                ImportManager.loadingScreen = null;
                Game.Get().contentImport = null;
                Game.Get().gameSelect.Draw();
            };
            modalLayer.Add(contBtn);
        }

        private string GetGameName()
        {
            if (gameType.Equals(ValkyrieConstants.typeDescent))
                return D2E_NAME.Translate();
            if (gameType.Equals(ValkyrieConstants.typeMom))
                return MOM_NAME.Translate();
            return gameType;
        }

        public void Update()
        {
            ImportManager.Update();
        }
    }
}
