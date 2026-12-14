using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;
using ValkyrieTools;

namespace Assets.Scripts.UI.Screens
{
    public partial class QuestSelectionScreen : MonoBehaviour, IContentImageToolkitDrawer
    {
        public IEnumerator DrawQuestList()
        {
            if (loadingLabel != null)
            {
                loadingLabel.style.display = DisplayStyle.Flex;
            }
            if (scrollArea != null)
            {
                scrollArea.style.display = DisplayStyle.None;
                scrollArea.Clear();
            }

            last_author = "";
            last_update_info = null;

            while (game.questsList.quest_list_mode == QuestsManager.QuestListMode.DOWNLOADING)
            {
                yield return null;
            }

            if (game.questsList.quest_list_mode != QuestsManager.QuestListMode.ONLINE)
            {
                yield return StartCoroutine(game.questsList.WaitForQuestsLoad());
            }

            GetQuestList();

            yield return StartCoroutine(DrawListItems());

            if (loadingLabel != null)
            {
                loadingLabel.style.display = DisplayStyle.None;
            }
            if (scrollArea != null)
            {
                scrollArea.style.display = DisplayStyle.Flex;
            }
        }

        private IEnumerator DrawListItems()
        {
            if (scrollArea == null) yield break;

            int nb_filtered_out_quest = 0;
            int nb_invalid_quest = 0;
            int total_scenarios = questList.Count;

            System.Diagnostics.Stopwatch stopwatch = new System.Diagnostics.Stopwatch();
            stopwatch.Start();

            foreach (string key in questList)
            {
                QuestData.Quest q = game.questsList.GetQuestData(key);

                if (!q.valid)
                {
                    ValkyrieDebug.Log("WARNING: Scenario " + key + " is not valid, skipping it");
                    nb_invalid_quest++;
                    continue;
                }

                if (!HasSelectedLanguage(q))
                {
                    nb_filtered_out_quest++;
                    continue;
                }

                if (filter_missing_expansions && q.GetMissingPacks(game.cd.GetLoadedPackIDs()).Count != 0)
                {
                    nb_filtered_out_quest++;
                    continue;
                }

                if (!searchFilter.Equals(""))
                {
                    QuestGetTranslations(q, out string name_t, out _);
                    if (!name_t.ToLower().Contains(searchFilter.ToLower()))
                    {
                        nb_filtered_out_quest++;
                        continue;
                    }
                }

                try
                {
                    string filename = key.ToLower() + ValkyrieConstants.ScenarioDownloadContainerExtension;
                    bool has_stats = game.stats != null && game.stats.scenarios_stats != null && game.stats.scenarios_stats.ContainsKey(filename);
                    int stats_play_count = 0;
                    int stats_win_ratio = 0;
                    int stats_avg_duration = 0;
                    float stats_rating = 0f;
                    if (has_stats)
                    {
                        ScenarioStats q_stats = game.stats.scenarios_stats[filename];
                        stats_play_count = q_stats.scenario_play_count;
                        stats_win_ratio = (int)(q_stats.scenario_avg_win_ratio * 100);
                        stats_avg_duration = (int)(q_stats.scenario_avg_duration);
                        stats_rating = q_stats.scenario_avg_rating / 10;
                    }

                    QuestGetTranslations(q, out string name_translation, out string synopsys_translation);

                    DrawSortInfo(key);

                    VisualElement row = new VisualElement();
                    row.AddToClassList("valk-qsel-row");

                    // Thumbnail
                    VisualElement thumbWrap = new VisualElement();
                    thumbWrap.AddToClassList("valk-download-thumb-wrap");
                    row.Add(thumbWrap);
                    QuestRenderImage(thumbWrap, q);

                    // Info column
                    VisualElement infoCol = new VisualElement();
                    infoCol.AddToClassList("valk-qsel-info");
                    row.Add(infoCol);

                    // Top line: title + language flags
                    VisualElement topLine = new VisualElement();
                    topLine.AddToClassList("valk-qsel-top-line");
                    infoCol.Add(topLine);

                    if (name_translation.Length >= 70)
                        name_translation = name_translation.Substring(0, 65) + "(...)";
                    Label nameLabel = new Label(name_translation);
                    nameLabel.AddToClassList("valk-qsel-name");
                    topLine.Add(nameLabel);
                    QuestRenderLanguageFlags(topLine, q);

                    // Meta line: pack symbols + min/max heroes
                    VisualElement metaLine = new VisualElement();
                    metaLine.AddToClassList("valk-qsel-meta-line");
                    infoCol.Add(metaLine);

                    bool is_expansion_missing = false;
                    QuestRenderPackSymbols(metaLine, ref is_expansion_missing, q);

                    Label heroesLabel = new Label($"{q.minHero}-{q.maxHero} {game.gameType.HeroesName().Translate()}");
                    heroesLabel.AddToClassList("valk-qsel-heroes");
                    metaLine.Add(heroesLabel);

                    // Synopsis
                    if (synopsys_translation != null)
                    {
                        if (synopsys_translation.Length >= 105)
                            synopsys_translation = synopsys_translation.Substring(0, 100) + "(...)";
                        Label synLabel = new Label(synopsys_translation);
                        synLabel.AddToClassList("valk-qsel-synopsis");
                        infoCol.Add(synLabel);
                    }

                    // Stats line
                    VisualElement statsLine = new VisualElement();
                    statsLine.AddToClassList("valk-qsel-stats-line");
                    infoCol.Add(statsLine);
                    QuestRenderStatsLine(statsLine, q, has_stats, stats_avg_duration, stats_win_ratio, stats_play_count, stats_rating);

                    // Action button
                    Button actionBtn = new Button();
                    actionBtn.AddToClassList("valk-btn");
                    actionBtn.AddToClassList("valk-qsel-action-btn");
                    UpdateButtonVisuals(actionBtn, key, q, is_expansion_missing);
                    questActionButtons[key] = actionBtn;
                    row.Add(actionBtn);

                    scrollArea.Add(row);

                    UpdateFilteredCount(total_scenarios, nb_filtered_out_quest, nb_invalid_quest);
                }
                catch (Exception e)
                {
                    ValkyrieDebug.Log("ERROR: Error while processing quest " + key + ": " + e.Message);
                }

                if (stopwatch.ElapsedMilliseconds > 4)
                {
                    yield return null;
                    if (scrollArea == null) yield break;
                    stopwatch.Restart();
                }
            }

            UpdateFilteredCount(total_scenarios, nb_filtered_out_quest, nb_invalid_quest);
            images_list.StartDownloadASync(scrollArea);
        }

