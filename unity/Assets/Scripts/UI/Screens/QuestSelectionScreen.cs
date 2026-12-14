using System;
using System.Collections;
using System.Collections.Generic;
using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;
using ValkyrieTools;

namespace Assets.Scripts.UI.Screens
{
    // Class for quest selection window
    public partial class QuestSelectionScreen : MonoBehaviour, IContentImageToolkitDrawer
    {
        List<string> questList = null;

        private VisualElement root = null;
        private Label text_number_of_filtered_scenario = null;
        private Label loadingLabel = null;
        private Button onlineModeBtn = null;
        private ScrollView scrollArea = null;
        private TextField searchField = null;
        private bool popupOpen = false;

        ImgAsyncLoader images_list = null;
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

        // filters
        string[] langs = (string[])ValkyrieConstants.SupportedLanguages.Clone();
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
        Texture2D picture_shadow = null;
        Texture2D picture_pin = null;

        // Search
        string searchFilter = "";

        public void Start()
        {
            game = Game.Get();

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

            images_list = new ImgAsyncLoader(this);

            picture_shadow = Resources.Load("sprites/scenario_list/picture_shadow") as Texture2D;
            picture_pin = Resources.Load("sprites/scenario_list/picture_pin") as Texture2D;

            Show();
        }

        public void Show()
        {
            searchFilter = "";
            popupOpen = false;

            foreach (GameObject go in GameObject.FindGameObjectsWithTag(Game.DIALOG))
                Destroy(go);

            foreach (GameObject go in GameObject.FindGameObjectsWithTag(Game.QUESTUI))
                Destroy(go);

            Dictionary<string, string> config_values = game.config.data.Get("UserConfig");

            langs_selected = new Dictionary<string, bool>();
            foreach (string lang in langs)
            {
                langs_selected.Add(lang, false);
            }

            if (config_values.ContainsKey("filterLangs"))
            {
                foreach (string lang in config_values["filterLangs"].Split(';'))
                {
                    if (langs_selected.ContainsKey(lang))
                        langs_selected[lang] = true;
                }
            }
            else
            {
                foreach (string lang in langs)
                {
                    langs_selected[lang] = true;
                }
                langs_selected["Japanese"] = false;
            }

            if (config_values.ContainsKey("filterMissingExpansions"))
            {
                filter_missing_expansions = false;
                bool.TryParse(config_values["filterMissingExpansions"], out filter_missing_expansions);
            }

            UIDocumentHost.ClearModals();
            root = UIDocumentHost.MountScreen("UI/QuestSelectionScreen");
            if (root == null) return;

            Image bgImage = root.Q<Image>("BgImage");
            Texture2D bgTex = Resources.Load($"sprites/GameBackground{game.gameType.TypeName()}") as Texture2D;
            if (bgImage != null && bgTex != null)
            {
                bgImage.image = bgTex;
                bgImage.scaleMode = ScaleMode.ScaleAndCrop;
            }

            Label titleLabel = root.Q<Label>("TitleLabel");
            if (titleLabel != null)
            {
                titleLabel.text = new StringKey("val", "SELECT", game.gameType.QuestName()).Translate();
            }

            Button backBtn = root.Q<Button>("BackBtn");
            if (backBtn != null)
            {
                backBtn.text = CommonStringKeys.BACK.Translate();
                backBtn.clicked += Cancel;
            }

            onlineModeBtn = root.Q<Button>("OnlineModeBtn");
            text_number_of_filtered_scenario = root.Q<Label>("FilteredCountLabel");
            loadingLabel = root.Q<Label>("LoadingLabel");
            if (loadingLabel != null)
            {
                loadingLabel.text = CommonStringKeys.LOADINGSCENARIOS.Translate();
            }
            scrollArea = root.Q<ScrollView>("QuestsScroll");

            searchField = root.Q<TextField>("SearchField");
            if (searchField != null)
            {
                searchField.SetValueWithoutNotify(searchFilter);
                searchField.RegisterValueChangedCallback(evt =>
                {
                    string next = (evt.newValue ?? "").Trim();
                    if (!next.Equals(searchFilter))
                    {
                        searchFilter = next;
                        ReloadQuestList();
                    }
                });
            }

            ConfigureIconButton(root.Q<Button>("FilterBtn"), "sprites/filter", FilterPopup);
            ConfigureIconButton(root.Q<Button>("ReloadBtn"), "sprites/refresh", () =>
            {
                game.questsList.UnloadLocalQuests();
                ReloadQuestList();
            });
            ConfigureIconButton(root.Q<Button>("SortBtn"), "sprites/sort", SortByPopup);

            DrawOnlineModeButton();

            if (co_display != null)
                StopCoroutine(co_display);
            co_display = StartCoroutine(DrawQuestList());
        }

