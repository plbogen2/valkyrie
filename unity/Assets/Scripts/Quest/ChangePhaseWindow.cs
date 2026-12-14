using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

public class ChangePhaseWindow
{
    private static readonly string IMG_BG_INVESTIGATORS_PHASE = "ImageGreenBG";
    private static readonly string IMG_BG_MYTHOS_PHASE = "ImageMythosBackground";

    private static readonly StringKey PHASE_INVESTIGATOR = new StringKey("val", "PHASE_INVESTIGATOR");
    private static readonly StringKey PHASE_MYTHOS = new StringKey("val", "PHASE_MYTHOS");

    private static GameObject gameobject_timer = null;
    private static SimpleTimer timer = null;

    public static float heroSize = 5f;
    public static float offset_size = 6f;
    public static float transition_duration = 3;

    public static void DisplayTransitionWindow(Quest.MoMPhase phase)
    {
        Game game = Game.Get();
        if (game.testMode)
            return;

        Destroyer.Transition();
        VisualElement logsLayer = UIDocumentHost.GetLogsLayer();
        if (logsLayer == null) return;

        VisualElement root = new VisualElement();
        root.name = "valk-transition";
        root.AddToClassList("valk-transition-root");
        UIDocumentHost.ApplyThemeClasses(root);

        Texture2D bgTex = phase == Quest.MoMPhase.investigator
            ? ContentData.FileToTexture(game.cd.Get<ImageData>(IMG_BG_INVESTIGATORS_PHASE).image)
            : ContentData.FileToTexture(game.cd.Get<ImageData>(IMG_BG_MYTHOS_PHASE).image);
        if (bgTex != null)
        {
            root.style.backgroundImage = new StyleBackground(bgTex);
        }

        Label title = new Label((phase == Quest.MoMPhase.investigator ? PHASE_INVESTIGATOR : PHASE_MYTHOS).Translate());
        title.AddToClassList("valk-transition-title");
        title.style.color = phase == Quest.MoMPhase.investigator
            ? (Color)new Color32(192, 192, 192, 255)
            : (Color)new Color32(139, 0, 0, 255);
        Font headerFont = game.gameType.GetHeaderFont();
        if (headerFont != null)
        {
            title.style.unityFontDefinition = FontDefinition.FromFont(headerFont);
        }
        root.Add(title);

        if (phase == Quest.MoMPhase.investigator)
        {
            VisualElement heroesRow = new VisualElement();
            heroesRow.AddToClassList("valk-transition-heroes");
            foreach (Quest.Hero h in game.CurrentQuest.heroes)
            {
                if (h.heroData != null)
                {
                    Texture2D newTex = ContentData.FileToTexture(h.heroData.image);
                    if (newTex != null)
                    {
                        Image img = new Image();
                        img.image = newTex;
                        img.scaleMode = ScaleMode.ScaleToFit;
                        img.AddToClassList("valk-transition-hero-img");
                        heroesRow.Add(img);
                    }
                }
            }
            root.Add(heroesRow);
        }

        logsLayer.Add(root);

        if (gameobject_timer == null)
        {
            gameobject_timer = new GameObject("TIMER");
            timer = gameobject_timer.AddComponent<SimpleTimer>();
        }

        timer.Init(transition_duration, Close);
    }

    public static void Close()
    {
        Destroyer.Transition();
        if (gameobject_timer != null)
        {
            Object.Destroy(gameobject_timer);
        }
    }
}
