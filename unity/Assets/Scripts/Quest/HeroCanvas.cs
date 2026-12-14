using System.Collections.Generic;
using Assets.Scripts.Content;
using Assets.Scripts.UI.Screens;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

// This class is for drawing hero images on the screen
public class HeroCanvas : MonoBehaviour
{
    public float offset;
    public Dictionary<int, Image> icons;
    public Dictionary<int, Image> icon_frames;
    public static float heroSize = 4;
    public static float offsetStart = 3.75f;
    public HeroSelection heroSelection;

    private VisualElement heroesContainer;

    public void SetupUI()
    {
        icons = new Dictionary<int, Image>();
        icon_frames = new Dictionary<int, Image>();
        offset = offsetStart;

        VisualElement hud = UIDocumentHost.GetHudLayer();
        hud?.Q<VisualElement>("valk-hud-heroes")?.RemoveFromHierarchy();

        heroesContainer = new VisualElement();
        heroesContainer.name = "valk-hud-heroes";
        heroesContainer.pickingMode = PickingMode.Ignore;
        heroesContainer.AddToClassList("valk-hud-heroes");
        UIDocumentHost.ApplyThemeClasses(heroesContainer);
        hud?.Add(heroesContainer);

        Game game = Game.Get();
        foreach (Quest.Hero h in game.CurrentQuest.heroes)
            AddHero(h, game);
    }

    public void Clean()
    {
        icons = null;
        icon_frames = null;
        heroesContainer?.RemoveFromHierarchy();
        heroesContainer = null;
        foreach (GameObject go in GameObject.FindGameObjectsWithTag("herodisplay"))
            Object.Destroy(go);
    }

    private void AddHero(Quest.Hero h, Game game)
    {
        if (heroesContainer == null) return;

        Texture2D frameTex = game.gameType is MoMGameType
            ? Resources.Load<Texture2D>("sprites/borders/momframeempty")
            : Resources.Load<Texture2D>("sprites/borders/grey_frame");

        if (h.heroData != null)
        {
            frameTex = game.gameType is MoMGameType
                ? Resources.Load<Texture2D>("sprites/borders/momframe")
                : Resources.Load<Texture2D>("sprites/borders/blue_frame");
        }

        int heroId = h.id;
        VisualElement slot = new VisualElement();
        slot.AddToClassList("valk-hero-slot");
        slot.RegisterCallback<ClickEvent>(_ => HeroDiag(heroId));
        if (game.CurrentQuest.heroes.Count > 5)
        {
            float scaledSize = Mathf.Max(64f, 520f / game.CurrentQuest.heroes.Count);
            slot.style.width = scaledSize;
            slot.style.height = scaledSize;
            slot.style.marginBottom = 6;
        }

        Image portrait = new Image();
        portrait.pickingMode = PickingMode.Ignore;
        portrait.scaleMode = ScaleMode.ScaleToFit;
        portrait.AddToClassList("valk-hero-slot-portrait");
        if (h.heroData != null)
        {
            portrait.image = ContentData.FileToTexture(h.heroData.image);
            portrait.tintColor = Color.white;
        }
        else
        {
            portrait.tintColor = Color.clear;
        }
        slot.Add(portrait);

        Image frame = new Image();
        frame.pickingMode = PickingMode.Ignore;
        frame.scaleMode = ScaleMode.StretchToFill;
        frame.AddToClassList("valk-hero-slot-frame");
        frame.style.width = Length.Percent(100);
        frame.style.height = Length.Percent(100);
        frame.tintColor = Color.white;
        frame.image = frameTex;
        slot.Add(frame);

        icons.Add(h.id, portrait);
        icon_frames.Add(h.id, frame);
        heroesContainer.Add(slot);
    }

    public void UpdateStatus()
    {
        if (icons == null || icon_frames == null) return;

        Game game = Game.Get();
        foreach (Quest.Hero h in game.CurrentQuest.heroes)
        {
            if (!icons.ContainsKey(h.id) || !icon_frames.ContainsKey(h.id)) continue;

            icons[h.id].tintColor = Color.white;
            icon_frames[h.id].tintColor = Color.white;

            if (h.defeated)
            {
                icons[h.id].tintColor = new Color(0.2f, 0.2f, 0.2f, 1f);
            }
            if (h.activated)
            {
                icon_frames[h.id].tintColor = new Color(0.2f, 0.2f, 0.2f, 1f);
            }
            if (h.heroData == null)
            {
                icons[h.id].tintColor = Color.clear;
                icon_frames[h.id].tintColor = game.CurrentQuest.heroesSelected ? Color.clear : Color.white;
            }
            if (h.selected)
            {
                icon_frames[h.id].tintColor = Color.green;
            }
        }
    }

