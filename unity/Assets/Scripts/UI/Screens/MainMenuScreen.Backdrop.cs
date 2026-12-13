using System.Collections.Generic;
using Assets.Scripts.Content;
using UnityEngine;
using UnityEngine.UI;
using ValkyrieTools;

namespace Assets.Scripts.UI.Screens
{


    public partial class MainMenuScreen
    {
        private class RenderTextureCleanup : MonoBehaviour
        {
            public RenderTexture target;
            public UnityEngine.Video.VideoPlayer player;

            private void OnDestroy()
            {
                if (player != null)
                {
                    player.Stop();
                    player.targetTexture = null;
                }
                if (target != null)
                {
                    target.Release();
                    Destroy(target);
                }
            }
        }

        private class MainMenuBackdropAnimator : MonoBehaviour
        {
            private struct SkyFlier
            {
                public RectTransform rt;
                public UnityEngine.UI.Image img;
                public float speed;
                public float baseY;
                public float ampY;
                public float flapSpeed;
                public float phase;
            }

            private struct MistWisp
            {
                public RectTransform rt;
                public float speed;
                public float baseY;
                public float phase;
            }

            private struct EmberSpark
            {
                public RectTransform rt;
                public UnityEngine.UI.Image img;
                public float speedY;
                public float baseX;
                public float phase;
                public float baseAlpha;
            }

            private RectTransform rt;
            private bool isMom;
            private readonly List<SkyFlier> fliers = new List<SkyFlier>();
            private readonly List<MistWisp> mists = new List<MistWisp>();
            private readonly List<EmberSpark> embers = new List<EmberSpark>();
            private readonly List<UnityEngine.UI.Image> windowGlows = new List<UnityEngine.UI.Image>();

            private static Sprite birdSprite;
            private static Sprite mistSprite;

            private void Awake()
            {
                rt = GetComponent<RectTransform>();
                Game game = Game.Get();
                isMom = game != null && game.gameType is MoMGameType;
                BuildSceneOverlays();
            }

            private void BuildSceneOverlays()
            {
                if (rt == null) return;
                EnsureSprites();

                float w = Screen.width > 0 ? Screen.width : 1920f;
                float h = Screen.height > 0 ? Screen.height : 1080f;

                // Drifting mist wisps (both themes)
                for (int i = 0; i < 3; i++)
                {
                    var go = new GameObject("MenuMist_" + i);
                    go.tag = Game.DIALOG;
                    go.transform.SetParent(transform, false);
                    var mRt = go.AddComponent<RectTransform>();
                    mRt.sizeDelta = new Vector2(w * 0.55f, h * 0.16f);
                    float yPos = -h * (0.20f + i * 0.11f);
                    mRt.anchoredPosition = new Vector2(-w * 0.4f + i * w * 0.35f, yPos);
                    var img = go.AddComponent<UnityEngine.UI.Image>();
                    img.sprite = mistSprite;
                    img.color = isMom ? new Color(0.55f, 0.72f, 0.62f, 0.08f) : new Color(0.75f, 0.85f, 1.0f, 0.07f);
                    img.raycastTarget = false;
                    mists.Add(new MistWisp { rt = mRt, speed = 18f + i * 7f, baseY = yPos, phase = i * 2.1f });
                }

                // Flying birds (MoM) or soaring wyverns (Descent)
                int flierCount = isMom ? 5 : 3;
                for (int i = 0; i < flierCount; i++)
                {
                    var go = new GameObject("MenuFlier_" + i);
                    go.tag = Game.DIALOG;
                    go.transform.SetParent(transform, false);
                    var fRt = go.AddComponent<RectTransform>();
                    float sz = isMom ? (26f + (i % 3) * 10f) : (42f + i * 12f);
                    fRt.sizeDelta = new Vector2(sz, sz * 0.45f);
                    float yPos = h * (0.26f + (i % 3) * 0.07f);
                    float xPos = -w * 0.45f + i * (w * 0.22f);
                    fRt.anchoredPosition = new Vector2(xPos, yPos);
                    var img = go.AddComponent<UnityEngine.UI.Image>();
                    img.sprite = birdSprite;
                    img.color = isMom ? new Color(0.06f, 0.07f, 0.08f, 0.82f) : new Color(0.10f, 0.12f, 0.16f, 0.72f);
                    img.raycastTarget = false;
                    fliers.Add(new SkyFlier
                    {
                        rt = fRt,
                        img = img,
                        speed = isMom ? (48f + i * 11f) : (28f + i * 8f),
                        baseY = yPos,
                        ampY = isMom ? 10f : 14f,
                        flapSpeed = isMom ? (7.5f + i * 1.1f) : (3.2f + i * 0.6f),
                        phase = i * 1.7f
                    });
                }

                if (isMom)
                {
                    // Eerie flickering manor window glows
                    Vector2[] winOffsets =
                    {
                        new Vector2(w * 0.135f, h * 0.105f),
                        new Vector2(w * 0.195f, h * 0.115f),
                    };
                    for (int i = 0; i < winOffsets.Length; i++)
                    {
                        var go = new GameObject("ManorWindowGlow_" + i);
                        go.tag = Game.DIALOG;
                        go.transform.SetParent(transform, false);
                        var gRt = go.AddComponent<RectTransform>();
                        gRt.sizeDelta = new Vector2(w * 0.06f, h * 0.09f);
                        gRt.anchoredPosition = winOffsets[i];
                        var img = go.AddComponent<UnityEngine.UI.Image>();
                        img.sprite = mistSprite;
                        img.color = new Color(0.30f, 0.92f, 0.52f, 0.16f);
                        img.raycastTarget = false;
                        windowGlows.Add(img);
                    }
                }
                else
                {
                    // Rising molten embers in Descent
                    for (int i = 0; i < 14; i++)
                    {
                        var go = new GameObject("MenuEmber_" + i);
                        go.tag = Game.DIALOG;
                        go.transform.SetParent(transform, false);
                        var eRt = go.AddComponent<RectTransform>();
                        float sz = 6f + (i % 3) * 3f;
                        eRt.sizeDelta = new Vector2(sz, sz);
                        float xPos = -w * 0.42f + (i / 14f) * w * 0.84f;
                        float yPos = -h * 0.45f + (i % 5) * (h * 0.16f);
                        eRt.anchoredPosition = new Vector2(xPos, yPos);
                        var img = go.AddComponent<UnityEngine.UI.Image>();
                        img.sprite = mistSprite;
                        float baseAlpha = 0.45f + (i % 3) * 0.18f;
                        img.color = new Color(1.0f, 0.56f, 0.16f, baseAlpha);
                        img.raycastTarget = false;
                        embers.Add(new EmberSpark
                        {
                            rt = eRt,
                            img = img,
                            speedY = 26f + (i % 4) * 9f,
                            baseX = xPos,
                            phase = i * 0.9f,
                            baseAlpha = baseAlpha
                        });
                    }
                }
            }

