using System.Collections.Generic;
using UnityEngine;

namespace SatisfyRings.Core
{
    public enum CatExpression
    {
        Normal,
        Blink,
        Happy,
        Panic
    }

    /// <summary>Loads cozy art and caches generated animal, jar and UI sprites.</summary>
#if UNITY_6000_4_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class ProceduralSprites
    {
        private static Sprite _circleSprite;
        private static Sprite _softGlowSprite;
        private static Sprite _roundedRectSprite;
        private static Sprite _starSprite;
        private static Sprite _cozyBgSprite;
        private static Sprite _emptySprite;
        private static Font _gameFont;
        private static Font _boldFont;
        private static Font _memeFont;
        private static Material _defaultSpriteMaterial;
        private static readonly Dictionary<(string, CatExpression), Sprite> _catSpriteCache = new();
        private static readonly Dictionary<(string, CatExpression), Sprite> _catBodySpriteCache = new();
        private static readonly Dictionary<string, Sprite> _catEarsSpriteCache = new();
        private static readonly Dictionary<string, Sprite> _memeCatSpriteCache = new();
        private static readonly Dictionary<string, Sprite> _uiSpriteCache = new();
        private static readonly Dictionary<string, Sprite> _jarSpriteCache = new();

        public static void ResetCache()
        {
            _circleSprite = null;
            _softGlowSprite = null;
            _roundedRectSprite = null;
            _starSprite = null;
            _cozyBgSprite = null;
            _emptySprite = null;
            _gameFont = null;
            _boldFont = null;
            _memeFont = null;
            _defaultSpriteMaterial = null;
            _catSpriteCache.Clear();
            _catBodySpriteCache.Clear();
            _catEarsSpriteCache.Clear();
            _memeCatSpriteCache.Clear();
            _uiSpriteCache.Clear();
            _jarSpriteCache.Clear();
        }

        public static Sprite Circle => _circleSprite ??= BuildCircleSprite(128, 0.04f);
        public static Sprite SoftGlow => _softGlowSprite ??= BuildSoftGlowSprite(128);
        public static Sprite RoundedRect => _roundedRectSprite ??= BuildRoundedRectSprite(128, 44);
        public static Sprite Star => _starSprite ??= BuildStarSprite(96);

        /// <summary>
        /// Static cuts of Rubik (Latin and Cyrillic). Unity renders a variable font at its lightest weight
        /// and fakes the bold, so do not go back to the variable file.
        /// </summary>
        public static Font DefaultFont => _gameFont != null ? _gameFont : _gameFont = LoadFont("Rubik-Medium");
        public static Font BoldFont => _boldFont != null ? _boldFont : _boldFont = LoadFont("Rubik-Bold");

        /// <summary>Heavy condensed capitals for captions, titles and numbers (Latin and Cyrillic).</summary>
        public static Font MemeFont => _memeFont != null ? _memeFont : _memeFont = LoadFont("SofiaSansExtraCondensed-Black");

        private static Font LoadFont(string name)
        {
            var font = Resources.Load<Font>($"Fonts/{name}");
            return font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        // UI art is drawn at twice the canvas size, so 200 texture pixels are 100 canvas units.
        private const float UiPixelsPerUnit = 200f;

        /// <summary>White rounded rectangle ("round_56", "round_36") to tint; the number is the corner radius.</summary>
        public static Sprite GetUiShape(string name)
        {
            float radius = name == "round_56" ? 112f : 72f;
            return GetSliced(name, new Vector4(radius, radius, radius, radius));
        }

        /// <summary>White card with a thick black outline ("panel_56", "panel_36"). A tint colours only the inside.</summary>
        public static Sprite GetUiPanel(string name)
        {
            float radius = name == "panel_56" ? 112f : 72f;
            return GetSliced(name, new Vector4(radius, radius + 12f, radius, radius));
        }

        /// <summary>Button face with a black outline and a hard shadow along the bottom edge.</summary>
        public static Sprite GetUiButton(string name) => GetSliced(name, new Vector4(76f, 96f, 76f, 76f));

        /// <summary>Speech bubble with its tail at the bottom left.</summary>
        public static Sprite SpeechBubble => GetSliced("bubble", new Vector4(136f, 126f, 76f, 76f));

        private static Sprite GetSliced(string name, Vector4 border)
        {
            string key = "sliced:" + name;
            if (_uiSpriteCache.TryGetValue(key, out var s) && s != null) return s;
            var tex = Resources.Load<Texture2D>($"Art/UI/{name}");
            if (tex == null) return RoundedRect;
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), UiPixelsPerUnit, 0, SpriteMeshType.FullRect, border);
            _uiSpriteCache[key] = s;
            return s;
        }

        /// <summary>A merge cat cut out of its photo like a sticker.</summary>
        public static Sprite GetStickerSprite(CatSkin skin) => GetCutout("Stickers", skin.Id) ?? GetCatSprite(skin);

