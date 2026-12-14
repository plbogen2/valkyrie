using UnityEngine;
using UnityEngine.UIElements;
using Assets.Scripts.Content;
using Assets.Scripts.UI;
using Assets.Scripts.UI.Toolkit;
using System.Security.Cryptography;
using System.IO;
using Ionic.Zip;
using ValkyrieTools;
using System.Collections.Generic;
using Assets.Scripts;

public class EditorTools
{
    private static readonly StringKey VALIDATE_SCENARIO = new StringKey("val", "VALIDATE_SCENARIO");
    private static readonly StringKey OPTIMIZE_LOCALIZATION = new StringKey("val", "OPTIMIZE_LOCALIZATION");
    private static readonly StringKey CREATE_PACKAGE = new StringKey("val", "CREATE_PACKAGE");
    private static readonly StringKey REORDER_COMPONENTS = new StringKey("val", "REORDER_COMPONENTS");

    public static void Create()
    {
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

        Label title = new Label("Tools");
        title.AddToClassList("valk-panel-title");
        panel.Add(title);

        AddToolButton(panel, VALIDATE_SCENARIO.Translate(), Validate_Scenario, false);
        AddToolButton(panel, OPTIMIZE_LOCALIZATION.Translate(), Optimize_Localization, false);
        AddToolButton(panel, CREATE_PACKAGE.Translate(), CreatePackage, false);
        AddToolButton(panel, REORDER_COMPONENTS.Translate(), delegate { new ReorderComponents(); }, false);
        AddToolButton(panel, "Node Graph", delegate { new EditorGraphWindow(); }, false);
        AddToolButton(panel, CommonStringKeys.CANCEL.Translate(), Destroyer.Dialog, true, isDestructive: true);
    }

    private static void AddToolButton(VisualElement parent, string text, System.Action onClick, bool isLast, bool isDestructive = false)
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

    /// <summary>
    /// Check the scenario to find possible bugs (Issue #56)
    /// </summary>
    private static void Validate_Scenario()
    {
        Destroyer.Dialog();
        Game game = Game.Get();
        DictionaryI18n questDict = null;
        LocalizationRead.dicts.TryGetValue("qst", out questDict);
        List<string> warnings = QuestValidator.Validate(
            game.CurrentQuest.qd,
            game.gameType is MoMGameType,
            game.cd.GetAll<ItemData>(),
            questDict,
            game.cd.GetAll<TileSideData>());

        foreach (string w in warnings)
        {
            ValkyrieDebug.Log("Validation warning: " + w);
        }

        VisualElement modalLayer = UIDocumentHost.GetModalLayer();
        if (modalLayer == null) return;

        VisualElement overlay = new VisualElement();
        overlay.AddToClassList("valk-modal-backdrop");
        modalLayer.Add(overlay);

        VisualElement panel = new VisualElement();
        panel.AddToClassList("valk-panel");
        panel.style.width = 760;
        panel.style.maxHeight = new Length(82, LengthUnit.Percent);
        UIDocumentHost.ApplyThemeClasses(panel);
        overlay.Add(panel);

        Label title = new Label(VALIDATE_SCENARIO.Translate());
        title.AddToClassList("valk-panel-title");
        panel.Add(title);

        ScrollView scroll = new ScrollView(ScrollViewMode.Vertical);
        scroll.AddToClassList("valk-scroll-view");
        scroll.style.height = 420;
        scroll.style.marginBottom = 18;
        scroll.style.paddingLeft = 8;
        scroll.style.paddingRight = 8;
        panel.Add(scroll);

        if (warnings.Count == 0)
        {
            Label okLabel = new Label("No validation issues found.");
            okLabel.style.color = new Color(0.38f, 0.86f, 0.45f);
            okLabel.style.fontSize = 16;
            okLabel.style.marginTop = 8;
            scroll.Add(okLabel);
        }
        else
        {
            foreach (string w in warnings)
            {
                Label warnLabel = new Label(w);
                warnLabel.style.color = new Color(0.98f, 0.84f, 0.28f);
                warnLabel.style.fontSize = 15;
                warnLabel.style.whiteSpace = WhiteSpace.Normal;
                warnLabel.style.marginBottom = 8;
                scroll.Add(warnLabel);
            }
        }

        VisualElement footer = new VisualElement();
        footer.AddToClassList("valk-footer");
        panel.Add(footer);

        Button closeBtn = new Button(Destroyer.Dialog);
        closeBtn.text = CommonStringKeys.CLOSE.Translate();
        closeBtn.AddToClassList("valk-btn");
        closeBtn.AddToClassList("valk-btn-destructive");
        footer.Add(closeBtn);
    }

