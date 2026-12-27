using System;
using System.Collections.Generic;

namespace SatisfyRings.Core
{
    public sealed class LeaderboardEntry
    {
        public int Rank; // 1-based
        public string Name;
        public int Score;
        public bool IsMe;
    }

    public sealed class LeaderboardPage
    {
        public List<LeaderboardEntry> Top = new();
        public LeaderboardEntry Mine; // null when the player has no online score yet
    }

    /// <summary>
    /// Online score storage. Callbacks must run on the main thread, exactly once per call.
    /// LeaderboardService only submits scores higher than the last accepted one.
    /// </summary>
    public interface ILeaderboardBackend
    {
        void Submit(string playerName, int score, Action<bool> done);
        /// <summary>Passes null when the ranking could not be loaded.</summary>
        void Fetch(int topCount, Action<LeaderboardPage> done);
        /// <summary>Deletes the player's online score and identity.</summary>
        void DeletePlayer(Action<bool> done);
    }

    /// <summary>
    /// Decides which endless scores go online and when. The game asks once, on the
    /// first launch. Nothing is sent before the player agrees, or after they decline or leave.
    /// Scores earned offline stay pending in the save and are sent on the next Sync.
    /// </summary>
    public sealed class LeaderboardService
    {
        /// <summary>
        /// Raise this whenever a released change makes endless scores easier or harder to earn,
        /// and create the matching new board, so old and new scores are never ranked together.
        /// </summary>
        public const int ScoreRulesVersion = 1;
        public const int TopCount = 10;

        private readonly ILeaderboardBackend _backend;
        private readonly Func<SaveData> _data;
        private readonly Action _markDirty;
        private readonly Random _random = new();
        private bool _submitting;
        private bool _leaving;
        private Action<bool> _pendingLeave;

        public LeaderboardService(ILeaderboardBackend backend, Func<SaveData> data, Action markDirty)
        {
            _backend = backend;
            _data = data;
            _markDirty = markDirty;

            var save = data();
            if (save.RankedRulesVersion != ScoreRulesVersion)
            {
                save.RankedRulesVersion = ScoreRulesVersion;
                save.RankedBestScore = 0;
                save.RankedSubmittedScore = 0;
                markDirty();
            }
        }

        public bool IsAvailable => _backend != null;
        public bool IsJoined => _data().LeaderboardJoined;
        /// <summary>True until the player has agreed or declined.</summary>
        public bool NeedsAnswer => IsAvailable && !IsJoined && !_data().LeaderboardOptedOut;

        /// <summary>Remembers an endless score. Cheap enough to call on every score change.</summary>
        public void RecordScore(int score)
        {
            var save = _data();
            if (score <= save.RankedBestScore) return;
            save.RankedBestScore = score;
            _markDirty();
        }

        public void Join()
        {
            if (!IsAvailable || IsJoined || _leaving) return;
            var save = _data();
            save.LeaderboardJoined = true;
            save.LeaderboardOptedOut = false;
            save.LeaderboardName = CatNickname.Create(_random);
            _markDirty();
        }

        public void Decline()
        {
            if (!NeedsAnswer) return;
            _data().LeaderboardOptedOut = true;
            _markDirty();
        }

        /// <summary>Sends the best score if the server does not have it yet.</summary>
        public void Sync(Action done = null)
        {
            var save = _data();
            if (!IsAvailable || !save.LeaderboardJoined || _submitting || _leaving
                || save.RankedBestScore <= save.RankedSubmittedScore)
            {
                done?.Invoke();
                return;
            }

            int score = save.RankedBestScore;
            _submitting = true;
            _backend.Submit(save.LeaderboardName, score, ok =>
            {
                _submitting = false;
                if (ok)
                {
                    _data().RankedSubmittedScore = score;
                    _markDirty();
                }

                if (_pendingLeave != null)
                {
                    var leave = _pendingLeave;
                    _pendingLeave = null;
                    done?.Invoke();
                    Leave(leave);
                }
                else if (ok) Sync(done); // a higher score may have arrived meanwhile
                else done?.Invoke();
            });
        }

        /// <summary>Sends a pending score first, so the player sees their latest rank.</summary>
        public void Load(Action<LeaderboardPage> done)
        {
            if (!IsAvailable || !IsJoined)
            {
                done(null);
                return;
            }
            Sync(() => _backend.Fetch(TopCount, done));
        }

        /// <summary>Deletes the online score and stops sending new ones until the player joins again.</summary>
        public void Leave(Action<bool> done)
        {
            if (!IsAvailable || !IsJoined || _leaving || _pendingLeave != null)
            {
                done(false);
                return;
            }
            if (_submitting)
            {
                _pendingLeave = done; // a submit that lands after the delete would restore the score
                return;
            }

            _leaving = true;
            _backend.DeletePlayer(ok =>
            {
                _leaving = false;
                var save = _data();
                // Also after a failure: the score may already be cleared online, and a player
                // who stays joined needs it sent again.
                save.RankedSubmittedScore = 0;
                if (ok)
                {
                    save.LeaderboardJoined = false;
                    save.LeaderboardOptedOut = true;
                    save.LeaderboardName = "";
                }
                _markDirty();
                done(ok);
            });
        }
    }

    /// <summary>
    /// Random public names. Players cannot type their own, so there is nothing to moderate
    /// and no personal data in the ranking.
    /// </summary>
    public static class CatNickname
    {
        private static readonly string[] First =
        {
            "Fluffy", "Sleepy", "Happy", "Tiny", "Brave", "Lucky", "Cosmic", "Fuzzy", "Speedy", "Sunny",
            "Jolly", "Mighty", "Cozy", "Bouncy", "Clever", "Gentle", "Golden", "Silver", "Sneaky", "Royal"
        };

        private static readonly string[] Second =
        {
            "Paws", "Whiskers", "Kitten", "Purr", "Meow", "Tabby", "Tail", "Mittens", "Ginger", "Calico",
            "Biscuit", "Pounce", "Noodle", "Pickle", "Muffin", "Cookie", "Button", "Pebble", "Waffle", "Mochi"
        };

        public static string Create(Random random) =>
            $"{First[random.Next(First.Length)]}{Second[random.Next(Second.Length)]}{random.Next(10, 100)}";
    }
}