        private void UpdateFilteredCount(int total_scenarios, int nb_filtered_out_quest, int nb_invalid_quest)
        {
            if (text_number_of_filtered_scenario == null) return;
            if (nb_filtered_out_quest > 0)
            {
                StringKey filterText = new StringKey(new StringKey("val", "FILTER_TEXT_TOTAL_AND_FILTERED"), "{0}:" + (total_scenarios - nb_filtered_out_quest - nb_invalid_quest), "{1}:" + nb_filtered_out_quest);
                text_number_of_filtered_scenario.text = filterText.Translate();
            }
            else
            {
                StringKey filterText = new StringKey("val", "FILTER_TEXT_TOTAL_ONLY", total_scenarios - nb_filtered_out_quest - nb_invalid_quest);
                text_number_of_filtered_scenario.text = filterText.Translate();
            }
        }

        public void UpdateQuestButton(string key)
        {
            if (questActionButtons.TryGetValue(key, out Button btn))
            {
                QuestData.Quest q = game.questsList.GetQuestData(key);
                bool is_expansion_missing = q.GetMissingPacks(game.cd.GetLoadedPackIDs()).Count != 0;
                UpdateButtonVisuals(btn, key, q, is_expansion_missing);
            }
        }

        private void UpdateButtonVisuals(Button btn, string key, QuestData.Quest q, bool is_expansion_missing)
        {
            string label;
            bool clickable = !is_expansion_missing;

            btn.RemoveFromClassList("valk-btn-danger");
            btn.RemoveFromClassList("valk-btn-primary");

            if (is_expansion_missing)
            {
                label = "Missing Packs";
                btn.AddToClassList("valk-btn-danger");
            }
            else if (game.questsList.quest_list_mode != QuestsManager.QuestListMode.ONLINE)
            {
                label = "Play";
                btn.AddToClassList("valk-btn-primary");
            }
            else if (q.downloaded)
            {
                label = q.update_available ? "Update" : "Play";
                btn.AddToClassList("valk-btn-primary");
            }
            else
            {
                label = "Download";
            }

            btn.text = label;
            btn.SetEnabled(clickable);
            if (clickable)
            {
                string capturedKey = key;
                btn.clicked += () => Selection(capturedKey);
            }
        }