        private static void ConfigureIconButton(Button btn, string iconResource, Action onClick)
        {
            if (btn == null) return;
            Texture2D tex = Resources.Load(iconResource) as Texture2D;
            if (tex != null)
            {
                Image icon = new Image();
                icon.image = tex;
                icon.scaleMode = ScaleMode.ScaleToFit;
                icon.AddToClassList("valk-qsel-icon-img");
                btn.Add(icon);
            }
            btn.clicked += onClick;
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

        private void FilterPopup()
        {
            if (popupOpen) return;
            popupOpen = true;

            UIDocumentHost.ClearModals();
            VisualElement modalLayer = UIDocumentHost.GetModalLayer();
            if (modalLayer == null) return;

            VisualElement overlay = new VisualElement();
            overlay.AddToClassList("valk-modal-backdrop");
            modalLayer.Add(overlay);

            VisualElement panel = new VisualElement();
            panel.AddToClassList("valk-panel");
            panel.AddToClassList("valk-qsel-popup");
            UIDocumentHost.ApplyThemeClasses(panel);
            overlay.Add(panel);

            Label title = new Label(FILTER_TITLE.Translate());
            title.AddToClassList("valk-title");
            panel.Add(title);

            Label langLabel = new Label(FILTER_SELECT_LANG.Translate());
            langLabel.AddToClassList("valk-qsel-popup-section");
            panel.Add(langLabel);

            VisualElement flagsContainer = new VisualElement();
            flagsContainer.AddToClassList("valk-qsel-popup-flags");
            panel.Add(flagsContainer);
            DrawFlags(flagsContainer);

            Button missingBtn = new Button();
            missingBtn.AddToClassList("valk-btn");
            missingBtn.text = (filter_missing_expansions ? FILTER_MISSING_EXPANSIONS_ON : FILTER_MISSING_EXPANSIONS_OFF).Translate();
            missingBtn.clicked += () =>
            {
                SetFilterMissingExpansions(missingBtn);
            };
            panel.Add(missingBtn);

            VisualElement footer = new VisualElement();
            footer.AddToClassList("valk-footer");
            panel.Add(footer);

            Button okBtn = new Button(() =>
            {
                UIDocumentHost.ClearModals();
                popupOpen = false;
                ReloadQuestList();
            });
            okBtn.text = CommonStringKeys.OK.Translate();
            okBtn.AddToClassList("valk-btn");
            okBtn.AddToClassList("valk-btn-primary");
            footer.Add(okBtn);
        }

        private void SetFilterMissingExpansions(Button btn)
        {
            game.config.data.Add("UserConfig", "filterMissingExpansions", (!filter_missing_expansions).ToString());
            game.config.Save();

            filter_missing_expansions = !filter_missing_expansions;
            btn.text = (filter_missing_expansions ? FILTER_MISSING_EXPANSIONS_ON : FILTER_MISSING_EXPANSIONS_OFF).Translate();
        }

        private void DrawOnlineModeButton()
        {
            if (onlineModeBtn == null) return;

            onlineModeBtn.clicked -= OnGoOfflineClicked;
            onlineModeBtn.clicked -= OnGoOnlineClicked;
            onlineModeBtn.RemoveFromClassList("valk-btn-danger");
            onlineModeBtn.RemoveFromClassList("valk-btn-start");
            onlineModeBtn.SetEnabled(true);

            if (game.questsList.quest_list_mode == QuestsManager.QuestListMode.ERROR_DOWNLOAD)
            {
                onlineModeBtn.text = OFFLINE_DUE_TO_ERROR.Translate();
                onlineModeBtn.AddToClassList("valk-btn-danger");
                onlineModeBtn.SetEnabled(false);
            }
            else if (game.questsList.quest_list_mode == QuestsManager.QuestListMode.DOWNLOADING)
            {
                onlineModeBtn.text = DOWNLOAD_ONGOING.Translate();
                onlineModeBtn.SetEnabled(false);
                game.questsList.Register_cb_download(RemoteQuestsListDownload_cb);
            }
            else if (game.questsList.quest_list_mode == QuestsManager.QuestListMode.ONLINE)
            {
                onlineModeBtn.text = GO_OFFLINE.Translate();
                onlineModeBtn.AddToClassList("valk-btn-danger");
                onlineModeBtn.clicked += OnGoOfflineClicked;
            }
            else
            {
                onlineModeBtn.text = GO_ONLINE.Translate();
                onlineModeBtn.AddToClassList("valk-btn-start");
                onlineModeBtn.clicked += OnGoOnlineClicked;
            }
        }

        private void OnGoOfflineClicked() => SetOnlineMode(false);
        private void OnGoOnlineClicked() => SetOnlineMode(true);

        private void DrawFlags(VisualElement flagsContainer)
        {
            if (flagsContainer == null) return;
            flagsContainer.Clear();

            foreach (KeyValuePair<string, bool> k in langs_selected)
            {
                string lang = k.Key;
                bool activated = k.Value;

                Button flagBtn = new Button(() => SetFilterLang(lang, flagsContainer));
                flagBtn.AddToClassList("valk-qsel-popup-flag-btn");
                if (!activated)
                {
                    flagBtn.AddToClassList("valk-qsel-popup-flag-btn--off");
                }

                Texture2D flagTex = Resources.Load("sprites/flags/" + lang) as Texture2D;
                if (flagTex != null)
                {
                    Image img = new Image();
                    img.image = flagTex;
                    img.scaleMode = ScaleMode.ScaleToFit;
                    img.AddToClassList("valk-qsel-icon-img");
                    flagBtn.Add(img);
                }

                flagsContainer.Add(flagBtn);
            }
        }

        public void DrawPicture(Texture2D texture, VisualElement target)
        {
            if (target == null) return;
            target.Clear();

            if (picture_shadow != null)
            {
                Image shadow = new Image();
                shadow.image = picture_shadow;
                shadow.scaleMode = ScaleMode.StretchToFill;
                shadow.AddToClassList("valk-download-thumb-shadow");
                target.Add(shadow);
            }

            Image pic = new Image();
            pic.image = texture != null ? texture : images_list.GetTexture(null);
            pic.scaleMode = ScaleMode.ScaleToFit;
            pic.AddToClassList("valk-download-thumb-img");
            target.Add(pic);

            if (picture_pin != null)
            {
                Image pin = new Image();
                pin.image = picture_pin;
                pin.scaleMode = ScaleMode.ScaleToFit;
                pin.AddToClassList("valk-download-thumb-pin");
                target.Add(pin);
            }
        }

        private void SetFilterLang(string lang, VisualElement flagsContainer)
        {
            langs_selected[lang] = !langs_selected[lang];

            string list_langs = "";
            foreach (KeyValuePair<string, bool> ls in langs_selected)
            {
                if (ls.Value) list_langs += ls.Key + ";";
            }

            if (list_langs.Length == 0)
            {
                langs_selected[lang] = !langs_selected[lang];
                return;
            }

            list_langs = list_langs.Substring(0, list_langs.Length - 1);
            game.config.data.Add("UserConfig", "filterLangs", list_langs);
            game.config.Save();

            DrawFlags(flagsContainer);
        }

        private void SortByPopup()
        {
            if (popupOpen) return;
            popupOpen = true;

            UIDocumentHost.ClearModals();
            VisualElement modalLayer = UIDocumentHost.GetModalLayer();
            if (modalLayer == null) return;

            VisualElement overlay = new VisualElement();
            overlay.AddToClassList("valk-modal-backdrop");
            modalLayer.Add(overlay);

            VisualElement panel = new VisualElement();
            panel.AddToClassList("valk-panel");
            panel.AddToClassList("valk-qsel-popup");
            UIDocumentHost.ApplyThemeClasses(panel);
            overlay.Add(panel);

            Label title = new Label(SORT_TITLE.Translate());
            title.AddToClassList("valk-title");
            panel.Add(title);

            Label critLabel = new Label(SORT_SELECT_CRITERIA.Translate());
            critLabel.AddToClassList("valk-qsel-popup-section");
            panel.Add(critLabel);

            VisualElement criteriaGrid = new VisualElement();
            criteriaGrid.AddToClassList("valk-qsel-sort-grid");
            panel.Add(criteriaGrid);

            Label orderLabel = new Label(SORT_SELECT_ORDER.Translate());
            orderLabel.AddToClassList("valk-qsel-popup-section");
            panel.Add(orderLabel);

            VisualElement orderGrid = new VisualElement();
            orderGrid.AddToClassList("valk-qsel-sort-grid");
            panel.Add(orderGrid);

            DrawSortCriteriaButtons(criteriaGrid);
            DrawSortOrderButtons(orderGrid, criteriaGrid);

            VisualElement footer = new VisualElement();
            footer.AddToClassList("valk-footer");
            panel.Add(footer);

            Button okBtn = new Button(() =>
            {
                UIDocumentHost.ClearModals();
                popupOpen = false;
                ReloadQuestList();
            });
            okBtn.text = CommonStringKeys.OK.Translate();
            okBtn.AddToClassList("valk-btn");
            okBtn.AddToClassList("valk-btn-primary");
            footer.Add(okBtn);
        }

        private void DrawSortCriteriaButtons(VisualElement criteriaGrid)
        {
            if (criteriaGrid == null) return;
            criteriaGrid.Clear();

            foreach (SortOption s in sort_options_offline)
            {
                string local_name = s.name;
                Button btn = new Button(() => SetSort(local_name, criteriaGrid));
                btn.text = s.button_text.Translate();
                btn.AddToClassList("valk-btn");
                btn.AddToClassList("valk-qsel-sort-btn");
                if (s.name == sort_criteria) btn.AddToClassList("valk-qsel-sort-btn--active");
                criteriaGrid.Add(btn);
            }

            bool isOnline = game.questsList.quest_list_mode == QuestsManager.QuestListMode.ONLINE;
            foreach (SortOption s in sort_options_online)
            {
                string local_name = s.name;
                Button btn = new Button(() => SetSort(local_name, criteriaGrid));
                btn.text = s.button_text.Translate();
                btn.AddToClassList("valk-btn");
                btn.AddToClassList("valk-qsel-sort-btn");
                if (s.name == sort_criteria) btn.AddToClassList("valk-qsel-sort-btn--active");
                btn.SetEnabled(isOnline);
                criteriaGrid.Add(btn);
            }
        }

        private void DrawSortOrderButtons(VisualElement orderGrid, VisualElement criteriaGrid)
        {
            if (orderGrid == null) return;
            orderGrid.Clear();

            Button ascBtn = new Button(() =>
            {
                sort_order = "ascending";
                DrawSortOrderButtons(orderGrid, criteriaGrid);
                SetSort(sort_criteria, criteriaGrid);
            });
            ascBtn.text = SORT_ASCENDING.Translate();
            ascBtn.AddToClassList("valk-btn");
            ascBtn.AddToClassList("valk-qsel-sort-btn");
            if (sort_order == "ascending") ascBtn.AddToClassList("valk-qsel-sort-btn--active");
            orderGrid.Add(ascBtn);

            Button descBtn = new Button(() =>
            {
                sort_order = "descending";
                DrawSortOrderButtons(orderGrid, criteriaGrid);
                SetSort(sort_criteria, criteriaGrid);
            });
            descBtn.text = SORT_DESCENDING.Translate();
            descBtn.AddToClassList("valk-btn");
            descBtn.AddToClassList("valk-qsel-sort-btn");
            if (sort_order != "ascending") descBtn.AddToClassList("valk-qsel-sort-btn--active");
            orderGrid.Add(descBtn);
        }

        private void DrawSortInfo(string key)
        {
            if (scrollArea == null) return;

            switch (sort_criteria)
            {
                case "author":
                    string current_author = game.questsList.GetQuestData(key).GetShortAuthor();
                    if (current_author != last_author)
                    {
                        Label hdr = new Label(current_author);
                        hdr.AddToClassList("valk-qsel-group-header");
                        scrollArea.Add(hdr);
                        last_author = current_author;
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

                    if (current_update_information != null && current_update_information != last_update_info)
                    {
                        Label hdr = new Label(current_update_information.Translate().ToUpperInvariant());
                        hdr.AddToClassList("valk-qsel-group-header");
                        scrollArea.Add(hdr);
                        last_update_info = current_update_information;
                    }
                    break;
            }
        }

        public void SetSort(string sort_selected_option, VisualElement criteriaGrid = null)
        {
            if (game.questsList.quest_list_mode == QuestsManager.QuestListMode.ONLINE)
            {
                game.config.data.Add("UserConfig", "sortCriteria", sort_selected_option);
                game.config.data.Add("UserConfig", "sortOrder", sort_order);
                game.config.Save();
            }
            else
            {
                game.config.data.Add("UserConfig", "offlineSortCriteria", sort_selected_option);
                game.config.data.Add("UserConfig", "offlineSortOrder", sort_order);
                game.config.Save();
            }

            sort_criteria = sort_selected_option;

            questList = Game.Get().questsList.GetList(sort_selected_option);
            if (sort_order == "descending")
                questList.Reverse();

            if (criteriaGrid != null)
            {
                DrawSortCriteriaButtons(criteriaGrid);
            }
        }

        public void GetQuestList()
        {
            Dictionary<string, string> config_values = game.config.data.Get("UserConfig");

            if (game.questsList.quest_list_mode == QuestsManager.QuestListMode.ONLINE)
            {
                sort_criteria = config_values.ContainsKey("sortCriteria") ? config_values["sortCriteria"] : "rating";
                sort_order = config_values.ContainsKey("sortOrder") ? config_values["sortOrder"] : "descending";
            }
            else
            {
                sort_criteria = config_values.ContainsKey("offlineSortCriteria") ? config_values["offlineSortCriteria"] : "name";
                sort_order = config_values.ContainsKey("offlineSortOrder") ? config_values["offlineSortOrder"] : "descending";
            }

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

        Dictionary<string, Button> questActionButtons = new Dictionary<string, Button>();

        public void CleanQuestList()
        {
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

            if (scrollArea != null)
            {
                scrollArea.Clear();
            }
            questActionButtons.Clear();
            images_list.Clear();

            if (co_display != null)
                StopCoroutine(co_display);
        }

        public bool HasSelectedLanguage(QuestData.Quest q)
        {
            foreach (KeyValuePair<string, bool> lang in langs_selected)
            {
                if (!lang.Value)
                    continue;

                if (game.questsList.quest_list_mode != QuestsManager.QuestListMode.ONLINE)
                {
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
