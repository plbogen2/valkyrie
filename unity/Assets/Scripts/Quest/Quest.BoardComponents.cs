using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Assets.Scripts.Content;
using Assets.Scripts.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ValkyrieTools;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;
using TextAlignment = Assets.Scripts.Content.TextAlignment;
using System.Globalization;

public partial class Quest
{
    public class Tile : BoardComponent
    {
        // This is the quest information
        public QuestData.Tile qTile;

        // This is the component information
        public TileSideData cTile;



        public void MoveTo(float x, float y)
        {
            UnityEngine.Vector2 delta = new UnityEngine.Vector2(x - qTile.location.x, y - qTile.location.y);
            qTile.location = new UnityEngine.Vector2(x, y);
            if (unityObject != null)
            {
                unityObject.transform.Translate(new UnityEngine.Vector3(delta.x, delta.y, 0), UnityEngine.Space.World);
            }
        }

        // Construct with data from the quest, pass Game for speed
        public Tile(QuestData.Tile questTile, Game gameObject) : base(gameObject)
        {
            qTile = questTile;

            Texture2D newTex;
            if (qTile.customImage.Length > 0)
            {
                if (game.cd.TryGet(qTile.customImage, out ImageData imageData))
                {
                    Vector2 texPos = new Vector2(imageData.x, imageData.y);
                    Vector2 texSize = new Vector2(imageData.width, imageData.height);
                    newTex = ContentData.FileToTexture(imageData.image, texPos, texSize);
                }
                else
                {
                    string questDir = System.IO.Path.GetDirectoryName(game.CurrentQuest.qd.questPath);
                    string path = FindLocalisedMultimediaFile(qTile.customImage, questDir);
                    newTex = ContentData.FileToTexture(path);
                }
                
                // If we have a custom image, we create a dummy TileSideData to steer rendering
                Dictionary<string, string> dict = new Dictionary<string, string>();
                if (qTile.top == 0 && qTile.left == 0)
                {
                    // Default to center if not set
                    dict.Add("top", (newTex.height / 2f).ToString(System.Globalization.CultureInfo.InvariantCulture));
                    dict.Add("left", (newTex.width / 2f).ToString(System.Globalization.CultureInfo.InvariantCulture));
                }
                else
                {
                    // Use values from editor
                    dict.Add("top", qTile.top.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    dict.Add("left", qTile.left.ToString(System.Globalization.CultureInfo.InvariantCulture));
                }
                cTile = new TileSideData(qTile.customImage, dict, "");
            }
            else
            {

            cTile = SelectTileSide(qTile, game.cd, game.CurrentQuest != null ? game.CurrentQuest.tileSelect : null);

            if (cTile == null)
            {
                // Fatal if not found
                ValkyrieDebug.Log("Error: Failed to locate TileSide: '" + qTile.tileSideName +
                                  "' in quest component: '" + qTile.sectionName + "'");
                Application.Quit();
                return;
            }

            // Attempt to load image
            newTex = ContentData.FileToTexture(cTile.image);
            }

            if (newTex == null)
            {
                // Fatal if missing
                ValkyrieDebug.Log("Error: cannot open image file for TileSide: '" + cTile.image + "' named: '" +
                                  qTile.tileSideName + "'");
                Application.Quit();
                return;
            }

            // Create a unity object for the tile
            unityObject = new GameObject("Object" + qTile.sectionName);
            unityObject.tag = Game.BOARD;
            unityObject.transform.SetParent(game.boardCanvas.transform);

            // Add image to object
            image = unityObject.AddComponent<Image>();
            // Create sprite from texture
            Sprite tileSprite = null;
            if (game.gameType is MoMGameType)
            {
                // This is faster
                tileSprite = Sprite.Create(newTex, new Rect(0, 0, newTex.width, newTex.height), Vector2.zero, 1, 0,
                    SpriteMeshType.FullRect);
            }
            else
            {
                tileSprite = Sprite.Create(newTex, new Rect(0, 0, newTex.width, newTex.height), Vector2.zero, 1);
            }

            // Set image sprite
            image.sprite = tileSprite;
            // Move to get the top left square corner at 0,0
            float vPPS = cTile.pxPerSquare;
            float hPPS = vPPS;
            // manual aspect control
            // We need this for the 3x2 MoM tiles because they don't have square pixels!!
            if (cTile.aspect != 0)
            {
                hPPS = (vPPS * newTex.width / newTex.height) / cTile.aspect;
            }

            // Perform alignment move
            unityObject.transform.Translate(Vector3.right * ((newTex.width / 2) - cTile.left) / hPPS, Space.World);
            unityObject.transform.Translate(Vector3.down * ((newTex.height / 2) - cTile.top) / vPPS, Space.World);
            // Move to get the middle of the top left square at 0,0
            // We don't do this for MoM because it spaces differently
            if (game.gameType.TileOnGrid())
            {
                unityObject.transform.Translate(new Vector3(-(float) 0.5, (float) 0.5, 0), Space.World);
            }

            // Set the size to the image size
            image.rectTransform.sizeDelta = new Vector2((float) newTex.width / hPPS, (float) newTex.height / vPPS);

            // Rotate around 0,0 rotation amount
            unityObject.transform.RotateAround(Vector3.zero, Vector3.forward, qTile.rotation);
            // Move tile into target location (Space.World is needed because tile has been rotated)
            unityObject.transform.Translate(new Vector3(qTile.location.x, qTile.location.y, 0), Space.World);
            image.color = new Color(1, 1, 1, 0);

            if (!Game.Get().CurrentQuest.firstTileDisplayed)
            {
                Game.Get().CurrentQuest.firstTileDisplayed = true;

                // We wait for the first tile displayed on MoM to display the 'NextStage' button bar
                // Don't do anything if quest is being loaded and stageUI does not exist yet
                if (game.gameType.TypeName() == "MoM" && game.stageUI != null)
                {
                    game.stageUI.Update();
                }
            }
        }

        // Remove this tile
        public override void Remove()
        {
            Object.Destroy(unityObject);
        }

        // Tiles are not interactive, no event
        public override QuestData.Event GetEvent()
        {
            return null;
        }
    }

