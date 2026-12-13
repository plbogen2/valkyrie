using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Assets.Scripts.Content;
using UnityEngine;
using UnityEngine.Events;
using ValkyrieTools;
using Object = UnityEngine.Object;
using Assets.Scripts.UI;

namespace Assets.Scripts.UI.Screens
{
    // Class for quest selection window
    public partial class QuestSelectionScreen : MonoBehaviour, IContentImageDrawer
    {
        // List of Quest.QuestData to display (either local or remote)
        List<string> questList = null;

        // Persistent UI Element
        UIElement text_connection_status = null;
        UIElement text_number_of_filtered_scenario = null;
        UIElementScrollVertical scrollArea = null;
        UIElement sortOptionsPopup = null;
        UIElement filtersPopup = null;
        UIElement filter_missing_expansions_text = null;

        // Class to handle async images to display
        ImgAsyncLoader images_list = null;

        // Display coroutine
        Coroutine co_display = null;

        Game game = null;

        // texts
        private readonly StringKey SORT_TITLE = new StringKey("val", "SORT_TITLE");
        private readonly StringKey SORT_SELECT_CRITERIA = new StringKey("val", "SORT_SELECT_CRITERIA");
        private readonly StringKey SORT_SELECT_ORDER = new StringKey("val", "SORT_SELECT_ORDER");
        private readonly StringKey SORT_ASCENDING = new StringKey("val", "SORT_ASCENDING");
        private readonly StringKey SORT_DESCENDING = new StringKey("val", "SORT_DESCENDING");

        private readonly StringKey SORT_BY_AUTHOR = new StringKey("val", "SORT_BY_AUTHOR");
        private readonly StringKey SORT_BY_NAME = new StringKey("val", "SORT_BY_NAME");
        private readonly StringKey SORT_BY_DIFFICULTY = new StringKey("val", "SORT_BY_DIFFICULTY");
        private readonly StringKey SORT_BY_DURATION = new StringKey("val", "SORT_BY_DURATION");
        private readonly StringKey SORT_BY_RATING = new StringKey("val", "SORT_BY_RATING");
        private readonly StringKey SORT_BY_AVERAGE_DURATION = new StringKey("val", "SORT_BY_AVERAGE_DURATION");
        private readonly StringKey SORT_BY_WIN_RATIO = new StringKey("val", "SORT_BY_WIN_RATIO");
        private readonly StringKey SORT_BY_DATE = new StringKey("val", "SORT_BY_DATE");

        private readonly StringKey FILTER_TITLE = new StringKey("val", "FILTER_TITLE");
        private readonly StringKey FILTER_SELECT_LANG = new StringKey("val", "FILTER_SELECT_LANG");
        private readonly StringKey FILTER_MISSING_EXPANSIONS_ON = new StringKey("val", "FILTER_MISSING_EXPANSIONS_ON");
        private readonly StringKey FILTER_MISSING_EXPANSIONS_OFF = new StringKey("val", "FILTER_MISSING_EXPANSIONS_OFF");

        private readonly StringKey MISSING_EXPANSIONS = new StringKey("val", "MISSING_EXPANSIONS");

        private readonly StringKey STATS_NO_AVERAGE_WIN_RATIO = new StringKey("val", "STATS_NO_AVERAGE_WIN_RATIO");
        private readonly StringKey STATS_NO_AVERAGE_DURATION = new StringKey("val", "STATS_NO_AVERAGE_DURATION");
        
        private readonly StringKey SEARCH_BY_NAME = new StringKey("val", "SEARCH_BY_NAME");
        
        private readonly StringKey GO_OFFLINE = new StringKey("val", "GO_OFFLINE");
        private readonly StringKey GO_ONLINE = new StringKey("val", "GO_ONLINE");
        private readonly StringKey DOWNLOAD_ONGOING = new StringKey("val", "DOWNLOAD_ONGOING");
        private readonly StringKey OFFLINE_DUE_TO_ERROR = new StringKey("val", "OFFLINE_DUE_TO_ERROR");

        private readonly StringKey QUEST_LOAD_ERROR_TITLE = new StringKey("val", "QUEST_LOAD_ERROR_TITLE");
        private readonly StringKey QUEST_LOAD_ERROR_CANNOT_OPEN = new StringKey("val", "QUEST_LOAD_ERROR_CANNOT_OPEN");
        private readonly StringKey QUEST_LOAD_ERROR_DETAIL = new StringKey("val", "QUEST_LOAD_ERROR_DETAIL");
        private readonly StringKey QUEST_LOAD_ERROR_REDOWNLOAD = new StringKey("val", "QUEST_LOAD_ERROR_REDOWNLOAD");
        private readonly StringKey QUEST_LOAD_ERROR_REPORT = new StringKey("val", "QUEST_LOAD_ERROR_REPORT");
        private readonly StringKey QUEST_LOAD_ERROR_RETURN = new StringKey("val", "QUEST_LOAD_ERROR_RETURN");