    public void UpdateImages()
    {
        if (icons == null || icon_frames == null) return;

        Game game = Game.Get();

        foreach (Quest.Hero h in game.CurrentQuest.heroes)
        {
            if (!icons.ContainsKey(h.id) || !icon_frames.ContainsKey(h.id)) continue;

            Texture2D frameTex = game.gameType is MoMGameType
                ? Resources.Load<Texture2D>("sprites/borders/momframeempty")
                : Resources.Load<Texture2D>("sprites/borders/grey_frame");

            icons[h.id].tintColor = Color.clear;
            icon_frames[h.id].tintColor = Color.clear;

            if (!game.CurrentQuest.heroesSelected)
            {
                icon_frames[h.id].tintColor = Color.white;
            }

            if (h.heroData != null)
            {
                frameTex = game.gameType is MoMGameType
                    ? Resources.Load<Texture2D>("sprites/borders/momframe")
                    : Resources.Load<Texture2D>("sprites/borders/blue_frame");

                Texture2D heroTex = ContentData.FileToTexture(h.heroData.image);
                if (heroTex != null)
                {
                    icons[h.id].image = heroTex;
                }
                icons[h.id].tintColor = Color.white;
                icon_frames[h.id].tintColor = Color.white;
            }

            if (frameTex != null)
            {
                icon_frames[h.id].image = frameTex;
            }
        }
    }

    void HeroDiag(int id)
    {
        Game game = Game.Get();
        Quest.Hero target = null;

        foreach (Quest.Hero h in game.CurrentQuest.heroes)
        {
            if (h.id == id)
            {
                target = h;
                break;
            }
        }

        if (!game.CurrentQuest.heroesSelected)
        {
            target.heroData = null;
            UpdateImages();
            if (heroSelection != null) heroSelection.Update();
            return;
        }

        if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null || UIDocumentHost.GetModalLayer().childCount > 0)
        {
            if (game.CurrentQuest.eManager.currentEvent != null && game.CurrentQuest.eManager.currentEvent.qEvent.maxHeroes != 0)
            {
                target.selected = !target.selected;
                UpdateStatus();
            }
            return;
        }

        if (game.CurrentQuest.heroesSelected && target.heroData != null)
        {
            if (!game.CurrentQuest.UIItemsPresent())
            {
                new HeroDialog(target);
            }
        }
    }

    public void EndSection()
    {
        int heroCount = 0;

        Destroyer.Dialog();

        Game game = Game.Get();
        foreach (Quest.Hero h in game.CurrentQuest.heroes)
        {
            if (h.heroData != null)
            {
                heroCount++;
                game.CurrentQuest.vars.SetValue("#" + h.heroData.sectionName, 1);
            }
        }

        if (heroCount < game.CurrentQuest.qd.quest.minHero) return;

        UIDocumentHost.GetHudLayer()?.Q<VisualElement>("valk-hero-select")?.RemoveFromHierarchy();
        foreach (GameObject go in GameObject.FindGameObjectsWithTag(Game.HEROSELECT))
            Object.Destroy(go);
        heroSelection = null;

        for (int i = 0; i < game.CurrentQuest.heroes.Count - 1; i++)
        {
            int j = i;

            while (game.CurrentQuest.heroes[i].heroData == null && j < game.CurrentQuest.heroes.Count)
            {
                game.CurrentQuest.heroes[i].heroData = game.CurrentQuest.heroes[j].heroData;
                game.CurrentQuest.heroes[j].heroData = null;
                j++;
            }
        }

        game.CurrentQuest.vars.SetValue("#heroes", heroCount);
        game.CurrentQuest.heroesSelected = true;

        UpdateImages();
        UpdateStatus();

        if (!game.gameType.DisplayHeroes())
        {
            Clean();
            new InvestigatorItems();
        }

        if (game.gameType is D2EGameType)
        {
            new ClassSelectionScreen();
        }
        else
        {
            new InvestigatorItems();
        }
    }
}