            private void Update()
            {
                if (rt == null) return;
                float dt = Time.unscaledDeltaTime;
                float t = Time.unscaledTime;

                // Subtle breathing & tree/sky sway on backdrop
                float scale = 1.025f + 0.015f * Mathf.Sin(t * 0.25f);
                rt.localScale = new Vector3(scale, scale, 1f);
                rt.anchoredPosition = new Vector2(6f * Mathf.Sin(t * 0.18f), 3f * Mathf.Cos(t * 0.14f));

                float halfW = (Screen.width > 0 ? Screen.width : 1920f) * 0.58f;
                float halfH = (Screen.height > 0 ? Screen.height : 1080f) * 0.55f;

                for (int i = 0; i < fliers.Count; i++)
                {
                    var f = fliers[i];
                    if (f.rt == null) continue;
                    Vector2 p = f.rt.anchoredPosition;
                    p.x += f.speed * dt;
                    if (p.x > halfW) p.x = -halfW;
                    p.y = f.baseY + Mathf.Sin(t * 1.4f + f.phase) * f.ampY;
                    f.rt.anchoredPosition = p;
                    float wingY = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(t * f.flapSpeed + f.phase));
                    f.rt.localScale = new Vector3(1f, wingY, 1f);
                }

                for (int i = 0; i < mists.Count; i++)
                {
                    var m = mists[i];
                    if (m.rt == null) continue;
                    Vector2 p = m.rt.anchoredPosition;
                    p.x += m.speed * dt;
                    if (p.x > halfW + 200f) p.x = -halfW - 200f;
                    p.y = m.baseY + Mathf.Sin(t * 0.4f + m.phase) * 6f;
                    m.rt.anchoredPosition = p;
                }

                for (int i = 0; i < windowGlows.Count; i++)
                {
                    var img = windowGlows[i];
                    if (img == null) continue;
                    Color c = img.color;
                    c.a = 0.11f + 0.08f * Mathf.Sin(t * (2.2f + i * 0.7f)) + 0.03f * Mathf.Sin(t * 7.3f + i);
                    img.color = c;
                }

                for (int i = 0; i < embers.Count; i++)
                {
                    var e = embers[i];
                    if (e.rt == null) continue;
                    Vector2 p = e.rt.anchoredPosition;
                    p.y += e.speedY * dt;
                    if (p.y > halfH) p.y = -halfH;
                    p.x = e.baseX + Mathf.Sin(t * 1.6f + e.phase) * 18f;
                    e.rt.anchoredPosition = p;
                    if (e.img != null)
                    {
                        Color c = e.img.color;
                        c.a = e.baseAlpha * (0.65f + 0.35f * Mathf.Sin(t * 3.5f + e.phase));
                        e.img.color = c;
                    }
                }
            }

            private static void EnsureSprites()
            {
                if (birdSprite == null)
                {
                    int w = 48;
                    int h = 24;
                    var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                    Color[] px = new Color[w * h];
                    for (int y = 0; y < h; y++)
                    {
                        for (int x = 0; x < w; x++)
                        {
                            float nx = (x - w * 0.5f) / (w * 0.5f);
                            float ny = (y - h * 0.35f) / (h * 0.5f);
                            float arch = Mathf.Abs(nx) * 0.75f - (nx * nx) * 0.35f;
                            float dist = Mathf.Abs(ny - arch);
                            float thickness = 0.22f * (1f - Mathf.Abs(nx) * 0.65f);
                            float a = Mathf.Clamp01(1f - dist / Mathf.Max(0.04f, thickness));
                            px[y * w + x] = new Color(1f, 1f, 1f, a);
                        }
                    }
                    tex.SetPixels(px);
                    tex.Apply();
                    birdSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 1f);
                }

                if (mistSprite == null)
                {
                    int s = 64;
                    var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
                    Color[] px = new Color[s * s];
                    for (int y = 0; y < s; y++)
                    {
                        for (int x = 0; x < s; x++)
                        {
                            float dx = (x - s * 0.5f) / (s * 0.5f);
                            float dy = (y - s * 0.5f) / (s * 0.5f);
                            float r = Mathf.Sqrt(dx * dx + dy * dy);
                            float a = Mathf.Clamp01(1f - r);
                            px[y * s + x] = new Color(1f, 1f, 1f, a * a);
                        }
                    }
                    tex.SetPixels(px);
                    tex.Apply();
                    mistSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 1f);
                }
            }
        }
    }
}