        // text colors
        private Color grey_transparent_text_color => UITheme.Current.MutedInk;
        private Color dark_grey_text_color => UITheme.Current.PrimaryInk;
        private Color dark_red_text_color => UITheme.Current.DestructiveInk;

        // filters
        string[] langs = "English,Spanish,French,German,Italian,Portuguese,Polish,Russian,Chinese,Czech,Korean,Japanese,Ukrainian".Split(',');
        Dictionary<string, bool> langs_selected = null;
        bool filter_missing_expansions = false;

        // sort options

        List<SortOption> sort_options_offline = null;
        List<SortOption> sort_options_online = null;

        string sort_criteria = "rating";
        string sort_order = "descending";
        string last_author = "";
        StringKey last_update_info = null;
        SortedDictionary<float, StringKey> nbDays_durationText = null;

        // textures
        Texture2D scroll_paper = null;
        Texture2D picture_shadow = null;
        Texture2D picture_pin = null;
        Texture2D button_download = null;
        Texture2D button_update = null;
        Texture2D button_play = null;
        Texture2D button_no_entry = null;
        Texture2D button_hole = null;
        Texture2D button_search = null;

        // Search
        string searchFilter = "";
        UIElementEditable uiSearchInput = null;

        public void Start()
        {
            game = Game.Get();

            // initialize sort information
            nbDays_durationText = new SortedDictionary<float, StringKey>();
            nbDays_durationText.Add(7, new StringKey("val", "UPDATED_THIS_WEEK"));
            nbDays_durationText.Add(30, new StringKey("val", "UPDATED_THIS_MONTH"));
            nbDays_durationText.Add(90, new StringKey("val", "UPDATED_THIS_TRIMESTER"));
            nbDays_durationText.Add(180, new StringKey("val", "UPDATED_THIS_SEMESTER"));
            nbDays_durationText.Add(356, new StringKey("val", "UPDATED_THIS_YEAR"));
            nbDays_durationText.Add(700, new StringKey("val", "UPDATED_TWO_YEARS_AGO"));
            nbDays_durationText.Add(999999, new StringKey("val", "UPDATE_OLDER_THAN_TWO_YEAR"));

            sort_options_offline = new List<SortOption>();
            sort_options_offline.Add(new SortOption("author", SORT_BY_AUTHOR));
            sort_options_offline.Add(new SortOption("name", SORT_BY_NAME));
            sort_options_offline.Add(new SortOption("difficulty", SORT_BY_DIFFICULTY));
            sort_options_offline.Add(new SortOption("duration", SORT_BY_DURATION));
            sort_options_online = new List<SortOption>();
            sort_options_online.Add(new SortOption("rating", SORT_BY_RATING));
            sort_options_online.Add(new SortOption("date", SORT_BY_DATE));
            sort_options_online.Add(new SortOption("average_win_ratio", SORT_BY_WIN_RATIO));
            sort_options_online.Add(new SortOption("average_duration", SORT_BY_AVERAGE_DURATION));

            // Initialize list of images for asynchronous loading
            images_list = new ImgAsyncLoader(this);

            // preload textures
            scroll_paper = Resources.Load("sprites/scenario_list/scroll_paper") as Texture2D;
            picture_shadow = Resources.Load("sprites/scenario_list/picture_shadow") as Texture2D;
            picture_pin = Resources.Load("sprites/scenario_list/picture_pin") as Texture2D;
            button_hole = Resources.Load("sprites/scenario_list/button_hole") as Texture2D;
            button_download = Resources.Load("sprites/scenario_list/button_download") as Texture2D;
            button_update = Resources.Load("sprites/scenario_list/button_update") as Texture2D;
            button_play = Resources.Load("sprites/scenario_list/button_play") as Texture2D;
            button_no_entry = Resources.Load("sprites/scenario_list/button_no_entry") as Texture2D;
            button_search = Resources.Load("sprites/search") as Texture2D;

            Show();
        }

