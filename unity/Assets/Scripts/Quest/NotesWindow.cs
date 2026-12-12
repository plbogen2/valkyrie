using System.IO;
using UnityEngine;
using Assets.Scripts.Content;
using Assets.Scripts.UI;

namespace Assets.Scripts.Quest
{
    /// <summary>In-game player notes modal persisted alongside the quest save folder (backported from Valkyrie Universalis).</summary>
    public class NotesWindow
    {
        private static string currentNotes = "";
        private UIElementEditable textField;

        public static string GetNotesPath()
        {
            string saveDir = SaveManager.SaveDir();
            if (!string.IsNullOrEmpty(saveDir))
            {
                return Path.Combine(saveDir, "notes.txt");
            }
            Game game = Game.Get();
            if (game != null && game.CurrentQuest != null && !string.IsNullOrEmpty(game.CurrentQuest.questPath))
            {
                return Path.Combine(game.CurrentQuest.questPath, "notes.txt");
            }
            return "";
        }

        public static string LoadNotes()
        {
            string path = GetNotesPath();
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                currentNotes = File.ReadAllText(path);
            }
            return currentNotes;
        }

        public static void SaveNotes(string notes)
        {
            currentNotes = notes ?? "";
            string path = GetNotesPath();
            if (!string.IsNullOrEmpty(path))
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                File.WriteAllText(path, currentNotes);
            }
        }

        public NotesWindow()
        {
            LoadNotes();
            Draw();
        }

        private void Draw()
        {
            Destroyer.Dialog();

            UIElement bg = new UIElement();
            bg.SetLocation(UIScaler.GetHCenter(-14), 3, 28, 22);
            bg.SetBGColor(new Color(0.05f, 0.05f, 0.06f, 0.96f));
            new UIElementBorder(bg);

            UIElement title = new UIElement();
            title.SetLocation(UIScaler.GetHCenter(-13), 3.5f, 26, 2);
            title.SetText("Notes", Color.white);
            title.SetFontSize(UIScaler.GetMediumFont());

            textField = new UIElementEditable();
            textField.SetLocation(UIScaler.GetHCenter(-13), 6, 26, 14);
            textField.SetText(currentNotes);
            textField.SetFontSize(UIScaler.GetSmallFont());
            textField.SetSingleLine(false);
            new UIElementBorder(textField);

            UIElement saveBtn = new UIElement();
            saveBtn.SetLocation(UIScaler.GetHCenter(-10), 21.5f, 9, 2);
            saveBtn.SetText(CommonStringKeys.SAVE);
            saveBtn.SetFontSize(UIScaler.GetMediumFont());
            saveBtn.SetButton(delegate
            {
                SaveNotes(textField.GetText());
                Destroyer.Dialog();
            });
            new UIElementBorder(saveBtn);

            UIElement closeBtn = new UIElement();
            closeBtn.SetLocation(UIScaler.GetHCenter(1), 21.5f, 9, 2);
            closeBtn.SetText(CommonStringKeys.CLOSE);
            closeBtn.SetFontSize(UIScaler.GetMediumFont());
            closeBtn.SetButton(Destroyer.Dialog);
            new UIElementBorder(closeBtn);
        }
    }
}
