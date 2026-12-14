using System;
using System.IO;
using System.Linq;
using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;
using ValkyrieTools;

namespace Assets.Scripts.UI.Screens
{

    // First screen which contains game type selection
    // and import controls
    public class GameSelectionScreen
    {
        private static readonly StringKey D2E_NAME = new StringKey("val", "D2E_NAME");
        private static readonly StringKey D2E_APP_NOT_FOUND = new StringKey("val", "D2E_APP_NOT_FOUND");

        private static readonly StringKey MOM_NAME = new StringKey("val", "MOM_NAME");
        private static readonly StringKey MOM_APP_NOT_FOUND = new StringKey("val", "MOM_APP_NOT_FOUND");

        private static readonly StringKey IMPORT_GAME_DATA = new StringKey("val", "IMPORT_GAME_DATA");
        private static readonly StringKey REIMPORT_GAME_DATA = new StringKey("val", "REIMPORT_GAME_DATA");

        private static bool initialLaunchChecked = false;
        private Button newVersionBtn;

        public static string ResolveAutoLaunchGame(string rememberSetting, string defaultGame, bool d2eImported, bool momImported)
        {
            if (rememberSetting != "1" || string.IsNullOrEmpty(defaultGame)) return "";
            if (defaultGame == ValkyrieConstants.typeDescent && d2eImported) return ValkyrieConstants.typeDescent;
            if (defaultGame == ValkyrieConstants.typeMom && momImported) return ValkyrieConstants.typeMom;
            return "";
        }

        // Create a menu which will take up the whole screen and have options.  All items are dialog for destruction.
        public GameSelectionScreen(bool allowAutoLaunch = true)
        {
            if (allowAutoLaunch && !initialLaunchChecked)
            {
                initialLaunchChecked = true;
                Game game = Game.Get();
                if (game != null && game.config != null && game.config.data != null)
                {
                    ImportManager.Inspect();
                    string auto = ResolveAutoLaunchGame(
                        game.config.data.Get("UserConfig", "rememberGame"),
                        game.config.data.Get("UserConfig", "defaultGame"),
                        !ImportManager.NeedImport(ValkyrieConstants.typeDescent),
                        !ImportManager.NeedImport(ValkyrieConstants.typeMom));
                    if (auto == ValkyrieConstants.typeDescent)
                    {
                        D2E();
                        return;
                    }
                    if (auto == ValkyrieConstants.typeMom)
                    {
                        MoM();
                        return;
                    }
                }
            }
            Draw();
        }

        public void Draw()
        {
            Destroyer.Destroy();

            Game game = Game.Get();
            game.gameType = new NoGameType();

            ImportManager.Inspect();

            VisualElement root = UIDocumentHost.MountScreen("UI/GameSelectionScreen");
            if (root == null) return;

            bool d2eReady = !ImportManager.NeedImport(ValkyrieConstants.typeDescent);
            bool momReady = !ImportManager.NeedImport(ValkyrieConstants.typeMom);

            SetBackgroundImage(root.Q<Image>("BgD2E"), "sprites/GameBackgroundD2E", d2eReady);
            SetBackgroundImage(root.Q<Image>("BgMoM"), "sprites/GameBackgroundMoM", momReady);

            Image bannerImg = root.Q<Image>("BannerImg");
            Texture2D bannerTex = Resources.Load<Texture2D>("sprites/banner");
            if (bannerImg != null && bannerTex != null)
            {
                bannerImg.image = bannerTex;
                bannerImg.scaleMode = ScaleMode.ScaleToFit;
            }

            Label versionLabel = root.Q<Label>("VersionLabel");
            if (versionLabel != null)
            {
                versionLabel.text = string.IsNullOrEmpty(game.version) ? "" : "v" + game.version;
            }

            PopulateGameCard(
                root,
                "D2E",
                D2E_NAME,
                D2E_APP_NOT_FOUND,
                ValkyrieConstants.typeDescent,
                Resources.Load<Font>("Fonts/ColumbusMT"),
                D2E);

            PopulateGameCard(
                root,
                "MoM",
                MOM_NAME,
                MOM_APP_NOT_FOUND,
                ValkyrieConstants.typeMom,
                Resources.Load<Font>("Fonts/MADGaramondPro"),
                MoM);

            Button exitBtn = root.Q<Button>("ExitBtn");
            if (exitBtn != null)
            {
                exitBtn.text = CommonStringKeys.EXIT.Translate();
                exitBtn.clicked += Exit;
            }

            Toggle rememberToggle = root.Q<Toggle>("RememberToggle");
            if (rememberToggle != null)
            {
                bool remember = game.config != null && game.config.data != null &&
                                game.config.data.Get("UserConfig", "rememberGame") == "1";
                rememberToggle.SetValueWithoutNotify(remember);
                rememberToggle.RegisterValueChangedCallback(evt =>
                {
                    if (game.config == null || game.config.data == null) return;
                    game.config.data.Add("UserConfig", "rememberGame", evt.newValue ? "1" : "0");
                    game.config.Save();
                });
            }

            newVersionBtn = root.Q<Button>("NewVersionBtn");
            if (newVersionBtn != null)
            {
                newVersionBtn.style.display = DisplayStyle.None;
            }

            AttachKeyboardShortcuts();

            // will display a button if a new version is available
            VersionManager.GetLatestVersionAsync(CheckForNewValkyrieVersion);
        }