        /// <summary>The first meme cat wearing pixel sunglasses.</summary>
        public static Sprite CoolCatSticker => GetCutout("Stickers", "cool") ?? GetStickerSprite(CatCatalog.MergeTierCats[1]);

        /// <summary>Sepia version of a cat sticker for the pause screen.</summary>
        public static Sprite GetPausedCatSprite(CatSkin skin) => GetCutout("PausedCats", skin.Id) ?? GetCatSprite(skin);

        private static Sprite GetCutout(string folder, string id)
        {
            string key = $"{folder}:{id}";
            if (_uiSpriteCache.TryGetValue(key, out var s) && s != null) return s;
            var tex = Resources.Load<Texture2D>($"Art/{folder}/{id}");
            if (tex == null) return null;
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            _uiSpriteCache[key] = s;
            return s;
        }

        /// <summary>Loads a simple un-sliced UI icon or circular button sprite from Resources/Art/UI/.</summary>
        public static Sprite GetUiSprite(string name)
        {
            string key = "spr:" + name;
            if (_uiSpriteCache.TryGetValue(key, out var s) && s != null) return s;
            var tex = Resources.Load<Texture2D>($"Art/UI/{name}");
            if (tex == null) return Circle;
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            _uiSpriteCache[key] = s;
            return s;
        }

        public static Sprite CozyBackground
        {
            get
            {
                if (_cozyBgSprite == null)
                {
                    var tex = Resources.Load<Texture2D>("Art/bg_cozy");
                    if (tex != null)
                        _cozyBgSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                }
                return _cozyBgSprite;
            }
        }

        private static Sprite EmptySprite
        {
            get
            {
                if (_emptySprite == null)
                {
                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    tex.SetPixels(new[] { Color.clear, Color.clear, Color.clear, Color.clear });
                    tex.Apply();
                    _emptySprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
                }
                return _emptySprite;
            }
        }

