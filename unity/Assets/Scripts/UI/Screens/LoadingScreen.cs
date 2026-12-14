using System.Collections.Generic;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

namespace Assets.Scripts.UI.Screens
{
    public class LoadingScreen
    {
        private VisualElement root;
        private Image logoImage;
        private Label messageLabel;
        private ScrollView scrollView;
        private readonly List<Label> logLabels = new List<Label>();
        private readonly List<string> logLines = new List<string>();

        public LoadingScreen(string display = "")
        {
            Destroyer.Dialog();
            Draw(display);
        }

        public LoadingScreen(UnityWebRequest download, string display = "")
        {
            Destroyer.Dialog();
            Draw(display);

            if (root == null) return;
            VisualElement track = root.Q<VisualElement>("progress-track");
            VisualElement fill = root.Q<VisualElement>("progress-fill");
            if (track != null && fill != null && download != null)
            {
                track.style.display = DisplayStyle.Flex;
                fill.schedule.Execute(() =>
                {
                    if (download == null) return;
                    fill.style.width = Length.Percent(Mathf.Clamp01(download.downloadProgress) * 100f);
                }).Every(50);
            }
        }

        private void Draw(string display)
        {
            root = UIDocumentHost.MountScreen("UI/LoadingScreen");
            if (root == null) return;

            logoImage = root.Q<Image>("logo-image");
            if (logoImage != null)
            {
                Texture2D tex = Resources.Load("sprites/logo") as Texture2D;
                if (tex != null)
                {
                    logoImage.image = tex;
                    logoImage.scaleMode = ScaleMode.ScaleToFit;
                }
                logoImage.schedule.Execute(() =>
                {
                    float alpha = 0.65f + 0.35f * Mathf.Sin(Time.time * 3f);
                    logoImage.style.opacity = alpha;
                }).Every(33);
            }

            messageLabel = root.Q<Label>("message-label");
            if (messageLabel != null)
            {
                messageLabel.text = display ?? "";
            }

            scrollView = root.Q<ScrollView>("log-scroll");
        }

        public void UpdateDisplay(string display)
        {
            if (root == null || display == null) return;

            if (scrollView != null && scrollView.style.display == DisplayStyle.None)
            {
                scrollView.style.display = DisplayStyle.Flex;
                if (logoImage != null) logoImage.style.display = DisplayStyle.None;
            }

            display = display.Replace("\\", "\u200B\\").Replace("/", "\u200B/");
            display = display.Replace("<\u200B/", "</");

            if (logLines.Count >= 50)
            {
                logLines.RemoveAt(0);
                Label recycled = logLabels[0];
                logLabels.RemoveAt(0);
                logLabels.Add(recycled);
                recycled.BringToFront();
            }
            else if (scrollView != null)
            {
                Label lbl = new Label();
                lbl.AddToClassList("valk-loading-log-line");
                logLabels.Add(lbl);
                scrollView.Add(lbl);
            }

            logLines.Add(display);
            for (int i = 0; i < logLines.Count; i++)
            {
                logLabels[i].text = logLines[i];
            }

            if (scrollView != null)
            {
                scrollView.schedule.Execute(() => scrollView.scrollOffset = new Vector2(0f, float.MaxValue));
            }

            UpdateIndicator(Time.time);
        }

        public void UpdateIndicator(float time)
        {
            if (scrollView == null || scrollView.style.display == DisplayStyle.None || logLines.Count == 0) return;

            int dots = (int)(time * 2f) % 4;
            string indicator = new string('.', dots);
            int lastIdx = logLabels.Count - 1;
            logLabels[lastIdx].text = logLines[lastIdx] + "\n" + indicator;
        }
    }
}
