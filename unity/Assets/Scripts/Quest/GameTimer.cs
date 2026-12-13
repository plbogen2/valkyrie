using System;
using System.Globalization;
using UnityEngine;
using Assets.Scripts.UI;

namespace Assets.Scripts.Quest
{
    /// <summary>Displays elapsed scenario time and current round duration (backported from Valkyrie Universalis).</summary>
    public static class GameTimer
    {
        private static int lastRound = -1;
        private static DateTime roundStartUtc = DateTime.UtcNow;

        public static bool IsEnabled()
        {
            Game game = Game.Get();
            if (game == null || game.config == null || game.config.data == null) return false;
            string v = game.config.data.Get("UserConfig", "gameTimer");
            return v == "1" || string.Equals(v, "true", StringComparison.OrdinalIgnoreCase);
        }

        public static void ResetRound(int currentRound)
        {
            if (currentRound != lastRound)
            {
                lastRound = currentRound;
                roundStartUtc = DateTime.UtcNow;
            }
        }

        public static string FormatElapsed(double totalSeconds)
        {
            if (totalSeconds < 0) totalSeconds = 0;
            int total = (int)totalSeconds;
            int hours = total / 3600;
            int mins = (total % 3600) / 60;
            int secs = total % 60;
            if (hours > 0)
            {
                return string.Format(CultureInfo.InvariantCulture, "{0}:{1:D2}:{2:D2}", hours, mins, secs);
            }
            return string.Format(CultureInfo.InvariantCulture, "{0:D2}:{1:D2}", mins, secs);
        }

        public static string GetTimerLabel(global::Quest quest)
        {
            if (quest == null) return "";
            int round = (int)quest.vars.GetValue("#round");
            ResetRound(round);
            double totalSec = quest.duration * 60.0 + (DateTime.UtcNow - quest.start_time).TotalSeconds;
            double roundSec = (DateTime.UtcNow - roundStartUtc).TotalSeconds;
            return FormatElapsed(totalSec) + " (R" + round + ": " + FormatElapsed(roundSec) + ")";
        }

        public static void DrawOverlay()
        {
            if (!IsEnabled()) return;
            Game game = Game.Get();
            if (game == null || game.CurrentQuest == null) return;

            UIElement ui = new UIElement(Game.UIPHASE);
            ui.SetLocation(UIScaler.GetRight(-12f), 0.5f, 11.5f, 1.5f);
            ui.SetText(GetTimerLabel(game.CurrentQuest), Color.white);
            ui.SetFontSize(UIScaler.GetSmallFont());
            ui.SetBGColor(new Color(0f, 0f, 0f, 0.7f));
            new UIElementBorder(ui);
        }
    }
}
