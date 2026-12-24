namespace SatisfyRings.Core
{
    /// <summary>One item sold for real money and the boosts it gives.</summary>
    public sealed class BoostPack
    {
        public string ProductId;
        public int Removes;
        public int Shakes;
        public int SecondChances;
    }

    /// <summary>
    /// Everything sold for real money. Product ids must match App Store Connect and Google Play exactly.
    /// Prices are set in the stores, never here: the shop shows the price the store returns.
    /// </summary>
    public static class BoostCatalog
    {
        public const string RemovePackId = "boost_remove_5";
        public const string ShakePackId = "boost_shake_5";
        public const string SecondChancePackId = "boost_second_chance_3";
        public const string BundleId = "boost_bundle";

        /// <summary>Share of the jar height, measured down from the danger line, that a second chance empties.</summary>
        public const float SecondChanceClearShare = 0.35f;

        public static readonly BoostPack[] Packs =
        {
            new BoostPack { ProductId = RemovePackId, Removes = 5 },
            new BoostPack { ProductId = ShakePackId, Shakes = 5 },
            new BoostPack { ProductId = SecondChancePackId, SecondChances = 3 },
            new BoostPack { ProductId = BundleId, Removes = 5, Shakes = 5, SecondChances = 3 }
        };

        public static BoostPack Find(string productId)
        {
            foreach (var pack in Packs)
                if (pack.ProductId == productId) return pack;
            return null;
        }
    }
}