        private static void SetBackgroundImage(Image img, string resourcePath, bool ready)
        {
            if (img == null) return;
            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex == null) return;
            img.image = tex;
            img.scaleMode = ScaleMode.ScaleAndCrop;
            img.tintColor = ready ? new Color(0.92f, 0.92f, 0.96f, 1f) : new Color(0.38f, 0.40f, 0.44f, 1f);
        }

        private static void PopulateGameCard(
            VisualElement root,
            string prefix,
            StringKey titleKey,
            StringKey notFoundKey,
            string gameTypeName,
            Font titleFont,
            Action playAction)
        {
            bool needImport = ImportManager.NeedImport(gameTypeName);
            bool importAvailable = ImportManager.ImportAvailable(gameTypeName);

            Label titleLabel = root.Q<Label>(prefix + "Title");
            if (titleLabel != null)
            {
                titleLabel.text = titleKey.Translate();
                if (titleFont != null)
                {
                    titleLabel.style.unityFontDefinition = FontDefinition.FromFont(titleFont);
                }
                if (needImport)
                {
                    titleLabel.style.color = new Color(0.55f, 0.55f, 0.58f, 1f);
                }
            }

            Button primaryBtn = root.Q<Button>(prefix + "PrimaryBtn");
            if (primaryBtn != null)
            {
                if (!needImport)
                {
                    primaryBtn.text = new StringKey("val", "START").Translate();
                    if (titleFont != null)
                    {
                        primaryBtn.style.unityFontDefinition = FontDefinition.FromFont(titleFont);
                    }
                    primaryBtn.clicked += playAction;
                }
                else
                {
                    primaryBtn.text = IMPORT_GAME_DATA.Translate();
                    primaryBtn.SetEnabled(importAvailable);
                    if (importAvailable)
                    {
                        primaryBtn.clicked += () => new ContentImportScreen(gameTypeName, needImport);
                    }
                }
            }

            Button secondaryBtn = root.Q<Button>(prefix + "SecondaryBtn");
            Label statusBadge = root.Q<Label>(prefix + "StatusBadge");
            if (!needImport)
            {
                if (secondaryBtn != null)
                {
                    secondaryBtn.text = REIMPORT_GAME_DATA.Translate();
                    secondaryBtn.style.display = DisplayStyle.Flex;
                    secondaryBtn.clicked += () => new ContentImportScreen(gameTypeName, needImport);
                }
                if (statusBadge != null)
                {
                    statusBadge.style.display = DisplayStyle.None;
                }
            }
            else
            {
                if (secondaryBtn != null)
                {
                    secondaryBtn.style.display = DisplayStyle.None;
                }
                if (statusBadge != null)
                {
                    statusBadge.style.display = DisplayStyle.Flex;
                    statusBadge.text = (importAvailable ? IMPORT_GAME_DATA : notFoundKey).Translate();
                    if (!importAvailable)
                    {
                        statusBadge.AddToClassList("valk-gamesel-badge--error");
                    }
                }
            }
        }

        private void AttachKeyboardShortcuts()
        {
            GameObject inputObj = new GameObject("GameSelectionInput");
            inputObj.tag = Game.DIALOG;
            inputObj.transform.SetParent(Game.Get().uICanvas.transform);
            GameSelectionInputHandler handler = inputObj.AddComponent<GameSelectionInputHandler>();
            handler.onDescent = delegate { ActivateGame(ValkyrieConstants.typeDescent, D2E); };
            handler.onMom = delegate { ActivateGame(ValkyrieConstants.typeMom, MoM); };
            handler.onExit = Exit;
        }

        private static void ActivateGame(string gameTypeName, Action playAction)
        {
            bool needImport = ImportManager.NeedImport(gameTypeName);
            if (!needImport)
            {
                playAction();
            }
            else if (ImportManager.ImportAvailable(gameTypeName))
            {
                new ContentImportScreen(gameTypeName, true);
            }
        }

        private class GameSelectionInputHandler : MonoBehaviour
        {
            public Action onDescent;
            public Action onMom;
            public Action onExit;

            private void Update()
            {
                if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
                {
                    onDescent?.Invoke();
                }
                else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
                {
                    onMom?.Invoke();
                }
                else if (Input.GetKeyDown(KeyCode.Escape))
                {
                    onExit?.Invoke();
                }
            }
        }

