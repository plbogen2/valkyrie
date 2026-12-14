using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;
using ValkyrieTools;

namespace Assets.Scripts.UI.Screens
{
    // Class for content (expansions) selection page
    public class ContentSelectScreen
    {
        private StringKey SELECT_EXPANSION = new StringKey("val", "SELECT_EXPANSION");
        private static readonly StringKey SELECT_EXPANSION_CUSTOM = new StringKey("val", "CONTENTPACK_CATEGORY_CUSTOM");
        private static readonly StringKey CONTENTPACK_DOWNLOAD = new StringKey("val", "CONTENTPACK_DOWNLOAD");
        private static readonly StringKey DEFAULT_LANGUAGE_KEY = CommonStringKeys.BASE;

        public Game game;
        public List<string> selected;

        private readonly Dictionary<string, VisualElement> packRows = new Dictionary<string, VisualElement>();
        private readonly Dictionary<string, Button> languageButtons = new Dictionary<string, Button>();

        public ContentSelectScreen()
        {
            Destroyer.Destroy();
            game = Game.Get();

            if (game.cd.Count<PackTypeData>() > 1)
            {
                DrawTypeList();
            }
            else
            {
                DrawList("");
            }
        }

        public void DrawTypeList()
        {
            Destroyer.Dialog();
            UIThemeSprites.AddScreenBackdrop();

            VisualElement root = UIDocumentHost.MountScreen("UI/ContentSelectTypeScreen");
            if (root == null) return;

            Label title = root.Q<Label>("title-label");
            if (title != null) title.text = SELECT_EXPANSION.Translate().ToUpperInvariant();

            ScrollView scroll = root.Q<ScrollView>("types-scroll");
            if (scroll != null)
            {
                scroll.Clear();
                string typeIdCustom = RemoteContentPackManager.GetCustomCategory();
                foreach (PackTypeData type in game.cd.Values<PackTypeData>())
                {
                    string typeId = type.sectionName.Substring(ValkyrieConstants.PackType.Length);
                    if (typeId.Equals(typeIdCustom, StringComparison.OrdinalIgnoreCase)) continue;
                    string label = string.IsNullOrWhiteSpace(type.name?.ToString())
                        ? SELECT_EXPANSION_CUSTOM.Translate()
                        : new StringKey(type.name.ToString()).Translate();
                    Texture2D tex = ContentData.FileToTexture(type.image);
                    scroll.Add(BuildPackTypeRow(typeId, label, tex));
                }
                Texture2D customTex = Resources.Load("sprites/CustomContentPackIcon") as Texture2D;
                scroll.Add(BuildPackTypeRow(typeIdCustom, SELECT_EXPANSION_CUSTOM.Translate(), customTex));
            }

            Button backBtn = root.Q<Button>("back-btn");
            if (backBtn != null)
            {
                backBtn.text = CommonStringKeys.BACK.Translate();
                backBtn.clicked += Quit;
            }

            Button dlBtn = root.Q<Button>("download-btn");
            if (dlBtn != null)
            {
                dlBtn.text = CONTENTPACK_DOWNLOAD.Translate();
                dlBtn.clicked += ContentSelectDownload;
            }
        }

        private VisualElement BuildPackTypeRow(string typeId, string label, Texture2D tex)
        {
            Button row = new Button();
            row.AddToClassList("valk-type-row");
            row.clicked += () => DrawList(typeId);

            if (tex != null)
            {
                Image icon = new Image();
                icon.AddToClassList("valk-type-icon");
                icon.image = tex;
                icon.scaleMode = ScaleMode.ScaleToFit;
                icon.pickingMode = PickingMode.Ignore;
                row.Add(icon);
            }

            Label lbl = new Label(label);
            lbl.AddToClassList("valk-type-label");
            lbl.pickingMode = PickingMode.Ignore;
            row.Add(lbl);
            return row;
        }

