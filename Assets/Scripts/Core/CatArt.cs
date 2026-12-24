using UnityEngine;
using static SatisfyRings.Core.ProceduralSprites;

namespace SatisfyRings.Core
{
    internal enum CatSpriteLayer
    {
        Full,
        BodyOnly,
        EarsOnly
    }

    internal static class CatArt
    {
        public static Sprite Build(CatSkin skin, CatExpression expr, CatSpriteLayer layer = CatSpriteLayer.Full)
        {
            if (skin.Breed == CatBreed.MeowDonalds)
            {
                if (layer == CatSpriteLayer.EarsOnly) return BuildEmptySprite();
                return BuildMeowDonalds(skin, expr);
            }
            const int size = 256;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Color[] pixels = new Color[size * size];
            Color ink = new Color(0.28f, 0.19f, 0.15f, 1f);
            Color irisColor = skin.EyeColor;
            Color blushColor = new Color(1f, 0.54f, 0.64f, 0.62f);
            Color noseColor = ((skin.Breed == CatBreed.Siamese) ? new Color(0.26f, 0.18f, 0.15f, 1f) : new Color(1f, 0.48f, 0.58f, 1f));
            for (int py = 0; py < size; py++)
            {
                for (int px = 0; px < size; px++)
                {
                    float x = ((float)px + 0.5f) / (float)size * 2f - 1f;
                    float y = ((float)py + 0.5f) / (float)size * 2f - 1f;
                    float absX = Mathf.Abs(x);
                    Vector2 point = new Vector2(x, y);
                    float radius = 0.72f;
                    Vector2 center = new Vector2(0f, -0.1f);
                    float bodyDistance;
                    if (skin.Breed == CatBreed.Sphynx)
                    {
                        bodyDistance = Vector2.Distance(new Vector2(x * 1.07f, (y + 0.12f) * 1.02f), Vector2.zero) - 0.69f;
                    }
                    else if (skin.Breed is CatBreed.MaineCoon or CatBreed.Lion)
                    {
                        float headDistance = Vector2.Distance(point, center) - 0.72f;
                        float cheekDistance = Vector2.Distance(new Vector2((absX - 0.46f) * 1.15f, (y + 0.24f) * 1.45f), Vector2.zero) - 0.34f;
                        bodyDistance = Mathf.Min(headDistance, cheekDistance);
                    }
                    else if (skin.Breed is CatBreed.Persian or CatBreed.RoyalKing)
                    {
                        float face = Vector2.Distance(point, center) - radius;
                        float fluff = Vector2.Distance(new Vector2(absX - 0.52f, (y + 0.23f) * 1.24f), Vector2.zero) - 0.24f;
                        bodyDistance = Mathf.Min(face, fluff);
                    }
                    else
                    {
                        bodyDistance = Vector2.Distance(point, center) - radius;
                    }
                    float earDistance;
                    float innerEarDistance;
                    if (skin.Breed == CatBreed.Sphynx)
                    {
                        earDistance = SdTriangle(new Vector2(absX, y), new Vector2(0.18f, 0.36f), new Vector2(0.84f, 0.14f), new Vector2(0.76f, 0.96f)) - 0.05f;
                        innerEarDistance = SdTriangle(new Vector2(absX, y), new Vector2(0.28f, 0.4f), new Vector2(0.74f, 0.24f), new Vector2(0.7f, 0.85f)) - 0.02f;
                    }
                    else if (skin.Breed == CatBreed.ScottishFold)
                    {
                        earDistance = SdTriangle(new Vector2(absX, y), new Vector2(0.32f, 0.56f), new Vector2(0.82f, 0.3f), new Vector2(0.68f, 0.6f)) - 0.08f;
                        innerEarDistance = 1f;
                    }
                    else if (skin.Breed is CatBreed.MaineCoon or CatBreed.Lion)
                    {
                        float earBase = SdTriangle(new Vector2(absX, y), new Vector2(0.22f, 0.38f), new Vector2(0.72f, 0.24f), new Vector2(0.6f, 0.88f)) - 0.05f;
                        float tuft = SdTriangle(new Vector2(absX, y), new Vector2(0.5f, 0.82f), new Vector2(0.66f, 0.78f), new Vector2(0.64f, 0.99f)) - 0.015f;
                        earDistance = Mathf.Min(earBase, tuft);
                        innerEarDistance = SdTriangle(new Vector2(absX, y), new Vector2(0.3f, 0.42f), new Vector2(0.62f, 0.34f), new Vector2(0.56f, 0.74f)) - 0.02f;
                    }
                    else
                    {
                        earDistance = SdTriangle(new Vector2(absX, y), new Vector2(0.24f, 0.4f), new Vector2(0.74f, 0.24f), new Vector2(0.62f, 0.86f)) - 0.06f;
                        innerEarDistance = SdTriangle(new Vector2(absX, y), new Vector2(0.32f, 0.44f), new Vector2(0.64f, 0.34f), new Vector2(0.58f, 0.74f)) - 0.02f;
                    }
                    if (skin.Breed == CatBreed.StreetTabby && x < -0.4f)
                    {
                        float earNotch = Vector2.Distance(point, new Vector2(-0.68f, 0.62f)) - 0.09f;
                        earDistance = Mathf.Max(earDistance, 0f - earNotch);
                    }
                    float headAndEars = Mathf.Min(bodyDistance, earDistance);
                    float crownDistance = 1f;
                    if (skin.Breed == CatBreed.RoyalKing)
                    {
                        float crownBand = SdBox(new Vector2(x, y - 0.7f), new Vector2(0.26f, 0.1f));
                        float outerPoints = SdTriangle(new Vector2(absX, y), new Vector2(0.08f, 0.74f), new Vector2(0.29f, 0.74f), new Vector2(0.25f, 0.94f));
                        float centerPoint = SdTriangle(point, new Vector2(-0.1f, 0.74f), new Vector2(0.1f, 0.74f), new Vector2(0f, 0.98f));
                        crownDistance = Mathf.Min(crownBand, Mathf.Min(outerPoints, centerPoint)) - 0.015f;
                    }
                    float shapeDistance = layer switch
                    {
                        CatSpriteLayer.BodyOnly => bodyDistance,
                        CatSpriteLayer.EarsOnly => Mathf.Min(earDistance, crownDistance),
                        _ => Mathf.Min(headAndEars, crownDistance)
                    };
                    float opacity = 1f - SmoothStep01(-0.02f, 0.02f, shapeDistance);
                    if (opacity <= 0.001f)
                    {
                        pixels[py * size + px] = Color.clear;
                        continue;
                    }
                    float lightGradient = Mathf.Clamp01(0.93f + y * 0.14f - x * 0.05f);
                    Color pixel = new Color(Mathf.Clamp01(skin.FurColor.r * lightGradient), Mathf.Clamp01(skin.FurColor.g * lightGradient), Mathf.Clamp01(skin.FurColor.b * lightGradient), 1f);
                    if (skin.Breed != CatBreed.Siamese && skin.Breed != CatBreed.Sphynx)
                    {
                        float muzzleLight = 1f - SmoothStep01(0.2f, 0.42f, Vector2.Distance(point, new Vector2(0f, -0.28f)));
                        pixel = Color.Lerp(pixel, Color.Lerp(skin.FurColor, Color.white, 0.5f), muzzleLight * 0.6f);
                    }
                    if (skin.Breed == CatBreed.StreetTabby)
                    {
                        float centerStripe = 1f - SmoothStep01(0.025f, 0.048f, Mathf.Abs(x));
                        float sideStripe = 1f - SmoothStep01(0.022f, 0.045f, Mathf.Abs(absX - 0.17f));
                        if (y > 0.22f && y < 0.58f)
                        {
                            pixel = Color.Lerp(pixel, skin.AccentColor, Mathf.Max(centerStripe, sideStripe) * 0.85f);
                        }
                        float cheekStripe = 1f - SmoothStep01(0.02f, 0.04f, Mathf.Abs(y + 0.08f));
                        if (absX > 0.52f && absX < 0.72f)
                        {
                            pixel = Color.Lerp(pixel, skin.AccentColor, cheekStripe * 0.75f);
                        }
                    }
                    else if (skin.Breed == CatBreed.GingerStray)
                    {
                        float centerStripe = 1f - SmoothStep01(0.03f, 0.055f, Mathf.Abs(x));
                        float sideStripe = 1f - SmoothStep01(0.028f, 0.052f, Mathf.Abs(absX - 0.19f));
                        if (y > 0.2f && y < 0.62f)
                        {
                            pixel = Color.Lerp(pixel, skin.AccentColor, Mathf.Max(centerStripe, sideStripe) * 0.8f);
                        }
                        float upperCheekStripe = 1f - SmoothStep01(0.026f, 0.05f, Mathf.Abs(y - 0.02f));
                        float lowerCheekStripe = 1f - SmoothStep01(0.026f, 0.05f, Mathf.Abs(y + 0.16f));
                        if (absX > 0.46f)
                        {
                            pixel = Color.Lerp(pixel, skin.AccentColor, Mathf.Max(upperCheekStripe, lowerCheekStripe) * 0.75f);
                        }
                    }
                    else if (skin.Breed == CatBreed.Calico)
                    {
                        float gingerPatch = Vector2.Distance(point, new Vector2(-0.42f, 0.28f)) - 0.44f;
                        float darkPatch = Vector2.Distance(point, new Vector2(0.46f, 0.18f)) - 0.36f;
                        pixel = Color.Lerp(pixel, new Color(0.95f, 0.56f, 0.22f, 1f), 1f - SmoothStep01(-0.02f, 0.02f, gingerPatch));
                        pixel = Color.Lerp(pixel, new Color(0.3f, 0.22f, 0.19f, 1f), 1f - SmoothStep01(-0.02f, 0.02f, darkPatch));
                    }
                    else if (skin.Breed == CatBreed.Siamese)
                    {
                        if (earDistance < 0.05f && y > 0.25f)
                        {
                            float earTint = SmoothStep01(0.24f, 0.46f, y);
                            pixel = Color.Lerp(pixel, skin.AccentColor, earTint * 0.92f);
                        }
                        float faceMask = Vector2.Distance(new Vector2(x * 0.88f, (y + 0.14f) * 1.15f), Vector2.zero) - 0.42f;
                        pixel = Color.Lerp(pixel, skin.AccentColor, (1f - SmoothStep01(-0.08f, 0.18f, faceMask)) * 0.88f);
                    }
                    else if (skin.Breed == CatBreed.Sphynx)
                    {
                        if (absX < 0.28f && y > 0.22f && y < 0.54f)
                        {
                            float upperWrinkle = 1f - SmoothStep01(0.012f, 0.026f, Mathf.Abs(y - 0.42f - absX * absX * 0.6f));
                            float middleWrinkle = 1f - SmoothStep01(0.012f, 0.026f, Mathf.Abs(y - 0.32f - absX * absX * 0.4f));
                            float lowerWrinkle = 1f - SmoothStep01(0.012f, 0.026f, Mathf.Abs(y - 0.23f));
                            pixel = Color.Lerp(pixel, skin.AccentColor, Mathf.Max(upperWrinkle, Mathf.Max(middleWrinkle, lowerWrinkle)) * 0.78f);
                        }
                    }
                    else if (skin.Breed == CatBreed.ScottishFold)
                    {
                        if (y > 0.24f && absX > 0.38f)
                        {
                            pixel = Color.Lerp(pixel, skin.AccentColor, SmoothStep01(0.36f, 0.64f, absX) * 0.45f);
                        }
                    }
                    else if (skin.Breed is CatBreed.MaineCoon or CatBreed.Lion)
                    {
                        float chestMask = 1f - SmoothStep01(0.28f, 0.48f, Vector2.Distance(new Vector2(x * 0.8f, y + 0.58f), Vector2.zero));
                        pixel = Color.Lerp(pixel, new Color(0.96f, 0.9f, 0.82f, 1f), chestMask * 0.75f);
                        if (y > 0.18f && y < 0.58f)
                        {
                            float foreheadStripes = 1f - SmoothStep01(0.028f, 0.052f, Mathf.Min(Mathf.Abs(x), Mathf.Abs(absX - 0.18f)));
                            pixel = Color.Lerp(pixel, skin.AccentColor, foreheadStripes * 0.82f);
                        }
                    }
                    if (skin.Breed == CatBreed.Lion)
                    {
                        float mane = SmoothStep01(0.45f, 0.74f, Vector2.Distance(point, new Vector2(0f, -0.04f)));
                        pixel = Color.Lerp(pixel, skin.AccentColor, mane * 0.86f);
                    }
                    if (layer != CatSpriteLayer.BodyOnly && innerEarDistance < 0.03f)
                    {
                        pixel = Color.Lerp(pixel, skin.EarInnerColor, 1f - SmoothStep01(-0.016f, 0.016f, innerEarDistance));
                    }
                    if (layer != CatSpriteLayer.BodyOnly && crownDistance < 0.02f)
                    {
                        Color goldShade = Color.Lerp(new Color(1f, 0.72f, 0.1f, 1f), new Color(1f, 0.92f, 0.45f, 1f), SmoothStep01(0.65f, 0.95f, y));
                        pixel = Color.Lerp(pixel, goldShade, 1f - SmoothStep01(-0.015f, 0.015f, crownDistance));
                        float crownJewel = Vector2.Distance(point, new Vector2(0f, 0.73f)) - 0.055f;
                        pixel = Color.Lerp(pixel, new Color(0.96f, 0.22f, 0.36f, 1f), 1f - SmoothStep01(-0.012f, 0.012f, crownJewel));
                    }
                    if (layer != CatSpriteLayer.EarsOnly && skin.Breed != CatBreed.Siamese)
                    {
                        float blushDistance = Vector2.Distance(new Vector2((absX - 0.43f) * 0.85f, (y + 0.22f) * 1.35f), Vector2.zero) - 0.125f;
                        pixel = Color.Lerp(pixel, blushColor, (1f - SmoothStep01(-0.04f, 0.04f, blushDistance)) * blushColor.a);
                    }
                    Vector2 bodyUV = (point - center) / Mathf.Max(0.25f, radius);
                    float radialSquared = Mathf.Clamp01(bodyUV.x * bodyUV.x + bodyUV.y * bodyUV.y);
                    float surfaceDepth = Mathf.Sqrt(Mathf.Max(0f, 1f - radialSquared));
                    Vector3 normal = new Vector3(bodyUV.x * 0.92f, bodyUV.y * 0.92f, surfaceDepth).normalized;
                    Vector3 lightDirection = new Vector3(-0.42f, 0.56f, 0.71f).normalized;
                    float diffuse = Mathf.Clamp01(Vector3.Dot(normal, lightDirection)) * 0.52f + 0.48f;
                    Color shadow = new Color(pixel.r * 0.72f, pixel.g * 0.66f, pixel.b * 0.7f, 1f);
                    Color light = new Color(Mathf.Min(1f, pixel.r * 1.08f + 0.04f), Mathf.Min(1f, pixel.g * 1.06f + 0.03f), Mathf.Min(1f, pixel.b * 1.03f + 0.02f), 1f);
                    pixel = Color.Lerp(shadow, light, diffuse);
                    float rim = Mathf.Pow(1f - surfaceDepth, 2.4f) * Mathf.Clamp01(0.45f - normal.y * 0.5f + normal.x * 0.35f);
                    pixel = Color.Lerp(pixel, new Color(1f, 0.95f, 0.88f, 1f), rim * 0.42f);
                    Vector3 halfVector = (lightDirection + Vector3.forward).normalized;
                    float specular = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(normal, halfVector)), 28f);
                    pixel = Color.Lerp(pixel, Color.white, specular * 0.46f);
                    if (layer == CatSpriteLayer.Full && y > 0.25f && bodyDistance > -0.06f && bodyDistance < 0.06f)
                    {
                        float earSeam = 1f - SmoothStep01(0f, 0.06f, Mathf.Abs(bodyDistance));
                        pixel = Color.Lerp(pixel, ink, earSeam * 0.16f);
                    }
                    if (layer != CatSpriteLayer.EarsOnly)
                    {
                    Vector2 eyeCenter = new Vector2(0.28f, -0.04f);
                    switch (expr)
                    {
                    case CatExpression.Blink:
                    {
                        float lid = SdBox(new Vector2(absX - eyeCenter.x, y - eyeCenter.y), new Vector2(0.11f, 0.022f));
                        pixel = Color.Lerp(pixel, ink, 1f - SmoothStep01(-0.012f, 0.012f, lid));
                        break;
                    }
                    case CatExpression.Happy:
                    {
                        float smileArc = Mathf.Abs(Vector2.Distance(new Vector2(absX - eyeCenter.x, y - (eyeCenter.y - 0.06f)), Vector2.zero) - 0.11f);
                        if (y > eyeCenter.y - 0.05f && Mathf.Abs(absX - eyeCenter.x) < 0.13f)
                        {
                            pixel = Color.Lerp(pixel, ink, 1f - SmoothStep01(0.016f, 0.032f, smileArc));
                        }
                        break;
                    }
                    case CatExpression.Panic:
                    {
                        float wideEye = Vector2.Distance(new Vector2(absX, y), eyeCenter) - 0.155f;
                        pixel = Color.Lerp(pixel, Color.white, 1f - SmoothStep01(-0.015f, 0.015f, wideEye));
                        pixel = Color.Lerp(pixel, ink, 1f - SmoothStep01(0.012f, 0.026f, Mathf.Abs(wideEye)));
                        float smallPupil = Vector2.Distance(new Vector2(absX, y), eyeCenter) - 0.052f;
                        pixel = Color.Lerp(pixel, irisColor, 1f - SmoothStep01(-0.012f, 0.012f, smallPupil));
                        float tear = Vector2.Distance(new Vector2((x - 0.52f) * 1.4f, (y - 0.24f) * 0.9f), Vector2.zero) - 0.09f;
                        pixel = Color.Lerp(pixel, new Color(0.45f, 0.85f, 1f, 1f), 1f - SmoothStep01(-0.015f, 0.015f, tear));
                        break;
                    }
                    default:
                    {
                        float eyeRadius = ((skin.Breed == CatBreed.ScottishFold || skin.Breed == CatBreed.Sphynx) ? 0.145f : 0.125f);
                        float eyeDistance = Vector2.Distance(new Vector2(absX, y), eyeCenter) - eyeRadius;
                        float eyeCoverage = 1f - SmoothStep01(-0.015f, 0.015f, eyeDistance);
                        float irisGlow = SmoothStep01(eyeCenter.y - 0.02f, eyeCenter.y - eyeRadius, y);
                        Color iris = Color.Lerp(irisColor, Color.Lerp(irisColor, Color.white, 0.48f), irisGlow * 0.55f);
                        pixel = Color.Lerp(pixel, iris, eyeCoverage);
                        if (skin.Breed == CatBreed.Siamese || skin.Breed == CatBreed.Sphynx || skin.Breed == CatBreed.ScottishFold || skin.Breed is CatBreed.MaineCoon or CatBreed.Lion)
                        {
                            float pupil = Vector2.Distance(new Vector2(absX, y), eyeCenter) - eyeRadius * 0.54f;
                            pixel = Color.Lerp(pixel, new Color(0.08f, 0.06f, 0.09f, 1f), 1f - SmoothStep01(-0.012f, 0.012f, pupil));
                        }
                        float largeGlint = Vector2.Distance(new Vector2(absX, y), eyeCenter + new Vector2(-0.044f, 0.05f)) - 0.046f;
                        float smallGlint = Vector2.Distance(new Vector2(absX, y), eyeCenter + new Vector2(0.045f, -0.048f)) - 0.02f;
                        pixel = Color.Lerp(pixel, Color.white, 1f - SmoothStep01(-0.012f, 0.012f, Mathf.Min(largeGlint, smallGlint)));
                        break;
                    }
                    }
                    float nose = SdTriangle(point, new Vector2(-0.07f, -0.16f), new Vector2(0.07f, -0.16f), new Vector2(0f, -0.24f)) - 0.012f;
                    pixel = Color.Lerp(pixel, noseColor, 1f - SmoothStep01(-0.012f, 0.012f, nose));
                    float noseGlint = Vector2.Distance(point, new Vector2(-0.025f, -0.175f)) - 0.018f;
                    pixel = Color.Lerp(pixel, Color.white, (1f - SmoothStep01(-0.01f, 0.01f, noseGlint)) * 0.72f);
                    if (expr == CatExpression.Panic)
                    {
                        float openMouth = Vector2.Distance(point, new Vector2(0f, -0.34f)) - 0.065f;
                        pixel = Color.Lerp(pixel, new Color(0.75f, 0.26f, 0.34f, 1f), 1f - SmoothStep01(-0.012f, 0.012f, openMouth));
                    }
                    else
                    {
                        float smile = Mathf.Abs(Vector2.Distance(new Vector2(absX - 0.075f, y + 0.25f), Vector2.zero) - 0.075f);
                        if (y < -0.24f && absX < 0.16f)
                        {
                            pixel = Color.Lerp(pixel, ink, (1f - SmoothStep01(0.012f, 0.028f, smile)) * 0.85f);
                        }
                    }
                    if (skin.Breed != CatBreed.Sphynx && absX > 0.36f && absX < 0.72f)
                    {
                        float upperWhisker = Mathf.Abs(y + 0.16f - (absX - 0.45f) * 0.15f);
                        float lowerWhisker = Mathf.Abs(y + 0.26f + (absX - 0.45f) * 0.12f);
                        pixel = Color.Lerp(pixel, ink, (1f - SmoothStep01(0.01f, 0.024f, Mathf.Min(upperWhisker, lowerWhisker))) * 0.55f);
                    }
                    }
                    float outlineCoverage = SmoothStep01(-0.044f, -0.014f, shapeDistance) * opacity;
                    Color outlineColor = Color.Lerp(pixel * 0.58f, ink, 0.45f);
                    pixel = Color.Lerp(pixel, outlineColor, outlineCoverage * 0.78f);
                    pixel.a = opacity;
                    pixels[py * size + px] = pixel;
                }
            }
            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), (float)size * 0.76f);
        }

        private static Sprite BuildEmptySprite()
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.SetPixels(new[] { Color.clear, Color.clear, Color.clear, Color.clear });
            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f), 2f);
        }

        private static Sprite BuildMeowDonalds(CatSkin skin, CatExpression expr)
        {
            const int size = 256;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Color[] pixels = new Color[size * size];
            Color ink = Hex(0x6b5849);
            Color dark = Hex(0x3d2e26);
            Color fur = skin.FurColor;
            Color accent = skin.AccentColor;
            Color cream = Hex(0xf3e7d3);
            Color pink = skin.EarInnerColor;
            Color nose = Hex(0xd97f82);
            Color bag = Hex(0xf5f0e6);
            Color bagShade = Hex(0xe3d9c9);
            Color red = Hex(0xc9212e);
            Color redDark = Hex(0x8e1620);
            Color yellow = Hex(0xffc72c);
            Color gold = Hex(0xf7c531);
            Color goldDark = Hex(0xb47d12);
            Color white = Hex(0xfbfaf5);
            Color blush = Hex(0xf2a0a0);
            Color iris = skin.EyeColor;
            Color mouthPink = Hex(0x5a2c2c);
            Color tearBlue = new Color(0.45f, 0.85f, 1f, 1f);
            Color bellyCream = Hex(0xfff8ec);
            Color bellGlow = Hex(0xfff2b0);

            for (int py = 0; py < size; py++)
            {
                for (int px = 0; px < size; px++)
                {
                    float x = ((float)px + 0.5f) / size * 2f - 1f;
                    float y = ((float)py + 0.5f) / size * 2f - 1f;
                    float absX = Mathf.Abs(x);
                    Color col = new Color(0f, 0f, 0f, 0f);

                    // Torso peeking out behind the head and bag.
                    PaintOutlined(ref col, SdEllipse(x, y, 0f, -0.18f, 0.52f, 0.38f), Multiply(fur, 0.92f), ink, 0.012f, 0.035f, 0.7f);

                    // Ears with pink inner plates.
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float side = s;
                        float earD = SdTriangle(new Vector2(x, y), new Vector2(side * 0.62f, 0.50f), new Vector2(side * 0.18f, 0.62f), new Vector2(side * 0.52f, 0.985f)) - 0.015f;
                        PaintOutlined(ref col, earD, Multiply(fur, 0.96f), ink, 0.012f, 0.035f, 0.8f);
                        float innerD = SdTriangle(new Vector2(x, y), new Vector2(side * 0.54f, 0.58f), new Vector2(side * 0.30f, 0.66f), new Vector2(side * 0.49f, 0.895f)) - 0.01f;
                        PaintFill(ref col, innerD, pink, 0.012f);
                    }

                    // Tabby head.
                    float headD = SdEllipse(x, y, 0f, 0.34f, 0.60f, 0.44f);
                    PaintOutlined(ref col, headD, Multiply(fur, 0.96f + 0.06f * (y - 0.34f) - 0.02f * x), ink, 0.012f, 0.035f, 0.85f);
                    if (headD < 0f)
                    {
                        float ds = Mathf.Min(SdSegment(x, y, 0f, 0.58f, 0f, 0.77f),
                            Mathf.Min(SdSegment(x, y, 0.15f, 0.56f, 0.20f, 0.75f), SdSegment(x, y, -0.15f, 0.56f, -0.20f, 0.75f))) - 0.028f;
                        PaintFlat(ref col, ds, accent, 0.01f, 0.88f);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            float side = s;
                            float cheek = Mathf.Min(SdSegment(x, y, side * 0.60f, 0.30f, side * 0.44f, 0.275f),
                                SdSegment(x, y, side * 0.60f, 0.21f, side * 0.47f, 0.19f)) - 0.018f;
                            PaintFlat(ref col, cheek, accent, 0.01f, 0.65f);
                            PaintFlat(ref col, SdEllipse(x, y, side * 0.43f, 0.20f, 0.10f, 0.055f), blush, 0.03f, 0.35f);
                        }

                        // Cream muzzle pads and chin.
                        float muzzleD = Mathf.Min(SdEllipse(x, y, -0.125f, 0.185f, 0.22f, 0.155f), SdEllipse(x, y, 0.125f, 0.185f, 0.22f, 0.155f));
                        PaintFill(ref col, muzzleD, Multiply(cream, 0.98f + 0.04f * (y - 0.18f)), 0.02f);
                        PaintFlat(ref col, SdEllipse(x, y, 0f, 0.075f, 0.17f, 0.10f), Multiply(cream, 0.96f), 0.02f, 0.95f);
                    }

                    // Whiskers poking past the bag.
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float side = s;
                        float w1 = SdSegment(x, y, side * 0.36f, 0.225f, side * 0.84f, 0.30f) - 0.008f;
                        float w2 = SdSegment(x, y, side * 0.37f, 0.16f, side * 0.85f, 0.125f) - 0.008f;
                        PaintFlat(ref col, Mathf.Min(w1, w2), accent, 0.007f, 0.9f);
                    }

                    // Eyes.
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float ex = s * 0.235f;
                        float ey = 0.405f;
                        if (expr == CatExpression.Blink)
                        {
                            float lid = Mathf.Min(SdSegment(x, y, ex - 0.085f, ey, ex, ey - 0.025f), SdSegment(x, y, ex, ey - 0.025f, ex + 0.085f, ey)) - 0.018f;
                            PaintFlat(ref col, lid, dark, 0.012f, 1f);
                        }
                        else if (expr == CatExpression.Happy)
                        {
                            float arc = Mathf.Abs(SdCircle(x, y, ex, ey - 0.07f, 0.095f)) - 0.02f;
                            if (y > ey - 0.05f && y < ey + 0.07f)
                                PaintFlat(ref col, arc, dark, 0.012f, 1f);
                        }
                        else
                        {
                            PaintOutlined(ref col, SdEllipse(x, y, ex, ey, 0.10f, 0.098f), white, ink, 0.01f, 0.022f, 0.85f);
                            if (expr == CatExpression.Panic)
                            {
                                PaintFill(ref col, SdCircle(x, y, ex, ey, 0.035f), dark, 0.01f);
                            }
                            else
                            {
                                PaintFill(ref col, SdEllipse(x, y, ex, ey, 0.078f, 0.082f), iris, 0.008f);
                                PaintFill(ref col, SdCircle(x, y, ex, ey - 0.005f, 0.058f), dark, 0.01f);
                                PaintFill(ref col, SdCircle(x, y, ex - 0.028f, ey + 0.035f, 0.026f), Color.white, 0.008f);
                                PaintFill(ref col, SdCircle(x, y, ex + 0.022f, ey - 0.03f, 0.012f), Color.white, 0.008f);
                            }
                        }
                    }
                    if (expr == CatExpression.Panic)
                        PaintFill(ref col, SdCircle(x, y, 0.52f, 0.25f, 0.032f), tearBlue, 0.01f);

                    // Pink nose with gloss.
                    float noseD = SdTriangle(new Vector2(x, y), new Vector2(-0.062f, 0.248f), new Vector2(0.062f, 0.248f), new Vector2(0f, 0.168f)) - 0.012f;
                    PaintOutlined(ref col, noseD, nose, dark, 0.01f, 0.016f, 0.55f);
                    PaintFlat(ref col, SdCircle(x, y, -0.023f, 0.232f, 0.017f), Color.white, 0.01f, 0.75f);

                    // Mouth.
                    if (expr == CatExpression.Happy)
                    {
                        PaintFill(ref col, SdEllipse(x, y, 0f, 0.09f, 0.075f, 0.055f), mouthPink, 0.012f);
                        PaintFill(ref col, SdEllipse(x, y, 0.006f, 0.073f, 0.045f, 0.028f), pink, 0.01f);
                    }
                    else
                    {
                        float md = SdSegment(x, y, 0f, 0.168f, 0f, 0.118f);
                        md = Mathf.Min(md, SdSegment(x, y, 0f, 0.118f, -0.040f, 0.083f));
                        md = Mathf.Min(md, SdSegment(x, y, -0.040f, 0.083f, -0.105f, 0.088f));
                        md = Mathf.Min(md, SdSegment(x, y, 0f, 0.118f, 0.040f, 0.083f));
                        md = Mathf.Min(md, SdSegment(x, y, 0.040f, 0.083f, 0.105f, 0.088f));
                        PaintFlat(ref col, md - 0.014f, accent, 0.011f, 0.95f);
                    }

                    // Red collar (tucked behind the bag rim).
                    PaintOutlined(ref col, SdRoundedBox(x, y, 0f, 0.055f, 0.44f, 0.045f, 0.035f), red, redDark, 0.01f, 0.02f, 0.75f);

                    // White takeaway bag.
                    float bagD = SdRoundedBox(x, y, 0f, -0.49f, 0.76f, 0.45f, 0.115f);
                    if (bagD < 0.05f)
                    {
                        Color bagColor = Multiply(bag, 0.99f - 0.0175f * (y + 0.49f) + 0.02f * (0.2f - x));
                        float side = SmoothStep01(0.35f, 0.76f, absX) * 0.12f;
                        bagColor = Color.Lerp(bagColor, bagShade, side);
                        PaintOutlined(ref col, bagD, bagColor, ink, 0.012f, 0.045f, 0.85f);
                    }
                    if (bagD < 0f)
                    {
                        for (int s = -1; s <= 1; s += 2)
                        {
                            float crease = SdSegment(x, y, s * 0.61f, -0.80f, s * 0.5856f, -0.10f) - 0.008f;
                            PaintFlat(ref col, crease, bagShade, 0.02f, 0.12f);
                        }
                    }

                    // Red label.
                    float labelD = SdRoundedBox(x, y, 0f, -0.50f, 0.58f, 0.28f, 0.07f);
                    if (labelD < 0.05f)
                        PaintOutlined(ref col, labelD, Multiply(red, 0.95f + 0.02f * (y + 0.5f)), redDark, 0.012f, 0.028f, 0.9f);

                    // Yellow MEOW lettering.
                    float lx = x + 0.025f;
                    float mdLetter = SdSegment(lx, y, -0.40f, -0.49f, -0.40f, -0.30f);
                    mdLetter = Mathf.Min(mdLetter, SdSegment(lx, y, -0.40f, -0.30f, -0.31f, -0.405f));
                    mdLetter = Mathf.Min(mdLetter, SdSegment(lx, y, -0.31f, -0.405f, -0.22f, -0.30f));
                    mdLetter = Mathf.Min(mdLetter, SdSegment(lx, y, -0.22f, -0.30f, -0.22f, -0.49f));
                    mdLetter = Mathf.Min(mdLetter, SdSegment(lx, y, -0.15f, -0.49f, -0.15f, -0.30f));
                    mdLetter = Mathf.Min(mdLetter, SdSegment(lx, y, -0.15f, -0.30f, 0f, -0.30f));
                    mdLetter = Mathf.Min(mdLetter, SdSegment(lx, y, -0.15f, -0.398f, -0.03f, -0.398f));
                    mdLetter = Mathf.Min(mdLetter, SdSegment(lx, y, -0.15f, -0.49f, 0f, -0.49f));
                    mdLetter = Mathf.Min(mdLetter, SdSegment(lx, y, 0.27f, -0.30f, 0.315f, -0.49f));
                    mdLetter = Mathf.Min(mdLetter, SdSegment(lx, y, 0.315f, -0.49f, 0.37f, -0.36f));
                    mdLetter = Mathf.Min(mdLetter, SdSegment(lx, y, 0.37f, -0.36f, 0.425f, -0.49f));
                    mdLetter = Mathf.Min(mdLetter, SdSegment(lx, y, 0.425f, -0.49f, 0.47f, -0.30f));
                    mdLetter = Mathf.Min(mdLetter, Mathf.Abs(SdEllipse(lx, y, 0.145f, -0.397f, 0.083f, 0.095f)));
                    PaintFlat(ref col, mdLetter - 0.021f, yellow, 0.012f, 1f);
                    if (TinyText(x, y, "I'M LOVIN' IT", 0f, -0.615f, 0.0172f))
                        col = Over(col, yellow, 0.96f);

                    // Rolled bag rim.
                    float rimD = SdRoundedBox(x, y, 0f, -0.025f, 0.80f, 0.060f, 0.05f);
                    Color rimColor = Multiply(bag, 1.01f + 0.04f * (y + 0.025f));
                    PaintOutlined(ref col, rimD, rimColor, ink, 0.012f, 0.04f, 0.85f);
                    if (rimD < 0f)
                        PaintFlat(ref col, SdSegment(x, y, -0.72f, -0.052f, 0.72f, -0.052f) - 0.012f, bagShade, 0.015f, 0.25f);

                    // Cream paws draped over the rim with pink toe beans.
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float side = s;
                        PaintOutlined(ref col, SdEllipse(x, y, side * 0.44f, 0.005f, 0.17f, 0.098f), cream, ink, 0.012f, 0.035f, 0.85f);
                        for (int k = -1; k <= 1; k++)
                        {
                            float beanD = SdEllipse(x, y, side * 0.44f + k * 0.075f, -0.025f, 0.024f, 0.020f);
                            PaintOutlined(ref col, beanD, pink, nose, 0.008f, 0.01f, 0.4f);
                        }
                        PaintFlat(ref col, SdEllipse(x, y, side * 0.44f - 0.05f, 0.045f, 0.075f, 0.032f), bellyCream, 0.02f, 0.55f);
                    }

                    // Gold bell with dark slot.
                    PaintOutlined(ref col, SdCircle(x, y, 0f, -0.003f, 0.078f), gold, goldDark, 0.012f, 0.03f, 0.85f);
                    PaintFlat(ref col, SdEllipse(x, y, -0.025f, 0.025f, 0.028f, 0.022f), bellGlow, 0.015f, 0.7f);
                    PaintFlat(ref col, SdSegment(x, y, 0f, -0.01f, 0f, -0.052f) - 0.012f, accent, 0.01f, 1f);

                    pixels[py * size + px] = col;
                }
            }
            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), (float)size * 0.76f);
        }

        private static Color Hex(int rgb) => new Color(
            ((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);

        private static Color Multiply(Color color, float factor) => new Color(
            Mathf.Clamp01(color.r * factor), Mathf.Clamp01(color.g * factor), Mathf.Clamp01(color.b * factor), color.a);

        private static Color Over(Color destination, Color source, float alpha)
        {
            if (alpha <= 0f) return destination;
            float dstAlpha = destination.a;
            float outAlpha = alpha + dstAlpha * (1f - alpha);
            if (outAlpha <= 1e-6f) return new Color(0f, 0f, 0f, 0f);
            float inv = 1f / outAlpha;
            return new Color(
                (source.r * alpha + destination.r * dstAlpha * (1f - alpha)) * inv,
                (source.g * alpha + destination.g * dstAlpha * (1f - alpha)) * inv,
                (source.b * alpha + destination.b * dstAlpha * (1f - alpha)) * inv,
                outAlpha);
        }

        private static void PaintOutlined(ref Color col, float distance, Color fill, Color outline, float aa, float outlineWidth, float outlineAlpha)
        {
            float coverage = 1f - SmoothStep01(-aa, aa, distance);
            if (coverage <= 0f) return;
            float edge = SmoothStep01(-outlineWidth, -aa, distance) * outlineAlpha;
            Color shaded = Color.Lerp(fill, outline, edge);
            col = Over(col, shaded, coverage);
        }

        private static void PaintFill(ref Color col, float distance, Color fill, float aa)
        {
            float coverage = 1f - SmoothStep01(-aa, aa, distance);
            if (coverage > 0f) col = Over(col, fill, coverage);
        }

        private static void PaintFlat(ref Color col, float distance, Color fill, float aa, float alpha)
        {
            float coverage = (1f - SmoothStep01(-aa, aa, distance)) * alpha;
            if (coverage > 0f) col = Over(col, fill, coverage);
        }

        private static float SdCircle(float x, float y, float cx, float cy, float r)
        {
            float dx = x - cx, dy = y - cy;
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        }

        private static float SdEllipse(float x, float y, float cx, float cy, float rx, float ry)
        {
            float ux = (x - cx) / rx, uy = (y - cy) / ry;
            float k = Mathf.Sqrt(ux * ux + uy * uy);
            float minRadius = Mathf.Min(rx, ry);
            return k > 1e-5f ? (k - 1f) * minRadius : -minRadius;
        }

        private static float SdRoundedBox(float x, float y, float cx, float cy, float halfW, float halfH, float r)
        {
            float dx = Mathf.Abs(x - cx) - halfW + r;
            float dy = Mathf.Abs(y - cy) - halfH + r;
            float ax = Mathf.Max(dx, 0f), ay = Mathf.Max(dy, 0f);
            return Mathf.Sqrt(ax * ax + ay * ay) + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;
        }

        private static float SdSegment(float x, float y, float ax, float ay, float bx, float by)
        {
            float vx = bx - ax, vy = by - ay, wx = x - ax, wy = y - ay;
            float t = Mathf.Clamp01((wx * vx + wy * vy) / (vx * vx + vy * vy + 1e-12f));
            float dx = wx - vx * t, dy = wy - vy * t;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static bool TinyText(float x, float y, string text, float cx, float cy, float cell)
        {
            float total = (4 * text.Length - 1) * cell;
            float startX = cx - total * 0.5f;
            float startY = cy - 2.5f * cell;
            int index = Mathf.FloorToInt((x - startX) / cell);
            if (index < 0 || index >= 4 * text.Length) return false;
            int character = index / 4;
            int column = index % 4;
            if (column >= 3) return false;
            int row = 4 - Mathf.FloorToInt((y - startY) / cell);
            if (row < 0 || row > 4) return false;
            int glyph;
            switch (text[character])
            {
                case 'I': glyph = 0b111_010_010_010_111; break;
                case '\'': glyph = 0b010_010_000_000_000; break;
                case 'M': glyph = 0b101_111_111_101_101; break;
                case 'L': glyph = 0b100_100_100_100_111; break;
                case 'O': glyph = 0b111_101_101_101_111; break;
                case 'V': glyph = 0b101_101_101_101_010; break;
                case 'N': glyph = 0b101_111_111_111_101; break;
                case 'T': glyph = 0b111_010_010_010_010; break;
                default: glyph = 0; break;
            }
            return ((glyph >> ((4 - row) * 3 + (2 - column))) & 1) != 0;
        }

        private static float SdBox(Vector2 point, Vector2 halfSize)
        {
            Vector2 distance = new Vector2(Mathf.Abs(point.x), Mathf.Abs(point.y)) - halfSize;
            return Vector2.Max(distance, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(distance.x, distance.y), 0f);
        }

        private static float SdTriangle(Vector2 point, Vector2 first, Vector2 second, Vector2 third)
        {
            Vector2 edgeA = second - first, edgeB = third - second, edgeC = first - third;
            Vector2 offsetA = point - first, offsetB = point - second, offsetC = point - third;
            float orientation = Mathf.Sign(Cross(edgeA, edgeC));
            Vector2 Measure(Vector2 offset, Vector2 edge)
            {
                Vector2 nearest = offset - edge * Mathf.Clamp01(Vector2.Dot(offset, edge) / edge.sqrMagnitude);
                return new Vector2(nearest.sqrMagnitude, orientation * Cross(offset, edge));
            }
            Vector2 distance = Vector2.Min(Vector2.Min(Measure(offsetA, edgeA), Measure(offsetB, edgeB)), Measure(offsetC, edgeC));
            return -Mathf.Sqrt(distance.x) * Mathf.Sign(distance.y);
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    }
}
