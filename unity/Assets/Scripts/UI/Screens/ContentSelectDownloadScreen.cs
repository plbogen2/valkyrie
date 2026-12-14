using System;
using System.Collections.Generic;
using System.IO;
using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;
using ValkyrieTools;

namespace Assets.Scripts.UI.Screens
{
    public class ContentSelectDownloadScreen : IContentImageToolkitDrawer
    {
        private static readonly StringKey CONTENTPACK_DOWNLOAD = new StringKey("val", "CONTENTPACK_DOWNLOAD_HEADER");

        public Game game;

        private readonly StringKey OFFLINE = new StringKey("val", "OFFLINE");
        private readonly StringKey ONLINE = new StringKey("val", "ONLINE");
        private readonly StringKey DOWNLOAD_ONGOING = new StringKey("val", "DOWNLOAD_ONGOING");
        private readonly StringKey OFFLINE_DUE_TO_ERROR = new StringKey("val", "OFFLINE_DUE_TO_ERROR");

        private ImgAsyncLoader images_list = null;

        private Texture2D scroll_paper = null;
        private Texture2D picture_shadow = null;
        private Texture2D picture_pin = null;
        private Texture2D button_download = null;
        private Texture2D button_update = null;
        private Texture2D button_delete = null;

        private VisualElement root;
        private ScrollView packsScroll;
        private Label statusLabel;

        // Create page
        public ContentSelectDownloadScreen()
        {
            CleanUpDialogs();

            images_list = new ImgAsyncLoader(this);

            scroll_paper = Resources.Load("sprites/scenario_list/scroll_paper") as Texture2D;
            picture_shadow = Resources.Load("sprites/scenario_list/picture_shadow") as Texture2D;
            picture_pin = Resources.Load("sprites/scenario_list/picture_pin") as Texture2D;
            button_download = Resources.Load("sprites/scenario_list/button_download") as Texture2D;
            button_update = Resources.Load("sprites/scenario_list/button_update") as Texture2D;
            button_delete = Resources.Load("sprites/scenario_list/button_delete") as Texture2D;

            Destroyer.Destroy();
            game = Game.Get();

            root = UIDocumentHost.MountScreen("UI/ContentSelectDownloadScreen");
            if (root == null) return;

            packsScroll = root.Q<ScrollView>("PacksScroll");
            statusLabel = root.Q<Label>("ConnectionStatusLabel");

            DrawHeadingAndButtons();
            DrawContentPackList();
        }

        private static void CleanUpDialogs()
        {
            foreach (GameObject go in GameObject.FindGameObjectsWithTag(Game.DIALOG))
            {
                UnityEngine.Object.Destroy(go);
            }

            foreach (GameObject go in GameObject.FindGameObjectsWithTag(Game.CONTENTPACKLIST))
            {
                UnityEngine.Object.Destroy(go);
            }
        }

        private void DrawContentPackList()
        {
            if (packsScroll == null) return;
            packsScroll.Clear();
            images_list.Clear();

            Font headerFont = game.gameType.GetHeaderFont();

            foreach (var contentPack in game.remoteContentPackManager.remote_RemoteContentPack_data)
            {
                VisualElement row = new VisualElement();
                row.AddToClassList("valk-download-row");
                if (scroll_paper != null)
                {
                    row.style.backgroundImage = new StyleBackground(scroll_paper);
                }

                // Thumbnail container
                VisualElement thumbWrap = new VisualElement();
                thumbWrap.AddToClassList("valk-download-thumb-wrap");
                row.Add(thumbWrap);

                string imageUrl = contentPack.Value.image.Length > 0
                    ? contentPack.Value.package_url + contentPack.Value.image
                    : null;

                if (!string.IsNullOrEmpty(imageUrl))
                {
                    if (images_list.IsImageAvailable(imageUrl))
                    {
                        DrawPicture(images_list.GetTexture(imageUrl), thumbWrap);
                    }
                    else
                    {
                        images_list.Add(imageUrl, thumbWrap);
                    }
                }
                else
                {
                    DrawPicture(images_list.GetTexture(null), thumbWrap);
                }

                // Name + Description
                VisualElement textCol = new VisualElement();
                textCol.AddToClassList("valk-download-text-col");
                row.Add(textCol);

                Label nameLabel = new Label(contentPack.Value.GetTitle(game.currentLang));
                nameLabel.AddToClassList("valk-download-pack-name");
                if (headerFont != null)
                {
                    nameLabel.style.unityFontDefinition = FontDefinition.FromFont(headerFont);
                }
                textCol.Add(nameLabel);

                string description = contentPack.Value.GetDescription(game.currentLang);
                if (description != null)
                {
                    if (description.Length >= 400)
                        description = description.Substring(0, 395) + "(...)";
                    Label descLabel = new Label(description);
                    descLabel.AddToClassList("valk-download-pack-desc");
                    if (headerFont != null)
                    {
                        descLabel.style.unityFontDefinition = FontDefinition.FromFont(headerFont);
                    }
                    textCol.Add(descLabel);
                }

                // Action buttons
                VisualElement actionsCol = new VisualElement();
                actionsCol.AddToClassList("valk-download-actions-col");
                row.Add(actionsCol);

                if (contentPack.Value.update_available || !contentPack.Value.downloaded)
                {
                    Texture2D actionTex = contentPack.Value.downloaded ? button_update : button_download;
                    string id = contentPack.Value.identifier;
                    actionsCol.Add(BuildIconButton(actionTex, () => Download(id)));
                }

                if (contentPack.Value.downloaded)
                {
                    string id = contentPack.Value.identifier;
                    actionsCol.Add(BuildIconButton(button_delete, () => Delete(id)));
                }

                packsScroll.Add(row);
            }

            images_list.StartDownloadASync(packsScroll);
        }

