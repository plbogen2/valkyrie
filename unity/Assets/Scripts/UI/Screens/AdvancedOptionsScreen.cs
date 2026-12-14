using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;
using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;

namespace Assets.Scripts.UI.Screens
{
    /// <summary>
    /// Advanced Options screen hosted via Unity UI Toolkit (UIDocument + AdvancedOptionsScreen.uxml).
    /// </summary>
    public class AdvancedOptionsScreen
    {
        private readonly StringKey ADVANCED_OPTIONS = new StringKey("val", "ADVANCED_OPTIONS");
        private readonly StringKey SET_EDITOR_ALPHA = new StringKey("val", "SET_EDITOR_ALPHA");
        private readonly StringKey PLAY_AUDIO_IN_BACKGROUND = new StringKey("val", "PLAY_AUDIO_IN_BACKGROUND");
        private readonly StringKey EXPORT_LOG = new StringKey("val", "EXPORT_LOG");

        private Game game = Game.Get();
        private VisualElement root;

        public AdvancedOptionsScreen()
        {
            Destroyer.Destroy();
            game = Game.Get();
            CreateElements();
        }

        private void CreateElements()
        {
            UIThemeSprites.AddScreenBackdrop();
            root = UIDocumentHost.MountScreen("UI/AdvancedOptionsScreen");
            if (root == null) return;

            Label title = root.Q<Label>("title-label");
            if (title != null) title.text = ADVANCED_OPTIONS.Translate().ToUpperInvariant();

            BindEditorTransparency();
            BindTableMats();
            BindSystemAndAccessibility();

            Button backBtn = root.Q<Button>("back-btn");
            if (backBtn != null)
            {
                backBtn.text = CommonStringKeys.BACK.Translate();
                backBtn.clicked += () =>
                {
                    Destroyer.Dialog();
                    new OptionsScreen();
                };
            }

            Button exportBtn = root.Q<Button>("export-log-btn");
            if (exportBtn != null)
            {
                exportBtn.text = EXPORT_LOG.Translate();
                exportBtn.clicked += ExportLog;
            }
        }

        private void BindEditorTransparency()
        {
            Label hdr = root.Q<Label>("editor-header");
            if (hdr != null) hdr.text = SET_EDITOR_ALPHA.Translate().ToUpperInvariant();

            Label label = root.Q<Label>("transparency-label");
            Slider slider = root.Q<Slider>("transparency-slider");
            int pct = Mathf.RoundToInt(game.editorTransparency * 100f);
            if (label != null) label.text = "EDITOR TRANSPARENCY: " + pct + "%";

            if (slider != null)
            {
                slider.SetValueWithoutNotify(game.editorTransparency);
                slider.RegisterValueChangedCallback(evt =>
                {
                    float snapped = Mathf.Round(evt.newValue * 20f) / 20f;
                    int newPct = Mathf.RoundToInt(snapped * 100f);
                    if (label != null) label.text = "EDITOR TRANSPARENCY: " + newPct + "%";
                    if (!Mathf.Approximately(snapped, game.editorTransparency))
                    {
                        game.editorTransparency = snapped;
                        game.config.data.Add("UserConfig", "editortransparency", snapped.ToString("0.00", CultureInfo.InvariantCulture));
                        game.config.Save();
                    }
                });
            }
        }

        private void BindTableMats()
        {
            Label matLabel = root.Q<Label>("tablemat-label");
            VisualElement swatchRow = root.Q<VisualElement>("tablemat-swatches");
            string currentMat = TableMatManager.NormalizePreset(game.config.data.Get("UserConfig", "tablemat"));
            if (matLabel != null)
            {
                matLabel.text = ("Table Mat: " + TableMatManager.GetPresetDisplayName(currentMat)).ToUpperInvariant();
            }
            if (swatchRow == null) return;

            swatchRow.Clear();
            foreach (string preset in TableMatManager.Presets)
            {
                string captured = preset;
                Button swatch = new Button();
                swatch.AddToClassList("valk-swatch");
                if (captured == currentMat)
                {
                    swatch.AddToClassList("valk-swatch--selected");
                }

                Texture2D previewTex = TableMatManager.GetOrBuildPresetTexture(captured, 64);
                if (previewTex != null)
                {
                    swatch.style.backgroundImage = new StyleBackground(previewTex);
                }
                else
                {
                    swatch.text = "None";
                }

                swatch.clicked += () =>
                {
                    game.config.data.Add("UserConfig", "tablemat", captured);
                    game.config.Save();
                    if (game.CurrentQuest != null) TableMatManager.Apply(game.CurrentQuest);
                    new AdvancedOptionsScreen();
                };
                swatchRow.Add(swatch);
            }
        }

