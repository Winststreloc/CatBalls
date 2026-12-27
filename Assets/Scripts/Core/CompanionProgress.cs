using UnityEngine;

namespace SatisfyRings.Core
{
    public static class CompanionProgress
    {
        public const int MaxLevel = 5;
        public const int StarterIndex = 0;

        /// <summary>Saves made before the companion in slot 7 became Pop Cat still hold this id.</summary>
        private const string RetiredPopCatId = "meowdonalds";

        public static int Level(SaveData data, int index) => data.CompanionLevels[CatCatalog.Skins[index].Tier];
        public static int UnlockCost(int index) => index == StarterIndex ? 0 : index + 1;
        public static int UpgradeCost(int currentLevel) => currentLevel + 1;
        public static int ScoreBonusPercent(int level) => Mathf.Max(0, level - 1) * 5;
        public static int BonusPoints(int score, int level) => (score * ScoreBonusPercent(level) + 50) / 100;

        public static bool TrySelect(SaveData data, int index)
        {
            if ((uint)index >= CatCatalog.Skins.Length) return false;
            if (Level(data, index) == 0)
            {
                int cost = UnlockCost(index);
                if (data.PawCoins < cost) return false;
                data.PawCoins -= cost;
                data.CompanionLevels[CatCatalog.Skins[index].Tier] = 1;
            }
            data.ActiveCompanionId = CatCatalog.Skins[index].Id;
            return true;
        }

        public static bool TryUpgrade(SaveData data, int index)
        {
            if ((uint)index >= CatCatalog.Skins.Length) return false;
            int level = Level(data, index);
            if (level == 0 || level >= MaxLevel) return false;
            int cost = UpgradeCost(level);
            if (data.PawCoins < cost) return false;
            data.PawCoins -= cost;
            data.CompanionLevels[CatCatalog.Skins[index].Tier]++;
            return true;
        }

        public static int ActiveIndex(SaveData data)
        {
            for (int i = 0; i < CatCatalog.Skins.Length; i++)
                if (CatCatalog.Skins[i].Id == data.ActiveCompanionId && Level(data, i) > 0)
                    return i;
            return StarterIndex;
        }

        public static void MigrateAnimalSelection(SaveData data)
        {
            // Cat companions inherit the animal companions' save slots and levels.
            foreach (var skin in CatCatalog.Skins)
            {
                if (data.ActiveCompanionId != $"tier_{skin.Tier}") continue;
                data.ActiveCompanionId = skin.Id;
                return;
            }
        }

        public static void Normalize(SaveData data)
        {
            // Keep each companion's slot stable across catalog revisions and menu reordering.
            if (data.CompanionLevels == null)
                data.CompanionLevels = new int[CatCatalog.MergeTierCats.Length];
            else if (data.CompanionLevels.Length != CatCatalog.MergeTierCats.Length)
                System.Array.Resize(ref data.CompanionLevels, CatCatalog.MergeTierCats.Length);

            if (data.ActiveCompanionId == RetiredPopCatId) data.ActiveCompanionId = "popcat";
            for (int i = 0; i < CatCatalog.Skins.Length; i++)
            {
                int tier = CatCatalog.Skins[i].Tier;
                int minimum = i == StarterIndex ? 1 : 0;
                data.CompanionLevels[tier] = Mathf.Clamp(data.CompanionLevels[tier], minimum, MaxLevel);
            }
            data.ActiveCompanionId = CatCatalog.Skins[ActiveIndex(data)].Id;
        }
    }
}
