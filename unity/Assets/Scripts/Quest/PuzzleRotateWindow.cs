using Assets.Scripts.Content;
using UnityEngine;
using UnityEngine.UIElements;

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
        PuzzleWindowShell.Mount("Dial Lock", out VisualElement body, out VisualElement footer);
        if (body == null) return;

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

        Label hint = new Label(hintText);
        hint.AddToClassList("valk-puzzle-hint");
        if (solved) hint.AddToClassList("valk-puzzle-hint--solved");
        body.Add(hint);

        VisualElement centerRow = new VisualElement();
        centerRow.AddToClassList("valk-puzzle-center-row");
        body.Add(centerRow);

        // Left: Dial
        VisualElement dialCol = new VisualElement();
        dialCol.style.flexDirection = FlexDirection.Column;
        dialCol.style.alignItems = Align.Center;
        centerRow.Add(dialCol);

        Label topMarker = new Label(solved ? "▼ LOCKED" : "▼ ALIGN");
        topMarker.AddToClassList("valk-puzzle-badge");
        topMarker.style.marginBottom = 8;
        if (solved) topMarker.style.color = new Color(0.28f, 0.85f, 0.42f, 1f);
        dialCol.Add(topMarker);

        const float dialSize = 400f;
        VisualElement dialBox = new VisualElement();
        dialBox.style.width = dialSize;
        dialBox.style.height = dialSize;
        dialBox.style.justifyContent = Justify.Center;
        dialBox.style.alignItems = Align.Center;
        dialCol.Add(dialBox);

        int count = Mathf.Max(1, puzzle.dialCount);
        float outerNorm = 0.48f;
        float innerMinNorm = 0.14f;
        float band = (outerNorm - innerMinNorm) / count;
        Color positiveInk = new Color(0.28f, 0.85f, 0.42f, 1f);
        Color accentInk = new Color(0.90f, 0.78f, 0.48f, 1f);

        for (int i = 0; i < puzzle.dialCount; i++)
        {
            bool aligned = puzzle.positions[i] == 0;
            float rOut = outerNorm - i * band;
            float rIn = rOut - band * 0.86f;
            Color fill = aligned ? new Color(0.16f, 0.28f, 0.20f, 0.98f) : new Color(0.18f, 0.16f, 0.14f, 0.98f);
            Color rim = aligned ? positiveInk : new Color(0.58f, 0.48f, 0.28f, 1f);
            Color notch = solved ? positiveInk : (aligned ? positiveInk : accentInk);

            Texture2D ringTex = BuildRingTexture(384, rOut, rIn, puzzle.segments, puzzle.positions[i], fill, rim, notch);
            Image ringImg = new Image();
            ringImg.image = ringTex;
            ringImg.scaleMode = ScaleMode.ScaleToFit;
            ringImg.style.position = Position.Absolute;
            ringImg.style.left = 0;
            ringImg.style.top = 0;
            ringImg.style.width = dialSize;
            ringImg.style.height = dialSize;
            dialBox.Add(ringImg);
        }

        Label hub = new Label(solved ? "★" : "◆");
        hub.style.fontSize = 36;
        hub.style.color = solved ? positiveInk : accentInk;
        hub.style.unityTextAlign = TextAnchor.MiddleCenter;
        dialBox.Add(hub);

        // Right: ring buttons
        VisualElement ctrlCol = new VisualElement();
        ctrlCol.AddToClassList("valk-puzzle-sidebar");
        ctrlCol.style.minWidth = 280;
        centerRow.Add(ctrlCol);

        for (int i = 0; i < puzzle.dialCount; i++)
        {
            int idx = i;
            bool aligned = puzzle.positions[i] == 0;
            string ringName = GetRingName(i, puzzle.dialCount);
            Button btn = new Button(() =>
            {
                if (solved) return;
                puzzle.RotateDial(idx);
                CreateWindow();
            });
            btn.text = $"{ringName}  ({puzzle.positions[i]}/{puzzle.segments})";
            btn.AddToClassList("valk-btn");
            btn.AddToClassList("valk-setwindow-btn");
            if (aligned) btn.AddToClassList("valk-qsel-sort-btn--active");
            btn.SetEnabled(!solved);
            ctrlCol.Add(btn);
        }

        if (!solved)
        {
            footer.Add(PuzzleWindowShell.BuildFooterButton(CommonStringKeys.RESET.Translate(), true, false, false, () =>
            {
                Game.Get().CurrentQuest.puzzle[questPuzzle.sectionName] = new PuzzleRotate(questPuzzle.puzzleLevel, questPuzzle.puzzleAltLevel);
                new PuzzleRotateWindow(eventData);
            }));
        }

        footer.Add(PuzzleWindowShell.BuildFooterButton(
            solved ? CommonStringKeys.FINISHED.Translate() : CommonStringKeys.CLOSE.Translate(),
            true,
            solved,
            !solved,
            () => Finish(solved)));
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