        public void Show()
        {
            // Reset search filter on screen entry
            searchFilter = "";

            // If a dialog window is open we force it closed (this shouldn't happen)
            foreach (GameObject go in GameObject.FindGameObjectsWithTag(Game.DIALOG))
                Destroy(go);

            // Clean up downloader if present
            foreach (GameObject go in GameObject.FindGameObjectsWithTag(Game.QUESTUI))
                Destroy(go);

            // Get all user configuration
            Dictionary<string, string> config_values = game.config.data.Get("UserConfig");

            // initalize list of langs
            langs_selected = new Dictionary<string, bool>();
            foreach (string lang in langs)
            {
                // initialize dict
                langs_selected.Add(lang, false);
            }

            // apply lang configuration
            if (config_values.ContainsKey("filterLangs"))
            {
                // saved configuration
                foreach (string lang in config_values["filterLangs"].Split(';'))
                {
                    if (langs_selected.ContainsKey(lang))
                        langs_selected[lang] = true;
                }
            }
            else
            {
                // default configuration
                foreach (string lang in langs)
                {
                    // initialize dict
                    langs_selected[lang] = true;
                }
                langs_selected["Japanese"] = false;
            }

            if (config_values.ContainsKey("filterMissingExpansions"))
            {
                filter_missing_expansions = false;
                bool.TryParse(config_values["filterMissingExpansions"], out filter_missing_expansions);
            }

            UIThemeSprites.AddScreenBackdrop();
            UIThemePalette theme = UITheme.Current;
            float totalW = UIScaler.GetWidthUnits();

            // Heading
            UIElement ui = new UIElement(Game.QUESTUI);
            ui.SetLocation(10f, 0.65f, totalW - 20f, 2.1f);
            ui.SetText(new StringKey("val", "SELECT", game.gameType.QuestName()), theme.PrimaryInk);
            ui.SetFont(game.gameType.GetHeaderFont());
            ui.SetFontSize(UIScaler.GetLargeFont());
            ui.SetBGColor(Color.clear);

            // Back to menu
            Assets.Scripts.UI.Widgets.UIWidgets.Button(
                1.0f,
                0.7f,
                8.0f,
                1.9f,
                CommonStringKeys.BACK.Translate(),
                delegate { Cancel(); },
                Assets.Scripts.UI.Widgets.UIWidgetButtonStyle.Secondary);

            UIElement toolbarStrip = new UIElement(Game.QUESTUI);
            toolbarStrip.SetLocation(1.0f, 3.05f, totalW - 2.0f, 1.85f);
            toolbarStrip.SetBGColor(theme.Surface);
            new UIElementBorder(toolbarStrip, theme.BorderDefault);

            // Filtered scenario count
            text_number_of_filtered_scenario = new UIElement(Game.QUESTUI);
            text_number_of_filtered_scenario.SetLocation(1.5f, 3.25f, totalW - 18.5f, 1.45f);
            text_number_of_filtered_scenario.SetText(" ", theme.MutedInk);
            text_number_of_filtered_scenario.SetTextAlignment(TextAnchor.MiddleLeft);
            text_number_of_filtered_scenario.SetFont(Game.Get().gameType.GetHeaderFont());
            text_number_of_filtered_scenario.SetFontSize(UIScaler.GetSmallFont());
            text_number_of_filtered_scenario.SetBGColor(Color.clear);

            float btnSize = 1.65f;
            float gap = 0.35f;
            float toolY = 3.15f;
            float sortX = totalW - 1.0f - btnSize;
            float filterX = sortX - gap - btnSize;
            float reloadX = filterX - gap - btnSize;
            float searchW = 9.6f;
            float searchX = reloadX - gap - searchW;

            ui = CreateToolbarIconButton(filterX, toolY, btnSize, "sprites/filter", delegate { FilterPopup(); }, theme);
            ui = CreateToolbarIconButton(reloadX, toolY, btnSize, "sprites/refresh", delegate { game.questsList.UnloadLocalQuests(); ReloadQuestList(); }, theme);

            uiSearchInput = new UIElementSearchBox(Game.QUESTUI);
            uiSearchInput.SetLocation(searchX, toolY, searchW, btnSize);
            uiSearchInput.SetText(searchFilter);
            uiSearchInput.SetSingleLine();
            uiSearchInput.SetPlaceholder(SEARCH_BY_NAME);
            uiSearchInput.SetButton(delegate { PerformSearch(); });
            new UIElementBorder(uiSearchInput, theme.BorderDefault);

            ui = CreateToolbarIconButton(sortX, toolY, btnSize, "sprites/sort", delegate { SortByPopup(); }, theme);

            // Show offline/online button (or info)
            DrawOnlineModeButton();

            if (co_display != null)
                StopCoroutine(co_display);
            co_display = StartCoroutine(DrawQuestList());
        }

        private void RemoteQuestsListDownload_cb(bool is_available)
        {
            DrawOnlineModeButton();
        }

