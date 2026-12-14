using Assets.Scripts.UI.Toolkit;
using UnityEngine.UIElements;

namespace Assets.Scripts.UI.Screens
{
    /// <summary>
    /// Visual showcase of the dual-theme UI Toolkit widget library.
    /// </summary>
    public class WidgetGalleryScreen
    {
        public WidgetGalleryScreen()
        {
            Destroyer.Dialog();
            UIThemeSprites.AddScreenBackdrop();

            VisualElement root = UIDocumentHost.MountScreen("UI/WidgetGalleryScreen");
            if (root == null) return;

            Label title = root.Q<Label>("title-label");
            if (title != null)
            {
                title.text = UITheme.Current.Name == "Descent"
                    ? "WIDGET LIBRARY — QUEST TOME"
                    : "WIDGET LIBRARY — LEDGER";
            }

            Button backBtn = root.Q<Button>("back-btn");
            if (backBtn != null) backBtn.clicked += GameStateManager.MainMenu;

            Button confirmBtn = root.Q<Button>("confirm-btn");
            if (confirmBtn != null) confirmBtn.clicked += GameStateManager.MainMenu;
        }
    }
}