        private void QuestRenderImage(VisualElement thumbWrap, QuestData.Quest q)
        {
            if (q.image.Length > 0)
            {
                if (game.questsList.quest_list_mode != QuestsManager.QuestListMode.ONLINE)
                {
                    DrawPicture(ContentData.FileToTexture(Path.Combine(q.path, q.image)), thumbWrap);
                }
                else if (images_list.IsImageAvailable(q.package_url + q.image))
                {
                    DrawPicture(images_list.GetTexture(q.package_url + q.image), thumbWrap);
                }
                else
                {
                    DrawPicture(images_list.GetTexture(null), thumbWrap);
                    images_list.Add(q.package_url + q.image, thumbWrap);
                }
            }
            else
            {
                DrawPicture(images_list.GetTexture(null), thumbWrap);
            }
        }

        private void QuestGetTranslations(QuestData.Quest q, out string name_translation, out string synopsys_translation)
        {
            name_translation = "";
            synopsys_translation = "";
            if (game.questsList.quest_list_mode == QuestsManager.QuestListMode.ONLINE)
            {
                if (q.languages_name != null)
                {
                    bool valueFound = q.languages_name.TryGetValue(game.currentLang, out name_translation);
                    if (!valueFound || string.IsNullOrWhiteSpace(name_translation))
                    {
                        q.languages_name.TryGetValue(q.defaultLanguage, out name_translation);
                    }
                }
                if (q.languages_synopsys != null)
                {
                    bool valueFound = q.languages_synopsys.TryGetValue(game.currentLang, out synopsys_translation);
                    if (!valueFound || string.IsNullOrWhiteSpace(synopsys_translation))
                    {
                        q.languages_synopsys.TryGetValue(q.defaultLanguage, out synopsys_translation);
                    }
                }
            }
            else
            {
                LocalizationRead.RemoveDictionary("qst");
                LocalizationRead.AddDictionary("qst", q.localizationDict);
                name_translation = q.name.Translate();
                synopsys_translation = q.synopsys.Translate(true);
            }
        }

        private void QuestRenderLanguageFlags(VisualElement topLine, QuestData.Quest q)
        {
            if (!((q.languages_name != null && q.languages_name.Count > 0) ||
                  (q.localizationDict != null && game.questsList.quest_list_mode != QuestsManager.QuestListMode.ONLINE)))
            {
                return;
            }

            List<string> languages = q.languages_name.Count > 0
                ? new List<string>(q.languages_name.Keys)
                : q.localizationDict.GetLanguagesList();

            VisualElement flagsRow = new VisualElement();
            flagsRow.AddToClassList("valk-qsel-flags");
            foreach (string lang_name in languages)
            {
                Texture2D flagTex = Resources.Load("sprites/flags/" + lang_name) as Texture2D;
                if (flagTex == null) continue;
                Image flagImg = new Image();
                flagImg.image = flagTex;
                flagImg.scaleMode = ScaleMode.ScaleToFit;
                flagImg.AddToClassList("valk-qsel-flag");
                flagsRow.Add(flagImg);
            }
            topLine.Add(flagsRow);
        }