        private static Button BuildIconButton(Texture2D iconTex, Action onClick)
        {
            Button btn = new Button(onClick);
            btn.AddToClassList("valk-download-icon-btn");
            if (iconTex != null)
            {
                Image img = new Image();
                img.image = iconTex;
                img.scaleMode = ScaleMode.ScaleToFit;
                img.AddToClassList("valk-download-icon-img");
                btn.Add(img);
            }
            return btn;
        }

        public void Delete(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                ValkyrieDebug.Log("Could not delete content pack because of invalid key.");
                return;
            }

            try
            {
                string filePath = ContentData.CustomContentPackPath() + Path.DirectorySeparatorChar + key + ValkyrieConstants.ContentPackDownloadContainerExtension;
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                    game.remoteContentPackManager.SetContentPackAvailability(key, false);
                    ContentLoader.RemoveContentPack(game, key);
                }
                else
                {
                    ValkyrieDebug.Log("Could not find file: " + key);
                }
            }
            catch (Exception)
            {
                ValkyrieDebug.Log("Failed to delete content pack: " + key);
            }

            new ContentSelectDownloadScreen();
        }

        public void Download(string key)
        {
            Destroyer.Dialog();

            ValkyrieDebug.Log("INFO: ... and download quest");
            GameObject download = new GameObject("downloadPage");
            download.tag = Game.CONTENTPACKUI;
            QuestAndContentPackDownload qd = download.AddComponent<QuestAndContentPackDownload>();
            qd.Download(key, true);
        }

        private void DrawHeadingAndButtons()
        {
            Label headerLabel = root.Q<Label>("HeaderLabel");
            if (headerLabel != null)
            {
                headerLabel.text = CONTENTPACK_DOWNLOAD.Translate();
            }

            Button backBtn = root.Q<Button>("BackBtn");
            if (backBtn != null)
            {
                backBtn.text = CommonStringKeys.BACK.Translate();
                Font headerFont = game.gameType.GetHeaderFont();
                if (headerFont != null)
                {
                    backBtn.style.unityFontDefinition = FontDefinition.FromFont(headerFont);
                }
                backBtn.clicked += Quit;
            }

            DrawOnlineModeButton();
        }

        private void DrawOnlineModeButton()
        {
            if (statusLabel == null) return;

            Font headerFont = game.gameType.GetHeaderFont();
            if (headerFont != null)
            {
                statusLabel.style.unityFontDefinition = FontDefinition.FromFont(headerFont);
            }

            if (game.remoteContentPackManager.content_pack_list_Mode == RemoteContentPackManager.RemoteContentPackListMode.ERROR_DOWNLOAD)
            {
                statusLabel.text = OFFLINE_DUE_TO_ERROR.Translate();
                statusLabel.style.color = Color.red;
            }
            else if (game.remoteContentPackManager.content_pack_list_Mode == RemoteContentPackManager.RemoteContentPackListMode.DOWNLOADING)
            {
                statusLabel.text = DOWNLOAD_ONGOING.Translate();
                statusLabel.style.color = Color.cyan;
                game.remoteContentPackManager.Register_cb_download(RemoteQuestsListDownload_cb);
            }
            else if (game.remoteContentPackManager.content_pack_list_Mode == RemoteContentPackManager.RemoteContentPackListMode.ONLINE)
            {
                statusLabel.text = ONLINE.Translate();
                statusLabel.style.color = Color.green;
            }
            else
            {
                statusLabel.text = OFFLINE.Translate();
                statusLabel.style.color = Color.red;
            }
        }

        private void RemoteQuestsListDownload_cb(bool is_available)
        {
            DrawOnlineModeButton();
            DrawContentPackList();
        }

        public static void Quit()
        {
            ValkyrieDebug.Log("INFO: Accessing content selection screen");

            new ContentSelectScreen();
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
    }
}
