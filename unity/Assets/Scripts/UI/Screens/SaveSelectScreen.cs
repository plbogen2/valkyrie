using System.Collections.Generic;
using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

namespace Assets.Scripts.UI.Screens
{
    class SaveSelectScreen
    {
        public bool save;
        private readonly List<SaveManager.SaveData> saves;
        private readonly StringKey SELECT_SAVE = new StringKey("val", "SELECT_SAVE");
        private readonly StringKey SAVE = new StringKey("val", "SAVE");
        private readonly StringKey AUTOSAVE = new StringKey("val", "AUTOSAVE");

        public SaveSelectScreen(bool performSave = false, Texture2D s = null)
        {
            save = performSave;
            if (!save)
            {
                Destroyer.Destroy();
            }

            saves = SaveManager.GetSaves();
            CreateElements();
        }

        private void CreateElements()
        {
            if (!save)
            {
                UIThemeSprites.AddScreenBackdrop();
            }

            VisualElement root = UIDocumentHost.MountScreen("UI/SaveSelectScreen");
            if (root == null) return;

            Label title = root.Q<Label>("title-label");
            if (title != null) title.text = SELECT_SAVE.Translate().ToUpperInvariant();

            VisualElement slots = root.Q<VisualElement>("slots-container");
            if (slots != null)
            {
                slots.Clear();
                for (int i = 0; i < saves.Count; i++)
                {
                    if (i == 0 && save) continue;

                    int slotIdx = i;
                    if (saves[i].valid)
                    {
                        slots.Add(BuildValidSaveCard(slotIdx, saves[i]));
                    }
                    else
                    {
                        slots.Add(BuildEmptySaveCard(slotIdx));
                    }
                }
            }

            Button cancelBtn = root.Q<Button>("cancel-btn");
            if (cancelBtn != null)
            {
                if (save)
                {
                    cancelBtn.text = CommonStringKeys.CANCEL.Translate();
                    cancelBtn.clicked += Destroyer.Dialog;
                }
                else
                {
                    cancelBtn.text = CommonStringKeys.BACK.Translate();
                    cancelBtn.clicked += GameStateManager.MainMenu;
                }
            }
        }

        private VisualElement BuildValidSaveCard(int slotIdx, SaveManager.SaveData data)
        {
            Button card = new Button();
            card.AddToClassList("valk-save-card");
            card.clicked += () => Select(slotIdx);

            if (data.image != null)
            {
                Image thumb = new Image();
                thumb.AddToClassList("valk-save-thumb");
                thumb.image = data.image;
                thumb.scaleMode = ScaleMode.ScaleToFit;
                thumb.pickingMode = PickingMode.Ignore;
                card.Add(thumb);
            }

            VisualElement info = new VisualElement();
            info.AddToClassList("valk-save-info");
            info.pickingMode = PickingMode.Ignore;

            VisualElement header = new VisualElement();
            header.AddToClassList("valk-save-header-row");
            header.pickingMode = PickingMode.Ignore;

            string name = slotIdx == 0 ? AUTOSAVE.Translate() : (SAVE.Translate() + " " + slotIdx);
            Label nameLabel = new Label(name);
            nameLabel.AddToClassList("valk-save-name");
            nameLabel.pickingMode = PickingMode.Ignore;

            Label dateLabel = new Label(data.saveTime.ToString());
            dateLabel.AddToClassList("valk-save-date");
            dateLabel.pickingMode = PickingMode.Ignore;

            header.Add(nameLabel);
            header.Add(dateLabel);

            Label questLabel = new Label(data.quest_name);
            questLabel.AddToClassList("valk-save-quest");
            questLabel.pickingMode = PickingMode.Ignore;

            info.Add(header);
            info.Add(questLabel);
            card.Add(info);
            return card;
        }

        private VisualElement BuildEmptySaveCard(int slotIdx)
        {
            Button emptyBtn = new Button();
            emptyBtn.AddToClassList("valk-save-empty");
            emptyBtn.text = SAVE.Translate() + " " + slotIdx + " — Empty";
            emptyBtn.clicked += () => Select(slotIdx);
            return emptyBtn;
        }

        public void Select(int num)
        {
            if (save)
            {
                SaveManager.Save(num);
                Destroyer.Dialog();
            }
            else if (saves[num].valid)
            {
                SaveManager.Load(num);
            }
        }
    }
}