        private void QuestRenderPackSymbols(VisualElement metaLine, ref bool is_expansion_missing, QuestData.Quest q)
        {
            List<string> missing_packs = q.GetMissingPacks(game.cd.GetLoadedPackIDs());
            string pack_symbol_available = "";
            string pack_symbol_missing = "";
            List<ContentPack> available_icons = new List<ContentPack>();
            List<ContentPack> missing_icons = new List<ContentPack>();
            List<string> allPackNames = new List<string>();

            foreach (string pack in q.packs)
            {
                ContentPack packData = game.cd.GetPackById(pack);
                if (packData != null)
                {
                    string packName = game.cd.GetContentName(pack);
                    if (missing_packs.Contains(pack))
                    {
                        packName = "<color=red>" + packName + "</color>";
                    }
                    allPackNames.Add(packName);
                }

                string pack_symbol = game.cd.packSymbolDict.ContainsKey(pack)
                    ? game.cd.packSymbolDict[pack].Translate(true)
                    : "";

                if (pack_symbol != "" && !(pack_symbol_available.Contains(pack_symbol) || pack_symbol_missing.Contains(pack_symbol)))
                {
                    if (missing_packs.Contains(pack))
                        pack_symbol_missing += pack_symbol;
                    else
                        pack_symbol_available += pack_symbol;
                }
                else
                {
                    ContentPack customPack = game.cd.GetPackById(pack);
                    if (customPack != null && !string.IsNullOrEmpty(customPack.icon))
                    {
                        if (missing_packs.Contains(pack))
                            missing_icons.Add(customPack);
                        else
                            available_icons.Add(customPack);
                    }
                    else
                    {
                        ValkyrieDebug.Log("ERROR: Could not find pack symbol for pack" + pack);
                        if (game.cd.loadedPacks.Contains(pack))
                            pack_symbol_available += pack;
                        else
                            pack_symbol_missing += $" {pack}";
                    }
                }
            }

            Button packsWrap = new Button(() =>
            {
                if (allPackNames.Count > 0) ShowPackInfo(allPackNames);
            });
            packsWrap.AddToClassList("valk-qsel-packs-btn");
            Font symbolFont = game.gameType.GetSymbolFont();

            if (!string.IsNullOrWhiteSpace(pack_symbol_available))
            {
                Label availLbl = new Label(pack_symbol_available);
                availLbl.AddToClassList("valk-qsel-pack-symbols");
                if (symbolFont != null) availLbl.style.unityFontDefinition = FontDefinition.FromFont(symbolFont);
                packsWrap.Add(availLbl);
            }

            foreach (ContentPack customPack in available_icons)
            {
                Texture2D tex = ContentData.FileToTexture(customPack.icon);
                if (tex == null) continue;
                Image icon = new Image();
                icon.image = tex;
                icon.scaleMode = ScaleMode.ScaleToFit;
                icon.AddToClassList("valk-qsel-pack-icon");
                packsWrap.Add(icon);
            }

            if (!string.IsNullOrWhiteSpace(pack_symbol_missing) || missing_icons.Count > 0)
            {
                is_expansion_missing = true;
                Label missPrefix = new Label(MISSING_EXPANSIONS.Translate() + " ");
                missPrefix.AddToClassList("valk-qsel-pack-missing");
                packsWrap.Add(missPrefix);

                if (!string.IsNullOrWhiteSpace(pack_symbol_missing))
                {
                    Label missSym = new Label(pack_symbol_missing);
                    missSym.AddToClassList("valk-qsel-pack-missing");
                    if (symbolFont != null) missSym.style.unityFontDefinition = FontDefinition.FromFont(symbolFont);
                    packsWrap.Add(missSym);
                }

                foreach (ContentPack customPack in missing_icons)
                {
                    Texture2D tex = ContentData.FileToTexture(customPack.icon);
                    if (tex == null) continue;
                    Image icon = new Image();
                    icon.image = tex;
                    icon.scaleMode = ScaleMode.ScaleToFit;
                    icon.tintColor = new Color(1f, 1f, 1f, 0.5f);
                    icon.AddToClassList("valk-qsel-pack-icon");
                    packsWrap.Add(icon);
                }
            }

            if (allPackNames.Count > 0)
            {
                Texture2D infoTex = Resources.Load("Sprites/Info") as Texture2D;
                if (infoTex != null)
                {
                    Image infoImg = new Image();
                    infoImg.image = infoTex;
                    infoImg.scaleMode = ScaleMode.ScaleToFit;
                    infoImg.AddToClassList("valk-qsel-pack-icon");
                    packsWrap.Add(infoImg);
                }
            }

            metaLine.Add(packsWrap);
        }

        private void ShowPackInfo(List<string> packNames)
        {
            UIDocumentHost.ClearModals();
            VisualElement modalLayer = UIDocumentHost.GetModalLayer();
            if (modalLayer == null) return;

            VisualElement overlay = new VisualElement();
            overlay.AddToClassList("valk-modal-backdrop");
            modalLayer.Add(overlay);

            VisualElement panel = new VisualElement();
            panel.AddToClassList("valk-panel");
            panel.AddToClassList("valk-dialog-panel");
            UIDocumentHost.ApplyThemeClasses(panel);
            overlay.Add(panel);

            Label hdr = new Label(new StringKey("val", "REQUIRED_EXPANSIONS").Translate());
            hdr.AddToClassList("valk-title");
            panel.Add(hdr);

            Label listLbl = new Label(string.Join("\n", packNames));
            listLbl.AddToClassList("valk-about-body");
            panel.Add(listLbl);

            VisualElement footer = new VisualElement();
            footer.AddToClassList("valk-footer");
            panel.Add(footer);

            Button closeBtn = new Button(() => UIDocumentHost.ClearModals());
            closeBtn.text = CommonStringKeys.CLOSE.Translate();
            closeBtn.AddToClassList("valk-btn");
            footer.Add(closeBtn);
        }

