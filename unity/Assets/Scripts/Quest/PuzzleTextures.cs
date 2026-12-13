using UnityEngine;

/// <summary>
/// Cached procedural textures (wood grain, carved stone, turned brass) for puzzle windows.
/// </summary>
public static class PuzzleTextures
{
    private static Sprite woodBlockSprite;
    private static Sprite crimsonWoodSprite;
    private static Sprite stoneTileSprite;
    private static Sprite brassDiskSprite;
    private static Sprite bevelBarSprite;

    public static Sprite GetWoodBlockSprite(bool crimsonKey = false)
    {
        if (crimsonKey)
        {
            if (crimsonWoodSprite == null)
            {
                crimsonWoodSprite = LoadSlicedSprite("Sprites/PuzzleShared/crimson_block", 240f, new Vector4(120f, 80f, 120f, 80f))
                    ?? BuildGrainBevelSprite(
                        128, 64,
                        new Color(0.46f, 0.14f, 0.14f, 1f),
                        new Color(0.32f, 0.08f, 0.09f, 1f),
                        new Color(0.86f, 0.62f, 0.34f, 1f),
                        horizontalGrain: true,
                        border: 12f);
            }
            return crimsonWoodSprite;
        }

        if (woodBlockSprite == null)
        {
            woodBlockSprite = LoadSlicedSprite("Sprites/PuzzleShared/wood_block", 240f, new Vector4(120f, 80f, 120f, 80f))
                ?? BuildGrainBevelSprite(
                    128, 64,
                    new Color(0.26f, 0.20f, 0.14f, 1f),
                    new Color(0.17f, 0.13f, 0.09f, 1f),
                    new Color(0.72f, 0.58f, 0.34f, 1f),
                    horizontalGrain: true,
                    border: 12f);
        }
        return woodBlockSprite;
    }

    public static Sprite GetStoneTileSprite()
    {
        if (stoneTileSprite == null)
        {
            stoneTileSprite = LoadSlicedSprite("Sprites/PuzzleShared/stone_tile", 260f, new Vector4(110f, 110f, 110f, 110f))
                ?? BuildStoneSprite(128, 128);
        }
        return stoneTileSprite;
    }

    public static Sprite GetBrassDiskSprite()
    {
        if (brassDiskSprite == null)
        {
            brassDiskSprite = LoadSlicedSprite("Sprites/PuzzleShared/brass_bar", 260f, new Vector4(120f, 80f, 120f, 80f))
                ?? BuildGrainBevelSprite(
                    128, 48,
                    new Color(0.56f, 0.44f, 0.22f, 1f),
                    new Color(0.34f, 0.25f, 0.12f, 1f),
                    new Color(0.92f, 0.78f, 0.44f, 1f),
                    horizontalGrain: true,
                    border: 10f);
        }
        return brassDiskSprite;
    }

    public static Sprite GetBevelBarSprite()
    {
        if (bevelBarSprite == null)
        {
            bevelBarSprite = LoadSlicedSprite("Sprites/PuzzleShared/pewter_metal", 300f, new Vector4(80f, 80f, 80f, 80f))
                ?? BuildGrainBevelSprite(
                    64, 64,
                    new Color(0.96f, 0.96f, 0.96f, 1f),
                    new Color(0.76f, 0.76f, 0.76f, 1f),
                    new Color(1.00f, 1.00f, 1.00f, 1f),
                    horizontalGrain: false,
                    border: 8f);
        }
        return bevelBarSprite;
    }

    private static Sprite LoadSlicedSprite(string resourcePath, float pixelsPerUnit, Vector4 border)
    {
        Texture2D tex = Resources.Load<Texture2D>(resourcePath);
        if (tex == null) return null;
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect, border);
    }

    private static Sprite BuildGrainBevelSprite(
        int w, int h,
        Color lightTone,
        Color darkTone,
        Color rimColor,
        bool horizontalGrain,
        float border)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[w * h];

        for (int y = 0; y < h; y++)
        {
            float ny = (float)y / (h - 1);
            for (int x = 0; x < w; x++)
            {
                float nx = (float)x / (w - 1);
                int edgeDist = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));

                if (edgeDist < 2)
                {
                    pixels[y * w + x] = rimColor * 0.75f;
                    continue;
                }
                if (edgeDist < 4)
                {
                    pixels[y * w + x] = rimColor;
                    continue;
                }

                float coord = horizontalGrain ? ny * 18f + Mathf.Sin(nx * 9f) * 0.8f : nx * 14f + Mathf.Sin(ny * 7f) * 0.6f;
                float grain = 0.5f + 0.5f * Mathf.Sin(coord + Hash01(x / 2, y / 2) * 0.65f);
                float bevel = (ny > 0.75f) ? 0.12f : (ny < 0.25f ? -0.10f : 0f);
                Color c = Color.Lerp(darkTone, lightTone, Mathf.Clamp01(grain * 0.85f + bevel));
                c.a = 1f;
                pixels[y * w + x] = c;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
    }

    private static Sprite BuildStoneSprite(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[w * h];

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int edgeDist = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                float n = Hash01(x / 3, y / 3) * 0.5f + Hash01(x, y) * 0.5f;
                float v = Mathf.Lerp(0.72f, 0.96f, n);
                if (edgeDist < 3) v *= 0.62f;
                else if (edgeDist < 6) v *= 1.08f;
                pixels[y * w + x] = new Color(v, v * 0.98f, v * 0.95f, 1f);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(10f, 10f, 10f, 10f));
    }

    private static float Hash01(int x, int y)
    {
        uint h = (uint)(x * 374761393 + y * 668265263);
        h = (h ^ (h >> 13)) * 1274126177u;
        return ((h ^ (h >> 16)) & 0xFFFFu) / 65535f;
    }
}
