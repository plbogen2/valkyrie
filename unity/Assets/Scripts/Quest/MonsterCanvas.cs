using System.Collections.Generic;
using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

// This class controls the list of monsters
public class MonsterCanvas : MonoBehaviour
{
    public int offset = 0;
    public static float monsterSize = 4;
    public List<MonsterIcon> icons;

    private VisualElement monstersContainer;

    void Awake()
    {
        icons = new List<MonsterIcon>();
    }

    public void UpdateList()
    {
        foreach (GameObject go in GameObject.FindGameObjectsWithTag(Game.MONSTERS))
            Object.Destroy(go);

        VisualElement hud = UIDocumentHost.GetHudLayer();
        hud?.Q<VisualElement>("valk-hud-monsters")?.RemoveFromHierarchy();

        monstersContainer = new VisualElement();
        monstersContainer.name = "valk-hud-monsters";
        monstersContainer.pickingMode = PickingMode.Ignore;
        monstersContainer.AddToClassList("valk-hud-monsters");
        UIDocumentHost.ApplyThemeClasses(monstersContainer);
        hud?.Add(monstersContainer);

        icons = new List<MonsterIcon>();

        Game game = Game.Get();
        int index = 0;
        foreach (Quest.Monster m in game.CurrentQuest.monsters)
        {
            icons.Add(new MonsterIcon(m, index++, monstersContainer));
        }

        if (game.CurrentQuest.monsters.Count - offset < 5)
        {
            offset = game.CurrentQuest.monsters.Count - 5;
            if (offset < 0)
            {
                offset = 0;
            }
        }

        DrawUp();

        foreach (MonsterIcon mi in icons)
        {
            mi.Draw(offset);
        }

        DrawDown();
    }

    public void DrawUp()
    {
        Game game = Game.Get();
        if (game.CurrentQuest.monsters.Count < 6 && offset == 0)
        {
            return;
        }
        Button upBtn = new Button(() => Move(-1));
        upBtn.text = "˄";
        upBtn.AddToClassList("valk-btn");
        upBtn.AddToClassList("valk-monster-scroll-btn");
        upBtn.SetEnabled(offset > 0);
        monstersContainer?.Add(upBtn);
    }

    public void DrawDown()
    {
        Game game = Game.Get();
        if (game.CurrentQuest.monsters.Count < 6)
        {
            return;
        }
        Button downBtn = new Button(() => Move(1));
        downBtn.text = "˅";
        downBtn.AddToClassList("valk-btn");
        downBtn.AddToClassList("valk-monster-scroll-btn");
        downBtn.SetEnabled(game.CurrentQuest.monsters.Count - offset >= 6);
        monstersContainer?.Add(downBtn);
    }

    public static void Move(int index = 1)
    {
        Game game = Game.Get();
        game.monsterCanvas.offset += index;
        game.monsterCanvas.UpdateList();
    }

    public static void noAction()
    {
    }

    public void UpdateStatus()
    {
        foreach (MonsterIcon mi in icons)
        {
            mi.Update();
        }
    }

    public class MonsterIcon
    {
        Quest.Monster m;
        Game game;
        VisualElement parentContainer;

        Texture2D iconTex;
        Texture2D frameTex;
        Texture2D duplicateTex;
        Image icon;
        Image iconFrame;
        Image iconDupe;

        int index;

        public MonsterIcon(Quest.Monster monster, int i, VisualElement container)
        {
            m = monster;
            index = i;
            parentContainer = container;
            game = Game.Get();

            iconTex = ContentData.FileToTexture(m.monsterData.image);
            frameTex = Resources.Load<Texture2D>("sprites/borders/Frame_Monster_1x1");
            duplicateTex = Resources.Load<Texture2D>("sprites/monster_duplicate_" + m.duplicate);
        }

