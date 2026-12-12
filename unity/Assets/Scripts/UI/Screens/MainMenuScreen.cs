using System.Collections.Generic;
using Assets.Scripts.Content;
using UnityEngine;
using UnityEngine.UI;
using ValkyrieTools;

namespace Assets.Scripts.UI.Screens
{

    // Class for creation and management of the main menu
    public class MainMenuScreen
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
        private static readonly Color BUTTON_BG_COLOR = new Color(0, 0.03f, 0f, 0.9f);
        private static readonly Color BUTTON_BORDER_COLOR_ACTIVE = new Color(1, 1, 1, 0.8f);
        private static readonly Color BUTTON_BORDER_COLOR_INACTIVE = new Color(Color.gray.r, Color.gray.g, Color.gray.b, 0.8f);

        private float ButtonWidth = 14;

        // Create a menu which will take up the whole screen and have options.  All items are dialog for destruction.
        public MainMenuScreen()
        {
            // This will destroy all, because we shouldn't have anything left at the main menu
            Destroyer.Destroy();
            Game game = Game.Get();

            List<string> music = new List<string>();
            foreach (AudioData ad in game.cd.Values<AudioData>())
            {
                if (ad.ContainsTrait("menu")) music.Add(ad.file);
            }
            game.audioControl.PlayDefaultQuestMusic(music);

            // Background image with looping video (when available) and subtle breathing fallback
            UIElement bg = new UIElement();
            bg.SetLocation(0, 0, UIScaler.GetWidthUnits(), UIScaler.GetHeightUnits());
            bg.SetImage(Resources.Load($"sprites/GameBackground{game.gameType.TypeName()}") as Texture2D, true, AspectRatioFitter.AspectMode.EnvelopeParent);
            bg.GetRectTransform().gameObject.AddComponent<MainMenuBackdropAnimator>();
            TryAttachBackdropVideo(bg, game.gameType);

            // Valkyrie winged logo (fallback to text if banner sprite missing)
            Texture2D bannerTex = Resources.Load("sprites/banner") as Texture2D;
            if (bannerTex != null)
            {
                float bannerW = 13.5f;
                float bannerH = 4.0f;
                GameObject bannerObj = new GameObject("MainMenuLogo");
                bannerObj.tag = Game.DIALOG;
                bannerObj.transform.SetParent(game.uICanvas.transform, false);
                RectTransform bannerRt = bannerObj.AddComponent<RectTransform>();
                bannerRt.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Top, 0.45f * UIScaler.GetPixelsPerUnit(), bannerH * UIScaler.GetPixelsPerUnit());
                bannerRt.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, (UIScaler.GetWidthUnits() - bannerW) * 0.5f * UIScaler.GetPixelsPerUnit(), bannerW * UIScaler.GetPixelsPerUnit());
                Image bannerImg = bannerObj.AddComponent<Image>();
                bannerImg.sprite = Sprite.Create(bannerTex, new Rect(0, 0, bannerTex.width, bannerTex.height), Vector2.zero, 1);
                bannerImg.preserveAspect = true;
                bannerImg.raycastTarget = false;
            }
            else
            {
                UIElement titleFallback = new UIElement();
                titleFallback.SetLocation(2, 1, UIScaler.GetWidthUnits() - 4, 3);
                titleFallback.SetText("Valkyrie");
                titleFallback.SetBGColor(Color.clear);
                titleFallback.SetFont(game.gameType.GetHeaderFont());
                titleFallback.SetFontSize(UIScaler.GetLargeFont());
                titleFallback.SetTextOutline(Color.black, 1);
            }

            float menuButtonsX = UIScaler.GetWidthUnits() * 0.05f;

            // Bespoke themed sidebar frame behind menu buttons
            Assets.Scripts.UI.Widgets.UIWidgets.Panel(menuButtonsX - 1.6f, 3.8f, ButtonWidth + 3.2f, 23.4f);

            // Unified version / beta badge in one framed pill
            bool isBeta = VersionManager.IsBeta(game.version);
            string verLabel = !string.IsNullOrEmpty(game.version)
                ? ("v" + game.version + (isBeta ? "  BETA" : ""))
                : (isBeta ? "BETA" : "");
            if (!string.IsNullOrEmpty(verLabel))
            {
                var verBtn = Assets.Scripts.UI.Widgets.UIWidgets.Button(
                    UIScaler.GetRight(-11.5f),
                    0.6f,
                    10.5f,
                    1.55f,
                    verLabel,
                    isBeta ? (UnityEngine.Events.UnityAction)delegate { TestCrash(); } : null,
                    Assets.Scripts.UI.Widgets.UIWidgetButtonStyle.Secondary);
                verBtn.SetFontSize(UIScaler.GetSmallerFont());
            }

            // Button for start quest/scenario
            Assets.Scripts.UI.Widgets.UIWidgets.Button(
                menuButtonsX,
                4.9f,
                ButtonWidth,
                2.0f,
                START_QUEST.Translate(),
                Start,
                Assets.Scripts.UI.Widgets.UIWidgetButtonStyle.Primary);

            if (SaveManager.SaveExists())
            {
                Assets.Scripts.UI.Widgets.UIWidgets.Button(
                    menuButtonsX,
                    7.6f,
                    ButtonWidth,
                    2.0f,
                    LOAD_QUEST.Translate(),
                    delegate { new SaveSelectScreen(); },
                    Assets.Scripts.UI.Widgets.UIWidgetButtonStyle.Secondary);
            }
            else
            {
                UIElement ui = new UIElement();
                ui.SetLocation(menuButtonsX, 7.6f, ButtonWidth, 2.0f);
                ui.SetText(LOAD_QUEST, Color.grey);
                ui.SetFont(game.gameType.GetHeaderFont());
                ui.SetFontSize(UIScaler.GetSmallFont());
                ui.SetBGColor(UITheme.Current.Surface);
                new UIElementBorder(ui, UITheme.Current.BorderDefault);
            }

            Assets.Scripts.UI.Widgets.UIWidgets.Button(
                menuButtonsX,
                10.3f,
                ButtonWidth,
                2.0f,
                SELECT_CONTENT.Translate(),
                Content,
                Assets.Scripts.UI.Widgets.UIWidgetButtonStyle.Secondary);

            Assets.Scripts.UI.Widgets.UIWidgets.Button(
                menuButtonsX,
                13.0f,
                ButtonWidth,
                2.0f,
                new StringKey("val", "QUEST_NAME_EDITOR", game.gameType.QuestName()).Translate(),
                Editor,
                Assets.Scripts.UI.Widgets.UIWidgetButtonStyle.Secondary);

            Assets.Scripts.UI.Widgets.UIWidgets.Button(
                menuButtonsX,
                15.7f,
                ButtonWidth,
                2.0f,
                ABOUT.Translate(),
                About,
                Assets.Scripts.UI.Widgets.UIWidgetButtonStyle.Secondary);

            Assets.Scripts.UI.Widgets.UIWidgets.Button(
                menuButtonsX,
                18.4f,
                ButtonWidth,
                2.0f,
                OPTIONS.Translate(),
                Config,
                Assets.Scripts.UI.Widgets.UIWidgetButtonStyle.Secondary);

            Assets.Scripts.UI.Widgets.UIWidgets.Button(
                menuButtonsX,
                21.1f,
                ButtonWidth,
                2.0f,
                SELECT_GAME_TYPE.Translate(),
                GameSelection,
                Assets.Scripts.UI.Widgets.UIWidgetButtonStyle.Secondary);

            Assets.Scripts.UI.Widgets.UIWidgets.Button(
                menuButtonsX,
                23.8f,
                ButtonWidth,
                2.0f,
                CommonStringKeys.EXIT.Translate(),
                Exit,
                Assets.Scripts.UI.Widgets.UIWidgetButtonStyle.Destructive);
        }

        // Start quest
        internal void Start()
        {
            ValkyrieDebug.Log("INFO: Accessing quests");

            Game game = Game.Get();

            // Remove the main menu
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
                float width = 28;
                float x = (UIScaler.GetWidthUnits() - width) / 2f;

                UIElement ui = new UIElement(Game.DIALOG_PART);
                ui.SetLocation(x, 8, width, 6);
                ui.SetText(new StringKey("val", "EDITOR_ANDROID_NOT_SUPPORTED"));
                ui.SetFontSize(UIScaler.GetMediumFont());
                new UIElementBorder(ui);

                ui = new UIElement(Game.DIALOG_PART);
                ui.SetLocation(x + (width / 2f) - 5, 15, 10, 2);
                ui.SetText(CommonStringKeys.CLOSE);
                ui.SetFontSize(UIScaler.GetMediumFont());
                ui.SetButton(delegate { Destroyer.DialogParts(); });
                new UIElementBorder(ui);
                return;
            }

            Game game = Game.Get();
            game.SelectEditQuest();
        }

        private void Config()
        {
            ValkyrieDebug.Log("INFO: Accessing config");
            new OptionsScreen();
        }

        public void GameSelection()
        {
            ValkyrieDebug.Log("INFO: Return to game selection");
            // Clean up everything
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

        static int click_counter = 0;

        static public void TestCrash()
        {
            click_counter++;

            if(click_counter >= 5)
            {
                DebugManager.Crash();
            }
        }

        // Create the about dialog
        public void About()
        {
            ValkyrieDebug.Log("INFO: Accessing about");

            // This will destroy all, because we shouldn't have anything left at the main menu
            Destroyer.Destroy();

            Game game = Game.Get();
            UIThemePalette theme = UITheme.Current;
            UIThemeSprites.AddScreenBackdrop();

            float totalW = UIScaler.GetWidthUnits();
            float totalH = UIScaler.GetHeightUnits();
            float panelW = Mathf.Min(42.0f, totalW - 4.0f);
            float panelH = Mathf.Min(25.4f, totalH - 3.6f);
            float panelX = (totalW - panelW) * 0.5f;
            float panelY = 1.8f;

            Assets.Scripts.UI.Widgets.UIWidgets.Panel(panelX, panelY, panelW, panelH, ABOUT.Translate());

            Texture2D bannerTex = Resources.Load("sprites/banner") as Texture2D;
            if (bannerTex != null)
            {
                float bannerW = Mathf.Min(11.5f, panelW - 6.0f);
                float bannerH = 3.2f;
                GameObject bannerObj = new GameObject("AboutBanner");
                bannerObj.tag = Game.DIALOG;
                bannerObj.transform.SetParent(game.uICanvas.transform, false);
                RectTransform bannerRt = bannerObj.AddComponent<RectTransform>();
                bannerRt.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Top, (panelY + 1.85f) * UIScaler.GetPixelsPerUnit(), bannerH * UIScaler.GetPixelsPerUnit());
                bannerRt.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, (totalW - bannerW) * 0.5f * UIScaler.GetPixelsPerUnit(), bannerW * UIScaler.GetPixelsPerUnit());
                Image bannerImg = bannerObj.AddComponent<Image>();
                bannerImg.sprite = Sprite.Create(bannerTex, new Rect(0, 0, bannerTex.width, bannerTex.height), Vector2.zero, 1);
                bannerImg.preserveAspect = true;
                bannerImg.raycastTarget = false;
            }

            if (!string.IsNullOrEmpty(game.version))
            {
                UIElement verEl = new UIElement();
                verEl.SetLocation(panelX + 2.0f, bannerTex != null ? panelY + 5.10f : panelY + 1.95f, panelW - 4.0f, 1.2f);
                verEl.SetText("v" + game.version, theme.Accent);
                verEl.SetBGColor(Color.clear);
                verEl.SetFont(game.gameType.GetHeaderFont());
                verEl.SetFontSize(UIScaler.GetSmallFont());
            }

            float footerH = 2.2f;
            float footerY = panelY + panelH - footerH - 1.3f;
            float scrollX = panelX + 2.0f;
            float scrollY = bannerTex != null ? panelY + 6.55f : panelY + 3.4f;
            float scrollW = panelW - 4.0f;
            float scrollH = Mathf.Max(6.0f, footerY - scrollY - 0.9f);

            UIElementScrollVertical scrollArea = new UIElementScrollVertical();
            scrollArea.SetLocation(scrollX, scrollY, scrollW, scrollH);
            scrollArea.SetBGColor(theme.Surface);
            new UIElementBorder(scrollArea, theme.BorderDefault);

            float contentX = 0.5f;
            float contentW = scrollW - 1.7f;
            float y = 0.5f;

            UIElement ffgEl = new UIElement(scrollArea.GetScrollTransform());
            ffgEl.SetLocation(contentX, y, contentW, 4.4f);
            ffgEl.SetText(ABOUT_FFG.Translate(), theme.PrimaryInk);
            ffgEl.SetBGColor(Color.clear);
            ffgEl.SetFont(game.gameType.GetFont());
            ffgEl.SetFontSize(UIScaler.GetSmallFont());
            ffgEl.SetTextAlignment(TextAnchor.UpperLeft);
            y += 4.8f;

            y += AddAboutSectionHeader(scrollArea.GetScrollTransform(), contentX, y, contentW, ABOUT_CREDITS.Translate(), theme, game);
            y += AddContributorRow(
                scrollArea.GetScrollTransform(),
                contentX,
                y,
                contentW,
                ABOUT_CREDITS_CREATOR.Translate(),
                "NPBruce",
                theme,
                game,
                1.5f);
            y += AddContributorRow(
                scrollArea.GetScrollTransform(),
                contentX,
                y,
                contentW,
                ABOUT_CREDITS_CORE.Translate(),
                "Quantumrunner, BenRQ, eorahil, redwolf2, estarriol, seinsinnes, plbogen2",
                theme,
                game,
                2.4f);
            y += AddContributorRow(
                scrollArea.GetScrollTransform(),
                contentX,
                y,
                contentW,
                ABOUT_CREDITS_CONTRIBUTORS.Translate(),
                "asn-d6, mayjak, LordPyrex, luisbmier, ambush404, chmod555, Sodiumbrella, Landar77, alexandershalin",
                theme,
                game,
                2.5f);

            y += 0.4f;
            y += AddAboutSectionHeader(scrollArea.GetScrollTransform(), contentX, y, contentW, ABOUT_LIBS_HEADER.Translate(), theme, game);

            UIElement libsEl = new UIElement(scrollArea.GetScrollTransform());
            libsEl.SetLocation(contentX, y, contentW, 3.6f);
            libsEl.SetText(ABOUT_LIBS.Translate(), theme.MutedInk);
            libsEl.SetBGColor(Color.clear);
            libsEl.SetFont(game.gameType.GetFont());
            libsEl.SetFontSize(UIScaler.GetSmallFont());
            libsEl.SetTextAlignment(TextAnchor.UpperLeft);
            y += 4.0f;

            scrollArea.SetScrollSize(y + 0.4f);

            float backW = Mathf.Min(12.0f, panelW - 4.0f);
            Assets.Scripts.UI.Widgets.UIWidgets.Button(
                (totalW - backW) * 0.5f,
                footerY,
                backW,
                footerH,
                CommonStringKeys.BACK.Translate(),
                GameStateManager.MainMenu,
                Assets.Scripts.UI.Widgets.UIWidgetButtonStyle.Destructive);
        }

        private static float AddAboutSectionHeader(
            Transform parent,
            float x,
            float y,
            float w,
            string title,
            UIThemePalette theme,
            Game game)
        {
            UIElement hdr = new UIElement(parent);
            hdr.SetLocation(x, y, w, 1.5f);
            hdr.SetText(theme.SectionGlyph + title.ToUpperInvariant(), theme.Accent);
            hdr.SetBGColor(theme.Elevated);
            hdr.SetFont(game.gameType.GetHeaderFont());
            hdr.SetFontSize(UIScaler.GetSmallFont());
            hdr.SetTextPadding(0.4f);
            hdr.SetTextAlignment(TextAnchor.MiddleLeft);
            new UIElementBorder(hdr, theme.BorderDefault);
            return 1.85f;
        }

        private static float AddContributorRow(
            Transform parent,
            float x,
            float y,
            float w,
            string role,
            string names,
            UIThemePalette theme,
            Game game,
            float rowHeight)
        {
            float roleW = Mathf.Min(12.5f, w * 0.36f);
            float namesX = x + roleW + 0.6f;
            float namesW = w - roleW - 0.6f;

            UIElement roleEl = new UIElement(parent);
            roleEl.SetLocation(x, y, roleW, rowHeight);
            roleEl.SetText(role, theme.MutedInk);
            roleEl.SetBGColor(Color.clear);
            roleEl.SetFont(game.gameType.GetFont());
            roleEl.SetFontSize(UIScaler.GetSmallFont());
            roleEl.SetTextAlignment(TextAnchor.UpperLeft);

            UIElement namesEl = new UIElement(parent);
            namesEl.SetLocation(namesX, y, namesW, rowHeight);
            namesEl.SetText(names, theme.PrimaryInk);
            namesEl.SetBGColor(Color.clear);
            namesEl.SetFont(game.gameType.GetFont());
            namesEl.SetFontSize(UIScaler.GetSmallFont());
            namesEl.SetTextAlignment(TextAnchor.UpperLeft);

            return rowHeight + 0.35f;
        }

        public void Exit()
        {
            Application.Quit();
        }

        private static void TryAttachBackdropVideo(UIElement bg, GameType gameType)
        {
            if (bg == null || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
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
            videoObj.transform.SetParent(bg.GetTransform(), false);
            videoObj.transform.SetAsFirstSibling();

            RectTransform rt = videoObj.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            RawImage raw = videoObj.AddComponent<RawImage>();
            raw.color = Color.clear;
            raw.raycastTarget = false;

            RenderTexture renderTex = new RenderTexture(1920, 1080, 0);
            raw.texture = renderTex;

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
                if (raw != null)
                {
                    raw.color = Color.white;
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
                if (raw != null)
                {
                    raw.color = Color.clear;
                }
            };

            RenderTextureCleanup cleanup = videoObj.AddComponent<RenderTextureCleanup>();
            cleanup.target = renderTex;
            cleanup.player = player;
            player.Prepare();
        }

        private class RenderTextureCleanup : MonoBehaviour
        {
            public RenderTexture target;
            public UnityEngine.Video.VideoPlayer player;

            private void OnDestroy()
            {
                if (player != null)
                {
                    player.Stop();
                    player.targetTexture = null;
                }
                if (target != null)
                {
                    target.Release();
                    Destroy(target);
                }
            }
        }

        private class MainMenuBackdropAnimator : MonoBehaviour
        {
            private struct SkyFlier
            {
                public RectTransform rt;
                public UnityEngine.UI.Image img;
                public float speed;
                public float baseY;
                public float ampY;
                public float flapSpeed;
                public float phase;
            }

            private struct MistWisp
            {
                public RectTransform rt;
                public float speed;
                public float baseY;
                public float phase;
            }

            private struct EmberSpark
            {
                public RectTransform rt;
                public UnityEngine.UI.Image img;
                public float speedY;
                public float baseX;
                public float phase;
                public float baseAlpha;
            }

            private RectTransform rt;
            private bool isMom;
            private readonly List<SkyFlier> fliers = new List<SkyFlier>();
            private readonly List<MistWisp> mists = new List<MistWisp>();
            private readonly List<EmberSpark> embers = new List<EmberSpark>();
            private readonly List<UnityEngine.UI.Image> windowGlows = new List<UnityEngine.UI.Image>();

            private static Sprite birdSprite;
            private static Sprite mistSprite;

            private void Awake()
            {
                rt = GetComponent<RectTransform>();
                Game game = Game.Get();
                isMom = game != null && game.gameType is MoMGameType;
                BuildSceneOverlays();
            }

            private void BuildSceneOverlays()
            {
                if (rt == null) return;
                EnsureSprites();

                float w = Screen.width > 0 ? Screen.width : 1920f;
                float h = Screen.height > 0 ? Screen.height : 1080f;

                // Drifting mist wisps (both themes)
                for (int i = 0; i < 3; i++)
                {
                    var go = new GameObject("MenuMist_" + i);
                    go.tag = Game.DIALOG;
                    go.transform.SetParent(transform, false);
                    var mRt = go.AddComponent<RectTransform>();
                    mRt.sizeDelta = new Vector2(w * 0.55f, h * 0.16f);
                    float yPos = -h * (0.20f + i * 0.11f);
                    mRt.anchoredPosition = new Vector2(-w * 0.4f + i * w * 0.35f, yPos);
                    var img = go.AddComponent<UnityEngine.UI.Image>();
                    img.sprite = mistSprite;
                    img.color = isMom ? new Color(0.55f, 0.72f, 0.62f, 0.08f) : new Color(0.75f, 0.85f, 1.0f, 0.07f);
                    img.raycastTarget = false;
                    mists.Add(new MistWisp { rt = mRt, speed = 18f + i * 7f, baseY = yPos, phase = i * 2.1f });
                }

                // Flying birds (MoM) or soaring wyverns (Descent)
                int flierCount = isMom ? 5 : 3;
                for (int i = 0; i < flierCount; i++)
                {
                    var go = new GameObject("MenuFlier_" + i);
                    go.tag = Game.DIALOG;
                    go.transform.SetParent(transform, false);
                    var fRt = go.AddComponent<RectTransform>();
                    float sz = isMom ? (26f + (i % 3) * 10f) : (42f + i * 12f);
                    fRt.sizeDelta = new Vector2(sz, sz * 0.45f);
                    float yPos = h * (0.26f + (i % 3) * 0.07f);
                    float xPos = -w * 0.45f + i * (w * 0.22f);
                    fRt.anchoredPosition = new Vector2(xPos, yPos);
                    var img = go.AddComponent<UnityEngine.UI.Image>();
                    img.sprite = birdSprite;
                    img.color = isMom ? new Color(0.06f, 0.07f, 0.08f, 0.82f) : new Color(0.10f, 0.12f, 0.16f, 0.72f);
                    img.raycastTarget = false;
                    fliers.Add(new SkyFlier
                    {
                        rt = fRt,
                        img = img,
                        speed = isMom ? (48f + i * 11f) : (28f + i * 8f),
                        baseY = yPos,
                        ampY = isMom ? 10f : 14f,
                        flapSpeed = isMom ? (7.5f + i * 1.1f) : (3.2f + i * 0.6f),
                        phase = i * 1.7f
                    });
                }

                if (isMom)
                {
                    // Eerie flickering manor window glows
                    Vector2[] winOffsets =
                    {
                        new Vector2(w * 0.135f, h * 0.105f),
                        new Vector2(w * 0.195f, h * 0.115f),
                    };
                    for (int i = 0; i < winOffsets.Length; i++)
                    {
                        var go = new GameObject("ManorWindowGlow_" + i);
                        go.tag = Game.DIALOG;
                        go.transform.SetParent(transform, false);
                        var gRt = go.AddComponent<RectTransform>();
                        gRt.sizeDelta = new Vector2(w * 0.06f, h * 0.09f);
                        gRt.anchoredPosition = winOffsets[i];
                        var img = go.AddComponent<UnityEngine.UI.Image>();
                        img.sprite = mistSprite;
                        img.color = new Color(0.30f, 0.92f, 0.52f, 0.16f);
                        img.raycastTarget = false;
                        windowGlows.Add(img);
                    }
                }
                else
                {
                    // Rising molten embers in Descent
                    for (int i = 0; i < 14; i++)
                    {
                        var go = new GameObject("MenuEmber_" + i);
                        go.tag = Game.DIALOG;
                        go.transform.SetParent(transform, false);
                        var eRt = go.AddComponent<RectTransform>();
                        float sz = 6f + (i % 3) * 3f;
                        eRt.sizeDelta = new Vector2(sz, sz);
                        float xPos = -w * 0.42f + (i / 14f) * w * 0.84f;
                        float yPos = -h * 0.45f + (i % 5) * (h * 0.16f);
                        eRt.anchoredPosition = new Vector2(xPos, yPos);
                        var img = go.AddComponent<UnityEngine.UI.Image>();
                        img.sprite = mistSprite;
                        float baseAlpha = 0.45f + (i % 3) * 0.18f;
                        img.color = new Color(1.0f, 0.56f, 0.16f, baseAlpha);
                        img.raycastTarget = false;
                        embers.Add(new EmberSpark
                        {
                            rt = eRt,
                            img = img,
                            speedY = 26f + (i % 4) * 9f,
                            baseX = xPos,
                            phase = i * 0.9f,
                            baseAlpha = baseAlpha
                        });
                    }
                }
            }

            private void Update()
            {
                if (rt == null) return;
                float dt = Time.unscaledDeltaTime;
                float t = Time.unscaledTime;

                // Subtle breathing & tree/sky sway on backdrop
                float scale = 1.025f + 0.015f * Mathf.Sin(t * 0.25f);
                rt.localScale = new Vector3(scale, scale, 1f);
                rt.anchoredPosition = new Vector2(6f * Mathf.Sin(t * 0.18f), 3f * Mathf.Cos(t * 0.14f));

                float halfW = (Screen.width > 0 ? Screen.width : 1920f) * 0.58f;
                float halfH = (Screen.height > 0 ? Screen.height : 1080f) * 0.55f;

                for (int i = 0; i < fliers.Count; i++)
                {
                    var f = fliers[i];
                    if (f.rt == null) continue;
                    Vector2 p = f.rt.anchoredPosition;
                    p.x += f.speed * dt;
                    if (p.x > halfW) p.x = -halfW;
                    p.y = f.baseY + Mathf.Sin(t * 1.4f + f.phase) * f.ampY;
                    f.rt.anchoredPosition = p;
                    float wingY = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(t * f.flapSpeed + f.phase));
                    f.rt.localScale = new Vector3(1f, wingY, 1f);
                }

                for (int i = 0; i < mists.Count; i++)
                {
                    var m = mists[i];
                    if (m.rt == null) continue;
                    Vector2 p = m.rt.anchoredPosition;
                    p.x += m.speed * dt;
                    if (p.x > halfW + 200f) p.x = -halfW - 200f;
                    p.y = m.baseY + Mathf.Sin(t * 0.4f + m.phase) * 6f;
                    m.rt.anchoredPosition = p;
                }

                for (int i = 0; i < windowGlows.Count; i++)
                {
                    var img = windowGlows[i];
                    if (img == null) continue;
                    Color c = img.color;
                    c.a = 0.11f + 0.08f * Mathf.Sin(t * (2.2f + i * 0.7f)) + 0.03f * Mathf.Sin(t * 7.3f + i);
                    img.color = c;
                }

                for (int i = 0; i < embers.Count; i++)
                {
                    var e = embers[i];
                    if (e.rt == null) continue;
                    Vector2 p = e.rt.anchoredPosition;
                    p.y += e.speedY * dt;
                    if (p.y > halfH) p.y = -halfH;
                    p.x = e.baseX + Mathf.Sin(t * 1.6f + e.phase) * 18f;
                    e.rt.anchoredPosition = p;
                    if (e.img != null)
                    {
                        Color c = e.img.color;
                        c.a = e.baseAlpha * (0.65f + 0.35f * Mathf.Sin(t * 3.5f + e.phase));
                        e.img.color = c;
                    }
                }
            }

            private static void EnsureSprites()
            {
                if (birdSprite == null)
                {
                    int w = 48;
                    int h = 24;
                    var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                    Color[] px = new Color[w * h];
                    for (int y = 0; y < h; y++)
                    {
                        for (int x = 0; x < w; x++)
                        {
                            float nx = (x - w * 0.5f) / (w * 0.5f);
                            float ny = (y - h * 0.35f) / (h * 0.5f);
                            float arch = Mathf.Abs(nx) * 0.75f - (nx * nx) * 0.35f;
                            float dist = Mathf.Abs(ny - arch);
                            float thickness = 0.22f * (1f - Mathf.Abs(nx) * 0.65f);
                            float a = Mathf.Clamp01(1f - dist / Mathf.Max(0.04f, thickness));
                            px[y * w + x] = new Color(1f, 1f, 1f, a);
                        }
                    }
                    tex.SetPixels(px);
                    tex.Apply();
                    birdSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 1f);
                }

                if (mistSprite == null)
                {
                    int s = 64;
                    var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
                    Color[] px = new Color[s * s];
                    for (int y = 0; y < s; y++)
                    {
                        for (int x = 0; x < s; x++)
                        {
                            float dx = (x - s * 0.5f) / (s * 0.5f);
                            float dy = (y - s * 0.5f) / (s * 0.5f);
                            float r = Mathf.Sqrt(dx * dx + dy * dy);
                            float a = Mathf.Clamp01(1f - r);
                            px[y * s + x] = new Color(1f, 1f, 1f, a * a);
                        }
                    }
                    tex.SetPixels(px);
                    tex.Apply();
                    mistSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 1f);
                }
            }
        }
    }
}