using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

// Special class for the Skills button present while in a quest
public class SkillButton
{
    private StringKey SKILLS = new StringKey("val", "SKILLS");

    public SkillButton()
    {
        Game game = Game.Get();
        if (game.editMode) return;
        if (game.gameType is MoMGameType) return;

        VisualElement hud = UIDocumentHost.GetHudLayer();
        if (hud == null) return;
        hud.Q<Button>("valk-hud-skills")?.RemoveFromHierarchy();

        Button btn = new Button(Skills);
        btn.name = "valk-hud-skills";
        btn.text = SKILLS.Translate();
        btn.AddToClassList("valk-btn");
        btn.AddToClassList("valk-hud-d2e-btn");
        btn.AddToClassList("valk-hud-d2e-skills");
        UIDocumentHost.ApplyThemeClasses(btn);
        Font headerFont = game.gameType.GetHeaderFont();
        if (headerFont != null) btn.style.unityFontDefinition = FontDefinition.FromFont(headerFont);
        hud.Add(btn);
    }

    // When pressed bring up the appropriate menu
    public void Skills()
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null) return;
        if (GameObject.FindGameObjectWithTag(Game.ACTIVATION) != null) return;
        if (UIDocumentHost.GetModalLayer().childCount > 0) return;
        new SkillWindow();
    }
}