    /// <summary>
    /// Create keys to repeated texts and reference it
    /// </summary>
    private static void Optimize_Localization()
    {

    }

    /// <summary>
    /// Create a .valkyrie package and associated meta data
    /// </summary>
    private static void CreatePackage()
    {
        Destroyer.Dialog();
        Game game = Game.Get();

        // save content before creating the package
        QuestEditor.Save();

        string packageName = Path.GetFileName(Path.GetDirectoryName(game.CurrentQuest.qd.questPath));
        try
        {
            string desktopDir = System.Environment.GetFolderPath(System.Environment.SpecialFolder.Desktop);
            string destination = Path.Combine(desktopDir, packageName);
            int postfix = 2;
            while (Directory.Exists(destination))
            {
                destination = Path.Combine(desktopDir, packageName + postfix++);
            }
            Directory.CreateDirectory(destination);

            string packageFile = Path.Combine(destination, packageName + ValkyrieConstants.ScenarioDownloadContainerExtension);

            using (var zip = new ZipFile())
            {
                zip.AddDirectory(Path.GetDirectoryName(game.CurrentQuest.qd.questPath));
                zip.Save(packageFile);
            }

            // Append sha version
            using (FileStream stream = File.OpenRead(packageFile))
            {
                byte[] checksum = SHA256Managed.Create().ComputeHash(stream);
                game.CurrentQuest.qd.quest.version = System.BitConverter.ToString(checksum);
            }

            string icon = game.CurrentQuest.qd.quest.image.Replace('\\', '/');
            if (icon.Length > 0)
            {
                string iconName = Path.GetFileName(icon);
                // Temp hack to get ToString to output local file
                game.CurrentQuest.qd.quest.image = iconName;
                string src = Path.Combine(Path.GetDirectoryName(game.CurrentQuest.qd.questPath), icon);
                string dest = Path.Combine(destination, iconName);
                File.Copy(src, dest);
            }
            string manifest = game.CurrentQuest.qd.quest.ToString();
            // Restore icon
            game.CurrentQuest.qd.quest.image = icon;

            foreach (KeyValuePair<string, string> kv in LocalizationRead.selectDictionary("qst").ExtractAllMatches("quest.name"))
            {
                manifest += "name." + kv.Key + "=" + kv.Value + System.Environment.NewLine;
            }

            foreach (KeyValuePair<string, string> kv in LocalizationRead.selectDictionary("qst").ExtractAllMatches("quest.synopsys"))
            {
                manifest += "synopsys." + kv.Key + "=" + kv.Value.Replace("\n", "").Replace("\r", "") + System.Environment.NewLine;
            }

            foreach (KeyValuePair<string, string> kv in LocalizationRead.selectDictionary("qst").ExtractAllMatches("quest.description"))
            {
                manifest += "description." + kv.Key + "=" + kv.Value.Replace("\n", "\\n").Replace("\r", "") + System.Environment.NewLine;
            }

            foreach (KeyValuePair<string, string> kv in LocalizationRead.selectDictionary("qst").ExtractAllMatches("quest.authors"))
            {
                manifest += "authors." + kv.Key + "=" + kv.Value.Replace("\n", "\\n").Replace("\\r", "") + System.Environment.NewLine;
            }

            foreach (KeyValuePair<string, string> kv in LocalizationRead.selectDictionary("qst").ExtractAllMatches("quest.authors_short"))
            {
                manifest += "authors_short." + kv.Key + "=" + kv.Value.Replace("\n", "").Replace("\r", "") + System.Environment.NewLine;
            }

            File.WriteAllText(Path.Combine(destination, packageName + ".ini"), manifest);
        }
        catch (System.IO.IOException e)
        {
            ValkyrieDebug.Log("Warning: Unable to write to valkyrie package." + e.Message);
        }
    }
}
