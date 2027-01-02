#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using SatisfyRings.Core;
using UnityEditor;
using UnityEngine;

namespace SatisfyRings.Editor
{
    /// <summary>
    /// Checks cat art, companions, saves, boosts and localization.
    /// </summary>
    public static class AutoVisualSelfTest
    {
        [MenuItem("CatBalls/Run Self-Test")]
        public static void RunAllChecks()
        {
            int passed = 0;
            int failed = 0;

            void Assert(bool condition, string name)
            {
                if (condition)
                {
                    passed++;
                    Debug.Log($"[SelfTest PASS] {name}");
                }
                else
                {
                    failed++;
                    Debug.LogError($"[SelfTest FAIL] {name}");
                }
            }

            Assert(CatCatalog.Skins.Length == 7, $"Companion skins == 7 (got {CatCatalog.Skins.Length})");
            Assert(CatCatalog.MergeTierCats.Length == 11, $"Merge tier kittens == 11 (got {CatCatalog.MergeTierCats.Length})");
            Assert(CatCatalog.MergeTierRadii.Length == 11, $"Merge tier radii == 11 (got {CatCatalog.MergeTierRadii.Length})");
            var companionTiers = new HashSet<int>();
            foreach (var skin in CatCatalog.Skins) companionTiers.Add(skin.Tier);
            Assert(companionTiers.Count == CatCatalog.Skins.Length, "Each companion has its own save slot");

            var profile = JsonUtility.FromJson<SaveData>("{\"SchemaVersion\":4,\"PawCoins\":5,\"BestEndlessScore\":1200}");
            CompanionProgress.Normalize(profile);
            Assert(CompanionProgress.ActiveIndex(profile) == 0 && CompanionProgress.Level(profile, 0) == 1
                && profile.PawCoins == 5 && profile.BestEndlessScore == 1200, "Old profile keeps coins and score and starts with Ginger");
            Assert(!CompanionProgress.TryUpgrade(profile, 1), "Locked kittens cannot be upgraded");
            Assert(CompanionProgress.TrySelect(profile, 1) && CompanionProgress.ActiveIndex(profile) == 1
                && profile.PawCoins == 3, "Unlocking Spotty spends two paws and selects her");
            Assert(CompanionProgress.TryUpgrade(profile, 1) && CompanionProgress.Level(profile, 1) == 2
                && profile.PawCoins == 1 && CompanionProgress.ScoreBonusPercent(2) == 5, "Spotty upgrade spends two paws and gives a 5% bonus");
            Assert(!CompanionProgress.TryUpgrade(profile, 1) && !CompanionProgress.TrySelect(profile, 2)
                && profile.PawCoins == 1 && CompanionProgress.ActiveIndex(profile) == 1, "Insufficient funds leave the profile unchanged");
            var reloaded = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(profile));
            CompanionProgress.Normalize(reloaded);
            Assert(CompanionProgress.ActiveIndex(reloaded) == 1 && CompanionProgress.Level(reloaded, 1) == 2
                && CompanionProgress.Level(reloaded, 0) == 1, "Selection and separate companion levels survive a save round-trip");
            var animalSave = JsonUtility.FromJson<SaveData>("{\"SchemaVersion\":5,\"ActiveCompanionId\":\"tier_3\",\"CompanionLevels\":[1,0,0,3],\"PawCoins\":5}");
            CompanionProgress.MigrateAnimalSelection(animalSave);
            CompanionProgress.Normalize(animalSave);
            Assert(animalSave.ActiveCompanionId == "calico" && CompanionProgress.Level(animalSave, 1) == 3
                && animalSave.PawCoins == 5, "Animal Balls profile keeps selection, levels and coins in CatBalls");

            LeaderboardSelfTest.Run(Assert);
            PlatformGamesSelfTest.Run(Assert);

            bool monotonic = true;
            for (int i = 1; i < CatCatalog.MergeTierRadii.Length; i++)
                if (CatCatalog.MergeTierRadii[i] <= CatCatalog.MergeTierRadii[i - 1]) monotonic = false;
            Assert(monotonic, "Merge tier radii strictly increase");
            var drops = new int[CatCatalog.MergeTierCats.Length];
            for (int i = 0; i < 100; i++) drops[CatCatalog.EndlessDropTier((i + 0.5f) / 100f)]++;
            Assert(drops[0] == 45 && drops[1] == 30 && drops[2] == 25 && CatCatalog.EndlessDropTier(1f) == 2,
                "Endless mode drops only the three smallest cats, at 45, 30 and 25 percent");

