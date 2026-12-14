using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;
using Assets.Scripts.Content;
using System.IO;
using System.Linq;

namespace Assets.Scripts.UI
{
    class UIWindowSelectionListImage : UIWindowSelectionListTraits
    {
        protected Dictionary<string, ItemDraw> spriteCache = new Dictionary<string, ItemDraw>();

        public UIWindowSelectionListImage(UnityEngine.Events.UnityAction<string> call, string title = "") : base(call, title)
        {
        }

        public UIWindowSelectionListImage(UnityEngine.Events.UnityAction<string> call, StringKey title) : base(call, title)
        {
        }

        override public void Draw()
        {
            GenerateSpriteCache();
            base.Draw();
        }

        protected void GenerateSpriteCache()
        {
            foreach (SelectionItem item in traitItems.Values)
            {
                float aspect = 0;
                Texture2D tex = GetTexture(item.GetKey(), out aspect);
                if (tex == null) continue;

                ItemDraw spriteData = new ItemDraw();
                spriteData.color = item.GetColor();
                spriteData.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.zero, 1, 0, SpriteMeshType.FullRect);

                spriteData.height = 3.95f;
                spriteData.width = spriteData.height * tex.width / tex.height;
                if (aspect != 0)
                {
                    spriteData.width = spriteData.height * aspect;
                }
                if (spriteData.width > 20)
                {
                    spriteData.width = 20;
                    spriteData.height = spriteData.width * tex.height / tex.width;
                }
                string key = item.GetKey();
                spriteCache.Add(key, spriteData);
            }
        }

        protected Texture2D GetTexture(string key, out float aspect)
        {
            Game game = Game.Get();
            aspect = 0;
            if (game.cd.TryGet(key, out TokenData tokenData))
            {
                Vector2 texPos = new Vector2(tokenData.x, tokenData.y);
                Vector2 texSize = new Vector2(tokenData.width, tokenData.height);

                return ContentData.FileToTexture(tokenData.image, texPos, texSize);
            }
            else if (game.cd.TryGet(key, out MonsterData monsterData))
            {
                return ContentData.FileToTexture(monsterData.image);
            }
            else if (game.cd.TryGet(key, out PuzzleData puzzleData))
            {
                return ContentData.FileToTexture(puzzleData.image);
            }
            else if (game.cd.TryGet(key, out ImageData imageData))
            {
                Vector2 texPos = new Vector2(imageData.x, imageData.y);
                Vector2 texSize = new Vector2(imageData.width, imageData.height);
                return ContentData.FileToTexture(imageData.image, texPos, texSize);
            }
            else if (game.cd.TryGet<TileSideData>(key, out var tileSideData))
            {
                aspect = tileSideData.aspect;
                return ContentData.FileToTexture(tileSideData.image);
            }
            else if (File.Exists(Path.GetDirectoryName(game.CurrentQuest.qd.questPath) + Path.DirectorySeparatorChar + key))
            {
                return ContentData.FileToTexture(Path.GetDirectoryName(game.CurrentQuest.qd.questPath) + Path.DirectorySeparatorChar + key);
            }
            return null;
        }

        protected override void DrawItemList(ScrollView itemScrollView)
        {
            itemScrollView.Clear();
            itemScrollView.contentContainer.style.flexDirection = FlexDirection.Row;
            itemScrollView.contentContainer.style.flexWrap = Wrap.Wrap;

            foreach (SelectionItemTraits item in allItems)
            {
                var itemKey = item.GetKey();
                if (!traitGroups.All(tg => tg.ActiveItem(item)))
                {
                    continue;
                }

                if (spriteCache.ContainsKey(itemKey))
                {
                    ItemDraw cached = spriteCache[itemKey];
                    Button imgBtn = new Button();
                    imgBtn.AddToClassList("valk-image-swatch-btn");
                    imgBtn.style.width = cached.width * 28f;
                    imgBtn.style.height = cached.height * 28f;
                    imgBtn.style.backgroundImage = new StyleBackground(cached.sprite);
                    imgBtn.style.backgroundColor = new StyleColor(cached.color);
                    imgBtn.clicked += () => SelectItem(itemKey);
                    itemScrollView.Add(imgBtn);
                }
                else
                {
                    DrawItem(item, itemScrollView);
                }
            }
        }

        protected class ItemDraw
        {
            public Sprite sprite;
            public Color color;
            public float width;
            public float height;
        }
    }
}
