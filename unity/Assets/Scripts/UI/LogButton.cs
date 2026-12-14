using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

// Special class for the Log button present while in a quest
public class LogButton
{
    private StringKey LOG = new StringKey("val", "LOG");

    public LogButton()
    {
        Game game = Game.Get();
        if (game.editMode) return;
        if (game.gameType is MoMGameType) return;

        VisualElement hud = UIDocumentHost.GetHudLayer();
        if (hud == null) return;
        hud.Q<Button>("valk-hud-log")?.RemoveFromHierarchy();

        Button btn = new Button(Log);
        btn.name = "valk-hud-log";
        btn.text = LOG.Translate();
        btn.AddToClassList("valk-btn");
        btn.AddToClassList("valk-hud-d2e-btn");
        btn.AddToClassList("valk-hud-d2e-log");
        UIDocumentHost.ApplyThemeClasses(btn);
        Font headerFont = game.gameType.GetHeaderFont();
        if (headerFont != null) btn.style.unityFontDefinition = FontDefinition.FromFont(headerFont);
        hud.Add(btn);
    }

    // When pressed bring up the appropriate menu
    public void Log()
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null) return;
        if (GameObject.FindGameObjectWithTag(Game.ACTIVATION) != null) return;
        if (UIDocumentHost.GetModalLayer().childCount > 0) return;
        new LogWindow();
    }
}