    // Tokens are events that are tied to a token placed on the board
    public class Token : BoardComponent
    {
        // Quest info on the token
        public QuestData.Token qToken;

        // Construct with quest info and reference to Game
        public Token(QuestData.Token questToken, Game gameObject) : base(gameObject)
        {
            qToken = questToken;

            string tokenName = qToken.tokenName;
            Texture2D newTex = null;
            float PPS = 0;

            // Check that token exists
            if (qToken.customImage.Length > 0)
            {
                if (game.cd.TryGet(qToken.customImage, out ImageData imageData))
                {
                    Vector2 texPos = new Vector2(imageData.x, imageData.y);
                    Vector2 texSize = new Vector2(imageData.width, imageData.height);
                    newTex = ContentData.FileToTexture(imageData.image, texPos, texSize);
                }
                else
                {
                    string questDir = System.IO.Path.GetDirectoryName(game.CurrentQuest.qd.questPath);
                    string path = FindLocalisedMultimediaFile(qToken.customImage, questDir);
                    newTex = ContentData.FileToTexture(path);
                }
            }
            else if (game.cd.ContainsKey<TokenData>(tokenName))
            {
                // Get texture for token
                var tokenData = game.cd.Get<TokenData>(tokenName);
                Vector2 texPos = new Vector2(tokenData.x, tokenData.y);
                Vector2 texSize = new Vector2(tokenData.width, tokenData.height);
                newTex = ContentData.FileToTexture(tokenData.image, texPos, texSize);
                PPS = tokenData.pxPerSquare;
            }
            else if (game.cd.ContainsKey<MonsterData>(tokenName))
            {
                var monsterData = game.cd.Get<MonsterData>(tokenName);
                newTex = ContentData.FileToTexture(monsterData.image);
            }
            
            if (newTex == null)
            {
                game.CurrentQuest.log.Add(new LogEntry(
                    "Warning: Quest component " + qToken.sectionName + " is using missing token type: " + tokenName,
                    true));
                // Catch for older quests with different types (0.4.0 or older)
                if (game.cd.ContainsKey<TokenData>("TokenSearch"))
                {
                    tokenName = "TokenSearch";
                    var tokenData = game.cd.Get<TokenData>(tokenName);
                    Vector2 texPos = new Vector2(tokenData.x, tokenData.y);
                    Vector2 texSize = new Vector2(tokenData.width, tokenData.height);
                    newTex = ContentData.FileToTexture(tokenData.image, texPos, texSize);
                    PPS = tokenData.pxPerSquare;
                }
            }

            if (newTex == null)
            {
                ValkyrieDebug.Log("Error: Token " + tokenName + " does not have a valid picture");
                return;
            }

            // Create object
            unityObject = new GameObject("Object" + qToken.sectionName);
            unityObject.tag = Game.BOARD;

            unityObject.transform.SetParent(game.tokenCanvas.transform);

            // Create the image
            image = unityObject.AddComponent<Image>();
            Sprite tileSprite = Sprite.Create(newTex, new Rect(0, 0, newTex.width, newTex.height), Vector2.zero, 1);
            image.color = new Color(1, 1, 1, 0);
            image.sprite = tileSprite;

            if (PPS == 0)
            {
                if (qToken.customImage.Length > 0 && (qToken.tokenSize.Equals("Original") || qToken.tokenSize.Length == 0))
                {
                    PPS = game.gameType.TilePixelPerSquare();
                }

                if (PPS == 0)
                {
                    PPS = (float) newTex.width;
                }
            }

            // Set the size to the image size
            if (qToken.tokenSize.Equals("small"))
            {
               image.rectTransform.sizeDelta = new Vector2(0.95f, 0.95f);
            }
            else if (qToken.tokenSize.Equals("medium"))
            {
               image.rectTransform.sizeDelta = new Vector2(1.95f, 0.95f);
            }
            else if (qToken.tokenSize.Equals("huge"))
            {
               image.rectTransform.sizeDelta = new Vector2(1.95f, 1.95f);
            }
            else if (qToken.tokenSize.Equals("massive"))
            {
               image.rectTransform.sizeDelta = new Vector2(2.95f, 1.95f);
            }
            else
            {
                if (qToken.tokenSize.Equals("Original") || qToken.tokenSize.Length == 0)
                {
                    // Use native token PPS or image width if token doesn't specify PPS
                    if (PPS > 0)
                    {
                        image.rectTransform.sizeDelta = new Vector2((float) newTex.width / PPS, (float) newTex.height / PPS);
                    }
                }
                else if (float.TryParse(qToken.tokenSize, NumberStyles.Float, CultureInfo.InvariantCulture, out float size))
                {
                    image.rectTransform.sizeDelta = new Vector2(size * 0.95f, size * 0.95f);
                }
                else
                {
                    // Fallback for valid tokenSize string that failed to parse (should not happen)
                    image.rectTransform.sizeDelta = new Vector2(0.95f, 0.95f);
                }
            }
            // Rotate around 0,0 rotation amount
            unityObject.transform.RotateAround(Vector3.zero, Vector3.forward, qToken.rotation);

            // Move to square
            // Align top left for larger predefined and numeric sizes
            if (qToken.tokenSize.Length > 0 && !qToken.tokenSize.Equals("Original") && !qToken.tokenSize.Equals("small"))
            {
                float width = 1f;
                float height = 1f;
                
                if (qToken.tokenSize.Equals("medium")) width = 2f;
                else if (qToken.tokenSize.Equals("huge")) { width = 2f; height = 2f; }
                else if (qToken.tokenSize.Equals("massive")) { width = 3f; height = 2f; }
                else if (float.TryParse(qToken.tokenSize, NumberStyles.Float, CultureInfo.InvariantCulture, out float size))
                {
                    width = size;
                    height = size;
                }

                if (width != 1f || height != 1f)
                {
                    unityObject.transform.Translate(Vector3.right * (width - 1) / 2f, Space.World);
                    unityObject.transform.Translate(Vector3.down * (height - 1) / 2f, Space.World);
                }
            }
            else if (qToken.customImage.Length > 0 && (qToken.tokenSize.Length == 0 || qToken.tokenSize.Equals("Original")))
            {
                float width = 1f;
                float height = 1f;
                if (PPS == 0) PPS = game.gameType.TilePixelPerSquare();
                if (PPS > 0)
                {
                    width = newTex.width / PPS;
                    height = newTex.height / PPS;
                }

                if (width != 1f || height != 1f)
                {
                    unityObject.transform.Translate(Vector3.right * (width - 1) / 2f, Space.World);
                    unityObject.transform.Translate(Vector3.down * (height - 1) / 2f, Space.World);
                }
            }

            // Move to target location
            unityObject.transform.Translate(new Vector3(qToken.location.x, qToken.location.y, 0), Space.World);

            game.tokenBoard.Add(this);
        }

