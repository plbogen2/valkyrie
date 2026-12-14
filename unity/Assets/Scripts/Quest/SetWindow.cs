using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

// SetWindow is used by MoM to toggle fire and investigator elimination
public class SetWindow
{
    private StringKey SET_FIRE = new StringKey("val", "SET_FIRE");
    private StringKey CLEAR_FIRE = new StringKey("val", "CLEAR_FIRE");
    private StringKey INVESTIGATOR_ELIMINATED = new StringKey("val", "INVESTIGATOR_ELIMINATED");
    private StringKey CLEAR_ELIMINATED = new StringKey("val", "CLEAR_ELIMINATED");

    // Construct and display
    public SetWindow()
    {
        Game game = Game.Get();
        foreach (GameObject go in GameObject.FindGameObjectsWithTag(Game.SETWINDOW))
            Object.Destroy(go);

        UIDocumentHost.ClearModals();
        VisualElement modalLayer = UIDocumentHost.GetModalLayer();
        if (modalLayer == null) return;

        VisualElement overlay = new VisualElement();
        overlay.AddToClassList("valk-modal-backdrop");
        modalLayer.Add(overlay);

        VisualElement panel = new VisualElement();
        panel.AddToClassList("valk-panel");
        panel.AddToClassList("valk-setwindow-panel");
        UIDocumentHost.ApplyThemeClasses(panel);
        overlay.Add(panel);

        Button fireBtn = game.CurrentQuest.vars.GetValue("$fire") > 0
            ? new Button(ClearFire) { text = CLEAR_FIRE.Translate() }
            : new Button(SetFire) { text = SET_FIRE.Translate() };
        fireBtn.AddToClassList("valk-btn");
        fireBtn.AddToClassList("valk-setwindow-btn");
        panel.Add(fireBtn);

        Button elimBtn = new Button();
        elimBtn.AddToClassList("valk-btn");
        elimBtn.AddToClassList("valk-setwindow-btn");
        if (game.CurrentQuest.vars.GetValue("#eliminated") > 0)
        {
            if (IsEliminateLocked(game.CurrentQuest.vars))
            {
                elimBtn.text = INVESTIGATOR_ELIMINATED.Translate();
                elimBtn.SetEnabled(false);
            }
            else
            {
                elimBtn.text = CLEAR_ELIMINATED.Translate();
                elimBtn.clicked += Uneliminate;
            }
        }
        else
        {
            elimBtn.text = INVESTIGATOR_ELIMINATED.Translate();
            elimBtn.clicked += Eliminate;
        }
        panel.Add(elimBtn);

        VisualElement footer = new VisualElement();
        footer.AddToClassList("valk-footer");
        panel.Add(footer);

        Button closeBtn = new Button(Destroyer.SetWindow);
        closeBtn.text = CommonStringKeys.CLOSE.Translate();
        closeBtn.AddToClassList("valk-btn");
        closeBtn.AddToClassList("valk-btn-danger");
        footer.Add(closeBtn);
    }

    public void SetFire()
    {
        Game game = Game.Get();
        game.CurrentQuest.vars.SetValue("$fire", 1);
        new SetWindow();
    }

    public void ClearFire()
    {
        Game game = Game.Get();
        game.CurrentQuest.vars.SetValue("$fire", 0);
        new SetWindow();
    }

    public void Eliminate()
    {
        Game game = Game.Get();
        game.CurrentQuest.vars.SetValue("#eliminated", 1);
        new SetWindow();
    }

    public static bool IsEliminateLocked(VarManager vars)
    {
        return vars != null && vars.GetValue("#eliminatedcomplete") > 0.1f;
    }

    public void Uneliminate()
    {
        Game game = Game.Get();
        if (IsEliminateLocked(game.CurrentQuest.vars))
        {
            return;
        }

        game.CurrentQuest.vars.SetValue("#eliminated", 0);
        game.CurrentQuest.vars.SetValue("#eliminatedprev", 0);
        new SetWindow();
    }
}