        private void SetOnlineMode(bool go_online)
        {
            if (go_online)
            {
                ValkyrieDebug.Log("INFO: Set online mode for quests");

                game.questsList.SetMode(QuestsManager.QuestListMode.ONLINE);
            }
            else
            {
                ValkyrieDebug.Log("INFO: Set offline mode for quests");
                game.questsList.SetMode(QuestsManager.QuestListMode.LOCAL);
            }

            DrawOnlineModeButton();
            ReloadQuestList();
        }

        // Show button and initialize the popup
        private void FilterPopup()
        {
            if (sortOptionsPopup != null || filtersPopup != null)
                return;

            // popup background
            filtersPopup = new UIElement();
            filtersPopup.SetLocation(UIScaler.GetHCenter(-21), 3, 42, 24);
            filtersPopup.SetBGColor(Color.black);
            new UIElementBorder(filtersPopup);

            // Title
            UIElement ui = new UIElement(filtersPopup.GetTransform());
            ui.SetLocation(11, 2, 20, 3);
            ui.SetText(FILTER_TITLE);
            ui.SetFont(game.gameType.GetHeaderFont());
            ui.SetTextAlignment(TextAnchor.MiddleCenter);
            ui.SetFontSize(UIScaler.GetLargeFont());

            // List of flags
            ui = new UIElement(filtersPopup.GetTransform());
            ui.SetLocation(6, 9, 30, 2);
            ui.SetText(FILTER_SELECT_LANG);
            ui.SetFont(game.gameType.GetHeaderFont());
            ui.SetFontSize(UIScaler.GetMediumFont());

            DrawFlags();

            // Missing expansions checkbox
            filter_missing_expansions_text = new UIElement(filtersPopup.GetTransform());
            filter_missing_expansions_text.SetLocation(2, 15, 38, 2);
            if (filter_missing_expansions)
                filter_missing_expansions_text.SetText(FILTER_MISSING_EXPANSIONS_ON);
            else
                filter_missing_expansions_text.SetText(FILTER_MISSING_EXPANSIONS_OFF);
            filter_missing_expansions_text.SetFont(game.gameType.GetHeaderFont());
            filter_missing_expansions_text.SetFontSize(UIScaler.GetMediumFont());
            filter_missing_expansions_text.SetButton(delegate { SetFilterMissingExpansions(); });

            // OK button closes popup and refresh quest list
            ui = new UIElement(filtersPopup.GetTransform());
            ui.SetLocation(18, 20, 6, 2);
            ui.SetText(CommonStringKeys.OK);
            ui.SetBGColor(new Color(0.03f, 0.0f, 0f));
            ui.SetFont(game.gameType.GetHeaderFont());
            ui.SetFontSize(UIScaler.GetMediumFont());
            ui.SetButton(delegate { filtersPopup.Destroy(); filtersPopup = null; ReloadQuestList(); });
            new UIElementBorder(ui);
        }

        private void SetFilterMissingExpansions()
        {
            // save filter configuration
            game.config.data.Add("UserConfig", "filterMissingExpansions", (!filter_missing_expansions).ToString());
            game.config.Save();

            // update configuration
            if (filter_missing_expansions)
            {
                filter_missing_expansions = false;
                filter_missing_expansions_text.SetText(FILTER_MISSING_EXPANSIONS_OFF);
            }
            else
            {
                filter_missing_expansions = true;
                filter_missing_expansions_text.SetText(FILTER_MISSING_EXPANSIONS_ON);
            }
        }

        private void PerformSearch()
        {
            if (uiSearchInput == null) return;
            string newFilter = uiSearchInput.GetText().Trim();
            if (newFilter.Equals(searchFilter)) return;
            searchFilter = newFilter;
            ReloadQuestList();
        }

        private static UIElement CreateToolbarIconButton(
            float x,
            float y,
            float size,
            string iconResource,
            UnityAction onClick,
            UIThemePalette theme)
        {
            UIElement btn = new UIElement(Game.QUESTUI);
            btn.SetLocation(x, y, size, size);
            btn.SetButton(onClick);
            btn.SetBGColor(theme.Surface);
            new UIElementBorder(btn, theme.BorderDefault);

            Texture2D tex = Resources.Load(iconResource) as Texture2D;
            if (tex != null)
            {
                UIElement icon = new UIElement(Game.QUESTUI, btn.GetTransform());
                icon.SetLocation(0.2f, 0.2f, size - 0.4f, size - 0.4f);
                icon.SetImage(tex);
                icon.SetButton(onClick);
            }
            return btn;
        }

