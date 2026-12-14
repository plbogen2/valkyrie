using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;
using ValkyrieTools;
using Assets.Scripts.Content;
using Assets.Scripts.UI;
using Assets.Scripts.UI.Toolkit;

namespace Assets.Scripts.UI.Screens
{
    // Class for options menu
    public class OptionsScreen
    {
        public static readonly HashSet<string> ENABLED_LANGS = new HashSet<string>(ValkyrieConstants.SupportedLanguages);

        private readonly StringKey OPTIONS = new StringKey("val", "OPTIONS");
        private readonly StringKey LANGUAGE = new StringKey("val", "LANGUAGE");
        private readonly StringKey CHOOSE_LANG = new StringKey("val", "CHOOSE_LANG");
        private readonly StringKey FALLBACK_LANG = new StringKey("val", "FALLBACK_LANG");
        private readonly StringKey NONE = new StringKey("val", "NONE");
        private readonly StringKey EFFECTS = new StringKey("val", "EFFECTS");
        private readonly StringKey MUSIC = new StringKey("val", "MUSIC");
        private readonly StringKey RESTART_TO_APPLY = new StringKey("val", "RESTART_TO_APPLY");
        private readonly StringKey RESOLUTION = new StringKey("val", "RESOLUTION");
        private readonly StringKey FULLSCREEN = new StringKey("val", "FULLSCREEN");
        private readonly StringKey ADVANCED_OPTIONS = new StringKey("val", "ADVANCED_OPTIONS");

        Game game = Game.Get();
        private VisualElement root;

        public OptionsScreen()
        {
            Destroyer.Destroy();
            game = Game.Get();
            CreateElements();
        }

        private void CreateElements()
        {
            UIThemeSprites.AddScreenBackdrop();
            root = UIDocumentHost.MountScreen("UI/OptionsScreen");
            if (root == null) return;

            Label title = root.Q<Label>("title-label");
            if (title != null) title.text = OPTIONS.Translate().ToUpperInvariant();

            BindLanguageElements();
            BindResolutionAndFullScreenOptions();
            BindAudioElements();

            Button backBtn = root.Q<Button>("back-btn");
            if (backBtn != null)
            {
                backBtn.text = CommonStringKeys.BACK.Translate();
                backBtn.clicked += GameStateManager.MainMenu;
            }

            Button advBtn = root.Q<Button>("advanced-btn");
            if (advBtn != null)
            {
                advBtn.text = ADVANCED_OPTIONS.Translate();
                advBtn.clicked += () => new AdvancedOptionsScreen();
            }
        }

        private void BindLanguageElements()
        {
            Label langLabel = root.Q<Label>("lang-label");
            if (langLabel != null) langLabel.text = LANGUAGE.Translate().ToUpperInvariant();

            Button langBtn = root.Q<Button>("lang-btn");
            if (langBtn != null)
            {
                langBtn.text = game.currentLang;
                langBtn.clicked += OpenLanguageSelection;
            }

            Label fbLabel = root.Q<Label>("fallback-lang-label");
            if (fbLabel != null) fbLabel.text = FALLBACK_LANG.Translate().ToUpperInvariant();

            Button fbBtn = root.Q<Button>("fallback-lang-btn");
            if (fbBtn != null)
            {
                string currentFallback = game.fallbackLang ?? string.Empty;
                fbBtn.text = string.IsNullOrEmpty(currentFallback) ? NONE.Translate() : currentFallback;
                fbBtn.clicked += OpenFallbackLangSelection;
            }
        }

