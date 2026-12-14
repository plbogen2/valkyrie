using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

// Special class for the Menu button present while in a quest
public class MenuButton
{
    private StringKey MENU = new StringKey("val", "MENU");

    public MenuButton()
    {
        Game game = Game.Get();
        VisualElement hud = UIDocumentHost.GetHudLayer();
        if (hud == null) return;
        hud.Q<Button>("valk-hud-menu")?.RemoveFromHierarchy();

        Button btn = new Button(Menu);
        btn.name = "valk-hud-menu";
        btn.text = MENU.Translate();
        btn.AddToClassList("valk-btn");
        btn.AddToClassList("valk-hud-menu-btn");
        if (game.editMode)
        {
            btn.AddToClassList("valk-hud-menu-btn--editor");
        }
        UIDocumentHost.ApplyThemeClasses(btn);
        Font headerFont = game.gameType.GetHeaderFont();
        if (headerFont != null) btn.style.unityFontDefinition = FontDefinition.FromFont(headerFont);
        hud.Add(btn);
    }

    // When pressed bring up the appropriate menu
    public void Menu()
    {
        Game game = Game.Get();
        if (game.editMode)
        {
            EditorMenu.Create();
        }
        else
        {
            GameMenu.Create();
        }
    }
}