        private void DrawOnlineModeButton()
        {
            bool border = false;

            if (text_connection_status != null)
                text_connection_status.Destroy();

            UIThemePalette theme = UITheme.Current;
            text_connection_status = new UIElement(Game.QUESTUI);

            if (game.questsList.quest_list_mode == QuestsManager.QuestListMode.ERROR_DOWNLOAD)
            {
                text_connection_status.SetText(OFFLINE_DUE_TO_ERROR, theme.DestructiveInk);
            }
            else if (game.questsList.quest_list_mode == QuestsManager.QuestListMode.DOWNLOADING)
            {
                text_connection_status.SetText(DOWNLOAD_ONGOING, theme.PositiveInk);
                game.questsList.Register_cb_download(RemoteQuestsListDownload_cb);
            }
            else if (game.questsList.quest_list_mode == QuestsManager.QuestListMode.ONLINE)
            {
                text_connection_status.SetText(GO_OFFLINE, theme.DestructiveInk);
                text_connection_status.SetButton(delegate { SetOnlineMode(false); });
                border = true;
            }
            else
            {
                text_connection_status.SetText(GO_ONLINE, theme.PositiveInk);
                text_connection_status.SetButton(delegate { SetOnlineMode(true); });
                border = true;
            }

            float btnW = 8.0f;
            text_connection_status.SetLocation(UIScaler.GetWidthUnits() - btnW - 1.0f, 0.7f, btnW, 1.9f);
            text_connection_status.SetFont(game.gameType.GetHeaderFont());
            text_connection_status.SetFontSize(UIScaler.GetSmallFont());
            text_connection_status.SetTextAlignment(TextAnchor.MiddleCenter);
            if (border)
            {
                var img = text_connection_status.GetRectTransform().GetComponent<UnityEngine.UI.Image>();
                if (img != null)
                {
                    img.sprite = UIThemeSprites.GetButtonSprite();
                    img.type = UnityEngine.UI.Image.Type.Sliced;
                    img.pixelsPerUnitMultiplier = 1.6f;
                    img.color = game.questsList.quest_list_mode == QuestsManager.QuestListMode.ONLINE
                        ? new Color(0.95f, 0.56f, 0.56f, 1f)
                        : Color.white;
                }
            }
            else
            {
                text_connection_status.SetBGColor(Color.clear);
            }
        }

        private void DrawFlags()
        {
            int flagCount = langs_selected.Count;
            const float flag_size = 1.7f;
            const float flag_spacing = 0.3f;
            float totalFlagsWidth = flagCount * flag_size + (flagCount - 1) * flag_spacing;
            float popupWidth = 42f;
            float x_offset = (popupWidth - totalFlagsWidth) / 2f;
            float y_offset = 11f;

            foreach (KeyValuePair<string, bool> k in langs_selected)
            {
                string lang = k.Key;
                bool activated = k.Value;

                UIElement ui = new UIElement(filtersPopup.GetTransform());
                Texture2D flagTex = Resources.Load("sprites/flags/" + lang) as Texture2D;
                ui.SetLocation(x_offset, y_offset, flag_size, flag_size);
                ui.SetImage(flagTex);
                ui.SetButton(delegate { SetFilterLang(lang); });

                if (!activated)
                {
                    ui = new UIElement(filtersPopup.GetTransform());
                    ui.SetLocation(x_offset, y_offset, flag_size, flag_size);
                    ui.SetBGColor(new Color(0, 0, 0, 0.8f));
                    ui.SetButton(delegate { SetFilterLang(lang); });
                }

                x_offset += flag_size + flag_spacing;
            }
        }

        public void DrawPicture(Texture2D texture, UIElement ui_picture_shadow)
        {
            float width_heigth = ui_picture_shadow.GetRectTransform().rect.width / UIScaler.GetPixelsPerUnit();

            // draw picture shadow
            ui_picture_shadow.SetImage(picture_shadow);

            // draw image
            UIElement picture = new UIElement(Game.QUESTLIST, ui_picture_shadow.GetTransform());
            picture.SetLocation(0.30f, 0.30f, width_heigth - 0.6f, width_heigth - 0.6f);
            picture.SetBGColor(Color.clear);
            picture.SetImage(texture);

            // draw pin
            const float pin_width = 1.4f;
            const float pin_height = 1.6f;
            UIElement pin = new UIElement(Game.QUESTLIST, picture.GetTransform());
            pin.SetLocation((width_heigth / 2f) - (pin_width / 1.5f), (-pin_height / 2f), pin_width, pin_height);
            pin.SetBGColor(Color.clear);
            pin.SetImage(picture_pin);
        }