        public void DrawList(string type = "")
        {
            Destroyer.Dialog();
            UIThemeSprites.AddScreenBackdrop();
            selected = new List<string>(game.config.GetPacks(game.gameType.TypeName()));

            VisualElement root = UIDocumentHost.MountScreen("UI/ContentSelectScreen");
            if (root == null) return;

            Label title = root.Q<Label>("title-label");
            if (title != null) title.text = SELECT_EXPANSION.Translate().ToUpperInvariant();

            packRows.Clear();
            languageButtons.Clear();

            ScrollView scroll = root.Q<ScrollView>("packs-scroll");
            if (scroll != null)
            {
                scroll.Clear();
                var packLanguages = game.config.GetPackLanguages(game.gameType.TypeName());
                string baseContentPackId = game.gameType.BaseContentPackId();

                foreach (ContentPack cp in game.cd.allPacks)
                {
                    if (cp.id.Length > 0 && cp.type.Equals(type))
                    {
                        string id = cp.id;
                        bool isBase = baseContentPackId.Equals(id);
                        bool isActive = isBase || selected.Contains(id);

                        Button row = new Button();
                        row.AddToClassList("valk-pack-row");
                        row.EnableInClassList("valk-pack-row--dim", !isActive);
                        row.clicked += () => Select(id);

                        Texture2D tex = ContentData.FileToTexture(cp.image);
                        if (tex != null)
                        {
                            Image icon = new Image();
                            icon.AddToClassList("valk-pack-icon");
                            icon.image = tex;
                            icon.scaleMode = ScaleMode.ScaleToFit;
                            icon.pickingMode = PickingMode.Ignore;
                            row.Add(icon);
                        }

                        VisualElement info = new VisualElement();
                        info.AddToClassList("valk-pack-info");
                        info.pickingMode = PickingMode.Ignore;

                        Label nameLbl = new Label(game.cd.GetContentName(id));
                        nameLbl.AddToClassList("valk-pack-name");
                        nameLbl.pickingMode = PickingMode.Ignore;
                        info.Add(nameLbl);

                        Label acrLbl = new Label(isBase
                            ? "(" + CommonStringKeys.REQUIRED.Translate() + ")"
                            : "(" + game.cd.GetContentAcronym(id) + ")");
                        acrLbl.AddToClassList("valk-pack-acronym");
                        if (isBase) acrLbl.AddToClassList("valk-pack-acronym--required");
                        if (game.gameType.GetSymbolFont() != null)
                        {
                            acrLbl.style.unityFontDefinition = FontDefinition.FromFont(game.gameType.GetSymbolFont());
                        }
                        acrLbl.pickingMode = PickingMode.Ignore;
                        info.Add(acrLbl);
                        row.Add(info);

                        packLanguages.TryGetValue(id, out string packLanguage);
                        Button langBtn = new Button();
                        langBtn.AddToClassList("valk-pack-lang-btn");
                        langBtn.text = string.IsNullOrWhiteSpace(packLanguage) ? DEFAULT_LANGUAGE_KEY.Translate() : packLanguage;
                        langBtn.clicked += () => SelectLanguage(id, type);
                        row.Add(langBtn);

                        packRows[id] = row;
                        languageButtons[id] = langBtn;
                        scroll.Add(row);
                    }
                }
            }

            Button backBtn = root.Q<Button>("back-btn");
            if (backBtn != null)
            {
                backBtn.text = CommonStringKeys.BACK.Translate();
                backBtn.clicked += () =>
                {
                    if (game.cd.Count<PackTypeData>() > 1) DrawTypeList();
                    else Quit();
                };
            }
        }

        private void SelectLanguage(string id, string type)
        {
            UIWindowSelectionList select = new UIWindowSelectionList(
                delegate (string val) { UpdateLanguage(id, val, type); }, CommonStringKeys.CHOOSE_LANGUAGE, true);

            select.AddItem(DEFAULT_LANGUAGE_KEY);
            foreach (var s in OptionsScreen.ENABLED_LANGS)
            {
                select.AddItem(s);
            }

            select.Draw();
        }

        private void UpdateLanguage(string id, string val, string type)
        {
            if (val == DEFAULT_LANGUAGE_KEY.key)
            {
                val = "";
            }

            if (val != null)
            {
                game.config.AddPack(game.gameType.TypeName(), id, val);
            }

            DrawList(type);
        }

        public static void Quit()
        {
            GameStateManager.MainMenu();
        }

        public static void ContentSelectDownload()
        {
            ValkyrieDebug.Log("INFO: Accessing content select download screen");
            new ContentSelectDownloadScreen();
        }

        public void Update()
        {
            var packs = game.config.GetPacks(game.gameType.TypeName());
            string baseContentPackId = game.gameType.BaseContentPackId();
            foreach (KeyValuePair<string, VisualElement> kv in packRows)
            {
                bool active = baseContentPackId.Equals(kv.Key) || packs.Contains(kv.Key);
                kv.Value.EnableInClassList("valk-pack-row--dim", !active);
            }

            foreach (KeyValuePair<string, Button> kv in languageButtons)
            {
                if (!packs.Contains(kv.Key))
                {
                    kv.Value.text = DEFAULT_LANGUAGE_KEY.Translate();
                }
            }
        }

        public void Select(string id)
        {
            var packs = game.config.GetPacks(game.gameType.TypeName()).ToSet();
            if (packs.Contains(id))
            {
                string baseContentPackId = game.gameType.BaseContentPackId();
                if (baseContentPackId.Equals(id))
                {
                    return;
                }
                game.config.RemovePack(game.gameType.TypeName(), id);
            }
            else
            {
                game.config.AddPack(game.gameType.TypeName(), id);
            }

            Update();
        }
    }
}
