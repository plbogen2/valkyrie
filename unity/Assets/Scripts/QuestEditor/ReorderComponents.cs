using UnityEngine;
using UnityEngine.UIElements;
using Assets.Scripts.Content;
using System.Collections.Generic;
using Assets.Scripts.UI;
using Assets.Scripts.UI.Toolkit;

public class ReorderComponents
{
    string source = "";
    List<Label> names;

    public ReorderComponents()
    {
        Game game = Game.Get();

        HashSet<string> sources = new HashSet<string>();
        foreach (QuestData.QuestComponent c in game.CurrentQuest.qd.components.Values)
        {
            if (!(c is PerilData)) sources.Add(c.source);
        }

        UIWindowSelectionList select = new UIWindowSelectionList(ReorderSource, new StringKey("val", "SELECT", CommonStringKeys.FILE));
        foreach (string s in sources)
        {
            select.AddItem(s);
        }
        select.Draw();
    }

    public void ReorderSource(string s)
    {
        source = s;
        Draw();
    }

    public void Draw()
    {
        Game game = Game.Get();
        Destroyer.Dialog();

        VisualElement modalLayer = UIDocumentHost.GetModalLayer();
        if (modalLayer == null) return;

        VisualElement overlay = new VisualElement();
        overlay.AddToClassList("valk-modal-backdrop");
        modalLayer.Add(overlay);

        VisualElement panel = new VisualElement();
        panel.AddToClassList("valk-panel");
        panel.style.width = 720;
        panel.style.maxHeight = new Length(86, LengthUnit.Percent);
        UIDocumentHost.ApplyThemeClasses(panel);
        overlay.Add(panel);

        Label title = new Label(source);
        title.AddToClassList("valk-panel-title");
        panel.Add(title);

        ScrollView scroll = new ScrollView(ScrollViewMode.Vertical);
        scroll.AddToClassList("valk-scroll-view");
        scroll.style.height = 460;
        scroll.style.marginBottom = 18;
        panel.Add(scroll);

        names = new List<Label>();
        int index = 0;
        foreach (QuestData.QuestComponent c in game.CurrentQuest.qd.components.Values)
        {
            if (!c.source.Equals(source)) continue;

            int tmp = index++;
            VisualElement row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.marginBottom = 4;
            scroll.Add(row);

            Button moveBtn = new Button(delegate { IncComponent(tmp); });
            moveBtn.text = tmp > 0 ? "△" : " ";
            moveBtn.SetEnabled(tmp > 0);
            moveBtn.AddToClassList("valk-btn");
            moveBtn.AddToClassList("valk-btn-secondary");
            moveBtn.style.width = 38;
            moveBtn.style.height = 30;
            moveBtn.style.marginRight = 8;
            moveBtn.style.paddingLeft = 0;
            moveBtn.style.paddingRight = 0;
            row.Add(moveBtn);

            Label nameLabel = new Label(c.sectionName);
            nameLabel.style.flexGrow = 1;
            nameLabel.style.fontSize = 15;
            nameLabel.style.color = new Color(0.92f, 0.92f, 0.92f);
            nameLabel.style.backgroundColor = new Color(0.14f, 0.16f, 0.21f, 0.95f);
            nameLabel.style.paddingTop = 5;
            nameLabel.style.paddingBottom = 5;
            nameLabel.style.paddingLeft = 10;
            nameLabel.style.paddingRight = 10;
            row.Add(nameLabel);
            names.Add(nameLabel);
        }

        VisualElement footer = new VisualElement();
        footer.AddToClassList("valk-footer");
        panel.Add(footer);

        Button finishBtn = new Button(delegate { Destroyer.Dialog(); });
        finishBtn.text = CommonStringKeys.FINISHED.Translate();
        finishBtn.AddToClassList("valk-btn");
        finishBtn.AddToClassList("valk-btn-start");
        footer.Add(finishBtn);
    }

    public void Update()
    {
        int i = 0;
        foreach (QuestData.QuestComponent c in Game.Get().CurrentQuest.qd.components.Values)
        {
            if (c.source.Equals(source))
            {
                names[i++].text = c.sectionName;
            }
        }
    }

    public void IncComponent(int index)
    {
        string name = names[index].text;
        Game game = Game.Get();
        Dictionary<string, QuestData.QuestComponent> preDict = new Dictionary<string, QuestData.QuestComponent>();
        List<QuestData.QuestComponent> postList = new List<QuestData.QuestComponent>();
        foreach (QuestData.QuestComponent c in game.CurrentQuest.qd.components.Values)
        {
            if (c.sectionName.Equals(name))
            {
                preDict.Add(c.sectionName, c);
            }
            else
            {
                if (c.source.Equals(game.CurrentQuest.qd.components[name].source))
                {
                    foreach (QuestData.QuestComponent post in postList)
                    {
                        preDict.Add(post.sectionName, post);
                    }
                    postList = new List<QuestData.QuestComponent>();
                }
                postList.Add(c);
            }
        }

        foreach (QuestData.QuestComponent post in postList)
        {
            preDict.Add(post.sectionName, post);
        }

        game.CurrentQuest.qd.components = preDict;
        Update();
    }
}
