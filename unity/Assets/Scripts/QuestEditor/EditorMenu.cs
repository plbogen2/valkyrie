using Assets.Scripts.Content;
using Assets.Scripts.UI;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

// Menu popup when in editor
public class EditorMenu
{
    private static readonly StringKey SAVE = new StringKey("val", "SAVE");
    private static readonly StringKey RELOAD = new StringKey("val", "RELOAD");
    private static readonly StringKey MAIN_MENU = new StringKey("val", "MAIN_MENU");
    private static readonly StringKey OPEN_IN_FILE_MANAGER = new StringKey("val", "OPEN_IN_FILE_MANAGER");

    public static void Create()
    {
        Game game = Game.Get();
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null)
        {
            return;
        }

        VisualElement modalLayer = UIDocumentHost.GetModalLayer();
        if (modalLayer == null || modalLayer.childCount > 0)
        {
            return;
        }

        VisualElement overlay = new VisualElement();
        overlay.AddToClassList("valk-modal-backdrop");
        modalLayer.Add(overlay);

        VisualElement panel = new VisualElement();
        panel.AddToClassList("valk-panel");
        panel.AddToClassList("valk-gamemenu-panel");
        UIDocumentHost.ApplyThemeClasses(panel);
        overlay.Add(panel);

        AddMenuButton(panel, SAVE.Translate(), QuestEditor.Save, false);
        AddMenuButton(panel, RELOAD.Translate(), delegate { QuestEditor.Reload(game.CurrentQuest.originalPath); }, false);
        AddMenuButton(panel, OPEN_IN_FILE_MANAGER.Translate(), delegate { Application.OpenURL(game.CurrentQuest.originalPath); }, false);
        AddMenuButton(panel, MAIN_MENU.Translate(), GameStateManager.MainMenu, false);
        AddMenuButton(panel, CommonStringKeys.CANCEL.Translate(), Destroyer.Dialog, true, isDestructive: true);
    }

    private static void AddMenuButton(VisualElement parent, string text, System.Action onClick, bool isLast, bool isDestructive = false)
    {
        Button btn = new Button(() => onClick?.Invoke());
        btn.text = text;
        btn.AddToClassList("valk-btn");
        btn.AddToClassList(isDestructive ? "valk-btn-destructive" : "valk-btn-secondary");
        btn.AddToClassList("valk-gamemenu-btn");
        if (isLast)
        {
            btn.AddToClassList("valk-gamemenu-btn-last");
        }
        parent.Add(btn);
    }
}
