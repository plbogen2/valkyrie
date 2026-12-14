using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

// Window with Monster activation
public class ActivateDialog
{
    public Quest.Monster monster;
    public bool master;
    private readonly StringKey ACTIONS = new StringKey("val", "ACTIONS");
    private readonly StringKey MONSTER_MASTER = new StringKey("val", "MONSTER_MASTER");
    private readonly StringKey MONSTER_MINION = new StringKey("val", "MONSTER_MINION");
    private readonly StringKey ACTIVATED = new StringKey("val", "ACTIVATED");

    public ActivateDialog(Quest.Monster m, bool masterIn, bool singleStep = false)
    {
        monster = m;
        master = masterIn;
        CreateWindow(singleStep);
    }

    virtual public void CreateWindow(bool singleStep = false)
    {
        Destroyer.Dialog();

        VisualElement modalLayer = UIDocumentHost.GetModalLayer();
        if (modalLayer == null) return;

        VisualElement overlay = new VisualElement();
        overlay.name = "valk-activation";
        overlay.AddToClassList("valk-modal-backdrop");
        modalLayer.Add(overlay);

        VisualElement panel = new VisualElement();
        panel.AddToClassList("valk-panel");
        panel.AddToClassList("valk-activate-panel");
        UIDocumentHost.ApplyThemeClasses(panel);
        overlay.Add(panel);

        Button nameBtn = new Button(() => new InfoDialog(monster));
        nameBtn.text = monster.monsterData.name.Translate();
        nameBtn.AddToClassList("valk-btn");
        nameBtn.AddToClassList("valk-setwindow-btn");
        panel.Add(nameBtn);

        if (monster.currentActivation.effect.Length > 0)
        {
            VisualElement effectBox = new VisualElement();
            effectBox.AddToClassList("valk-activate-box");
            Label effectLbl = new Label(monster.currentActivation.effect.Replace("\\n", "\n"));
            effectLbl.AddToClassList("valk-about-body");
            effectBox.Add(effectLbl);
            panel.Add(effectBox);
        }

        Label hdr = new Label(
            singleStep ? ACTIONS.Translate()
            : (master ? MONSTER_MASTER.Translate() : MONSTER_MINION.Translate()));
        hdr.AddToClassList("valk-title");
        if (!singleStep && master)
        {
            hdr.style.color = new Color(1f, 0.42f, 0.42f, 1f);
        }
        panel.Add(hdr);

        string activationText = master ? monster.currentActivation.masterActions : monster.currentActivation.minionActions;
        VisualElement actBox = new VisualElement();
        actBox.AddToClassList("valk-activate-box");
        if (master && !singleStep) actBox.AddToClassList("valk-activate-box--master");
        Label actLbl = new Label(activationText);
        actLbl.AddToClassList("valk-about-body");
        actBox.Add(actLbl);
        panel.Add(actBox);

        VisualElement footer = new VisualElement();
        footer.AddToClassList("valk-footer");
        panel.Add(footer);

        Button doneBtn = new Button(activated);
        doneBtn.text = singleStep
            ? ACTIVATED.Translate()
            : new StringKey("val", "X_ACTIVATED", master ? MONSTER_MASTER : MONSTER_MINION).Translate();
        doneBtn.AddToClassList("valk-btn");
        doneBtn.AddToClassList(master && !singleStep ? "valk-btn-danger" : "valk-btn-primary");
        footer.Add(doneBtn);
    }

    virtual public void activated()
    {
        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null) return;
        UIDocumentHost.GetModalLayer()?.Q<VisualElement>("valk-activation")?.RemoveFromHierarchy();
        foreach (GameObject go in GameObject.FindGameObjectsWithTag(Game.ACTIVATION))
            Object.Destroy(go);
        Game.Get().roundControl.MonsterActivated();
    }
}