        private void QuestRenderStatsLine(
            VisualElement statsLine,
            QuestData.Quest q,
            bool has_stats,
            int stats_avg_duration,
            int stats_win_ratio,
            int stats_play_count,
            float stats_rating)
        {
            // Duration
            if (q.lengthMax != 0)
            {
                string durText = $"{new StringKey("val", "DURATION").Translate()} {q.lengthMin}-{q.lengthMax}";
                if (has_stats)
                {
                    string avgText = stats_avg_duration > 0
                        ? new StringKey("val", "STATS_AVERAGE_DURATION", stats_avg_duration).Translate()
                        : STATS_NO_AVERAGE_DURATION.Translate();
                    durText += $" ({avgText})";
                }
                Label durLbl = new Label(durText);
                durLbl.AddToClassList("valk-qsel-stat");
                statsLine.Add(durLbl);
            }

            // Difficulty
            if (q.difficulty != 0)
            {
                string diffSym = game.gameType is MoMGameType
                    ? new StringKey("val", "ICON_SUCCESS_RESULT").Translate()
                    : "π";
                int filled = Mathf.Clamp(Mathf.RoundToInt(q.difficulty * 5f), 0, 5);
                string syms = new string(diffSym[0], filled);
                Label diffLbl = new Label($"{new StringKey("val", "DIFFICULTY").Translate()} {syms}");
                diffLbl.AddToClassList("valk-qsel-stat");
                if (game.gameType is MoMGameType)
                {
                    Font iconFont = game.gameType.GetFont();
                    if (iconFont != null) diffLbl.style.unityFontDefinition = FontDefinition.FromFont(iconFont);
                }
                statsLine.Add(diffLbl);
            }

            // Win ratio
            if (has_stats)
            {
                string winText = stats_win_ratio >= 0
                    ? new StringKey("val", "STATS_AVERAGE_WIN_RATIO", stats_win_ratio).Translate()
                    : STATS_NO_AVERAGE_WIN_RATIO.Translate();
                Label winLbl = new Label(winText);
                winLbl.AddToClassList("valk-qsel-stat");
                statsLine.Add(winLbl);
            }

            // Rating
            if (has_stats)
            {
                string ratingSym = game.gameType is MoMGameType
                    ? new StringKey("val", "ICON_TENTACLE").Translate()
                    : "★";
                int filled = Mathf.Clamp(Mathf.RoundToInt(stats_rating * 5f), 0, 5);
                string stars = new string(ratingSym[0], filled);
                string reviews = new StringKey("val", "STATS_NB_USER_REVIEWS", stats_play_count).Translate();
                Label ratingLbl = new Label($"{reviews} {stars}");
                ratingLbl.AddToClassList("valk-qsel-rating");
                if (game.gameType is MoMGameType)
                {
                    Font iconFont = game.gameType.GetFont();
                    if (iconFont != null) ratingLbl.style.unityFontDefinition = FontDefinition.FromFont(iconFont);
                }
                statsLine.Add(ratingLbl);
            }
        }

        public void Cancel()
        {
            searchField = null;
            CleanQuestList();
            GameStateManager.MainMenu();
        }