        public void Draw(int offset)
        {
            if (index < offset || index > offset + 4 || parentContainer == null)
            {
                return;
            }

            Button slot = new Button(MonsterDiag);
            slot.AddToClassList("valk-monster-slot");

            icon = new Image();
            icon.pickingMode = PickingMode.Ignore;
            icon.scaleMode = ScaleMode.ScaleToFit;
            icon.image = iconTex;
            icon.AddToClassList("valk-hero-slot-portrait");
            slot.Add(icon);

            iconFrame = null;
            if (game.gameType is D2EGameType)
            {
                iconFrame = new Image();
                iconFrame.pickingMode = PickingMode.Ignore;
                iconFrame.scaleMode = ScaleMode.StretchToFill;
                iconFrame.image = frameTex;
                iconFrame.AddToClassList("valk-hero-slot-frame");
                slot.Add(iconFrame);

                if (m.GetHealth() != 0)
                {
                    AddBadge(slot, m.GetHealth().ToString(), Color.red, false);
                }
            }
            else
            {
                if (game.CurrentQuest.phase == Quest.MoMPhase.investigator)
                {
                    if (m.monsterData.awareness != 0)
                        AddBadge(slot, m.monsterData.awareness.ToString(), Color.green, true);
                }
                else
                {
                    if (m.monsterData.horror != 0)
                        AddBadge(slot, m.monsterData.horror.ToString(), Color.blue, false);
                }
            }

            iconDupe = null;
            if (duplicateTex != null)
            {
                iconDupe = new Image();
                iconDupe.pickingMode = PickingMode.Ignore;
                iconDupe.scaleMode = ScaleMode.ScaleToFit;
                iconDupe.image = duplicateTex;
                iconDupe.AddToClassList("valk-monster-dupe");
                slot.Add(iconDupe);
            }

            parentContainer.Add(slot);
            Update();
        }

        private static void AddBadge(VisualElement slot, string text, Color color, bool top)
        {
            Label badge = new Label(text);
            badge.pickingMode = PickingMode.Ignore;
            badge.AddToClassList("valk-monster-badge");
            badge.AddToClassList(top ? "valk-monster-badge--top" : "valk-monster-badge--bottom");
            badge.style.color = color;
            badge.style.borderTopColor = color;
            badge.style.borderBottomColor = color;
            badge.style.borderLeftColor = color;
            badge.style.borderRightColor = color;
            slot.Add(badge);
        }

        public void Update()
        {
            if (iconFrame == null || icon == null) return;

            if (m.activated && m.unique)
            {
                icon.tintColor = new Color(0.5f, 0.5f, 0.5f, 1);
                iconFrame.tintColor = new Color(0f, 0.3f, 0f, 1);
                if (iconDupe != null) iconDupe.tintColor = new Color(0.5f, 0.5f, 0.5f, 1);
            }
            else if (m.activated)
            {
                icon.tintColor = new Color(0.5f, 0.5f, 0.5f, 1);
                iconFrame.tintColor = new Color(0.2f, 0.2f, 0.2f, 1);
                if (iconDupe != null) iconDupe.tintColor = new Color(0.5f, 0.5f, 0.5f, 1);
            }
            else if (m.unique)
            {
                icon.tintColor = Color.white;
                iconFrame.tintColor = new Color(0.6f, 1f, 0.6f, 1);
                if (iconDupe != null) iconDupe.tintColor = new Color(0.5f, 0.5f, 0.5f, 1);
            }
            else
            {
                icon.tintColor = Color.white;
                iconFrame.tintColor = Color.white;
                if (iconDupe != null) iconDupe.tintColor = Color.white;
            }
        }

        public void MonsterDiag()
        {
            if (GameObject.FindGameObjectWithTag(Game.DIALOG) != null || UIDocumentHost.GetModalLayer().childCount > 0)
                return;

            Game game = Game.Get();
            if (game.gameType.TypeName() == "MoM")
            {
                new MonsterDialogMoM(m);
            }
            else
            {
                new MonsterDialog(m);
            }
        }
    }
}
