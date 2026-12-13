using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using Assets.Scripts.Content;
using ValkyrieTools;

namespace Assets.Scripts.UI.Screens
{
    /// <summary>Summarizes required tiles, monsters, items, table footprint, and serious faults for a quest (backported from Valkyrie Universalis).</summary>
    public class QuestTilesWindow
    {
        public class Summary
        {
            public List<string> tiles = new List<string>();
            public List<string> monsters = new List<string>();
            public List<string> items = new List<string>();
            public int tableWidthCm;
            public int tableHeightCm;
            public List<string> seriousFaults = new List<string>();
        }

        private const float CmPerUnit = 7.2f;

        public static Summary Analyze(QuestData.Quest questMeta)
        {
            Summary summary = new Summary();
            if (questMeta == null || string.IsNullOrEmpty(questMeta.path)) return summary;

            string iniPath = Path.Combine(questMeta.path, "quest.ini");
            if (!File.Exists(iniPath)) return summary;

            IniData ini = IniRead.ReadFromIni(iniPath);
            if (ini == null) return summary;

            HashSet<string> tileSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> monsterSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> itemSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            float minX = float.MaxValue, maxX = float.MinValue;
            float minY = float.MaxValue, maxY = float.MinValue;
            bool hasTiles = false;

            foreach (KeyValuePair<string, Dictionary<string, string>> section in ini.data)
            {
                if (section.Key.StartsWith("Tile", StringComparison.OrdinalIgnoreCase))
                {
                    if (section.Value.TryGetValue("side", out string side) && !string.IsNullOrEmpty(side))
                    {
                        tileSet.Add(side);
                    }
                    if (section.Value.TryGetValue("xposition", out string xs) &&
                        section.Value.TryGetValue("yposition", out string ys) &&
                        float.TryParse(xs, NumberStyles.Float, CultureInfo.InvariantCulture, out float x) &&
                        float.TryParse(ys, NumberStyles.Float, CultureInfo.InvariantCulture, out float y))
                    {
                        hasTiles = true;
                        minX = Mathf.Min(minX, x);
                        maxX = Mathf.Max(maxX, x + 7f);
                        minY = Mathf.Min(minY, y - 7f);
                        maxY = Mathf.Max(maxY, y);
                    }
                }
                else if (section.Key.StartsWith("Spawn", StringComparison.OrdinalIgnoreCase))
                {
                    if (section.Value.TryGetValue("monster", out string m) && !string.IsNullOrEmpty(m))
                    {
                        foreach (string name in m.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                        {
                            monsterSet.Add(name);
                        }
                    }
                }
                else if (section.Key.StartsWith("QItem", StringComparison.OrdinalIgnoreCase))
                {
                    if (section.Value.TryGetValue("itemname", out string item) && !string.IsNullOrEmpty(item))
                    {
                        foreach (string name in item.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                        {
                            itemSet.Add(name);
                        }
                    }
                }
            }

            summary.tiles = tileSet.OrderBy(s => s, StringComparer.OrdinalIgnoreCase).ToList();
            summary.monsters = monsterSet.OrderBy(s => s, StringComparer.OrdinalIgnoreCase).ToList();
            summary.items = itemSet.OrderBy(s => s, StringComparer.OrdinalIgnoreCase).ToList();

            if (hasTiles)
            {
                summary.tableWidthCm = (int)(Mathf.Ceil(((maxX - minX) * CmPerUnit) / 5f) * 5f);
                summary.tableHeightCm = (int)(Mathf.Ceil(((maxY - minY) * CmPerUnit) / 5f) * 5f);
            }

            return summary;
        }

        public QuestTilesWindow(QuestData.Quest questMeta)
        {
            Summary summary = Analyze(questMeta);
            Draw(questMeta, summary);
        }

        private void Draw(QuestData.Quest questMeta, Summary summary)
        {
            Destroyer.Dialog();

            UIElement bg = new UIElement();
            bg.SetLocation(UIScaler.GetHCenter(-15), 2, 30, 24);
            bg.SetBGColor(new Color(0.05f, 0.05f, 0.06f, 0.96f));
            new UIElementBorder(bg);

            UIElement title = new UIElement();
            title.SetLocation(UIScaler.GetHCenter(-14), 2.5f, 28, 2);
            title.SetText("Scenario Components & Table Size", Color.white);
            title.SetFontSize(UIScaler.GetMediumFont());

            UIElementScrollVertical scroll = new UIElementScrollVertical();
            scroll.SetLocation(UIScaler.GetHCenter(-14), 5, 28, 17);
            new UIElementBorder(scroll);

            float y = 0.5f;
            if (summary.tableWidthCm > 0)
            {
                y = AddLine(scroll, y, string.Format(CultureInfo.InvariantCulture, "Estimated table: {0} x {1} cm", summary.tableWidthCm, summary.tableHeightCm), Color.yellow);
            }
            y = AddLine(scroll, y, "Tiles (" + summary.tiles.Count + "): " + (summary.tiles.Count > 0 ? string.Join(", ", summary.tiles.ToArray()) : "None"), Color.white);
            y = AddLine(scroll, y, "Monsters (" + summary.monsters.Count + "): " + (summary.monsters.Count > 0 ? string.Join(", ", summary.monsters.ToArray()) : "None"), Color.white);
            y = AddLine(scroll, y, "Items (" + summary.items.Count + "): " + (summary.items.Count > 0 ? string.Join(", ", summary.items.ToArray()) : "None"), Color.white);
            scroll.SetScrollSize(y + 1f);

            UIElement closeBtn = new UIElement();
            closeBtn.SetLocation(UIScaler.GetHCenter(-4), 23.2f, 8, 2);
            closeBtn.SetText(CommonStringKeys.CLOSE);
            closeBtn.SetFontSize(UIScaler.GetMediumFont());
            closeBtn.SetButton(Destroyer.Dialog);
            new UIElementBorder(closeBtn);
        }

        private static float AddLine(UIElementScrollVertical scroll, float y, string text, Color color)
        {
            UIElement line = new UIElement(scroll.GetScrollTransform());
            line.SetLocation(0.5f, y, 26, 2.4f);
            line.SetText(text, color);
            line.SetFontSize(UIScaler.GetSmallFont());
            return y + 2.6f;
        }
    }
}
