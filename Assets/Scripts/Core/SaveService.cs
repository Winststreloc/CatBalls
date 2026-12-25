using System;
using UnityEngine;

namespace SatisfyRings.Core
{
    [Serializable]
    public class SaveData
    {
        public int SchemaVersion = 7;
        public int BestEndlessScore = 0;
        public bool Muted = false;
        public bool MusicEnabled = true;
        public bool HapticsEnabled = true;
        public bool OnboardingCompleted = false;
        public string Language = ""; // "en", "de", "fr", "es", "it", "pt", "ru" or "ru"; empty = auto-detect
        public int PawCoins = 0;
        public int RemoveCharges = 1;
        public int[] LevelStars = new int[LevelCatalog.Count];
        public int[] LevelBestScore = new int[LevelCatalog.Count];
        public string ActiveCompanionId;
        public int[] CompanionLevels;
        // Bought boosts (schema 7). Older saves have none, so they load as zero.
        public int BoughtRemoves;
        public int BoughtShakes;
        public int SecondChances;
        public string[] ProcessedOrders;

        // Online ranking. Kept apart from BestEndlessScore, which may hold scores from older rules.
        public int RankedRulesVersion;
        public int RankedBestScore;
        public int RankedSubmittedScore;
        public bool LeaderboardJoined;
        public string LeaderboardName = "";
        public bool LeaderboardNameSent;
        public string LeaderboardSessionToken = "";
        public int HighestUnlockedTier = 0;
        public int UnlockedMemeMask = 1;
    }

