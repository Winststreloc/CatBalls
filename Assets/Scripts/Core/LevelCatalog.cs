using System;
using UnityEngine;

namespace SatisfyRings.Core
{
    public enum JarKind
    {
        Classic,
        NarrowNeck,
        Tilted,
        Divided,
        Sway
    }

    public enum LevelGoalKind
    {
        MergeTier,
        Score
    }

    [Serializable]
    public class LevelDef
    {
        public string Id;
        public LevelGoalKind GoalKind = LevelGoalKind.MergeTier;
        public int TargetTier = 2;
        public int TargetScore = 0;
        public int MaxDrops = 12;
        public int MaxDropTier = 2;
        public float HeavyChance = 0f;
        public int ShakeCharges = 0;
        public bool AllowRemove = true;
        public bool TenCatChain = false;
        public JarKind Jar = JarKind.Classic;
        public float JarScale = 1f;
        public float SwayAngle = 8f;
        public int Star3DropsLeft = 5;
        public int Star2DropsLeft = 2;

        public string Title => Localization.LevelTitle(Id);
        public string Hint => Localization.LevelHint(Id);
        public string GoalText => GoalKind == LevelGoalKind.MergeTier
            ? Localization.GoalMergeTier(CatCatalog.MergeTierCats[Mathf.Clamp(TargetTier, 0, CatCatalog.MergeTierCats.Length - 1)].LocalizedName)
            : Localization.GoalScore(TargetScore);

        public int StarsFor(int dropsUsed, int score)
        {
            if (GoalKind == LevelGoalKind.Score)
            {
                if (score >= TargetScore + 500) return 3;
                if (score >= TargetScore + 150) return 2;
                return 1;
            }
            int left = MaxDrops - dropsUsed;
            if (left >= Star3DropsLeft) return 3;
            if (left >= Star2DropsLeft) return 2;
            return 1;
        }
    }

    /// <summary>
    /// Single source of truth for the 12 tutorial levels: goals, drop pools,
    /// special mechanics, flask shape and star thresholds.
    /// </summary>
    public static class LevelCatalog
    {
        public const float BaseJarHalfWidth = 2.10f;
        public const float BaseJarHeight = 5.0f;

        public static readonly LevelDef[] Levels =
        {
            new LevelDef
            {
                Id = "l01", TargetTier = 2, MaxDrops = 12, MaxDropTier = 1,
                Star3DropsLeft = 5, Star2DropsLeft = 2
            },
            new LevelDef
            {
                Id = "l02", TargetTier = 3, MaxDrops = 16, MaxDropTier = 2,
                Star3DropsLeft = 6, Star2DropsLeft = 2
            },
            new LevelDef
            {
                Id = "l03", TargetTier = 5, MaxDrops = 24, MaxDropTier = 3, TenCatChain = true,
                Star3DropsLeft = 8, Star2DropsLeft = 3
            },
            new LevelDef
            {
                Id = "l04", TargetTier = 3, MaxDrops = 16, MaxDropTier = 2, HeavyChance = 0.22f,
                Star3DropsLeft = 6, Star2DropsLeft = 2
            },
            new LevelDef
            {
                Id = "l05", TargetTier = 4, MaxDrops = 16, MaxDropTier = 2, AllowRemove = true,
                Star3DropsLeft = 6, Star2DropsLeft = 2
            },
            new LevelDef
            {
                Id = "l06", TargetTier = 4, MaxDrops = 14, MaxDropTier = 2, ShakeCharges = 2,
                Star3DropsLeft = 5, Star2DropsLeft = 2
            },
            new LevelDef
            {
                Id = "l07", TargetTier = 3, MaxDrops = 14, MaxDropTier = 2, Jar = JarKind.NarrowNeck,
                Star3DropsLeft = 5, Star2DropsLeft = 2
            },
            new LevelDef
            {
                Id = "l08", TargetTier = 4, MaxDrops = 16, MaxDropTier = 2, Jar = JarKind.Tilted,
                Star3DropsLeft = 6, Star2DropsLeft = 2
            },
            new LevelDef
            {
                Id = "l09", TargetTier = 4, MaxDrops = 18, MaxDropTier = 2, Jar = JarKind.Divided,
                Star3DropsLeft = 6, Star2DropsLeft = 2
            },
            new LevelDef
            {
                Id = "l10", TargetTier = 5, MaxDrops = 22, MaxDropTier = 3, HeavyChance = 0.16f, TenCatChain = true,
                Star3DropsLeft = 7, Star2DropsLeft = 3
            },
            new LevelDef
            {
                Id = "l11", TargetTier = 4, MaxDrops = 18, MaxDropTier = 2, Jar = JarKind.Sway, SwayAngle = 10f,
                Star3DropsLeft = 6, Star2DropsLeft = 2
            },
            new LevelDef
            {
                Id = "l12", TargetTier = 6, MaxDrops = 26, MaxDropTier = 3, HeavyChance = 0.14f,
                ShakeCharges = 2, AllowRemove = true, TenCatChain = true,
                Star3DropsLeft = 8, Star2DropsLeft = 3
            }
        };

        public static int Count => Levels.Length;

        public static LevelDef Get(int index)
        {
            if (index < 0 || index >= Levels.Length) return null;
            return Levels[index];
        }

        public static bool IsValidTier(int tier) => tier >= 0 && tier < CatCatalog.MergeTierCats.Length;
    }
}
