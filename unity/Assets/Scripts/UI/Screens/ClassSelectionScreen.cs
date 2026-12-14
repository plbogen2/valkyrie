using System.Collections.Generic;
using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UIElements;

namespace Assets.Scripts.UI.Screens
{
    class ClassSelectionScreen
    {
        protected List<float> scrollOffset = new List<float>();
        protected List<ScrollView> scrollViews = new List<ScrollView>();

        public ClassSelectionScreen()
        {
            Draw();
        }

        public void Draw()
        {
            for (int i = 0; i < scrollViews.Count; i++)
            {
                if (scrollViews[i] != null && i < scrollOffset.Count)
                {
                    scrollOffset[i] = scrollViews[i].scrollOffset.y;
                }
            }

            Destroyer.Dialog();
            foreach (GameObject go in GameObject.FindGameObjectsWithTag(Game.HEROSELECT))
                Object.Destroy(go);

            Game game = Game.Get();
            VisualElement root = UIDocumentHost.MountScreen("UI/ClassSelectionScreen");
            if (root == null) return;

            Label title = root.Q<Label>("title-label");
            if (title != null) title.text = new StringKey("val", "SELECT_CLASS").Translate().ToUpperInvariant();

            VisualElement heroesRow = root.Q<VisualElement>("heroes-row");
            scrollViews.Clear();

            int heroCount = 0;
            foreach (Quest.Hero h in game.CurrentQuest.heroes)
            {
                if (h.heroData != null) heroCount++;
            }

            if (heroesRow != null)
            {
                heroesRow.Clear();
                for (int i = 0; i < heroCount; i++)
                {
                    heroesRow.Add(BuildHeroColumn(i));
                }
            }

            Button backBtn = root.Q<Button>("back-btn");
            if (backBtn != null)
            {
                backBtn.text = CommonStringKeys.BACK.Translate();
                UnityAction backAct = BackButtonAction();
                backBtn.clicked += () => backAct?.Invoke();
            }

            Button finishedBtn = root.Q<Button>("finished-btn");
            if (finishedBtn != null)
            {
                finishedBtn.text = CommonStringKeys.FINISHED.Translate();
                finishedBtn.clicked += Finished;
            }
        }

        private static UnityAction BackButtonAction()
        {
            Game game = Game.Get();
            if (game.testMode)
            {
                return GameStateManager.Editor.EditCurrentQuest;
            }
            return GameStateManager.Quest.RestartFromHeroSelection;
        }

        private VisualElement BuildHeroColumn(int hero)
        {
            Game game = Game.Get();
            VisualElement col = new VisualElement();
            col.AddToClassList("valk-class-col");

            Texture2D heroTex = ContentData.FileToTexture(game.CurrentQuest.heroes[hero].heroData.image);
            if (heroTex != null)
            {
                Image portrait = new Image();
                portrait.AddToClassList("valk-class-portrait");
                portrait.image = heroTex;
                portrait.scaleMode = ScaleMode.ScaleToFit;
                col.Add(portrait);
            }

            string archetype = game.CurrentQuest.heroes[hero].heroData.archetype;
            string hybridClass = game.CurrentQuest.heroes[hero].hybridClass;
            if (hybridClass.Length > 0)
            {
                ClassData classData = game.cd.Get<ClassData>(hybridClass);
                archetype = classData.hybridArchetype;
                Button hybridBtn = new Button();
                hybridBtn.AddToClassList("valk-class-btn");
                hybridBtn.AddToClassList("valk-class-btn--picked");
                hybridBtn.AddToClassList("valk-class-hybrid-btn");
                hybridBtn.text = classData.name.Translate();
                hybridBtn.clicked += () => Select(hero, hybridClass);
                col.Add(hybridBtn);
            }

            ScrollView sv = new ScrollView();
            sv.AddToClassList("valk-scroll-view");
            sv.AddToClassList("valk-class-scroll");

            foreach (ClassData cd in game.cd.Values<ClassData>())
            {
                if (!cd.archetype.Equals(archetype)) continue;
                if (cd.hybridArchetype.Length > 0 && hybridClass.Length > 0) continue;

                string className = cd.sectionName;
                bool available = true;
                bool pick = false;

                for (int i = 0; i < game.CurrentQuest.heroes.Count; i++)
                {
                    if (game.CurrentQuest.heroes[i].className.Equals(className))
                    {
                        available = false;
                        if (hero == i) pick = true;
                    }
                    if (game.CurrentQuest.heroes[i].hybridClass.Equals(className))
                    {
                        available = false;
                    }
                }

                Button btn = new Button();
                btn.AddToClassList("valk-class-btn");
                btn.text = cd.name.Translate();
                if (available)
                {
                    btn.clicked += () => Select(hero, className);
                }
                else
                {
                    btn.AddToClassList(pick ? "valk-class-btn--picked" : "valk-class-btn--taken");
                    btn.SetEnabled(false);
                }
                sv.Add(btn);
            }

            while (scrollOffset.Count <= hero) scrollOffset.Add(0f);
            float savedY = scrollOffset[hero];
            if (savedY > 0f)
            {
                sv.schedule.Execute(() => sv.scrollOffset = new Vector2(0f, savedY));
            }

            scrollViews.Add(sv);
            col.Add(sv);
            return col;
        }

        public void Select(int hero, string className)
        {
            Game game = Game.Get();
            if (game.cd.Get<ClassData>(className).hybridArchetype.Length > 0)
            {
                game.CurrentQuest.heroes[hero].className = "";
                if (game.CurrentQuest.heroes[hero].hybridClass.Length > 0)
                {
                    game.CurrentQuest.heroes[hero].hybridClass = "";
                }
                else
                {
                    game.CurrentQuest.heroes[hero].hybridClass = className;
                }
            }
            else
            {
                game.CurrentQuest.heroes[hero].className = className;
            }
            Draw();
        }

        public void Finished()
        {
            Game game = Game.Get();

            HashSet<string> items = new HashSet<string>();
            foreach (Quest.Hero h in game.CurrentQuest.heroes)
            {
                if (h.heroData == null) continue;
                if (h.className.Length == 0) return;

                game.CurrentQuest.vars.SetValue("#" + h.className, 1);

                foreach (string s in game.cd.Get<ClassData>(h.className).items)
                {
                    items.Add(s);
                }

                if (h.hybridClass.Length == 0) continue;
                foreach (string s in game.cd.Get<ClassData>(h.hybridClass).items)
                {
                    items.Add(s);
                }
            }
            game.CurrentQuest.items.UnionWith(items);

            Destroyer.Dialog();
            foreach (GameObject go in GameObject.FindGameObjectsWithTag(Game.HEROSELECT))
                Object.Destroy(go);
            game.moraleDisplay = new MoraleDisplay();
            game.QuestStartEvent();
        }
    }
}