        private void BindResolutionAndFullScreenOptions()
        {
            VisualElement resGroup = root.Q<VisualElement>("resolution-group");
            var p = Application.platform;
            bool isSupportedPlatform =
                p == RuntimePlatform.WindowsPlayer || p == RuntimePlatform.OSXPlayer || p == RuntimePlatform.LinuxPlayer
                || p == RuntimePlatform.WindowsEditor || p == RuntimePlatform.OSXEditor || p == RuntimePlatform.LinuxEditor;

            if (!isSupportedPlatform)
            {
                if (resGroup != null) resGroup.style.display = DisplayStyle.None;
                return;
            }

            var resolutions = ResolutionManager.GetAvailableResolutions();
            int currentIndex = -1;

            string configRes = game.config.data.Get("UserConfig", "resolution");
            if (!string.IsNullOrEmpty(configRes))
            {
                string[] parts = configRes.Split('x');
                if (parts.Length == 2 && int.TryParse(parts[0], out int rw) && int.TryParse(parts[1], out int rh))
                    currentIndex = resolutions.FindIndex(r => r.width == rw && r.height == rh);
            }
            if (currentIndex < 0)
                currentIndex = resolutions.FindIndex(r => r.width == Screen.width && r.height == Screen.height);
            if (currentIndex < 0) currentIndex = 0;

            var cur = resolutions[currentIndex];
            Label resLabel = root.Q<Label>("resolution-label");
            if (resLabel != null) resLabel.text = RESOLUTION.Translate().ToUpperInvariant();

            Button resBtn = root.Q<Button>("resolution-btn");
            if (resBtn != null)
            {
                resBtn.text = $"{cur.width} x {cur.height}";
                resBtn.clicked += () => OpenResolutionSelection(game, resolutions);
            }

            Label note = root.Q<Label>("restart-note");
            if (note != null) note.text = RESTART_TO_APPLY.Translate();

            string configFs = game.config.data.Get("UserConfig", "fullscreen");
            bool isFs = !string.IsNullOrEmpty(configFs) ? configFs == "1" : ResolutionManager.IsFullscreen();

            Toggle fsToggle = root.Q<Toggle>("fullscreen-toggle");
            if (fsToggle != null)
            {
                fsToggle.label = FULLSCREEN.Translate();
                fsToggle.SetValueWithoutNotify(isFs);
                fsToggle.RegisterValueChangedCallback(evt =>
                {
                    ResolutionManager.SetFullscreen(evt.newValue);
                    game.config.data.Add("UserConfig", "fullscreen", evt.newValue ? "1" : "0");
                    game.config.Save();
                    Game.Get().StartCoroutine(ReloadOptionsScreenNextFrame());
                });
            }
        }

        private void BindAudioElements()
        {
            Label hdr = root.Q<Label>("audio-header");
            if (hdr != null) hdr.text = MUSIC.Translate() + " / " + EFFECTS.Translate();

            Label musicLabel = root.Q<Label>("music-label");
            if (musicLabel != null) musicLabel.text = MUSIC.Translate().ToUpperInvariant();
            float mVolume = ReadFloatConfig("music", 1f);
            Slider musicSlider = root.Q<Slider>("music-slider");
            if (musicSlider != null)
            {
                musicSlider.SetValueWithoutNotify(mVolume);
                musicSlider.RegisterValueChangedCallback(evt =>
                {
                    game.config.data.Add("UserConfig", "music", evt.newValue.ToString(CultureInfo.InvariantCulture));
                    game.config.Save();
                    game.audioControl.audioSource.volume = evt.newValue;
                    game.audioControl.musicVolume = evt.newValue;
                });
            }

            Label fxLabel = root.Q<Label>("effects-label");
            if (fxLabel != null) fxLabel.text = EFFECTS.Translate().ToUpperInvariant();
            float eVolume = ReadFloatConfig("effects", 1f);
            Slider fxSlider = root.Q<Slider>("effects-slider");
            if (fxSlider != null)
            {
                fxSlider.SetValueWithoutNotify(eVolume);
                fxSlider.RegisterValueChangedCallback(evt =>
                {
                    game.config.data.Add("UserConfig", "effects", evt.newValue.ToString(CultureInfo.InvariantCulture));
                    game.config.Save();
                    game.audioControl.effectVolume = evt.newValue;
                });
                fxSlider.RegisterCallback<PointerUpEvent>(_ => PlayTestSound());
            }

            Label voiceLabel = root.Q<Label>("voice-label");
            if (voiceLabel != null) voiceLabel.text = "VOICE";
            float vVolume = Audio.ResolveVoiceVolume(game.config.data.Get("UserConfig", "voice"), eVolume);
            Slider voiceSlider = root.Q<Slider>("voice-slider");
            if (voiceSlider != null)
            {
                voiceSlider.SetValueWithoutNotify(vVolume);
                voiceSlider.RegisterValueChangedCallback(evt =>
                {
                    game.config.data.Add("UserConfig", "voice", evt.newValue.ToString(CultureInfo.InvariantCulture));
                    game.config.Save();
                    game.audioControl.voiceVolume = evt.newValue;
                });
            }

            Toggle ttsToggle = root.Q<Toggle>("tts-toggle");
            if (ttsToggle != null)
            {
                ttsToggle.SetValueWithoutNotify(game.config.data.Get("UserConfig", "tts") == "1");
                ttsToggle.RegisterValueChangedCallback(evt =>
                {
                    game.config.data.Add("UserConfig", "tts", evt.newValue ? "1" : "0");
                    game.config.Save();
                    if (evt.newValue) TextToSpeech.WarmUp(Application.temporaryCachePath);
                    else TextToSpeech.Stop();
                });
            }
        }