            // Players tell tiers apart by portrait and name. Breed only styles the procedural
            // fallback art, so two tiers may share one.
            var portraits = new HashSet<Hash128>();
            var names = new HashSet<string>();
            foreach (var skin in CatCatalog.MergeTierCats)
            {
                var source = ProceduralSprites.GetCatSprite(skin).texture;
                var tex = ReadableCopy(source);
                Assert(tex.GetPixel(tex.width / 2, tex.height / 2).a > 0.95f, $"'{skin.LocalizedName}' center opaque");
                Assert(tex.GetPixel(0, 0).a < 0.01f, $"'{skin.LocalizedName}' corner transparent");
                portraits.Add(Hash128.Compute(tex.GetRawTextureData()));
                names.Add(skin.LocalizedName);
                if (tex != source) Object.DestroyImmediate(tex);
            }
            Assert(portraits.Count == CatCatalog.MergeTierCats.Length, "Each merge tier has its own portrait");
            Assert(names.Count == CatCatalog.MergeTierCats.Length, "Each merge tier has its own name");

            foreach (var skin in CatCatalog.Skins)
            {
                var tex = ProceduralSprites.GetCatSprite(skin).texture;
                Assert(tex.GetPixel(tex.width / 2, tex.height / 2).a > 0.95f, $"Companion '{skin.LocalizedName}' center opaque");
                Assert(tex.GetPixel(0, 0).a < 0.01f, $"Companion '{skin.LocalizedName}' corner transparent");
            }

            var richProfile = new SaveData { SchemaVersion = 6, PawCoins = 20 };
            CompanionProgress.Normalize(richProfile);
            int popCatIndex = CatCatalog.Skins.Length - 1;
            Assert(CompanionProgress.TrySelect(richProfile, popCatIndex) && CompanionProgress.ActiveIndex(richProfile) == popCatIndex
                && richProfile.PawCoins == 20 - CompanionProgress.UnlockCost(popCatIndex),
                "Pop Cat unlocks with paw coins and becomes the active companion");

            var oldNameSave = new SaveData { ActiveCompanionId = "meowdonalds", CompanionLevels = new[] { 1, 0, 0, 0, 0, 0, 0, 4 } };
            CompanionProgress.Normalize(oldNameSave);
            Assert(oldNameSave.ActiveCompanionId == "popcat" && CompanionProgress.ActiveIndex(oldNameSave) == popCatIndex
                && CompanionProgress.Level(oldNameSave, popCatIndex) == 4,
                "A save with the companion's old id keeps it selected and levelled as Pop Cat");

            // Verify the full-width 6.84 arena fits top-tier animals comfortably.
            float topDiam = CatCatalog.MergeTierRadii[CatCatalog.MaxTier] * 2f;
            Assert(topDiam < 6.84f - 1.0f, "Arena fits Super-Cat with breathing room");

            int[] expectedPoints = { 10, 30, 60, 90, 120, 150, 180, 210, 240, 270 };
            bool pointsMatch = expectedPoints.Length == CatCatalog.MaxTier;
            for (int t = 1; t <= CatCatalog.MaxTier && pointsMatch; t++)
                pointsMatch = CatCatalog.MergePoints(t) == expectedPoints[t - 1];
            Assert(pointsMatch, "Merge points go 10, 30, 60, 90, 120, then +30 per tier");
            Assert(CatCatalog.MergeTierVolumes.Length == CatCatalog.MergeTierCats.Length, "Each merge tier has a sound volume");

            var levelSave = JsonUtility.FromJson<SaveData>("{\"SchemaVersion\":7,\"PawCoins\":9,\"BestEndlessScore\":4200,\"RemoveCharges\":2,\"BoughtRemoves\":5,\"HighestUnlockedTier\":6,\"LevelStars\":[3,3,3],\"LevelBestScore\":[90,80,70],\"CompanionLevels\":[1,0,0,3]}");
            CompanionProgress.Normalize(levelSave);
            BoostWallet.Normalize(levelSave);
            Assert(levelSave.PawCoins == 9 && levelSave.BestEndlessScore == 4200 && levelSave.RemoveCharges == 2
                && levelSave.BoughtRemoves == 5 && levelSave.HighestUnlockedTier == 6 && CompanionProgress.Level(levelSave, 1) == 3
                && !JsonUtility.ToJson(levelSave).Contains("LevelStars"), "A save with tutorial levels keeps everything but the level results");

            // Paid boosts
            var packIds = new HashSet<string>();
            bool packsValid = true;
            foreach (var pack in BoostCatalog.Packs)
            {
                if (!packIds.Add(pack.ProductId) || BoostCatalog.Find(pack.ProductId) != pack) packsValid = false;
                if (pack.Removes + pack.Shakes + pack.SecondChances <= 0) packsValid = false;
            }
            Assert(packsValid && packIds.Count == 4, "Boost packs have unique ids and give something");

