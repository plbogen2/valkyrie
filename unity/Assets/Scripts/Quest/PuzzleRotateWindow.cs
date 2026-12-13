using UnityEngine;
using Assets.Scripts.Content;
using Assets.Scripts.UI;

/// <summary>Interactive dialog window for PuzzleRotate.</summary>
public class PuzzleRotateWindow
{
    public EventManager.Event eventData;
    private readonly QuestData.Puzzle questPuzzle;
    public readonly PuzzleRotate puzzle;

    public PuzzleRotateWindow(EventManager.Event e)
    {
        eventData = e;
        Game game = Game.Get();
        questPuzzle = e.qEvent as QuestData.Puzzle;

        if (game.CurrentQuest.puzzle.ContainsKey(questPuzzle.sectionName))
        {
            puzzle = game.CurrentQuest.puzzle[questPuzzle.sectionName] as PuzzleRotate;
        }
        else
        {
            puzzle = new PuzzleRotate(questPuzzle.puzzleLevel, questPuzzle.puzzleAltLevel);
            game.CurrentQuest.puzzle.Add(questPuzzle.sectionName, puzzle);
        }

        CreateWindow();
    }

    public void CreateWindow()
    {
        Destroyer.Dialog();
        UIThemePalette theme = UITheme.Current;
        Assets.Scripts.UI.Widgets.UIWidgets.Panel(UIScaler.GetHCenter(-15.5f), 0.5f, 31f, 26.5f, "Dial Lock");

        bool solved = puzzle.Solved();
        int alignedCount = 0;
        for (int i = 0; i < puzzle.dialCount; i++)
        {
            if (puzzle.positions[i] == 0) alignedCount++;
        }

        string hintText = solved
            ? "All rings aligned! Lock disengaged."
            : (puzzle.linked
                ? "Align all notches to ▲ at top — linked gears also turn the next ring (" + alignedCount + "/" + puzzle.dialCount + ")"
                : "Align all notches to ▲ at top (" + alignedCount + "/" + puzzle.dialCount + " aligned)");

        UIElement hint = new UIElement();
        hint.SetLocation(UIScaler.GetHCenter(-13.5f), 2.1f, 27f, 1.4f);
        hint.SetText(hintText, solved ? theme.PositiveInk : theme.MutedInk);
        hint.SetBGColor(Color.clear);
        hint.SetFontSize(UIScaler.GetSmallFont());

        // Left side: concentric rotating rings + top alignment marker
        float dialSize = 15.2f;
        float dialX = UIScaler.GetHCenter(-13.8f);
        float dialY = 5.2f;

        UIElement topMarker = new UIElement();
        topMarker.SetLocation(dialX + dialSize * 0.5f - 2.2f, dialY - 1.35f, 4.4f, 1.25f);
        topMarker.SetText(solved ? "▼ LOCKED" : "▼ ALIGN", solved ? theme.PositiveInk : theme.Accent);
        topMarker.SetBGColor(theme.Elevated);
        topMarker.SetFontSize(UIScaler.GetSmallFont());
        new UIElementBorder(topMarker, solved ? theme.PositiveInk : theme.BorderActive);

        int count = Mathf.Max(1, puzzle.dialCount);
        float outerNorm = 0.48f;
        float innerMinNorm = 0.14f;
        float band = (outerNorm - innerMinNorm) / count;

        for (int i = 0; i < puzzle.dialCount; i++)
        {
            bool aligned = puzzle.positions[i] == 0;
            float rOut = outerNorm - i * band;
            float rIn = rOut - band * 0.86f;
            Color fill = aligned ? new Color(0.16f, 0.28f, 0.20f, 0.98f) : new Color(0.18f, 0.16f, 0.14f, 0.98f);
            Color rim = aligned ? theme.PositiveInk : new Color(0.58f, 0.48f, 0.28f, 1f);
            Color notch = solved ? theme.PositiveInk : (aligned ? theme.PositiveInk : theme.Accent);

            Texture2D ringTex = BuildRingTexture(384, rOut, rIn, puzzle.segments, puzzle.positions[i], fill, rim, notch);
            UIElement ringUi = new UIElement();
            ringUi.SetLocation(dialX, dialY, dialSize, dialSize);
            ringUi.SetImage(ringTex);
        }

        // Center solution hub
        float hubSize = 2.6f;
        UIElement hub = new UIElement();
        hub.SetLocation(dialX + (dialSize - hubSize) * 0.5f, dialY + (dialSize - hubSize) * 0.5f, hubSize, hubSize);
        hub.SetText(solved ? "★" : "◆", solved ? theme.PositiveInk : theme.Accent);
        hub.SetBGColor(Color.clear);
        hub.SetFontSize(UIScaler.GetMediumFont());

        // Right side: ring control stack
        float ctrlX = UIScaler.GetHCenter(2.8f);
        float ctrlW = 10.8f;
        float rowGap = 0.35f;
        float rowH = Mathf.Min(2.7f, (15.2f - rowGap * (count - 1)) / count);
        for (int i = 0; i < puzzle.dialCount; i++)
        {
            int idx = i;
            bool aligned = puzzle.positions[i] == 0;
            float ry = dialY + i * (rowH + rowGap);
            string ringName = GetRingName(i, puzzle.dialCount);

            Assets.Scripts.UI.Widgets.UIWidgets.Button(
                ctrlX,
                ry,
                ctrlW,
                rowH,
                ringName + "  (" + puzzle.positions[i] + "/" + puzzle.segments + ")",
                solved ? null : (UnityEngine.Events.UnityAction)delegate { puzzle.RotateDial(idx); CreateWindow(); },
                aligned ? Assets.Scripts.UI.Widgets.UIWidgetButtonStyle.ActiveTab : Assets.Scripts.UI.Widgets.UIWidgetButtonStyle.Secondary);
        }

        if (!solved)
        {
            Assets.Scripts.UI.Widgets.UIWidgets.Button(
                UIScaler.GetHCenter(-9.0f),
                22.8f,
                8.0f,
                2.0f,
                CommonStringKeys.RESET.Translate(),
                delegate
                {
                    Game.Get().CurrentQuest.puzzle[questPuzzle.sectionName] = new PuzzleRotate(questPuzzle.puzzleLevel, questPuzzle.puzzleAltLevel);
                    new PuzzleRotateWindow(eventData);
                },
                Assets.Scripts.UI.Widgets.UIWidgetButtonStyle.Secondary);
        }

        Assets.Scripts.UI.Widgets.UIWidgets.Button(
            solved ? UIScaler.GetHCenter(-4.5f) : UIScaler.GetHCenter(0.5f),
            22.8f,
            8.5f,
            2.0f,
            solved ? CommonStringKeys.FINISHED.Translate() : CommonStringKeys.CLOSE.Translate(),
            delegate { Finish(solved); },
            solved ? Assets.Scripts.UI.Widgets.UIWidgetButtonStyle.Primary : Assets.Scripts.UI.Widgets.UIWidgetButtonStyle.Destructive);
    }