        public void D2E()
        {
            ValkyrieDebug.Log("INFO: Start game as D2E");

            if (!ImportManager.NeedImport(ValkyrieConstants.typeDescent))
            {
                Game game = Game.Get();
                if (game.config != null && game.config.data != null)
                {
                    game.config.data.Add("UserConfig", "defaultGame", ValkyrieConstants.typeDescent);
                    game.config.Save();
                }

                game.gameType = new D2EGameType();

                // Clean up any old localization
                LocalizationRead.RemoveDictionary("ffg");
                LocalizationRead.RemoveDictionary("csh");
                // Clean up texture cache
                if (ContentData.textureCache != null) ContentData.textureCache.Clear();

                // Load localization before content
                loadLocalization();

                // Loading list of content - doing this later is not required
                ContentLoader.GetContentData(game);

                // Download quests list
                game.questsList = new QuestsManager();
                game.remoteContentPackManager = new RemoteContentPackManager();
                game.roundControl = new RoundController();
                Texture2D cursor = Resources.Load("sprites/CursorD2E") as Texture2D;
                UnityEngine.Cursor.SetCursor(cursor, Vector2.zero, CursorMode.Auto);

                GameStateManager.MainMenu();
            }
        }

        // Start game as MoM
        public void MoM()
        {
            ValkyrieDebug.Log("INFO: Start game as MoM");

            if (!ImportManager.NeedImport(ValkyrieConstants.typeMom))
            {
                Game game = Game.Get();
                if (game.config != null && game.config.data != null)
                {
                    game.config.data.Add("UserConfig", "defaultGame", ValkyrieConstants.typeMom);
                    game.config.Save();
                }
                game.gameType = new MoMGameType();

                // Clean up any old localization
                LocalizationRead.RemoveDictionary("ffg");
                LocalizationRead.RemoveDictionary("csh");
                // Clean up texture cache
                if (ContentData.textureCache != null) ContentData.textureCache.Clear();

                // Load localization before content
                loadLocalization();

                // Loading list of content - doing this later is not required
                ContentLoader.GetContentData(game);
                // Check if we found anything
                if (game.cd.GetPacks().Count == 0)
                {
                    ValkyrieDebug.Log("Error: Failed to find any content packs, please check that you have them present in: " + game.gameType.DataDirectory() + Environment.NewLine);
                    Application.Quit();
                }

                // Download quests list
                game.questsList = new QuestsManager();
                game.remoteContentPackManager = new RemoteContentPackManager();
                // MoM also has a special reound controller
                game.roundControl = new RoundControllerMoM();
                Texture2D cursor = Resources.Load("sprites/CursorMoM") as Texture2D;
                UnityEngine.Cursor.SetCursor(cursor, Vector2.zero, CursorMode.Auto);

                GameStateManager.MainMenu();
            }
        }

        /// <summary>
        /// After selecting game, we load the localization file.
        /// Deppends on the gameType selected.
        /// There are two Localization files from ffg, one for D2E and one for MoM
        /// </summary>
        private void loadLocalization()
        {
            // After content import, we load the localization file
            if (LocalizationRead.selectDictionary("ffg") == null)
            {
                DictionaryI18n ffgDict = new DictionaryI18n();
                var localizationFilesRaw = Directory.GetFiles(ContentData.ImportPath() + "/text", "Localization_*.txt");
                var localizationFiles = localizationFilesRaw.Where(x => !Path.GetFileName(x).Any(char.IsDigit));

                foreach (string file in localizationFiles)
                {
                    ffgDict.AddDataFromFile(file);
                }
                LocalizationRead.AddDictionary("ffg", ffgDict);

                // CoSH used for Dunwich Horror data
                DictionaryI18n cshDict = new DictionaryI18n();
                foreach (string file in Directory.GetFiles(ContentData.ImportPath() + "/text", "SCENARIO_CULT_OF_SENTINEL_HILL_MAD22_*.txt"))
                {
                    cshDict.AddDataFromFile(file);
                }
                LocalizationRead.AddDictionary("csh", cshDict);

                var game = Game.Get();
                foreach (var packInfo in game.config.GetPackLanguages(game.gameType.TypeName())
                    .Where(kv => !string.IsNullOrWhiteSpace(kv.Value)))
                {
                    LocalizationRead.SetGroupTranslationLanguage(packInfo.Key, packInfo.Value);
                }
            }
        }

        // Exit Valkyrie
        public void Exit()
        {
            ValkyrieDebug.Log("INFO: Leaving Valkyrie");

            Application.Quit();
        }

        public void CheckForNewValkyrieVersion()
        {
            if (newVersionBtn == null) return;
            StringKey NEW_VERSION_AVAILABLE = new StringKey("val", "NEW_VERSION_AVAILABLE");

            if (VersionManager.VersionNewer(Game.Get().version, VersionManager.online_version))
            {
                newVersionBtn.text = NEW_VERSION_AVAILABLE.Translate();
                newVersionBtn.style.display = DisplayStyle.Flex;
                newVersionBtn.clicked += () => GotoWebBrowser(VersionManager.GetlatestReleaseURL());
            }
        }

        // Open link and quit Valkyrie
        private void GotoWebBrowser(string url)
        {
            ValkyrieDebug.Log("INFO: Accessing new version");

            Application.OpenURL(url);

            Application.Quit();
        }

    }

}