        private float ReadFloatConfig(string key, float fallback)
        {
            string raw = game.config.data.Get("UserConfig", key);
            if (string.IsNullOrEmpty(raw)) return fallback;
            return float.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : fallback;
        }

        private static void OpenResolutionSelection(Game game, List<Resolution> resolutions)
        {
            UIWindowSelectionList selection = new UIWindowSelectionList(
                delegate(string result)
                {
                    if (result != null)
                    {
                        game.config.data.Add("UserConfig", "resolution", result);
                        game.config.Save();
                        Game.Get().StartCoroutine(ReloadOptionsScreenNextFrame());
                    }
                    else
                    {
                        new OptionsScreen();
                    }
                },
                "",
                callAfterCancel: true,
                showSortButtons: false);

            string configRes = game.config.data.Get("UserConfig", "resolution");
            foreach (var r in resolutions)
            {
                string key = $"{r.width}x{r.height}";
                string display = $"{r.width} x {r.height}";
                bool isSelected = key == configRes
                    || (string.IsNullOrEmpty(configRes) && r.width == Screen.width && r.height == Screen.height);
                selection.AddItem(display, key, isSelected ? Color.green : Color.white);
            }

            selection.Draw();
        }

        private void OpenLanguageSelection()
        {
            string[] langs = (string[])ValkyrieConstants.SupportedLanguages.Clone();
            Array.Sort(langs);

            UIWindowSelectionList selection = new UIWindowSelectionList(
                delegate(string result)
                {
                    if (result != null) SelectLang(result);
                    else new OptionsScreen();
                },
                CHOOSE_LANG,
                callAfterCancel: true,
                showSortButtons: false);

            foreach (string lang in langs)
            {
                selection.AddItem(lang, lang, lang == game.currentLang ? Color.green : Color.white);
            }

            selection.Draw();
        }

        private void OpenFallbackLangSelection()
        {
            string[] allLangs = (string[])ValkyrieConstants.SupportedLanguages.Clone();
            Array.Sort(allLangs);

            UIWindowSelectionList selection = new UIWindowSelectionList(
                delegate(string result)
                {
                    if (result != null)
                        SelectFallbackLang(result == "\x00none" ? string.Empty : result);
                    else
                        new OptionsScreen();
                },
                FALLBACK_LANG,
                callAfterCancel: true,
                showSortButtons: false);

            selection.AddItem(NONE.Translate(), "\x00none", alwaysOnTop: true);
            foreach (string lang in allLangs)
            {
                Color c = (lang == (game.fallbackLang ?? string.Empty)) ? Color.green : Color.white;
                selection.AddItem(lang, lang, c);
            }

            selection.Draw();
        }

        private void SelectFallbackLang(string lang)
        {
            game.fallbackLang = lang;
            game.config.data.Add("UserConfig", "fallbackLang", lang);
            game.config.Save();
            new OptionsScreen();
        }

        private void PlayTestSound()
        {
            game.audioControl.PlayTest();
        }

        private void SelectLang(string lang)
        {
            string newLang = lang;
            if (game.fallbackLang == newLang)
            {
                game.fallbackLang = string.Empty;
                game.config.data.Add("UserConfig", "fallbackLang", string.Empty);
            }

            game.config.data.Add("UserConfig", "currentLang", newLang);
            game.config.Save();
            game.currentLang = newLang;
            LocalizationRead.ChangeCurrentLangTo(newLang);
            ValkyrieDebug.Log("new current language stablished:" + newLang + Environment.NewLine);

            new OptionsScreen();
            Game.Get().questsList.UnloadLocalQuests();
        }

        private static IEnumerator ReloadOptionsScreenNextFrame()
        {
            yield return null;
            new OptionsScreen();
        }
    }
}
