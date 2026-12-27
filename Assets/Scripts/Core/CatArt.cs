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