        private void BindSystemAndAccessibility()
        {
            var p = Application.platform;
            bool isDesktop =
                p == RuntimePlatform.WindowsPlayer || p == RuntimePlatform.OSXPlayer || p == RuntimePlatform.LinuxPlayer
                || p == RuntimePlatform.WindowsEditor || p == RuntimePlatform.OSXEditor || p == RuntimePlatform.LinuxEditor;

            Toggle bgAudioToggle = root.Q<Toggle>("bg-audio-toggle");
            if (bgAudioToggle != null)
            {
                bgAudioToggle.style.display = isDesktop ? DisplayStyle.Flex : DisplayStyle.None;
                if (isDesktop)
                {
                    bgAudioToggle.label = PLAY_AUDIO_IN_BACKGROUND.Translate();
                    bgAudioToggle.SetValueWithoutNotify(game.config.data.Get("UserConfig", "playAudioInBackground") == "1");
                    bgAudioToggle.RegisterValueChangedCallback(evt =>
                    {
                        Application.runInBackground = evt.newValue;
                        game.config.data.Add("UserConfig", "playAudioInBackground", evt.newValue ? "1" : "0");
                        game.config.Save();
                    });
                }
            }

            Toggle viewLockToggle = root.Q<Toggle>("view-lock-toggle");
            if (viewLockToggle != null)
            {
                viewLockToggle.SetValueWithoutNotify(game.config.data.Get("UserConfig", "viewLock") == "1");
                viewLockToggle.RegisterValueChangedCallback(evt =>
                {
                    game.config.data.Add("UserConfig", "viewLock", evt.newValue ? "1" : "0");
                    game.config.Save();
                });
            }

            Toggle hcToggle = root.Q<Toggle>("high-contrast-toggle");
            if (hcToggle != null)
            {
                hcToggle.SetValueWithoutNotify(game.config.data.Get("UserConfig", "highcontrast") == "1");
                hcToggle.RegisterValueChangedCallback(evt =>
                {
                    game.config.data.Add("UserConfig", "highcontrast", evt.newValue ? "1" : "0");
                    game.config.Save();
                    UIScaler.highContrast = evt.newValue;
                    UIDocumentHost.ApplyThemeClasses(root);
                });
            }

            string scalePreset = game.config.data.Get("UserConfig", "uiscale");
            if (string.IsNullOrEmpty(scalePreset)) scalePreset = "default";
            Label scaleLabel = root.Q<Label>("text-scale-label");
            SliderInt scaleSlider = root.Q<SliderInt>("text-scale-slider");
            if (scaleLabel != null) scaleLabel.text = "Text Scale: " + scalePreset.ToUpperInvariant();
            if (scaleSlider != null)
            {
                scaleSlider.SetValueWithoutNotify(ScalePresetToIndex(scalePreset));
                scaleSlider.RegisterValueChangedCallback(evt =>
                {
                    string next = IndexToScalePreset(evt.newValue);
                    if (scaleLabel != null) scaleLabel.text = "Text Scale: " + next.ToUpperInvariant();
                    game.config.data.Add("UserConfig", "uiscale", next);
                    game.config.Save();
                    UIScaler.textScale = UIScaler.GetScalePresetValue(next);
                    UIDocumentHost.ApplyThemeClasses(root);
                });
            }
        }

        private static int ScalePresetToIndex(string preset)
        {
            if (preset == "compact") return 0;
            if (preset == "large") return 2;
            return 1;
        }

        private static string IndexToScalePreset(int index)
        {
            if (index <= 0) return "compact";
            if (index >= 2) return "large";
            return "default";
        }

        private static void ExportLog()
        {
            if (Application.platform == RuntimePlatform.Android)
            {
                NativeFilePicker.ExportFile(DebugManager.GetLogPath());
            }
            else
            {
                string path = System.IO.Path.GetDirectoryName(Application.consoleLogPath);
                Application.OpenURL(path);
            }
        }
    }
}
