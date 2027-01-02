#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;

namespace SatisfyRings.Core
{
    /// <summary>Apple Game Center through GameCenterBridge.mm.</summary>
    public sealed class GameCenterBackend : IPlatformGamesBackend
    {
        /// <summary>Holds scores of one rules version, like the Unity board. See LeaderboardService.ScoreRulesVersion.</summary>
        private const string LeaderboardId = "endless_best_v1";

        [DllImport("__Internal")] private static extern void _CB_GameCenterStart();
        [DllImport("__Internal")] private static extern bool _CB_GameCenterSignedIn();
        [DllImport("__Internal")] private static extern void _CB_GameCenterSubmit(string leaderboardId, long score);
        [DllImport("__Internal")] private static extern void _CB_GameCenterUnlock(string achievementId);
        [DllImport("__Internal")] private static extern void _CB_GameCenterShowAchievements();

        public bool IsSignedIn => _CB_GameCenterSignedIn();
        public void Start() => _CB_GameCenterStart();
        public bool SignIn() => false; // Apple shows its window by itself, and only the system settings bring it back
        public void SubmitScore(int score) => _CB_GameCenterSubmit(LeaderboardId, score);
        public void Unlock(Achievement achievement) => _CB_GameCenterUnlock(achievement.Id);
        public void ShowAchievements() => _CB_GameCenterShowAchievements();
    }
}
#elif UNITY_ANDROID && !UNITY_EDITOR
using System;
using UnityEngine;

namespace SatisfyRings.Core
{
    /// <summary>Google Play Games through PlayGames.androidlib.</summary>
    public sealed class PlayGamesBackend : IPlatformGamesBackend
    {
        /// <summary>Holds scores of one rules version, like the Unity board. See LeaderboardService.ScoreRulesVersion.</summary>
        private const string LeaderboardName = "leaderboard_endless_best";

        private readonly AndroidJavaClass _bridge;
        private readonly AndroidJavaObject _activity;

        private PlayGamesBackend(AndroidJavaClass bridge, AndroidJavaObject activity)
        {
            _bridge = bridge;
            _activity = activity;
        }

        /// <summary>Returns null until the IDs from Play Console are in games-ids.xml.</summary>
        public static PlayGamesBackend TryCreate()
        {
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                var bridge = new AndroidJavaClass("com.cats.balls.playgames.PlayGamesBridge");
                return bridge.CallStatic<bool>("isConfigured", activity) ? new PlayGamesBackend(bridge, activity) : null;
            }
            catch (Exception e)
            {
                TelemetryService.LogException("PlayGamesBackend.TryCreate", e);
                return null;
            }
        }

        public bool IsSignedIn => _bridge.CallStatic<bool>("isSignedIn");
        public void Start() => _bridge.CallStatic("checkSignIn", _activity);

        public bool SignIn()
        {
            _bridge.CallStatic("signIn", _activity);
            return true;
        }

        public void SubmitScore(int score) => _bridge.CallStatic("submitScore", _activity, LeaderboardName, (long)score);
        public void Unlock(Achievement achievement) => _bridge.CallStatic("unlock", _activity, achievement.PlayName);
        public void ShowAchievements() => _bridge.CallStatic("showAchievements", _activity);
    }
}
#endif
