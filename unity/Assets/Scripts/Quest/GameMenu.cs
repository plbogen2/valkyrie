using Assets.Scripts.Content;
using Assets.Scripts.UI.Screens;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

// In quest game menu
public class GameMenu
{
    private static readonly StringKey SAVE = new StringKey("val", "SAVE");
    private static readonly StringKey MAIN_MENU = new StringKey("val", "MAIN_MENU");
    private static readonly StringKey UNDO = new StringKey("val", "UNDO");

    // Open the menu
    public static void Create()
    {
        Game game = Game.Get();
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null || UIDocumentHost.GetModalLayer().childCount > 0)
        {
            return;
        }

        if (GameObject.FindGameObjectWithTag(Game.ACTIVATION) != null)
        {
            return;
        }

        // Take screen shot for save before menu is drawn
        game.cc.TakeScreenshot(delegate { Draw(); });
    }

    public static void Draw()
    {
        Game game = Game.Get();
        Font headerFont = game.gameType.GetHeaderFont();

        UIDocumentHost.ClearModals();
        VisualElement modalLayer = UIDocumentHost.GetModalLayer();
        if (modalLayer == null) return;

        VisualElement overlay = new VisualElement();
        overlay.AddToClassList("valk-modal-backdrop");
        modalLayer.Add(overlay);

        VisualElement panel = new VisualElement();
        panel.AddToClassList("valk-panel");
        panel.AddToClassList("valk-gamemenu-panel");
        UIDocumentHost.ApplyThemeClasses(panel);
        overlay.Add(panel);

        panel.Add(BuildMenuButton(UNDO.Translate(), headerFont, Undo));
        panel.Add(BuildMenuButton(SAVE.Translate(), headerFont, Save));

        if (game.testMode)
        {
            panel.Add(BuildMenuButton(new StringKey("val", "EDITOR").Translate(), headerFont, Editor));
            panel.Add(BuildMenuButton(new StringKey("val", "RELOAD").Translate(), headerFont, ToolsButton.HotReloadTest));
        }
        else
        {
            panel.Add(BuildMenuButton(MAIN_MENU.Translate(), headerFont, Quit));
        }

        Button cancelBtn = BuildMenuButton(CommonStringKeys.CANCEL.Translate(), headerFont, Destroyer.Dialog);
        cancelBtn.AddToClassList("valk-btn-danger");
        cancelBtn.AddToClassList("valk-gamemenu-btn-last");
        panel.Add(cancelBtn);
    }

    private static Button BuildMenuButton(string text, Font headerFont, System.Action onClick)
    {
        Button btn = new Button(onClick);
        btn.text = text;
        btn.AddToClassList("valk-btn");
        btn.AddToClassList("valk-gamemenu-btn");
        if (headerFont != null)
        {
            btn.style.unityFontDefinition = FontDefinition.FromFont(headerFont);
        }
        return btn;
    }

    public static void Undo()
    {
        Game game = Game.Get();
        Destroyer.Dialog();
        game.CurrentQuest.Undo();
    }

    public static void Save()
    {
        Destroyer.Dialog();
        new SaveSelectScreen(true);
    }

    public static void Quit()
    {
        Destroyer.Dialog();
        SaveManager.Save(0, true);
    }

    public static void Editor()
    {
        GameStateManager.Editor.EditCurrentQuest();
    }
}
