using System;
using UnityEngine;
using UnityEngine.UIElements;
using Assets.Scripts.Content;
using System.IO;

namespace Assets.Scripts.UI
{
    public class UIWindowSelectionListAudio : UIWindowSelectionListTraits
    {
        private static readonly Color AVAILABLE_COLOR = new Color(0.6f, 0.6f, 1f);
        private static readonly Color UNAVAILABLE_COLOR = new Color(0.3f, 0.3f, 0.3f);

        public UIWindowSelectionListAudio(UnityEngine.Events.UnityAction<string> call, string title = "") : base(call, title)
        {
        }

        public UIWindowSelectionListAudio(UnityEngine.Events.UnityAction<string> call, StringKey title) : base(call, title)
        {
        }

        protected override void DrawItem(SelectionItemTraits item, VisualElement container)
        {
            string key = item.GetKey();
            if (!string.IsNullOrEmpty(searchString))
            {
                if (key == null || key.IndexOf(searchString, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    return;
                }
            }

            VisualElement row = new VisualElement();
            row.AddToClassList("valk-audio-row");

            Button itemBtn = new Button();
            itemBtn.AddToClassList("valk-list-row");
            itemBtn.style.flexGrow = 1f;
            itemBtn.style.marginBottom = 0;
            itemBtn.style.height = 36f;
            itemBtn.style.backgroundColor = new StyleColor(item.GetColor());
            itemBtn.style.color = new StyleColor(Color.black);
            itemBtn.text = item.GetDisplay();
            itemBtn.clicked += () => SelectItem(key ?? "");

            var audioFilePath = FindAudioPathIfExists(key);
            Button playBtn = new Button();
            playBtn.AddToClassList("valk-audio-play-btn");
            playBtn.style.backgroundColor = new StyleColor(!string.IsNullOrEmpty(audioFilePath) ? AVAILABLE_COLOR : UNAVAILABLE_COLOR);
            playBtn.text = !string.IsNullOrEmpty(audioFilePath) ? "►" : "■";
            playBtn.clicked += () => Play(key);

            row.Add(itemBtn);
            row.Add(playBtn);
            container.Add(row);
        }

        protected void Play(string key)
        {
            Game game = Game.Get();
            game.audioControl.StopAudioEffect();
            var audioPath = FindAudioPathIfExists(key);
            
            if (String.IsNullOrEmpty(audioPath))
            {
                return;
            }
            game.audioControl.Play(audioPath);
        }

        private string FindAudioPathIfExists(string key)
        {
            if (key == null)
            {
                return null;
            }

            var audioPath = ConvertKeyToPath(key);
            if (!File.Exists(audioPath))
            {
                return null;
            }

            return audioPath;
        }

        private string ConvertKeyToPath(string key)
        {
            var game = Game.Get();
            
            // FFG/Valkyrie audio
            if (game.cd.TryGet(key, out AudioData audioData))
            {
                return audioData.file;
            }
            
            // Custom Quest audio
            return Path.GetDirectoryName(Game.Get().CurrentQuest.qd.questPath) + Path.DirectorySeparatorChar + key;
        }
    }
}