    /// <summary>
    /// Versioned JSON persistence service with dirty-flag batching.
    /// Avoids calling PlayerPrefs.Save() on every transaction; flushes cleanly
    /// on debounce timer, pause, focus loss, and quit.
    /// </summary>
#if UNITY_6000_4_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class SaveService
    {
        private const string SaveJsonKey = "CatMerge_SaveV6";
        private const string AnimalSaveKey = "CatMerge_SaveV5";
        private const string PreviousSaveKey = "CatMerge_SaveV4";
        private const string LegacySaveKey = "CatMerge_SaveV3";
        private const int CurrentSchemaVersion = 7;
        public const int RemoveCostPawCoins = 2;
        public const int MaxRemoveCharges = 9;

        private static SaveData _data;
        private static bool _dirty;
        private static float _lastSaveTime;

        public static SaveData Data
        {
            get
            {
                if (_data == null) Load();
                return _data;
            }
        }

        public static void ResetStatic()
        {
            _data = null;
            _dirty = false;
        }

        public static void Load()
        {
            string raw = PlayerPrefs.GetString(SaveJsonKey, "");
            bool migrating = false;
            if (string.IsNullOrEmpty(raw))
            {
                raw = PlayerPrefs.GetString(AnimalSaveKey, "");
                if (string.IsNullOrEmpty(raw))
                    raw = PlayerPrefs.GetString(PreviousSaveKey, "");
                if (string.IsNullOrEmpty(raw))
                    raw = PlayerPrefs.GetString(LegacySaveKey, "");
                migrating = !string.IsNullOrEmpty(raw);
            }

            if (!string.IsNullOrEmpty(raw))
            {
                try
                {
                    _data = JsonUtility.FromJson<SaveData>(raw);
                }
                catch (Exception e)
                {
                    TelemetryService.LogException("SaveService.Load", e);
                    _data = null;
                }
            }

            if (_data == null)
            {
                _data = CreateDefaultSave();
                MarkDirty();
                FlushImmediate();
            }
            else if (_data.SchemaVersion < CurrentSchemaVersion || migrating)
            {
                CompanionProgress.MigrateAnimalSelection(_data);
                Normalize(_data);
                MarkDirty();
                FlushImmediate();
            }

            Normalize(_data);
            _dirty = false;
            _lastSaveTime = Time.realtimeSinceStartup;
        }

        private static void Normalize(SaveData d)
        {
            d.SchemaVersion = CurrentSchemaVersion;
            d.BestEndlessScore = Mathf.Max(0, d.BestEndlessScore);
            d.PawCoins = Mathf.Max(0, d.PawCoins);
            d.RemoveCharges = Mathf.Clamp(d.RemoveCharges, 0, MaxRemoveCharges);
            if (d.UnlockedMemeMask <= 1 && d.HighestUnlockedTier == 0 && d.BestEndlessScore > 0)
            {
                int est = d.BestEndlessScore >= 18000 ? 9
                    : d.BestEndlessScore >= 9000 ? 8
                    : d.BestEndlessScore >= 4500 ? 7
                    : d.BestEndlessScore >= 2200 ? 6
                    : d.BestEndlessScore >= 1000 ? 5
                    : d.BestEndlessScore >= 450 ? 4
                    : d.BestEndlessScore >= 180 ? 3
                    : d.BestEndlessScore >= 60 ? 2 : 1;
                d.HighestUnlockedTier = est;
            }
            d.HighestUnlockedTier = Mathf.Clamp(d.HighestUnlockedTier, 0, CatCatalog.MaxTier);
            d.UnlockedMemeMask |= 1;
            for (int t = 0; t <= d.HighestUnlockedTier; t++)
                d.UnlockedMemeMask |= (1 << t);
            CompanionProgress.Normalize(d);
            BoostWallet.Normalize(d);
            if (d.LevelStars == null || d.LevelStars.Length != LevelCatalog.Count)
            {
                var resized = new int[LevelCatalog.Count];
                if (d.LevelStars != null)
                    Array.Copy(d.LevelStars, resized, Mathf.Min(d.LevelStars.Length, resized.Length));
                d.LevelStars = resized;
            }
            if (d.LevelBestScore == null || d.LevelBestScore.Length != LevelCatalog.Count)
            {
                var resized = new int[LevelCatalog.Count];
                if (d.LevelBestScore != null)
                    Array.Copy(d.LevelBestScore, resized, Mathf.Min(d.LevelBestScore.Length, resized.Length));
                d.LevelBestScore = resized;
            }
            for (int i = 0; i < LevelCatalog.Count; i++)
            {
                d.LevelStars[i] = Mathf.Clamp(d.LevelStars[i], 0, 3);
                d.LevelBestScore[i] = Mathf.Max(0, d.LevelBestScore[i]);
            }
            if (string.IsNullOrEmpty(d.Language))
                d.Language = DetectSystemLanguage();
        }

        private static string DetectSystemLanguage()
        {
            return Application.systemLanguage switch
            {
                SystemLanguage.German => "de",
                SystemLanguage.French => "fr",
                SystemLanguage.Spanish => "es",
                SystemLanguage.Italian => "it",
                SystemLanguage.Portuguese => "pt",
                SystemLanguage.Russian => "ru",
                _ => "en"
            };
        }

        private static SaveData CreateDefaultSave()
        {
            var data = new SaveData
            {
                SchemaVersion = CurrentSchemaVersion,
                BestEndlessScore = 0,
                Muted = false,
                MusicEnabled = true,
                HapticsEnabled = true,
                OnboardingCompleted = false,
                Language = DetectSystemLanguage(),
                PawCoins = 0,
                RemoveCharges = 1,
                LevelStars = new int[LevelCatalog.Count],
                LevelBestScore = new int[LevelCatalog.Count]
            };
            Normalize(data);
            return data;
        }

        public static void MarkDirty() => _dirty = true;

        public static void FlushIfDue(float minIntervalSeconds = 5f)
        {
            if (!_dirty) return;
            if (Time.realtimeSinceStartup - _lastSaveTime < minIntervalSeconds) return;
            FlushImmediate();
        }

        /// <summary>Returns true once the data is written to the device.</summary>
        public static bool FlushImmediate()
        {
            if (_data == null) return false;
            try
            {
                string json = JsonUtility.ToJson(_data);
                PlayerPrefs.SetString(SaveJsonKey, json);
                PlayerPrefs.Save();
                _dirty = false;
                _lastSaveTime = Time.realtimeSinceStartup;
                return true;
            }
            catch (Exception e)
            {
                TelemetryService.LogException("SaveService.FlushImmediate", e);
                return false;
            }
        }

        public static void ResetAll()
        {
            // Reset progress (best score, levels, stars, coins, skill charges), keep
            // player's language, audio/haptic preferences and bought boosts intact.
            var previous = _data ?? Data;
            bool muted = previous.Muted;
            bool music = previous.MusicEnabled;
            bool haptics = previous.HapticsEnabled;
            string language = previous.Language;

            // The online score is deleted from the leaderboard screen, so keep its state here.
            _data = CreateDefaultSave();
            BoostWallet.CopyPurchases(previous, _data);
            _data.RankedRulesVersion = previous.RankedRulesVersion;
            _data.RankedBestScore = previous.RankedBestScore;
            _data.RankedSubmittedScore = previous.RankedSubmittedScore;
            _data.LeaderboardJoined = previous.LeaderboardJoined;
            _data.LeaderboardName = previous.LeaderboardName;
            _data.LeaderboardNameSent = previous.LeaderboardNameSent;
            _data.LeaderboardSessionToken = previous.LeaderboardSessionToken;
            _data.Muted = muted;
            _data.MusicEnabled = music;
            _data.HapticsEnabled = haptics;
            _data.Language = string.IsNullOrEmpty(language) ? DetectSystemLanguage() : language;
            MarkDirty();
            FlushImmediate();
        }
    }
}