    private static string GetRingName(int index, int total)
    {
        if (index == 0) return "Outer";
        if (index == total - 1) return "Inner";
        if (total == 3 && index == 1) return "Middle";
        return "Ring " + (index + 1);
    }

    private static Texture2D BuildRingTexture(
        int size,
        float rOuterNorm,
        float rInnerNorm,
        int segments,
        int activePos,
        Color fillColor,
        Color rimColor,
        Color notchColor)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];
        float half = size * 0.5f;
        float rOut = rOuterNorm * size;
        float rIn = rInnerNorm * size;
        float rimW = Mathf.Max(2.2f, size * 0.008f);
        float targetAngle = (activePos % Mathf.Max(1, segments)) * (360f / Mathf.Max(1, segments));
        float stepAngle = 360f / Mathf.Max(1, segments);

        for (int y = 0; y < size; y++)
        {
            float dy = y + 0.5f - half;
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - half;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                if (dist < rIn || dist > rOut)
                {
                    pixels[y * size + x] = Color.clear;
                    continue;
                }

                // Angle in degrees clockwise from 12 o'clock (top)
                float deg = Mathf.Atan2(dx, dy) * Mathf.Rad2Deg;
                if (deg < 0f) deg += 360f;

                float diff = Mathf.Abs(Mathf.DeltaAngle(deg, targetAngle));
                bool isRim = (dist - rIn < rimW) || (rOut - dist < rimW);
                float segMod = deg % stepAngle;
                bool isTick = segMod < 2.2f || (stepAngle - segMod) < 2.2f;

                if (diff < 11f && dist > rIn + rimW * 0.6f && dist < rOut - rimW * 0.6f)
                {
                    pixels[y * size + x] = notchColor;
                }
                else if (isRim)
                {
                    pixels[y * size + x] = rimColor;
                }
                else if (isTick)
                {
                    pixels[y * size + x] = new Color(rimColor.r * 0.65f, rimColor.g * 0.65f, rimColor.b * 0.65f, 0.9f);
                }
                else
                {
                    float ringGrain = 0.88f + 0.24f * (0.5f + 0.5f * Mathf.Sin(dist * 0.55f + deg * 0.25f));
                    pixels[y * size + x] = new Color(fillColor.r * ringGrain, fillColor.g * ringGrain, fillColor.b * ringGrain, fillColor.a);
                }
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    private void Finish(bool solved)
    {
        Destroyer.Dialog();
        Game game = Game.Get();
        if (solved)
        {
            game.CurrentQuest.puzzle.Remove(questPuzzle.sectionName);
            game.CurrentQuest.eManager.EndEvent();
        }
        else
        {
            game.CurrentQuest.eManager.currentEvent = null;
            game.CurrentQuest.eManager.TriggerEvent();
        }
    }
}
