using System.Collections.Generic;
using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

// Skill selection window (D2E)
public class SkillWindow
{
    public SkillWindow()
    {
        Update();
    }

    public void Update(int hero = 0)
    {
        Destroyer.Dialog();
        Game game = Game.Get();

        VisualElement modalLayer = UIDocumentHost.GetModalLayer();
        if (modalLayer == null) return;

        VisualElement overlay = new VisualElement();
        overlay.AddToClassList("valk-modal-backdrop");
        modalLayer.Add(overlay);

        VisualElement panel = new VisualElement();
        panel.AddToClassList("valk-panel");
        panel.AddToClassList("valk-skill-panel");
        UIDocumentHost.ApplyThemeClasses(panel);
        overlay.Add(panel);

        Label title = new Label(new StringKey("val", "SELECT_SKILLS").Translate());
        title.AddToClassList("valk-title");
        panel.Add(title);

        int heroCount = 0;
        foreach (Quest.Hero h in game.CurrentQuest.heroes)
        {
            if (h.heroData != null) heroCount++;
        }

        VisualElement heroesRow = new VisualElement();
        heroesRow.AddToClassList("valk-skill-heroes-row");
        panel.Add(heroesRow);

        for (int i = 0; i < heroCount; i++)
        {
            int tmp = i;
            Button heroBtn = new Button(() => Update(tmp));
            heroBtn.AddToClassList("valk-skill-hero-btn");
            if (i == hero) heroBtn.AddToClassList("valk-skill-hero-btn--active");

            Texture2D heroTex = ContentData.FileToTexture(game.CurrentQuest.heroes[i].heroData.image);
            if (heroTex != null)
            {
                Image img = new Image();
                img.pickingMode = PickingMode.Ignore;
                img.image = heroTex;
                img.scaleMode = ScaleMode.ScaleToFit;
                img.style.width = Length.Percent(100);
                img.style.height = Length.Percent(100);
                if (i != hero) img.tintColor = new Color(0.4f, 0.4f, 0.4f, 1f);
                heroBtn.Add(img);
            }

            int xp = game.CurrentQuest.heroes[i].AvailableXP();
            if (xp != 0)
            {
                Label xpLbl = new Label(xp.ToString());
                xpLbl.pickingMode = PickingMode.Ignore;
                xpLbl.AddToClassList("valk-skill-xp-badge");
                heroBtn.Add(xpLbl);
            }

            heroesRow.Add(heroBtn);
        }

        ScrollView skillsScroll = new ScrollView();
        skillsScroll.AddToClassList("valk-scroll-view");
        skillsScroll.style.flexGrow = 1;
        panel.Add(skillsScroll);

        string hybridClass = game.CurrentQuest.heroes[hero].hybridClass;
        int availableXP = game.CurrentQuest.heroes[hero].AvailableXP();

        VisualElement tier1 = CreateTierRow("1");
        VisualElement tier2 = CreateTierRow("2");
        VisualElement tier3 = CreateTierRow("3");
        skillsScroll.Add(tier1);
        skillsScroll.Add(tier2);
        skillsScroll.Add(tier3);

        foreach (SkillData s in game.cd.Values<SkillData>())
        {
            if (s.xp == 0 || game.CurrentQuest.heroes[hero].className.Length == 0) continue;

            Color buttonColor = new Color(0.55f, 0.55f, 0.55f, 1f);
            if (game.CurrentQuest.heroes[hero].skills.Contains(s.sectionName))
            {
                buttonColor = Color.green;
            }
            else if (s.xp <= availableXP)
            {
                buttonColor = Color.white;
            }

            string skill = s.sectionName;
            bool isMainClass = s.sectionName.IndexOf("Skill" + game.CurrentQuest.heroes[hero].className.Substring("Class".Length)) == 0;
            bool isHybrid = hybridClass.Length > 0 && s.sectionName.IndexOf("Skill" + hybridClass.Substring("Class".Length)) == 0;

            if (isMainClass && !(hybridClass.Length > 0 && s.xp == 3))
            {
                VisualElement targetRow = s.xp == 1 ? tier1 : (s.xp == 2 ? tier2 : tier3);
                targetRow.Add(BuildSkillButton(s.name.Translate(), buttonColor, () => SelectSkill(hero, skill)));
            }
            else if (isHybrid)
            {
                tier3.Add(BuildSkillButton(s.name.Translate(), buttonColor, () => SelectSkill(hero, skill)));
            }
        }

        VisualElement footer = new VisualElement();
        footer.AddToClassList("valk-footer");
        panel.Add(footer);

        Button closeBtn = new Button(Destroyer.Dialog);
        closeBtn.text = CommonStringKeys.CLOSE.Translate();
        closeBtn.AddToClassList("valk-btn");
        closeBtn.AddToClassList("valk-btn-danger");
        footer.Add(closeBtn);
    }

    private static VisualElement CreateTierRow(string label)
    {
        VisualElement row = new VisualElement();
        row.AddToClassList("valk-skill-tier-row");
        Label numLbl = new Label(label);
        numLbl.AddToClassList("valk-skill-tier-num");
        row.Add(numLbl);
        return row;
    }

    private static Button BuildSkillButton(string text, Color color, System.Action onClick)
    {
        Button btn = new Button(onClick);
        btn.text = text;
        btn.AddToClassList("valk-btn");
        btn.AddToClassList("valk-skill-btn");
        btn.style.color = color;
        btn.style.borderTopColor = color;
        btn.style.borderBottomColor = color;
        btn.style.borderLeftColor = color;
        btn.style.borderRightColor = color;
        return btn;
    }

    public void SelectSkill(int hero, string skill)
    {
        Game game = Game.Get();
        List<string> skills = game.CurrentQuest.heroes[hero].skills;

        if (skills.Contains(skill))
        {
            skills.Remove(skill);
        }
        else
        {
            if (game.CurrentQuest.heroes[hero].AvailableXP() < game.cd.Get<SkillData>(skill).xp) return;
            skills.Add(skill);
        }
        Update(hero);
    }
}