        private void ShowQuestLoadError(string questName, string packageUrl, string key)
        {
            UIDocumentHost.ClearModals();
            VisualElement modalLayer = UIDocumentHost.GetModalLayer();
            if (modalLayer == null) return;

            VisualElement overlay = new VisualElement();
            overlay.AddToClassList("valk-modal-backdrop");
            modalLayer.Add(overlay);

            VisualElement panel = new VisualElement();
            panel.AddToClassList("valk-panel");
            panel.AddToClassList("valk-dialog-panel");
            UIDocumentHost.ApplyThemeClasses(panel);
            overlay.Add(panel);

            Label titleLbl = new Label(QUEST_LOAD_ERROR_TITLE.Translate());
            titleLbl.AddToClassList("valk-title");
            titleLbl.style.color = new Color(1f, 0.42f, 0.42f, 1f);
            panel.Add(titleLbl);

            Label detailLbl = new Label(new StringKey(QUEST_LOAD_ERROR_CANNOT_OPEN, "{0}", questName).Translate() + "\n" + QUEST_LOAD_ERROR_DETAIL.Translate());
            detailLbl.AddToClassList("valk-about-body");
            panel.Add(detailLbl);

            string capturedKey = key;
            Button redownloadBtn = new Button(() =>
            {
                UIDocumentHost.ClearModals();
                string filePath = Path.Combine(ContentData.DownloadPath(), capturedKey + ValkyrieConstants.ScenarioDownloadContainerExtension);
                if (File.Exists(filePath)) File.Delete(filePath);
                game.questsList.SetQuestAvailability(capturedKey, false);
                GameStateManager.Quest.List();
                Game.Get().questSelectionScreen.Selection(capturedKey);
            });
            redownloadBtn.text = QUEST_LOAD_ERROR_REDOWNLOAD.Translate();
            redownloadBtn.AddToClassList("valk-btn");
            redownloadBtn.AddToClassList("valk-btn-primary");
            panel.Add(redownloadBtn);

            string reportUrl = BuildGitHubIssueUrl(packageUrl);
            if (!string.IsNullOrEmpty(reportUrl))
            {
                string capturedUrl = reportUrl;
                Button reportBtn = new Button(() => Application.OpenURL(capturedUrl));
                reportBtn.text = QUEST_LOAD_ERROR_REPORT.Translate();
                reportBtn.AddToClassList("valk-btn");
                panel.Add(reportBtn);
            }

            Button returnBtn = new Button(() =>
            {
                UIDocumentHost.ClearModals();
                GameStateManager.Quest.List();
            });
            returnBtn.text = QUEST_LOAD_ERROR_RETURN.Translate();
            returnBtn.AddToClassList("valk-btn");
            returnBtn.AddToClassList("valk-btn-danger");
            panel.Add(returnBtn);
        }

        internal static string BuildGitHubIssueUrl(string packageUrl)
        {
            if (string.IsNullOrEmpty(packageUrl)) return null;
            string url = packageUrl.Replace("https://raw.githubusercontent.com/", "https://github.com/");
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri parsed)) return null;
            if (parsed.Scheme != Uri.UriSchemeHttps && parsed.Scheme != Uri.UriSchemeHttp) return null;
            if (!string.Equals(parsed.Host, "github.com", StringComparison.OrdinalIgnoreCase)) return null;
            string[] segments = parsed.AbsolutePath.Trim('/').Split('/');
            if (segments.Length < 2 || string.IsNullOrEmpty(segments[0]) || string.IsNullOrEmpty(segments[1])) return null;
            return $"https://github.com/{segments[0]}/{segments[1]}/issues";
        }

        public void Selection(string key)
        {
            ValkyrieDebug.Log("INFO: Select quest " + key);

            QuestData.Quest q = game.questsList.GetQuestData(key);

            if (game.questsList.quest_list_mode != QuestsManager.QuestListMode.ONLINE)
            {
                Destroyer.Dialog();
                CleanQuestList();
                foreach (GameObject go in GameObject.FindGameObjectsWithTag(Game.QUESTUI))
                    Destroy(go);
                ValkyrieDebug.Log("INFO: ... and launch offline quest");
                new QuestDetailsScreen(q);
            }
            else if (q.downloaded && !q.update_available)
            {
                Destroyer.Dialog();
                CleanQuestList();
                foreach (GameObject go in GameObject.FindGameObjectsWithTag(Game.QUESTUI))
                    Destroy(go);
                ValkyrieDebug.Log("INFO: ... and launch online quest");
                QuestData.Quest localQ = QuestLoader.GetSingleQuest(key);
                if (localQ == null)
                {
                    ValkyrieDebug.Log("ERROR: Failed to read quest file for: " + key + " (file may be corrupt or invalid)");
                    QuestGetTranslations(q, out string displayName, out _);
                    if (string.IsNullOrEmpty(displayName)) displayName = key;
                    ShowQuestLoadError(displayName, q.package_url, key);
                    return;
                }
                localQ.package_url = q.package_url;
                new QuestDetailsScreen(localQ);
            }
            else
            {
                ValkyrieDebug.Log("INFO: ... and download quest");
                GameObject download = new GameObject("downloadPage");
                download.tag = Game.QUESTUI;
                QuestAndContentPackDownload qd = download.AddComponent<QuestAndContentPackDownload>();
                qd.Download(key, false);
            }
        }
    }
}