        private void SetFilterLang(string lang)
        {
            // update configuration
            langs_selected[lang] = !langs_selected[lang];

            // count active langs
            string list_langs = "";
            foreach (KeyValuePair<string, bool> ls in langs_selected)
            {
                if (ls.Value) list_langs += ls.Key + ";";
            }

            // ignore last flag deactivation
            if (list_langs.Length == 0)
            {
                langs_selected[lang] = !langs_selected[lang];
                return;
            }

            // save filter configuration
            list_langs = list_langs.Substring(0, list_langs.Length - 1);
            game.config.data.Add("UserConfig", "filterLangs", list_langs);
            game.config.Save();

            // lazy : display new flag on top
            DrawFlags();
        }

        // Initialize the popup
        private void SortByPopup()
        {
            if (sortOptionsPopup != null || filtersPopup != null)
                return;

            // popup background
            sortOptionsPopup = new UIElement();
            sortOptionsPopup.SetLocation(UIScaler.GetHCenter(-21), 3, 42, 24);
            sortOptionsPopup.SetBGColor(Color.black);
            new UIElementBorder(sortOptionsPopup);

            // Title
            UIElement ui = new UIElement(sortOptionsPopup.GetTransform());
            ui.SetLocation(11, 1.5f, 20, 3);
            ui.SetText(SORT_TITLE);
            ui.SetFont(game.gameType.GetHeaderFont());
            ui.SetTextAlignment(TextAnchor.MiddleCenter);
            ui.SetFontSize(UIScaler.GetLargeFont());

            // Show sort options
            ui = new UIElement(sortOptionsPopup.GetTransform());
            ui.SetLocation(6, 6, 30, 2);
            ui.SetText(SORT_SELECT_CRITERIA);
            ui.SetFont(game.gameType.GetHeaderFont());
            ui.SetTextAlignment(TextAnchor.MiddleCenter);
            ui.SetFontSize(UIScaler.GetMediumFont());

            DrawSortCriteriaButtons();

            // Show sort options
            ui = new UIElement(sortOptionsPopup.GetTransform());
            ui.SetLocation(6, 14, 30, 2);
            ui.SetText(SORT_SELECT_ORDER);
            ui.SetFont(game.gameType.GetHeaderFont());
            ui.SetTextAlignment(TextAnchor.MiddleCenter);
            ui.SetFontSize(UIScaler.GetMediumFont());

            DrawSortOrderButtons();

            // OK button closes popup and refresh quest list
            ui = new UIElement(sortOptionsPopup.GetTransform());
            ui.SetLocation(18, 21, 6, 2);
            ui.SetText(CommonStringKeys.OK);
            ui.SetBGColor(new Color(0.03f, 0.0f, 0f));
            ui.SetFont(game.gameType.GetHeaderFont());
            ui.SetFontSize(UIScaler.GetMediumFont());
            ui.SetButton(delegate { sortOptionsPopup.Destroy(); sortOptionsPopup = null; ReloadQuestList(); });
            new UIElementBorder(ui);
        }


        private void DrawSortCriteriaButtons()
        {
            const float button_size = 9f;
            const float space_between_buttons = 0.8f;
            float x_offset = 1.5f;
            float y_offset = 8.2f;
            int font_size_sort_buttons = (int)(UIScaler.GetMediumFont() * 0.95f);

            // sort type
            UIElement ui = null;

            Color button_color = Color.grey;

            foreach (SortOption s in sort_options_offline)
            {
                button_color = Color.grey;
                if (s.name == sort_criteria)
                    button_color = Color.white;

                // local var required as button is called later with this value
                string local_name = s.name;

                ui = new UIElement(sortOptionsPopup.GetTransform());
                ui.SetLocation(x_offset, y_offset, button_size, 2f);
                ui.SetText(s.button_text, button_color);
                ui.SetFont(Game.Get().gameType.GetHeaderFont());
                ui.SetFontSize(UIScaler.GetMediumFont());
                ui.SetButton(delegate { SetSort(local_name); });
                new UIElementBorder(ui, button_color);

                x_offset += button_size + space_between_buttons;
            }

            y_offset += 2.5f;
            x_offset = 1.5f;

            foreach (SortOption s in sort_options_online)
            {
                button_color = Color.grey;
                if (s.name == sort_criteria)
                    button_color = Color.white;
                if (game.questsList.quest_list_mode != QuestsManager.QuestListMode.ONLINE)
                    button_color = Color.red;

                // local var required as button is called later with this value
                string local_name = s.name;

                ui = new UIElement(sortOptionsPopup.GetTransform());
                ui.SetLocation(x_offset, y_offset, button_size, 2f);
                ui.SetText(s.button_text, button_color);
                ui.SetFont(Game.Get().gameType.GetHeaderFont());
                ui.SetFontSize(font_size_sort_buttons);
                if (game.questsList.quest_list_mode == QuestsManager.QuestListMode.ONLINE)
                    ui.SetButton(delegate { SetSort(local_name); });
                new UIElementBorder(ui, button_color);

                x_offset += button_size + space_between_buttons;
            }
        }


