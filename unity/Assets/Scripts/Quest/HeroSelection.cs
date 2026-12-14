using System.Collections.Generic;
using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

// Hero selection options
// This comes up when selecting a hero icon to pick hero
public class HeroSelection
{
    public Dictionary<string, VisualElement> buttons;

    public HeroSelection()
    {
        Draw();
    }

    public void Draw()
    {
        Destroyer.Dialog();

        Game game = Game.Get();
        List<string> heroList = new List<string>(game.cd.Keys<HeroData>());
        heroList.Sort();

        VisualElement hud = UIDocumentHost.GetHudLayer();
        if (hud == null) return;
        hud.Q<VisualElement>("valk-hero-select")?.RemoveFromHierarchy();

        VisualElement panel = new VisualElement();
        panel.name = "valk-hero-select";
        panel.AddToClassList("valk-heroselect-panel");
        UIDocumentHost.ApplyThemeClasses(panel);
        hud.Add(panel);

        ScrollView scroll = new ScrollView();
        scroll.AddToClassList("valk-scroll-view");
        scroll.AddToClassList("valk-heroselect-scroll");
        panel.Add(scroll);

        VisualElement grid = new VisualElement();
        grid.AddToClassList("valk-heroselect-grid");
        scroll.Add(grid);

        buttons = new Dictionary<string, VisualElement>();
        foreach (string hero in heroList)
        {
            HeroData hd = game.cd.Get<HeroData>(hero);
            Texture2D newTex = ContentData.FileToTexture(hd.image);

            string capturedHero = hero;
            VisualElement card = new VisualElement();
            card.AddToClassList("valk-heroselect-card");
            card.RegisterCallback<ClickEvent>(_ => Select(capturedHero));

            if (newTex != null)
            {
                Image portrait = new Image();
                portrait.pickingMode = PickingMode.Ignore;
                portrait.image = newTex;
                portrait.scaleMode = ScaleMode.ScaleToFit;
                portrait.AddToClassList("valk-heroselect-portrait");
                card.Add(portrait);
            }

            Label nameLbl = new Label(hd.name.Translate());
            nameLbl.pickingMode = PickingMode.Ignore;
            nameLbl.AddToClassList("valk-heroselect-name");
            card.Add(nameLbl);

            buttons.Add(hero, card);
            grid.Add(card);
        }

        Update();
    }

    public void Select(string name)
    {
        Game game = Game.Get();
        HeroData hData = null;
        foreach (HeroData hd in game.cd.Values<HeroData>())
        {
            if (hd.sectionName.Equals(name))
            {
                hData = hd;
                break;
            }
        }
        foreach (Quest.Hero h in game.CurrentQuest.heroes)
        {
            if (hData == h.heroData)
            {
                return;
            }
        }
        foreach (Quest.Hero h in game.CurrentQuest.heroes)
        {
            if (h.heroData == null)
            {
                h.heroData = hData;
                game.heroCanvas.UpdateImages();
                Update();
                return;
            }
        }
    }

    public void Update()
    {
        if (buttons == null) return;
        foreach (KeyValuePair<string, VisualElement> kv in buttons)
        {
            bool selected = false;
            foreach (Quest.Hero h in Game.Get().CurrentQuest.heroes)
            {
                if (h.heroData != null && h.heroData.sectionName.Equals(kv.Key))
                {
                    selected = true;
                }
            }

            kv.Value.EnableInClassList("valk-heroselect-card--selected", selected);
        }
    }
}
