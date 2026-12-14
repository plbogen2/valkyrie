using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

// Used to display remaining morale
public class MoraleDisplay
{
    private readonly Label md;

    // Construct and display
    public MoraleDisplay()
    {
        VisualElement hud = UIDocumentHost.GetHudLayer();
        hud?.Q<Label>("valk-hud-morale")?.RemoveFromHierarchy();

        md = new Label();
        md.name = "valk-hud-morale";
        md.AddToClassList("valk-hud-morale");
        hud?.Add(md);

        Update();
    }

    // Update must be called if the morale is changed
    public void Update()
    {
        if (md == null) return;
        Game game = Game.Get();
        int morale = Mathf.RoundToInt(game.CurrentQuest.vars.GetValue("$%morale"));
        if (morale < 0)
        {
            morale = 0;
        }
        md.text = morale.ToString();
    }
}
