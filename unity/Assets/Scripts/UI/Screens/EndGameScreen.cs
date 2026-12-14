using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;
using ValkyrieTools;

namespace Assets.Scripts.UI.Screens
{
    public class EndGameScreen
    {
        private static readonly string IMG_BG_MOM = "ImageGreenBG";
        private static readonly string IMG_BG_DESCENT = "ImageDarkBackground";
        private static readonly StringKey STATS_WELCOME = new StringKey("val", "STATS_WELCOME");
        private static readonly StringKey STATS_ASK_VICTORY = new StringKey("val", "STATS_ASK_VICTORY");
        private static readonly StringKey STATS_ASK_VICTORY_YES = new StringKey("val", "STATS_ASK_VICTORY_YES");
        private static readonly StringKey STATS_ASK_VICTORY_NO = new StringKey("val", "STATS_ASK_VICTORY_NO");
        private static readonly StringKey STATS_ASK_RATING = new StringKey("val", "STATS_ASK_RATING");
        private static readonly StringKey STATS_ASK_COMMENTS = new StringKey("val", "STATS_ASK_COMMENTS");
        private static readonly StringKey STATS_SEND_BUTTON = new StringKey("val", "STATS_SEND_BUTTON");
        private static readonly StringKey STATS_MENU_BUTTON = new StringKey("val", "STATS_MENU_BUTTON");
        private static readonly StringKey STATS_MISSING_INFO = new StringKey("val", "STATS_MISSING_INFO");

        private Button yesBtn;
        private Button noBtn;
        private readonly Button[] ratingButtons = new Button[10];
        private TextField commentsField;
        private Label errorLabel;
        private string game_won = "not set";
        private int selected_rating = 0;

        public EndGameScreen()
        {
            ValkyrieDebug.Log("INFO: Show end screen");
            Game game = Game.Get();

            Texture2D bgTex = null;
            if (game.gameType.TypeName() == "MoM")
            {
                bgTex = ContentData.FileToTexture(game.cd.Get<ImageData>(IMG_BG_MOM).image);
            }
            else if (game.gameType.TypeName() == "D2E")
            {
                bgTex = ContentData.FileToTexture(game.cd.Get<ImageData>(IMG_BG_DESCENT).image);
            }
            else
            {
                GameStateManager.MainMenu();
                return;
            }

            VisualElement root = UIDocumentHost.MountScreen("UI/EndGameScreen");
            if (root == null) return;

            Image bgImg = root.Q<Image>("bg-image");
            if (bgImg != null && bgTex != null)
            {
                bgImg.image = bgTex;
                bgImg.scaleMode = ScaleMode.ScaleAndCrop;
            }

            Label title = root.Q<Label>("title-label");
            if (title != null) title.text = STATS_WELCOME.Translate();

            Label victoryQ = root.Q<Label>("victory-question");
            if (victoryQ != null) victoryQ.text = STATS_ASK_VICTORY.Translate();

            yesBtn = root.Q<Button>("yes-btn");
            noBtn = root.Q<Button>("no-btn");
            if (yesBtn != null)
            {
                yesBtn.text = STATS_ASK_VICTORY_YES.Translate();
                yesBtn.clicked += PressVictoryYes;
            }
            if (noBtn != null)
            {
                noBtn.text = STATS_ASK_VICTORY_NO.Translate();
                noBtn.clicked += PressVictoryNo;
            }

            Label ratingQ = root.Q<Label>("rating-question");
            if (ratingQ != null) ratingQ.text = STATS_ASK_RATING.Translate();

            VisualElement ratingContainer = root.Q<VisualElement>("rating-buttons");
            if (ratingContainer != null)
            {
                ratingContainer.Clear();
                for (int i = 0; i < 10; i++)
                {
                    int rating = i + 1;
                    Button btn = new Button();
                    btn.AddToClassList("valk-sort-btn");
                    btn.AddToClassList("valk-endgame-rating-btn");
                    btn.text = rating.ToString();
                    btn.clicked += () => PressRatingButton(rating);
                    ratingButtons[i] = btn;
                    ratingContainer.Add(btn);
                }
            }

            Label commentsQ = root.Q<Label>("comments-question");
            if (commentsQ != null) commentsQ.text = STATS_ASK_COMMENTS.Translate();

            commentsField = root.Q<TextField>("comments-field");
            errorLabel = root.Q<Label>("error-label");

            Button menuBtn = root.Q<Button>("menu-btn");
            if (menuBtn != null)
            {
                menuBtn.text = STATS_MENU_BUTTON.Translate();
                menuBtn.clicked += GameStateManager.MainMenu;
            }

            Button sendBtn = root.Q<Button>("send-btn");
            if (sendBtn != null)
            {
                sendBtn.text = STATS_SEND_BUTTON.Translate();
                sendBtn.clicked += SendStats;
            }
        }

        private void SendStats()
        {
            ValkyrieDebug.Log("INFO: Go back to main menu and provide feedback");

            if (game_won == "not set" || selected_rating == 0)
            {
                if (errorLabel != null) errorLabel.text = STATS_MISSING_INFO.Translate();
                return;
            }

            Game.Get().stats.PrepareStats(game_won, selected_rating, commentsField != null ? commentsField.value : "");
            Game.Get().stats.PublishData();
            GameStateManager.MainMenu();
        }

        private void PressVictoryYes()
        {
            game_won = "true";
            yesBtn?.EnableInClassList("valk-sort-btn--active", true);
            noBtn?.EnableInClassList("valk-sort-btn--active", false);
        }

        private void PressVictoryNo()
        {
            game_won = "false";
            noBtn?.EnableInClassList("valk-sort-btn--active", true);
            yesBtn?.EnableInClassList("valk-sort-btn--active", false);
        }

        private void PressRatingButton(int rating)
        {
            selected_rating = rating;
            for (int i = 0; i < ratingButtons.Length; i++)
            {
                ratingButtons[i]?.EnableInClassList("valk-sort-btn--active", (i + 1) == rating);
            }
        }
    }
}