            var wallet = JsonUtility.FromJson<SaveData>("{\"SchemaVersion\":6,\"RemoveCharges\":1}");
            BoostWallet.Normalize(wallet);
            Assert(wallet.BoughtRemoves == 0 && wallet.SecondChances == 0 && wallet.RemoveCharges == 1, "Save from before the shop loads with no bought boosts");
            var bundle = BoostCatalog.Find(BoostCatalog.BundleId);
            Assert(BoostWallet.TryGrant(wallet, "order-1", bundle, 1) && !BoostWallet.TryGrant(wallet, "order-1", bundle, 1)
                && wallet.BoughtRemoves == 5 && wallet.BoughtShakes == 5 && wallet.SecondChances == 3, "An order delivered twice is added once");
            Assert(!BoostWallet.TryGrant(wallet, "", bundle, 1) && !BoostWallet.TryGrant(wallet, "order-2", null, 1)
                && wallet.BoughtRemoves == 5, "Orders without an id or with an unknown product add nothing");
            Assert(BoostWallet.TrySpendRemove(wallet) && wallet.RemoveCharges == 0 && wallet.BoughtRemoves == 5
                && BoostWallet.TrySpendRemove(wallet) && wallet.BoughtRemoves == 4, "Free Remove charges are spent before bought ones");
            wallet = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(wallet));
            Assert(BoostWallet.IsProcessed(wallet, "order-1") && wallet.BoughtRemoves == 4, "Bought boosts and orders survive a save round-trip");
            for (int i = 0; i < BoostWallet.RememberedOrders; i++) BoostWallet.TryGrant(wallet, $"later-{i}", BoostCatalog.Packs[0], 1);
            Assert(wallet.ProcessedOrders.Length == BoostWallet.RememberedOrders && !BoostWallet.IsProcessed(wallet, "order-1")
                && BoostWallet.IsProcessed(wallet, "later-0"), "Only the latest orders are remembered");
            var resetWallet = new SaveData();
            BoostWallet.CopyPurchases(wallet, resetWallet);
            Assert(resetWallet.SecondChances == 3 && resetWallet.BoughtRemoves == wallet.BoughtRemoves
                && BoostWallet.IsProcessed(resetWallet, "later-0"), "Reset progress keeps bought boosts");

            // Verify every supported language produces non-empty UI, level and catalog text
            AppLanguage original = Localization.Current;
            foreach (AppLanguage lang in System.Enum.GetValues(typeof(AppLanguage)))
            {
                Localization.Current = lang;
                bool allDescriptions = true;
                foreach (var skin in CatCatalog.MergeTierCats)
                    if (string.IsNullOrWhiteSpace(skin.LocalizedDescription)) allDescriptions = false;
                bool allCompanions = true;
                foreach (var skin in CatCatalog.Skins)
                    if (string.IsNullOrWhiteSpace(skin.LocalizedName) || string.IsNullOrWhiteSpace(skin.LocalizedDescription)) allCompanions = false;

                bool allBoosts = !string.IsNullOrWhiteSpace(Localization.SecondChanceHint);
                foreach (var pack in BoostCatalog.Packs)
                    if (string.IsNullOrWhiteSpace(Localization.PackName(pack)) || string.IsNullOrWhiteSpace(Localization.PackDescription(pack))) allBoosts = false;
                foreach (BoostStoreStatus status in System.Enum.GetValues(typeof(BoostStoreStatus)))
                    if (status != BoostStoreStatus.Ready && string.IsNullOrWhiteSpace(Localization.StoreStatus(status))) allBoosts = false;

                bool ok = !string.IsNullOrWhiteSpace(Localization.Play)
                    && !string.IsNullOrWhiteSpace(Localization.Exit)
                    && !string.IsNullOrWhiteSpace(Localization.Restart)
                    && !string.IsNullOrWhiteSpace(Localization.Continue)
                    && !string.IsNullOrWhiteSpace(Localization.Next)
                    && !string.IsNullOrWhiteSpace(Localization.GameOver)
                    && !string.IsNullOrWhiteSpace(Localization.CatStage(1, 10))
                    && !string.IsNullOrWhiteSpace(Localization.BestLine("0"))
                    && !string.IsNullOrWhiteSpace(Localization.GameCenterSignIn)
                    && !string.IsNullOrWhiteSpace(Localization.CatName("tier_0"))
                    && !string.IsNullOrWhiteSpace(Localization.CatName("tier_8"))
                    && !string.IsNullOrWhiteSpace(Localization.CatName("tier_9"))
                    && !string.IsNullOrWhiteSpace(Localization.BuyRemove(SaveService.RemoveCostPawCoins))
                    && allDescriptions
                    && allCompanions
                    && allBoosts;
                Assert(ok, $"Localization complete for {lang}");
            }
            Localization.Current = original;

            string summary = $"Passed: {passed}, Failed: {failed}";
            Debug.Log($"[SelfTest] {summary}");
            if (!Application.isBatchMode)
                EditorUtility.DisplayDialog("CatBalls Self-Test", summary, "OK");
            else if (failed > 0)
                throw new System.InvalidOperationException(summary);
        }

        /// <summary>
        /// Portraits are imported without Read/Write to save memory on devices, so their pixels
        /// are decoded from the source file. Generated textures are readable and returned as is.
        /// </summary>
        private static Texture2D ReadableCopy(Texture2D texture)
        {
            if (texture.isReadable) return texture;
            var copy = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            copy.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(texture)));
            return copy;
        }
    }
}
#endif
