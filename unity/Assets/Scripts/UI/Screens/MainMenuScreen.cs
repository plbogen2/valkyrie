using System.Collections.Generic;
using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;
using ValkyrieTools;

namespace Assets.Scripts.UI.Screens
{
    public partial class MainMenuScreen
    {
        private static readonly StringKey SELECT_CONTENT = new StringKey("val", "SELECT_CONTENT");
        private static readonly StringKey SELECT_GAME_TYPE = new StringKey("val", "SELECT_GAME_TYPE");
        private static readonly StringKey ABOUT = new StringKey("val", "ABOUT");
        private static readonly StringKey OPTIONS = new StringKey("val", "OPTIONS");
        private static readonly StringKey ABOUT_FFG = new StringKey("val", "ABOUT_FFG");
        private static readonly StringKey ABOUT_LIBS = new StringKey("val", "ABOUT_LIBS");
        private static readonly StringKey ABOUT_CREDITS = new StringKey("val", "ABOUT_CREDITS");
        private static readonly StringKey ABOUT_CREDITS_CREATOR = new StringKey("val", "ABOUT_CREDITS_CREATOR");
        private static readonly StringKey ABOUT_CREDITS_CORE = new StringKey("val", "ABOUT_CREDITS_CORE");
        private static readonly StringKey ABOUT_CREDITS_CONTRIBUTORS = new StringKey("val", "ABOUT_CREDITS_CONTRIBUTORS");
        private static readonly StringKey ABOUT_LIBS_HEADER = new StringKey("val", "ABOUT_LIBS_HEADER");
        private static readonly StringKey START_QUEST = new StringKey("val", "START_QUEST");
        private static readonly StringKey LOAD_QUEST = new StringKey("val", "LOAD_QUEST");

        private static int click_counter = 0;

        // Create a menu which will take up the whole screen and have options.  All items are dialog for destruction.
        public MainMenuScreen()
        {
            Destroyer.Destroy();
            Game game = Game.Get();

            List<string> music = new List<string>();
            foreach (AudioData ad in game.cd.Values<AudioData>())
            {
                if (ad.ContainsTrait("menu")) music.Add(ad.file);
            }
            game.audioControl.PlayDefaultQuestMusic(music);

            VisualElement root = UIDocumentHost.MountScreen("UI/MainMenuScreen");
            if (root == null) return;

            Image bgImage = root.Q<Image>("BgImage");
            Texture2D bgTex = Resources.Load($"sprites/GameBackground{game.gameType.TypeName()}") as Texture2D;
            if (bgImage != null && bgTex != null)
            {
                bgImage.image = bgTex;
                bgImage.scaleMode = ScaleMode.ScaleAndCrop;
            }

            Image videoImage = root.Q<Image>("VideoImage");
            if (videoImage != null)
            {
                videoImage.style.display = DisplayStyle.None;
                TryAttachBackdropVideo(videoImage, game.gameType);
            }

            Image bannerImg = root.Q<Image>("BannerImg");
            Label bannerFallback = root.Q<Label>("BannerFallback");
            Texture2D bannerTex = Resources.Load("sprites/banner") as Texture2D;
            if (bannerTex != null && bannerImg != null)
            {
                bannerImg.image = bannerTex;
                bannerImg.scaleMode = ScaleMode.ScaleToFit;
                if (bannerFallback != null) bannerFallback.style.display = DisplayStyle.None;
            }
            else
            {
                if (bannerImg != null) bannerImg.style.display = DisplayStyle.None;
                if (bannerFallback != null) bannerFallback.style.display = DisplayStyle.Flex;
            }

            Button versionBtn = root.Q<Button>("VersionBtn");
            if (versionBtn != null)
            {
                bool isBeta = VersionManager.IsBeta(game.version);
                string verLabel = !string.IsNullOrEmpty(game.version)
                    ? ("v" + game.version + (isBeta ? "  BETA" : ""))
                    : (isBeta ? "BETA" : "");
                if (!string.IsNullOrEmpty(verLabel))
                {
                    versionBtn.text = verLabel;
                    if (isBeta)
                    {
                        versionBtn.clicked += TestCrash;
                    }
                    else
                    {
                        versionBtn.SetEnabled(false);
                    }
                }
                else
                {
                    versionBtn.style.display = DisplayStyle.None;
                }
            }

            WireMenuButton(root, "StartBtn", START_QUEST.Translate(), Start);

            Button loadBtn = root.Q<Button>("LoadBtn");
            if (loadBtn != null)
            {
                loadBtn.text = LOAD_QUEST.Translate();
                if (SaveManager.SaveExists())
                {
                    loadBtn.clicked += () => new SaveSelectScreen();
                }
                else
                {
                    loadBtn.SetEnabled(false);
                }
            }

            WireMenuButton(root, "ContentBtn", SELECT_CONTENT.Translate(), Content);
            WireMenuButton(root, "EditorBtn", new StringKey("val", "QUEST_NAME_EDITOR", game.gameType.QuestName()).Translate(), Editor);
            WireMenuButton(root, "AboutBtn", ABOUT.Translate(), About);
            WireMenuButton(root, "OptionsBtn", OPTIONS.Translate(), Config);
            WireMenuButton(root, "GameTypeBtn", SELECT_GAME_TYPE.Translate(), GameSelection);
            WireMenuButton(root, "ExitBtn", CommonStringKeys.EXIT.Translate(), Exit);
        }