        private static Sprite TryGetMemeCatSprite(CatSkin skin)
        {
            if (skin == null || string.IsNullOrEmpty(skin.Id) || !skin.Id.StartsWith("tier_"))
                return null;
            if (_memeCatSpriteCache.TryGetValue(skin.Id, out var cached))
                return cached;
            var tex = Resources.Load<Texture2D>($"Art/MemeCats/{skin.Id}");
            if (tex == null)
            {
                _memeCatSpriteCache[skin.Id] = null;
                return null;
            }
            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);
            _memeCatSpriteCache[skin.Id] = sprite;
            return sprite;
        }

        public static Sprite GetCatSprite(CatSkin skin, CatExpression expr = CatExpression.Normal)
        {
            if (skin == null) return Circle;
            var meme = TryGetMemeCatSprite(skin);
            if (meme != null) return meme;
            var key = (skin.Id, expr);
            if (!_catSpriteCache.TryGetValue(key, out var sprite) || sprite == null)
            {
                sprite = CatArt.Build(skin, expr, CatSpriteLayer.Full);
                _catSpriteCache[key] = sprite;
            }
            return sprite;
        }

        public static Sprite GetCatBodySprite(CatSkin skin, CatExpression expr = CatExpression.Normal)
        {
            if (skin == null) return Circle;
            var meme = TryGetMemeCatSprite(skin);
            if (meme != null) return meme;
            var key = (skin.Id, expr);
            if (!_catBodySpriteCache.TryGetValue(key, out var sprite) || sprite == null)
            {
                sprite = CatArt.Build(skin, expr, CatSpriteLayer.BodyOnly);
                _catBodySpriteCache[key] = sprite;
            }
            return sprite;
        }

        public static Sprite GetCatEarsSprite(CatSkin skin)
        {
            if (skin == null) return Circle;
            if (TryGetMemeCatSprite(skin) != null) return EmptySprite;
            if (!_catEarsSpriteCache.TryGetValue(skin.Id, out var sprite) || sprite == null)
            {
                sprite = CatArt.Build(skin, CatExpression.Normal, CatSpriteLayer.EarsOnly);
                _catEarsSpriteCache[skin.Id] = sprite;
            }
            return sprite;
        }

        /// <summary>
        /// Generates a single clean glass jar sprite matching exact inner width/height in world units.
        /// Eliminates mismatched wooden stick colliders.
        /// </summary>
        public static Sprite GetGlassJarSprite(float innerWidth, float innerHeight, out float worldWidth, out float worldHeight)
        {
            string key = $"{innerWidth:F2}x{innerHeight:F2}";
            float padX = 0.36f;
            float padBottom = 0.34f;
            float padTop = 0.22f;
            worldWidth = innerWidth + padX * 2f;
            worldHeight = innerHeight + padBottom + padTop;

            if (_jarSpriteCache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            const int texW = 384;
            int texH = Mathf.Clamp(Mathf.RoundToInt(texW * (worldHeight / worldWidth)), 256, 640);
            var tex = new Texture2D(texW, texH, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color[texW * texH];
            float ppuX = texW / worldWidth;
            float ppuY = texH / worldHeight;

            // Inner cavity coordinates in world space centered at X=0, Y in [0, innerHeight]
            float halfW = innerWidth * 0.5f;
            float cornerR = 0.48f;
            float rimThick = 0.16f;

            Color glassFill = new Color(0.10f, 0.12f, 0.17f, 0.72f);
            Color glassEdgeTint = new Color(0.28f, 0.35f, 0.48f, 0.82f);
            Color rimColor = new Color(0.42f, 0.50f, 0.64f, 0.94f);
            Color outlineColor = new Color(0.04f, 0.05f, 0.08f, 0.96f);
            Color highlightColor = new Color(0.84f, 0.91f, 1.00f, 0.36f);

            for (int py = 0; py < texH; py++)
            {
                float wy = (py + 0.5f) / ppuY - padBottom;
                for (int px = 0; px < texW; px++)
                {
                    float wx = (px + 0.5f) / ppuX - worldWidth * 0.5f;

                    // Distance to inner rounded-bottom U-cavity (open at top)
                    float dyBottom = wy - cornerR;
                    float dxSide = Mathf.Abs(wx) - (halfW - cornerR);

                    float innerDist;
                    if (wy > cornerR)
                        innerDist = Mathf.Abs(wx) - halfW;
                    else
                        innerDist = SdRoundBoxBottom(new Vector2(wx, wy), halfW, innerHeight + 1.0f, cornerR);

                    // Top flared glass lip slightly wider at the very top
                    float topLipY = innerHeight - 0.06f;
                    float lipDist = SdBox(new Vector2(wx, wy - topLipY), new Vector2(halfW + rimThick + 0.11f, 0.11f)) - 0.07f;

                    bool aboveOpening = wy > innerHeight;
                    float wallAlpha = 0f;
                    Color col = Color.clear;

                    if (!aboveOpening)
                    {
                        // Interior milk-glass body
                        if (innerDist < 0f)
                        {
                            float edgeShade = SmoothStep01(-0.55f, -0.02f, innerDist);
                            col = Color.Lerp(glassFill, glassEdgeTint, edgeShade * 0.55f);

                            // Soft diagonal glossy reflection on left side
                            float shine1 = 1f - SmoothStep01(0.08f, 0.16f, Mathf.Abs((wx + halfW * 0.62f) + (wy - innerHeight * 0.55f) * 0.12f));
                            float shine2 = 1f - SmoothStep01(0.03f, 0.08f, Mathf.Abs((wx + halfW * 0.42f) + (wy - innerHeight * 0.52f) * 0.12f));
                            if (wy > 0.55f && wy < innerHeight - 0.35f)
                            {
                                col = Color.Lerp(col, highlightColor, Mathf.Max(shine1 * 0.62f, shine2 * 0.40f));
                            }

                            // Subtle bottom glass thickness reflection
                            float bottomReflect = (1f - SmoothStep01(-0.34f, -0.06f, innerDist)) * SmoothStep01(0.08f, 0.35f, cornerR - wy);
                            if (wy < cornerR + 0.12f)
                                col = Color.Lerp(col, Color.white, bottomReflect * 0.25f);

                            wallAlpha = col.a;
                        }

                        // Thick rounded glass outer wall rim
                        float outerDist = innerDist - rimThick;
                        float isRim = (1f - SmoothStep01(-0.02f, 0.02f, outerDist)) * SmoothStep01(-0.02f, 0.02f, innerDist);
                        if (isRim > 0.01f)
                        {
                            float outerOutline = SmoothStep01(-0.045f, -0.015f, outerDist);
                            float innerOutline = 1f - SmoothStep01(0.005f, 0.032f, innerDist);
                            Color rCol = rimColor;
                            rCol = Color.Lerp(rCol, highlightColor, 1f - SmoothStep01(0.02f, 0.09f, Mathf.Abs(innerDist - rimThick * 0.48f)));
                            rCol = Color.Lerp(rCol, outlineColor, Mathf.Max(outerOutline, innerOutline * 0.65f));
                            col = Color.Lerp(col, rCol, isRim);
                            wallAlpha = Mathf.Max(wallAlpha, isRim * rCol.a);
                        }
                    }

                    // Draw sleek flared top glass lip across left & right rims (or translucent front rim)
                    if (wy > topLipY - 0.22f && lipDist < 0.03f)
                    {
                        float lipMask = 1f - SmoothStep01(-0.02f, 0.02f, lipDist);
                        float lipOutline = SmoothStep01(-0.045f, -0.015f, lipDist);
                        Color lCol = Color.Lerp(new Color(0.84f, 0.93f, 0.98f, 0.72f), highlightColor, SmoothStep01(topLipY - 0.04f, topLipY + 0.08f, wy) * 0.55f);
                        lCol = Color.Lerp(lCol, outlineColor, lipOutline * 0.85f);
                        // Keep center of opening mostly translucent so falling cats show clearly
                        float sideBias = SmoothStep01(halfW - 0.25f, halfW + 0.05f, Mathf.Abs(wx));
                        float finalLipAlpha = lipMask * Mathf.Lerp(0.32f, 0.95f, sideBias);
                        col = Color.Lerp(col, lCol, finalLipAlpha);
                        wallAlpha = Mathf.Max(wallAlpha, finalLipAlpha);
                    }

                    // Subtle soft drop shadow directly beneath the jar base
                    if (wy < 0f && wy > -0.32f && Mathf.Abs(wx) < halfW + 0.28f)
                    {
                        float shX = 1f - SmoothStep01(halfW - 0.1f, halfW + 0.25f, Mathf.Abs(wx));
                        float shY = 1f - SmoothStep01(-0.02f, -0.30f, wy);
                        float shAlpha = shX * shY * 0.22f;
                        if (wallAlpha < shAlpha)
                        {
                            col = new Color(0.45f, 0.30f, 0.20f, shAlpha);
                            wallAlpha = shAlpha;
                        }
                    }

                    col.a = wallAlpha;
                    pixels[py * texW + px] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            // Pivot aligned so local Y=0 is at the exact inner floor Y!
            float pivotY = padBottom / worldHeight;
            var sprite = Sprite.Create(tex, new Rect(0, 0, texW, texH), new Vector2(0.5f, pivotY), ppuX);
            _jarSpriteCache[key] = sprite;
            return sprite;
        }

        private static float SdRoundBoxBottom(Vector2 p, float halfW, float topH, float r)
        {
            float cy = Mathf.Max(r, p.y);
            float cx = Mathf.Clamp(p.x, -(halfW - r), halfW - r);
            Vector2 d = p - new Vector2(cx, cy);
            return d.magnitude - r;
        }

        public static Material DefaultSpriteMaterial
        {
            get
            {
                if (_defaultSpriteMaterial == null)
                {
                    Shader shader = Shader.Find("Sprites/Default");
                    if (shader == null)
                        shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                    _defaultSpriteMaterial = new Material(shader);
                }
                return _defaultSpriteMaterial;
            }
        }

        public static float SmoothStep01(float edge0, float edge1, float x)
        {
            if (Mathf.Approximately(edge0, edge1))
                return x < edge0 ? 0f : 1f;
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private static Sprite BuildStarSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            for (int py = 0; py < size; py++)
            {
                for (int px = 0; px < size; px++)
                {
                    float x = (px + 0.5f) / size * 2f - 1f;
                    float y = (py + 0.5f) / size * 2f - 1f;
                    float angle = Mathf.Atan2(y, x);
                    float r = Mathf.Sqrt(x * x + y * y);
                    float starR = 0.58f + 0.30f * Mathf.Cos(5f * angle);
                    pixels[py * size + px] = new Color(1f, 1f, 1f, 1f - SmoothStep01(starR - 0.06f, starR + 0.04f, r));
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite BuildCircleSprite(int size, float aaWidth)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            float half = size * 0.5f;
            float radius = half - 2f;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Mathf.Sqrt(Mathf.Pow((x + 0.5f - half) / radius, 2f) + Mathf.Pow((y + 0.5f - half) / radius, 2f));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, 1f - SmoothStep01(1f - aaWidth, 1f + aaWidth, dist));
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite BuildSoftGlowSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            float half = size * 0.5f;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Mathf.Clamp01(Mathf.Sqrt(Mathf.Pow((x + 0.5f - half) / half, 2f) + Mathf.Pow((y + 0.5f - half) / half, 2f)));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Pow(1f - dist, 2.2f));
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite BuildRoundedRectSprite(int size, int cornerRadius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            float r = cornerRadius;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, r, size - r);
                    float cy = Mathf.Clamp(y + 0.5f, r, size - r);
                    float dist = Mathf.Sqrt(Mathf.Pow((x + 0.5f) - cx, 2f) + Mathf.Pow((y + 0.5f) - cy, 2f));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, 1f - SmoothStep01(r - 1.5f, r + 0.5f, dist));
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
        }

        private static float SdBox(Vector2 p, Vector2 b)
        {
            Vector2 d = new Vector2(Mathf.Abs(p.x) - b.x, Mathf.Abs(p.y) - b.y);
            return new Vector2(Mathf.Max(d.x, 0f), Mathf.Max(d.y, 0f)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f);
        }
    }
}
