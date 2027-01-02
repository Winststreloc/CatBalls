#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using SatisfyRings.Core;

namespace SatisfyRings.Editor
{
    /// <summary>Checks what the game sends to Game Center and Google Play Games, without either of them.</summary>
    public static class PlatformGamesSelfTest
    {
        private const string PlayIds = "Assets/Plugins/Android/PlayGames.androidlib/src/main/res/values/games-ids.xml";

        private sealed class FakeBackend : IPlatformGamesBackend
        {
            public bool IsSignedIn { get; set; }
            public readonly List<string> Unlocked = new();
            public readonly List<int> Scores = new();
            public int Shown;

            public void Start() { }
            public bool SignIn() => false;
            public void SubmitScore(int score) => Scores.Add(score);
            public void Unlock(Achievement achievement) => Unlocked.Add(achievement.Id);
            public void ShowAchievements() => Shown++;
        }

        public static void Run(Action<bool, string> assert)
        {
            var save = new SaveData { RankedBestScore = 1200, MergeCount = 1 };
            CompanionProgress.Normalize(save);
            bool joined = false;
            var backend = new FakeBackend();
            var games = new PlatformGamesService(backend, () => save, () => joined);

            games.Tick(0f);
            games.Sync();
            assert(backend.Unlocked.Count == 0 && backend.Scores.Count == 0 && !games.Open() && backend.Shown == 0,
                "Nothing goes to Game Center or Play Games before sign-in");

            backend.IsSignedIn = true;
            games.Tick(0.5f);
            assert(backend.Unlocked.Count == 0, "Sign-in is checked once a second");
            games.Tick(1f);
            assert(string.Join(",", backend.Unlocked) == "first_merge,score_1000" && backend.Scores.Count == 0,
                "Signing in unlocks what was earned earlier, and keeps the score of a player who did not join the leaderboard");

            joined = true;
            games.Sync();
            games.Sync();
            assert(backend.Scores.Count == 1 && backend.Scores[0] == 1200 && backend.Unlocked.Count == 2,
                "The score is sent once after joining, and no achievement twice");

            save.SupernovaCount = 1;
            save.HighestUnlockedTier = 10;
            games.UnlockEarned();
            assert(backend.Unlocked.Count == 6 && backend.Unlocked.Contains("supernova") && backend.Unlocked.Contains("tier_10")
                && games.Open() && backend.Shown == 1, "New achievements unlock during the game");

            save.RankedBestScore = 30000;
            save.MergeCount = AchievementCatalog.ManyMerges;
            foreach (var skin in CatCatalog.Skins) save.CompanionLevels[skin.Tier] = 1;
            games.UnlockEarned();
            assert(backend.Unlocked.Count == AchievementCatalog.All.Length, "Every achievement can be earned");

            string store = File.ReadAllText("store/achievements.json");
            string playIds = File.ReadAllText(PlayIds);
            bool playOn = !playIds.Contains("name=\"app_id\" translatable=\"false\">0<");
            bool inStore = true;
            bool inPlay = !playOn || playIds.Contains("\"leaderboard_endless_best\"");
            foreach (var achievement in AchievementCatalog.All)
            {
                if (!store.Contains($"\"id\": \"{achievement.Id}\"") || !store.Contains($"\"playName\": \"{achievement.PlayName}\"")) inStore = false;
                if (playOn && !playIds.Contains($"\"{achievement.PlayName}\"")) inPlay = false;
            }
            assert(inStore, "Every achievement is described in store/achievements.json");
            assert(inPlay, playOn ? "games-ids.xml has every achievement and the leaderboard" : "Google Play Games is off: games-ids.xml has no app_id yet");
        }
    }
}
#endif