        private void DrawSortOrderButtons()
        {
            const float button_size = 9f;
            const float space_between_buttons = 1f;
            float x_offset = 12f;
            float y_offset = 16f;
            Color ascending_color = Color.white;
            Color descending_color = Color.white;
            int font_size_sort_order_buttons = (int)(UIScaler.GetMediumFont() * 0.95f);

            if (sort_order == "ascending")
                descending_color = Color.grey;
            else
                ascending_color = Color.grey;

            // sort order
            UIElement ui = new UIElement(sortOptionsPopup.GetTransform());
            ui.SetLocation(x_offset, y_offset, button_size, 2f);
            ui.SetText(SORT_ASCENDING, ascending_color);
            ui.SetFont(Game.Get().gameType.GetHeaderFont());
            ui.SetFontSize(font_size_sort_order_buttons);
            ui.SetButton(delegate { sort_order = "ascending"; DrawSortOrderButtons(); SetSort(sort_criteria); });
            new UIElementBorder(ui, ascending_color);

            x_offset += button_size + space_between_buttons;

            ui = new UIElement(sortOptionsPopup.GetTransform());
            ui.SetLocation(x_offset, y_offset, button_size, 2f);
            ui.SetText(SORT_DESCENDING, descending_color);
            ui.SetFont(Game.Get().gameType.GetHeaderFont());
            ui.SetFontSize(font_size_sort_order_buttons);
            ui.SetButton(delegate { sort_order = "descending"; DrawSortOrderButtons(); SetSort(sort_criteria); });
            new UIElementBorder(ui, descending_color);
        }

        private float DrawSortInfo(string key, float offset)
        {
            switch (sort_criteria)
            {
                case "author":
                    string current_author = game.questsList.GetQuestData(key).GetShortAuthor();
                    if (current_author != last_author)
                    {
                        UIElement ui = new UIElement(Game.QUESTLIST, scrollArea.GetScrollTransform());
                        ui.SetLocation(1f, offset + 0.4f, UIScaler.GetWidthUnits() - 5f, 2f);
                        ui.SetText(current_author, UITheme.Current.PrimaryInk);
                        ui.SetTextAlignment(TextAnchor.MiddleLeft);
                        ui.SetFont(game.gameType.GetHeaderFont());
                        if (game.gameType.TypeName() == "D2E")
                            ui.SetFontSize((int)(UIScaler.GetMediumFont() * 0.9f));
                        if (game.gameType.TypeName() == "MoM")
                            ui.SetFontSize(UIScaler.GetMediumFont());
                        ui.SetBGColor(Color.grey);
                        last_author = current_author;
                        offset += 2.7f;
                    }
                    break;

                case "date":
                    DateTime currentQuestDate = game.questsList.GetQuestData(key).latest_update;
                    float nb_days_since_update = (DateTime.Today - currentQuestDate).Days;
                    StringKey current_update_information = null;

                    foreach (KeyValuePair<float, StringKey> duration_text in nbDays_durationText)
                    {
                        if (nb_days_since_update < duration_text.Key)
                        {
                            current_update_information = duration_text.Value;
                            break;
                        }
                    }

                    if (current_update_information != last_update_info)
                    {
                        UIThemePalette theme = UITheme.Current;
                        UIElement ui = new UIElement(Game.QUESTLIST, scrollArea.GetScrollTransform());
                        ui.SetLocation(0.4f, offset + 0.4f, UIScaler.GetWidthUnits() - 3.8f, 2f);
                        bool isMom = theme.Name == "MoM";
                        Color ink = isMom ? new Color(0.14f, 0.09f, 0.05f, 1f) : theme.Accent;
                        ui.SetText("  " + current_update_information.Translate().ToUpperInvariant(), ink);
                        ui.SetTextAlignment(TextAnchor.MiddleLeft);
                        ui.SetFont(Game.Get().gameType.GetHeaderFont());
                        ui.SetFontSize(UIScaler.GetSmallFont());
                        var hdrImg = ui.GetRectTransform().GetComponent<UnityEngine.UI.Image>();
                        if (hdrImg != null)
                        {
                            hdrImg.sprite = isMom
                                ? Assets.Scripts.UI.Widgets.UIWidgetSprites.GetParchmentPlaque(withRivets: true)
                                : UIThemeSprites.GetButtonSprite();
                            hdrImg.type = UnityEngine.UI.Image.Type.Sliced;
                            hdrImg.pixelsPerUnitMultiplier = isMom ? 1.4f : 1.6f;
                            hdrImg.color = Color.white;
                        }
                        last_update_info = current_update_information;
                        offset += 2.6f;
                    }
                    break;

                default:
                    break;
            }

            return offset;
        }