        private static void WireMenuButton(VisualElement root, string name, string text, System.Action onClick)
        {
            Button btn = root.Q<Button>(name);
            if (btn == null) return;
            btn.text = text;
            btn.clicked += onClick;
        }

        // Start quest
        internal void Start()
        {
            ValkyrieDebug.Log("INFO: Accessing quests");

            Game game = Game.Get();
            Destroyer.Dialog();
            game.SelectQuest();
        }

        public void Content()
        {
            ValkyrieDebug.Log("INFO: Accessing content selection screen");
            new ContentSelectScreen();
        }

        public void Editor()
        {
            ValkyrieDebug.Log("INFO: Accessing editor selection screen");

            if (Application.platform == RuntimePlatform.Android)
            {
                ShowAndroidEditorNotice();
                return;
            }

            Game game = Game.Get();
            game.SelectEditQuest();
        }

        private static void ShowAndroidEditorNotice()
        {
            UIDocumentHost.ClearModals();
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

            Label msg = new Label(new StringKey("val", "EDITOR_ANDROID_NOT_SUPPORTED").Translate());
            msg.AddToClassList("valk-about-body");
            panel.Add(msg);

            VisualElement footer = new VisualElement();
            footer.AddToClassList("valk-footer");
            panel.Add(footer);

            Button closeBtn = new Button(() => UIDocumentHost.ClearModals());
            closeBtn.text = CommonStringKeys.CLOSE.Translate();
            closeBtn.AddToClassList("valk-btn");
            closeBtn.AddToClassList("valk-btn-danger");
            footer.Add(closeBtn);
        }

        private void Config()
        {
            ValkyrieDebug.Log("INFO: Accessing config");
            new OptionsScreen();
        }

        public void GameSelection()
        {
            ValkyrieDebug.Log("INFO: Return to game selection");
            Destroyer.Destroy();
            Game game = Game.Get();
            if (game.config != null && game.config.data != null)
            {
                game.config.data.Add("UserConfig", "rememberGame", "0");
                game.config.Save();
            }
            game.gameType = new NoGameType();
            new GameSelectionScreen(false);
        }

        static public void TestCrash()
        {
            click_counter++;

            if (click_counter >= 5)
            {
                DebugManager.Crash();
            }
        }

        // Create the about dialog
        public void About()
        {
            ValkyrieDebug.Log("INFO: Accessing about");

            Destroyer.Destroy();

            Game game = Game.Get();
            VisualElement root = UIDocumentHost.MountScreen("UI/MainMenuAboutScreen");
            if (root == null) return;

            Image bgImage = root.Q<Image>("BgImage");
            Texture2D bgTex = Resources.Load($"sprites/GameBackground{game.gameType.TypeName()}") as Texture2D;
            if (bgImage != null && bgTex != null)
            {
                bgImage.image = bgTex;
                bgImage.scaleMode = ScaleMode.ScaleAndCrop;
            }

            Label titleLabel = root.Q<Label>("TitleLabel");
            if (titleLabel != null) titleLabel.text = ABOUT.Translate();

            Image bannerImg = root.Q<Image>("BannerImg");
            Texture2D bannerTex = Resources.Load("sprites/banner") as Texture2D;
            if (bannerImg != null && bannerTex != null)
            {
                bannerImg.image = bannerTex;
                bannerImg.scaleMode = ScaleMode.ScaleToFit;
            }
            else if (bannerImg != null)
            {
                bannerImg.style.display = DisplayStyle.None;
            }

            Label versionLabel = root.Q<Label>("VersionLabel");
            if (versionLabel != null)
            {
                versionLabel.text = string.IsNullOrEmpty(game.version) ? "" : "v" + game.version;
            }

            ScrollView scroll = root.Q<ScrollView>("AboutScroll");
            if (scroll != null)
            {
                Label ffgLabel = new Label(ABOUT_FFG.Translate());
                ffgLabel.AddToClassList("valk-about-body");
                scroll.Add(ffgLabel);

                AddAboutSectionHeader(scroll, ABOUT_CREDITS.Translate());
                AddContributorRow(scroll, ABOUT_CREDITS_CREATOR.Translate(), "NPBruce");
                AddContributorRow(scroll, ABOUT_CREDITS_CORE.Translate(), "Quantumrunner, BenRQ, eorahil, redwolf2, estarriol, seinsinnes, plbogen2");
                AddContributorRow(scroll, ABOUT_CREDITS_CONTRIBUTORS.Translate(), "asn-d6, mayjak, LordPyrex, luisbmier, ambush404, chmod555, Sodiumbrella, Landar77, alexandershalin");

                AddAboutSectionHeader(scroll, ABOUT_LIBS_HEADER.Translate());

                Label libsLabel = new Label(ABOUT_LIBS.Translate());
                libsLabel.AddToClassList("valk-about-muted");
                scroll.Add(libsLabel);
            }

            Button backBtn = root.Q<Button>("BackBtn");
            if (backBtn != null)
            {
                backBtn.text = CommonStringKeys.BACK.Translate();
                backBtn.clicked += GameStateManager.MainMenu;
            }
        }

