using System;

namespace SatisfyRings.Core
{
    public sealed class Achievement
    {
        /// <summary>The achievement ID in App Store Connect. It cannot be changed there once created.</summary>
        public readonly string Id;
        /// <summary>The name Play Console gives the achievement in games-ids.xml, made from its English title.</summary>
        public readonly string PlayName;
        public readonly Func<SaveData, bool> IsEarned;

        public Achievement(string id, string playName, Func<SaveData, bool> isEarned)
        {
            Id = id;
            PlayName = playName;
            IsEarned = isEarned;
        }
    }

    /// <summary>
    /// What earns each achievement. Titles, points and pictures are in store/achievements.json,
    /// because Apple and Google show them, not the game.
    /// </summary>
    public static class AchievementCatalog
    {
        public const int ManyMerges = 1000;

        public static readonly Achievement[] All =
        {
            new("first_merge", "achievement_first_purr", d => d.MergeCount >= 1),
            new("tier_4", "achievement_pop_pop_pop", d => d.HighestUnlockedTier >= 4),
            new("tier_7", "achievement_suspicious_brow", d => d.HighestUnlockedTier >= 7),
            new("tier_10", "achievement_absolute_gigachad", d => d.HighestUnlockedTier >= 10),
            new("supernova", "achievement_supernova", d => d.SupernovaCount >= 1),
            new("score_1000", "achievement_warming_up", d => d.RankedBestScore >= 1000),
            new("score_10000", "achievement_cat_boss", d => d.RankedBestScore >= 10000),
            new("score_30000", "achievement_legend_of_the_pile", d => d.RankedBestScore >= 30000),
            new("merges_1000", "achievement_one_thousand_hugs", d => d.MergeCount >= ManyMerges),
            new("all_kittens", "achievement_full_house", HasEveryKitten)
        };

        private static bool HasEveryKitten(SaveData data)
        {
            for (int i = 0; i < CatCatalog.Skins.Length; i++)
                if (CompanionProgress.Level(data, i) == 0) return false;
            return true;
        }
    }

    /// <summary>
    /// Apple Game Center or Google Play Games. Both keep results earned offline and send them later,
    /// and ignore an achievement the player already has.
    /// </summary>
    public interface IPlatformGamesBackend
    {
        /// <summary>Becomes true some time after Start or SignIn.</summary>
        bool IsSignedIn { get; }
        void Start();
        /// <summary>Returns false when the platform has no sign-in window to show.</summary>
        bool SignIn();
        void SubmitScore(int score);
        void Unlock(Achievement achievement);
        void ShowAchievements();
    }

    /// <summary>
    /// Sends achievements and the best endless score to the phone's own game service. It works beside
    /// LeaderboardService, whose ranking is shared by iPhone and Android.
    /// Everything is sent again after each launch, so nothing about it is kept in the save.
    /// </summary>
    public sealed class PlatformGamesService
    {
        private const float SignInCheckSeconds = 1f;

        private readonly IPlatformGamesBackend _backend;
        private readonly Func<SaveData> _data;
        private readonly Func<bool> _mayShareScore;
        private readonly bool[] _sent = new bool[AchievementCatalog.All.Length];
        private int _sentScore;
        private bool _signedIn;
        private float _nextCheck;

        /// <param name="mayShareScore">Other players see the score, so it needs the player's answer to the leaderboard question.</param>
        public PlatformGamesService(IPlatformGamesBackend backend, Func<SaveData> data, Func<bool> mayShareScore)
        {
            _backend = backend;
            _data = data;
            _mayShareScore = mayShareScore;
            _backend?.Start();
        }

        public bool IsAvailable => _backend != null;

        /// <summary>Call every frame. Signing in takes a while and may happen at any time.</summary>
        public void Tick(float now)
        {
            if (_backend == null || _signedIn || now < _nextCheck) return;
            _nextCheck = now + SignInCheckSeconds;
            if (!_backend.IsSignedIn) return;
            _signedIn = true;
            Sync();
        }

        /// <summary>Unlocks what the player has just earned. Cheap enough to call on every merge.</summary>
        public void UnlockEarned()
        {
            if (!_signedIn) return;
            var data = _data();
            for (int i = 0; i < _sent.Length; i++)
            {
                if (_sent[i] || !AchievementCatalog.All[i].IsEarned(data)) continue;
                _sent[i] = true;
                _backend.Unlock(AchievementCatalog.All[i]);
            }
        }

        public void Sync()
        {
            if (!_signedIn) return;
            UnlockEarned();
            int score = _data().RankedBestScore;
            if (score <= _sentScore || !_mayShareScore()) return;
            _sentScore = score;
            _backend.SubmitScore(score);
        }

        /// <summary>Opens the achievements, or the sign-in window. Returns false when neither can be shown.</summary>
        public bool Open()
        {
            if (_backend == null) return false;
            if (!_signedIn) return _backend.SignIn();
            _backend.ShowAchievements();
            return true;
        }
    }
}