        public void SetSort(string sort_selected_option)
        {
            if (game.questsList.quest_list_mode == QuestsManager.QuestListMode.ONLINE)
            {
                // save sort configuration
                game.config.data.Add("UserConfig", "sortCriteria", sort_selected_option);
                game.config.data.Add("UserConfig", "sortOrder", sort_order);
                game.config.Save();
            }
            else
            {
                // save sort configuration
                game.config.data.Add("UserConfig", "offlineSortCriteria", sort_selected_option);
                game.config.data.Add("UserConfig", "offlineSortOrder", sort_order);
                game.config.Save();
            }

            // apply sort configuration
            sort_criteria = sort_selected_option;

            questList = Game.Get().questsList.GetList(sort_selected_option);
            if (sort_order == "descending")
                questList.Reverse();

            // update sort popup
            DrawSortCriteriaButtons();
        }

        public void GetQuestList()
        {
            // Get all user configuration
            Dictionary<string, string> config_values = game.config.data.Get("UserConfig");

            // check if connected on internet, and display scenario list accordingly (local or online)
            if (game.questsList.quest_list_mode == QuestsManager.QuestListMode.ONLINE)
            {
                if (config_values.ContainsKey("sortCriteria"))
                {
                    sort_criteria = config_values["sortCriteria"];
                }
                else
                {
                    sort_criteria = "rating";
                }

                if (config_values.ContainsKey("sortOrder"))
                {
                    sort_order = config_values["sortOrder"];
                }
                else
                {
                    sort_order = "descending";
                }
            }
            else
            {
                // check offline sort option is available
                if (config_values.ContainsKey("offlineSortCriteria"))
                {
                    sort_criteria = config_values["offlineSortCriteria"];
                }
                else
                {
                    sort_criteria = "name";
                }

                if (config_values.ContainsKey("offlineSortOrder"))
                {
                    sort_order = config_values["offlineSortOrder"];
                }
                else
                {
                    sort_order = "descending";
                }
            }

            // Get sorted list
            game.questsList.SortQuests();
            questList = game.questsList.GetList(sort_criteria);
            if (sort_order == "descending")
                questList.Reverse();
        }

        public void ReloadQuestList()
        {
            CleanQuestList();

            co_display = StartCoroutine(DrawQuestList());
        }

    Dictionary<string, UIElement> questActionButtons = new Dictionary<string, UIElement>();

    public void CleanQuestList()
    {
        // Clean up everything marked as 'questlist'
        foreach (GameObject go in GameObject.FindGameObjectsWithTag(Game.QUESTLIST))
            Destroy(go);

        if (ContentData.textureCache != null && game != null && game.cd != null && game.cd.allPacks != null)
        {
            foreach (ContentPack pack in game.cd.allPacks)
            {
                if (!string.IsNullOrEmpty(pack.icon) && ContentData.textureCache.ContainsKey(pack.icon))
                {
                    Texture2D tex = ContentData.textureCache[pack.icon];
                    ContentData.textureCache.Remove(pack.icon);
                    if (tex != null)
                    {
                        Destroy(tex);
                    }
                }
            }
        }

        scrollArea = null;
        questActionButtons.Clear();

        // quest images
        images_list.Clear();

        if (co_display != null)
            StopCoroutine(co_display);
    }

        // check if the quest proposes at least one selected language
        public bool HasSelectedLanguage(QuestData.Quest q)
        {
            foreach (KeyValuePair<string, bool> lang in langs_selected)
            {
                // check if lang is selected in filters
                if (!lang.Value)
                    continue;

                if (game.questsList.quest_list_mode != QuestsManager.QuestListMode.ONLINE)
                {
                    // check list of languages when offline
                    if (q.localizationDict == null)
                    {
                        Debug.Log("WARNING: Scenario " + q.package_url + " does not have dictionary, this should not happen");
                        return false;
                    }
                    if (q.localizationDict.SerializeMultiple() == null)
                    {
                        Debug.Log("WARNING: Scenario " + q.package_url + " does not have any languages, this should not happen");
                        return false;
                    }

                    if (q.localizationDict.SerializeMultiple().ContainsKey(lang.Key))
                    {
                        return true;
                    }

                }
                else
                {
                    // check list of languages when online
                    if (q == null || (q != null && q.languages_name != null && q.languages_name.Count <= 0))
                    {
                        Debug.Log("WARNING: Scenario " + q.package_url + " does not have a name, this should not happen");
                        return false;
                    }

                    if (q.languages_name.ContainsKey(lang.Key))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