        private static void AddAboutSectionHeader(ScrollView scroll, string title)
        {
            Label hdr = new Label(title.ToUpperInvariant());
            hdr.AddToClassList("valk-about-section-header");
            scroll.Add(hdr);
        }

        private static void AddContributorRow(ScrollView scroll, string role, string names)
        {
            VisualElement row = new VisualElement();
            row.AddToClassList("valk-about-contrib-row");

            Label roleLabel = new Label(role);
            roleLabel.AddToClassList("valk-about-contrib-role");
            row.Add(roleLabel);

            Label namesLabel = new Label(names);
            namesLabel.AddToClassList("valk-about-contrib-names");
            row.Add(namesLabel);

            scroll.Add(row);
        }

        public void Exit()
        {
            Application.Quit();
        }

        private static void TryAttachBackdropVideo(Image videoImage, GameType gameType)
        {
            if (videoImage == null || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                return;
            }

            string fileName = gameType is MoMGameType ? "bg_mom_loop.mp4" : "bg_descent_loop.mp4";
            string videoPath = System.IO.Path.Combine(Application.streamingAssetsPath, "theme", fileName);
            if (Application.platform != RuntimePlatform.Android && !System.IO.File.Exists(videoPath))
            {
                return;
            }

            GameObject videoObj = new GameObject("MainMenuBackdropVideo");
            videoObj.tag = Game.DIALOG;
            Game game = Game.Get();
            if (game != null && game.uICanvas != null)
            {
                videoObj.transform.SetParent(game.uICanvas.transform, false);
            }

            RenderTexture renderTex = new RenderTexture(1920, 1080, 0);

            UnityEngine.Video.VideoPlayer player = videoObj.AddComponent<UnityEngine.Video.VideoPlayer>();
            player.playOnAwake = false;
            player.source = UnityEngine.Video.VideoSource.Url;
            player.url = Application.platform == RuntimePlatform.Android
                ? videoPath
                : new System.Uri(videoPath).AbsoluteUri;
            player.isLooping = true;
            player.audioOutputMode = UnityEngine.Video.VideoAudioOutputMode.None;
            player.renderMode = UnityEngine.Video.VideoRenderMode.RenderTexture;
            player.targetTexture = renderTex;
            player.aspectRatio = UnityEngine.Video.VideoAspectRatio.FitOutside;
            player.sendFrameReadyEvents = true;

            player.frameReady += (vp, frameIdx) =>
            {
                if (videoImage != null && videoImage.panel != null)
                {
                    videoImage.image = renderTex;
                    videoImage.scaleMode = ScaleMode.ScaleAndCrop;
                    videoImage.style.display = DisplayStyle.Flex;
                }
                if (vp != null)
                {
                    vp.sendFrameReadyEvents = false;
                }
            };
            player.prepareCompleted += vp =>
            {
                if (vp != null)
                {
                    vp.Play();
                }
            };
            player.errorReceived += (_, msg) =>
            {
                ValkyrieDebug.Log($"WARN: MainMenu backdrop video error ({fileName}): {msg}");
                if (videoImage != null)
                {
                    videoImage.style.display = DisplayStyle.None;
                }
            };

            RenderTextureCleanup cleanup = videoObj.AddComponent<RenderTextureCleanup>();
            cleanup.target = renderTex;
            cleanup.player = player;
            player.Prepare();
        }
    }
}
