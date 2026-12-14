using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;
using ValkyrieTools;

// Monster information dialog (additional rules)
public class InfoDialog
{
    public InfoDialog(Quest.Monster m)
    {
        if (m == null)
        {
            ValkyrieDebug.Log("Warning: Invalid monster type requested.");
            return;
        }

        UIDocumentHost.ClearModals();
        VisualElement modalLayer = UIDocumentHost.GetModalLayer();
        if (modalLayer == null) return;

        VisualElement overlay = new VisualElement();
        overlay.AddToClassList("valk-modal-backdrop");
        modalLayer.Add(overlay);

        VisualElement panel = new VisualElement();
        panel.AddToClassList("valk-panel");
        panel.AddToClassList("valk-infodialog-panel");
        UIDocumentHost.ApplyThemeClasses(panel);
        overlay.Add(panel);

        string monsterInfoSymbolsReplace = string.Empty;
        if (m.monsterData != null && m.monsterData.info != null)
        {
            monsterInfoSymbolsReplace = EventManager.OutputSymbolReplace(m.monsterData.info.Translate());
        }

        ScrollView infoScroll = new ScrollView();
        infoScroll.AddToClassList("valk-scroll-view");
        infoScroll.AddToClassList("valk-infodialog-scroll");
        panel.Add(infoScroll);

        Label infoLbl = new Label(monsterInfoSymbolsReplace);
        infoLbl.AddToClassList("valk-about-body");
        infoScroll.Add(infoLbl);

        if (m.unique && m.uniqueText.KeyExists())
        {
            Label uniqueTitle = new Label(m.uniqueTitle.Translate());
            uniqueTitle.AddToClassList("valk-infodialog-unique-title");
            panel.Add(uniqueTitle);

            string uniqueText = EventManager.OutputSymbolReplace(m.uniqueText.Translate().Replace("\\n", "\n"));
            Label uniqueLbl = new Label(uniqueText);
            uniqueLbl.AddToClassList("valk-about-body");
            uniqueLbl.AddToClassList("valk-infodialog-unique-box");
            panel.Add(uniqueLbl);
        }

        VisualElement footer = new VisualElement();
        footer.AddToClassList("valk-footer");
        panel.Add(footer);

        Button closeBtn = new Button(onClose);
        closeBtn.text = CommonStringKeys.CLOSE.Translate();
        closeBtn.AddToClassList("valk-btn");
        closeBtn.AddToClassList("valk-btn-danger");
        footer.Add(closeBtn);
    }

    // Close cleans up
    public void onClose()
    {
        UIDocumentHost.ClearModals();
        foreach (GameObject go in GameObject.FindGameObjectsWithTag(Game.DIALOG))
            Object.Destroy(go);
    }
}
