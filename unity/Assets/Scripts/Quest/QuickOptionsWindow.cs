using UnityEngine;
using Assets.Scripts.Content;
using Assets.Scripts.UI;

namespace Assets.Scripts.Quest
{
    /// <summary>In-game quick options modal for accessibility, TTS, timer, and table mat (backported from Valkyrie Universalis).</summary>
    public class QuickOptionsWindow
    {
        public QuickOptionsWindow()
        {
            Draw();
        }

        private void Draw()
        {
            Destroyer.Dialog();
            Game game = Game.Get();

            UIElement bg = new UIElement();
            bg.SetLocation(UIScaler.GetHCenter(-12), 3, 24, 21);
            bg.SetBGColor(new Color(0.05f, 0.05f, 0.06f, 0.96f));
            new UIElementBorder(bg);

            UIElement title = new UIElement();
            title.SetLocation(UIScaler.GetHCenter(-11), 3.5f, 22, 2);
            title.SetText(new StringKey("val", "OPTIONS"), Color.white);
            title.SetFontSize(UIScaler.GetMediumFont());

            float y = 6.5f;

            // High Contrast toggle
            bool hc = game.config.data.Get("UserConfig", "highcontrast") == "1";
            AddToggleRow("High Contrast", hc, y, delegate
            {
                game.config.data.Add("UserConfig", "highcontrast", hc ? "0" : "1");
                game.config.Save();
                UIScaler.ApplyPresetFromConfig(game);
                new QuickOptionsWindow();
            });
            y += 2.8f;

            // Auto-TTS toggle
            bool tts = game.config.data.Get("UserConfig", "autotts") == "1";
            AddToggleRow("Auto Read Aloud (TTS)", tts, y, delegate
            {
                game.config.data.Add("UserConfig", "autotts", tts ? "0" : "1");
                game.config.Save();
                new QuickOptionsWindow();
            });
            y += 2.8f;

            // Game Timer toggle
            bool timer = GameTimer.IsEnabled();
            AddToggleRow("Game Timer", timer, y, delegate
            {
                game.config.data.Add("UserConfig", "gameTimer", timer ? "0" : "1");
                game.config.Save();
                new QuickOptionsWindow();
            });
            y += 2.8f;

            // Text Scale cycle
            string scale = game.config.data.Get("UserConfig", "textscale");
            if (string.IsNullOrEmpty(scale)) scale = "100";
            AddActionRow("Text Scale: " + scale + "%", y, delegate
            {
                string next = scale == "100" ? "115" : (scale == "115" ? "130" : "100");
                game.config.data.Add("UserConfig", "textscale", next);
                game.config.Save();
                UIScaler.ApplyPresetFromConfig(game);
                new QuickOptionsWindow();
            });
            y += 2.8f;

            // Table Mat cycle
            string mat = game.config.data.Get("UserConfig", "tablemat");
            if (string.IsNullOrEmpty(mat)) mat = "none";
            AddActionRow("Table Mat: " + mat, y, delegate
            {
                string[] mats = { "none", "astrology", "velvet", "tarot", "mahogany" };
                int idx = System.Array.IndexOf(mats, mat);
                string next = mats[(idx + 1) % mats.Length];
                game.config.data.Add("UserConfig", "tablemat", next);
                game.config.Save();
                if (game.CurrentQuest != null) TableMatManager.Apply(game.CurrentQuest);
                new QuickOptionsWindow();
            });

            UIElement closeBtn = new UIElement();
            closeBtn.SetLocation(UIScaler.GetHCenter(-4), 21.2f, 8, 2);
            closeBtn.SetText(CommonStringKeys.CLOSE);
            closeBtn.SetFontSize(UIScaler.GetMediumFont());
            closeBtn.SetButton(Destroyer.Dialog);
            new UIElementBorder(closeBtn);
        }

        private static void AddToggleRow(string label, bool on, float y, UnityEngine.Events.UnityAction onClick)
        {
            AddActionRow(label + ": " + (on ? "ON" : "OFF"), y, onClick);
        }

        private static void AddActionRow(string text, float y, UnityEngine.Events.UnityAction onClick)
        {
            UIElement btn = new UIElement();
            btn.SetLocation(UIScaler.GetHCenter(-10), y, 20, 2.2f);
            btn.SetText(text, Color.white);
            btn.SetFontSize(UIScaler.GetSmallFont());
            btn.SetButton(onClick);
            new UIElementBorder(btn);
        }
    }
}
