using UnityEngine;

namespace SatisfyRings.Core
{
    public enum CatRarity { Common, Rare, Epic, Legendary }
    public enum CatBreed { StreetTabby, GingerStray, Calico, Siamese, Sphynx, ScottishFold, MaineCoon, Persian, Lion, RoyalKing, MeowDonalds }

    public class CatSkin
    {
        public string Id;
        public int Tier;
        public CatRarity Rarity;
        public CatBreed Breed;
        public Color FurColor;
        public Color AccentColor;
        public Color EarInnerColor;
        public Color EyeColor;

        public string LocalizedName => Localization.CatName(Id);
        public string LocalizedDescription => Localization.CatDescription(Id);
    }

#if UNITY_6000_4_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class CatCatalog
    {
        public static Color GetRarityColor(CatRarity rarity) => rarity switch
        {
            CatRarity.Common => new Color(0.56f, 0.50f, 0.44f),
            CatRarity.Rare => new Color(0.28f, 0.62f, 0.90f),
            CatRarity.Epic => new Color(0.68f, 0.40f, 0.90f),
            CatRarity.Legendary => new Color(0.95f, 0.68f, 0.14f),
            _ => Color.gray
        };

        public static readonly CatSkin[] MergeTierCats =
        {
            Cat("tier_0", 0, CatBreed.StreetTabby, CatRarity.Common, 0xB8AB9E, 0x61574D, 0xF5ADB8, 0x33241F),
            Cat("tier_1", 1, CatBreed.GingerStray, CatRarity.Common, 0xFFB35C, 0xCC661F, 0xFF9EA8, 0x38241A),
            Cat("tier_2", 2, CatBreed.Calico, CatRarity.Common, 0xFCF5EB, 0xF08F3D, 0xFFA8B8, 0x33261F),
            Cat("tier_3", 3, CatBreed.Siamese, CatRarity.Rare, 0xF5E6C7, 0x52362B, 0x6B4738, 0x339EF5),
            Cat("tier_4", 4, CatBreed.Sphynx, CatRarity.Rare, 0xF2C2BD, 0xBD807A, 0xFA94A3, 0x52BD70),
            Cat("tier_5", 5, CatBreed.ScottishFold, CatRarity.Epic, 0xA8BAD6, 0x6B7D9E, 0xEBADB8, 0xEB9929),
            Cat("tier_6", 6, CatBreed.MaineCoon, CatRarity.Epic, 0xC28A61, 0x6B4029, 0xF5ADAD, 0xF5B82E),
            Cat("tier_7", 7, CatBreed.Persian, CatRarity.Legendary, 0xFFF2DB, 0xF5CCA3, 0xFFADBD, 0x47A3EB),
            Cat("tier_8", 8, CatBreed.Lion, CatRarity.Legendary, 0xF5C25C, 0x9E6129, 0xFAA38F, 0x5CAD57),
            Cat("tier_9", 9, CatBreed.Persian, CatRarity.Legendary, 0xBA84FF, 0x7E4AD4, 0xFFB8C7, 0xDB8F29),
            Cat("tier_10", 10, CatBreed.RoyalKing, CatRarity.Legendary, 0xFCF7EB, 0xE0AD38, 0xFFB8C7, 0xDB8F29)
        };

        public static readonly CatSkin[] Skins =
        {
            Cat("ginger", 0, CatBreed.GingerStray, CatRarity.Common, 0xFFB861, 0xD16B24, 0xFFA3AD, 0x33211A),
            Cat("calico", 3, CatBreed.Calico, CatRarity.Common, 0xFCF7F0, 0xF08F3D, 0xFFADBD, 0x38291F),
            Cat("siamese", 4, CatBreed.Siamese, CatRarity.Rare, 0xF5E6CC, 0x52382E, 0x755242, 0x3D9EF0),
            Cat("sphynx", 5, CatBreed.Sphynx, CatRarity.Rare, 0xF2C7C2, 0xC28A85, 0xFA9EA8, 0x5CC27A),
            Cat("fold", 6, CatBreed.ScottishFold, CatRarity.Epic, 0xADBDD1, 0x708099, 0xF0ADBD, 0xEB9E2E),
            Cat("persian", 9, CatBreed.Persian, CatRarity.Legendary, 0xFFF0D6, 0xFAD1A3, 0xFFADBD, 0x47A3EB),
            Cat("meowdonalds", 7, CatBreed.MeowDonalds, CatRarity.Legendary, 0x9F9488, 0x4A3A31, 0xE79B99, 0xD9A441)
        };

        // For an inner width of ~8.10u. Only the three smallest cats drop, so the sizes set how fast the
        // jar fills: with cats a quarter smaller a game lasts about twice as long.
        public static readonly float[] MergeTierRadii = { 0.38f, 0.49f, 0.62f, 0.82f, 1.04f, 1.25f, 1.46f, 1.67f, 1.86f, 2.04f, 2.21f };
        public const int MaxTier = 10;

        /// <summary>
        /// How often each of the smallest cats drops in endless mode, in percent. The owner chose these
        /// three cats and odds; tune the difficulty with MergeTierRadii instead.
        /// </summary>
        public static readonly int[] EndlessDropPercents = { 45, 30, 25 };

        /// <summary>The tier to drop for a random roll from 0 to 1.</summary>
        public static int EndlessDropTier(float roll)
        {
            float left = roll * 100f;
            int last = EndlessDropPercents.Length - 1;
            for (int tier = 0; tier < last; tier++)
            {
                left -= EndlessDropPercents[tier];
                if (left < 0f) return tier;
            }
            return last;
        }

        /// <summary>The meme cat that plays each companion in the interface, in the order of Skins.</summary>
        private static readonly int[] CompanionFaces = { 3, 0, 2, 6, 5, 7, 4 };

        public static CatSkin CompanionFace(int companion) => MergeTierCats[CompanionFaces[companion]];

        // Playback volume per tier. The clips are recorded at different loudness, so these even them out
        // and make every bigger cat about 1 dB louder than the one before it. Re-measure when a clip changes.
        public static readonly float[] MergeTierVolumes = { 0.88f, 0.54f, 0.50f, 0.96f, 0.72f, 0.75f, 0.46f, 0.91f, 0.90f, 0.91f, 1.00f };

        /// <summary>Points for creating a cat of the given tier: 10, 30, 60, 90, 120, then +30 per tier.</summary>
        public static int MergePoints(int newTier) => newTier <= 1 ? 10 : (newTier - 1) * 30;

        private static CatSkin Cat(string id, int tier, CatBreed breed, CatRarity rarity, int fur, int accent, int ears, int eyes) => new CatSkin
        {
            Id = id,
            Tier = tier,
            Breed = breed,
            Rarity = rarity,
            FurColor = ColorFromHex(fur),
            AccentColor = ColorFromHex(accent),
            EarInnerColor = ColorFromHex(ears),
            EyeColor = ColorFromHex(eyes)
        };

        private static Color ColorFromHex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