        // Tokens have an associated event to start on press
        public override QuestData.Event GetEvent()
        {
            return qToken;
        }

        // Clean up
        public override void Remove()
        {
            Object.Destroy(unityObject);
        }
    }

    // Tokens are events that are tied to a token placed on the board
    public class UI : BoardComponent
    {
        // Quest info on the token
        public QuestData.UI qUI;
        public UIElementBorder border;

        GameObject unityObject_text = null;
        Text uiText;
        TextMeshProUGUI richText;
        Image uiTextBG;

        // Construct with quest info and reference to Game
        public UI(QuestData.UI questUI, Game gameObject) : base(gameObject)
        {
            qUI = questUI;
            if (qUI.fadeSpeed.Equals("instant")) fadeSpeed = 100f;
            else if (qUI.fadeSpeed.Equals("slow")) fadeSpeed = 0.5f;
            else fadeSpeed = 1f;

            // Find quest UI panel
            GameObject panel = GameObject.Find("QuestUICanvas");
            if (panel == null)
            {
                // Create UI Panel
                panel = new GameObject("QuestUICanvas");
                panel.tag = Game.BOARD;
                panel.transform.SetParent(game.uICanvas.transform);
                panel.transform.SetAsFirstSibling();
                panel.AddComponent<RectTransform>();
                panel.GetComponent<RectTransform>()
                    .SetInsetAndSizeFromParentEdge(RectTransform.Edge.Top, 0, Screen.height);
                panel.GetComponent<RectTransform>()
                    .SetInsetAndSizeFromParentEdge(RectTransform.Edge.Right, 0, Screen.width);
            }

            Texture2D newTex = null;
            if (qUI.imageName.Length > 0)
            {
                if (game.cd.TryGet(qUI.imageName, out ImageData imageData))
                {
                    Vector2 texPos = new Vector2(imageData.x, imageData.y);
                    Vector2 texSize = new Vector2(imageData.width, imageData.height);
                    newTex = ContentData.FileToTexture(imageData.image, texPos, texSize);
                }
                else
                {
                    newTex = ContentData.FileToTexture(FindLocalisedMultimediaFile(qUI.imageName,
                        Path.GetDirectoryName(game.CurrentQuest.qd.questPath)));
                }
            }

            // Create object
            unityObject = new GameObject("Object" + qUI.sectionName);
            unityObject.tag = Game.BOARD;

            unityObject.transform.SetParent(panel.transform);

            float aspect = 1;
            RectTransform rectTransform = unityObject.AddComponent<RectTransform>();
            RectTransform rectTransform_text = null;

            if (qUI.imageName.Length == 0)
            {
                uiTextBG = unityObject.AddComponent<Image>();
                uiTextBG.color = ColorUtil.ColorFromName(qUI.textBackgroundColor);

                unityObject_text = new GameObject("Object" + qUI.sectionName + "text");
                unityObject_text.tag = Game.BOARD;
                unityObject_text.transform.SetParent(unityObject.transform);
                rectTransform_text = unityObject_text.AddComponent<RectTransform>();

                if (qUI.richText)
                {
                    richText = unityObject_text.AddComponent<TextMeshProUGUI>();
                    richText.text = GetText();
                    richText.alignment = ConvertRichTextAlignment(qUI.textAlignment);
                    richText.font = TMP_FontAsset.CreateFontAsset(game.gameType.GetFont());
                    richText.material = richText.material;
                    richText.fontSize = Mathf.RoundToInt(UIScaler.GetPixelsPerUnit() * qUI.textSize);
                }
                else
                {
                    uiText = unityObject_text.AddComponent<Text>();
                    uiText.text = GetText();
                    uiText.alignment = ConvertStandardTextAlignment(qUI.textAlignment);
                    uiText.font = game.gameType.GetFont();
                    uiText.material = uiText.font.material;
                    uiText.fontSize = Mathf.RoundToInt(UIScaler.GetPixelsPerUnit() * qUI.textSize);
                }

                SetColor(qUI.textColor);
                aspect = qUI.aspect;
            }
            else
            {
                // Create the image
                image = unityObject.AddComponent<Image>();
                Sprite tileSprite = Sprite.Create(newTex, new Rect(0, 0, newTex.width, newTex.height), Vector2.zero, 1);
                image.color = new Color(1, 1, 1, qUI.fadeSpeed.Equals("instant") ? 1 : 0);
                image.sprite = tileSprite;
                aspect = (float) newTex.width / (float) newTex.height;
            }

            float unitScale = Screen.width;
            float hSize = qUI.size * unitScale;
            float vSize = hSize / aspect;
            if (qUI.verticalUnits)
            {
                unitScale = Screen.height;
                vSize = qUI.size * unitScale;
                hSize = vSize * aspect;
            }

            float hOffset = qUI.location.x * unitScale;
            float vOffset = qUI.location.y * unitScale;

            if (qUI.hAlign < 0)
            {
                rectTransform.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, hOffset, hSize);
                rectTransform.ForceUpdateRectTransforms();
                if (rectTransform_text != null)
                    rectTransform_text.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, 0, hSize);
            }
            else if (qUI.hAlign > 0)
            {
                rectTransform.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Right, hOffset, hSize);
                rectTransform.ForceUpdateRectTransforms();
                if (rectTransform_text != null)
                    rectTransform_text.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Right, 0, hSize);
            }
            else
            {
                rectTransform.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left,
                    hOffset + ((Screen.width - hSize) / 2f), hSize);
                rectTransform.ForceUpdateRectTransforms();
                if (rectTransform_text != null)
                    rectTransform_text.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, 0, hSize);
            }

            if (qUI.vAlign < 0)
            {
                rectTransform.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Top, vOffset, vSize);
                rectTransform.ForceUpdateRectTransforms();
                if (rectTransform_text != null)
                    rectTransform_text.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Top, 0, vSize);
            }
            else if (qUI.vAlign > 0)
            {
                rectTransform.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Bottom, vOffset, vSize);
                rectTransform.ForceUpdateRectTransforms();
                if (rectTransform_text != null)
                    rectTransform_text.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Bottom, 0, vSize);
            }
            else
            {
                rectTransform.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Top,
                    vOffset + ((Screen.height - vSize) / 2f), vSize);
                rectTransform.ForceUpdateRectTransforms();
                if (rectTransform_text != null)
                    rectTransform_text.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Top, 0, vSize);
            }

            if (qUI.border)
            {
                border = new UIElementBorder(unityObject.transform, rectTransform, Game.BOARD, GetColor());
            }

            game.tokenBoard.Add(this);
        }

        private TMPro.TextAlignmentOptions ConvertRichTextAlignment(TextAlignment qUITextAlignment)
        {
            switch (qUITextAlignment)
            {
                case TextAlignment.TOP:
                    return TMPro.TextAlignmentOptions.Top;
                case TextAlignment.BOTTOM:
                    return TMPro.TextAlignmentOptions.Bottom;
            }
            return TMPro.TextAlignmentOptions.Center;
        }

        private TextAnchor ConvertStandardTextAlignment(TextAlignment qUITextAlignment)
        {
            switch (qUITextAlignment)
            {
                case TextAlignment.TOP:
                    return TextAnchor.UpperCenter;
                case TextAlignment.BOTTOM:
                    return TextAnchor.LowerCenter;
            }
            return TextAnchor.MiddleCenter;
        }

        // Tokens have an associated event to start on press
        public override QuestData.Event GetEvent()
        {
            return qUI;
        }

        override public void SetColor(Color c)
        {
            if (image != null && image.gameObject != null) image.color = c;
            if (uiText != null && uiText.gameObject != null)
            {
                uiText.color = c;
                uiText.canvasRenderer.SetAlpha(c.a);
            }

            if (richText != null && richText.gameObject != null)
            {
                richText.color = c;
                richText.canvasRenderer.SetAlpha(c.a);
            }

            if (border != null) border.SetColor(c);
            // Text BG has its own color, only alpha is changing
            if (uiTextBG != null && uiTextBG.gameObject != null && qUI.textBackgroundColor != "transparent")
            {
                Color tmp = uiTextBG.color;
                tmp.a = c.a;
                uiTextBG.color = tmp;
            }
        }

        override public Color GetColor()
        {
            if (image != null) return image.color;
            if (uiText != null) return uiText.color;
            if (richText != null) return richText.color;
            return Color.clear;
        }

        // Set visible can control the transparency level of the component
        public override void SetVisible(float alpha)
        {
            targetAlpha = alpha;
            // Hide in editor
            if (targetAlpha < 0.5f)
            {
                targetAlpha = 0;
            }
        }

        // Get the text to display on the UI
        virtual public string GetText()
        {
            string text = qUI.uiText.Translate(true);

            // Find and replace {q:element with the name of the
            // element
            text = EventManager.Event.ReplaceComponentText(text);

            // Fix new lines and replace symbol text with special characters
            return EventManager.OutputSymbolReplace(text).Replace("\\n", "\n");
        }

        // Clean up
        public override void Remove()
        {
            if (unityObject_text != null)
                Object.Destroy(unityObject_text);
            Object.Destroy(unityObject);
        }
    }

    // Doors are like tokens but placed differently and have different defaults
    // Note that MoM Explore tokens are tokens and do not use this
    public class Door : BoardComponent
    {
        public QuestData.Door qDoor;

        // Constuct with quest data and reference to Game
        public Door(QuestData.Door questDoor, Game gameObject) : base(gameObject)
        {
            qDoor = questDoor;

            // Load door texture, should be game specific
            Texture2D newTex = Resources.Load("sprites/door") as Texture2D;
            // Check load worked
            if (newTex == null)
            {
                ValkyrieDebug.Log("Error: Cannot load door image");
                Application.Quit();
            }

            // Create object
            unityObject = new GameObject("Object" + qDoor.sectionName);
            unityObject.tag = Game.BOARD;

            unityObject.transform.SetParent(game.tokenCanvas.transform);

            // Create the image
            image = unityObject.AddComponent<Image>();
            Sprite tileSprite = Sprite.Create(newTex, new Rect(0, 0, newTex.width, newTex.height), Vector2.zero, 1, 0,
                SpriteMeshType.FullRect);
            // Set door colour
            image.sprite = tileSprite;
            image.rectTransform.sizeDelta = new Vector2(0.4f, 1.6f);
            // Rotate as required
            unityObject.transform.RotateAround(Vector3.zero, Vector3.forward, qDoor.rotation);
            // Move to square
            unityObject.transform.Translate(new Vector3(-(float) 0.5, (float) 0.5, 0), Space.World);
            unityObject.transform.Translate(new Vector3(qDoor.location.x, qDoor.location.y, 0), Space.World);

            // Set the texture colour from quest data
            SetColor(qDoor.colourName);

            image.color = new Color(image.color.r, image.color.g, image.color.b, 0);

            game.tokenBoard.Add(this);
        }

        // Clean up
        public override void Remove()
        {
            Object.Destroy(unityObject);
        }

        // Doors have events that start when pressed
        public override QuestData.Event GetEvent()
        {
            return qDoor;
        }
    }


    // Super class for all quest components
    abstract public class BoardComponent
    {
        // image for display
        public Image image;

        // Game object
        public Game game;

        public GameObject unityObject;

        // Target alpha
        public float targetAlpha = 1f;
        public float fadeSpeed = 1f;

        public BoardComponent(Game gameObject)
        {
            game = gameObject;
        }

        abstract public void Remove();

        abstract public QuestData.Event GetEvent();

        // Set visible can control the transparency level of the component
        virtual public void SetVisible(float alpha)
        {
            targetAlpha = alpha;
        }

        // Set visible can control the transparency level of the component
        virtual public void UpdateAlpha(float time)
        {
            float alpha = GetColor().a;
            float distUpdate = time * fadeSpeed;
            float distRemain = targetAlpha - alpha;
            if (distRemain > distUpdate)
            {
                alpha += distUpdate;
            }
            else if (-distRemain > distUpdate)
            {
                alpha -= distUpdate;
            }
            else
            {
                alpha = targetAlpha;
            }

            SetColor(new Color(GetColor().r, GetColor().g, GetColor().b, alpha));
        }

        virtual public void SetColor(Color c)
        {
            if (image == null)
                return;
            if (image.gameObject == null)
                return;
            image.color = c;
        }

        virtual public Color GetColor()
        {
            if (image != null) return image.color;
            return Color.clear;
        }

        // Function to set color from string
        public void SetColor(string colorName)
        {
            // Translate from name to #RRGGBB, will return input if already #RRGGBB
            string colorRGB = ColorUtil.FromName(colorName);
            // Check format is valid
            if ((colorRGB.Length != 7) || (colorRGB[0] != '#'))
            {
                game.CurrentQuest.log.Add(
                    new LogEntry("Warning: Color must be in #RRGGBB format or a known name: " + colorName, true));
            }

            // State with white (used for alpha)
            Color colour = Color.white;
            // Hexadecimal to float convert (0x00-0xFF -> 0.0-1.0)
            colour[0] = (float) Convert.ToInt32(colorRGB.Substring(1, 2), 16) / 255f;
            colour[1] = (float) Convert.ToInt32(colorRGB.Substring(3, 2), 16) / 255f;
            colour[2] = (float) Convert.ToInt32(colorRGB.Substring(5, 2), 16) / 255f;
            SetColor(colour);
        }
    }

    // Class for holding current hero status
}
