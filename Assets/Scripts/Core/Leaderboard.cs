using System;
using System.Collections.Generic;
using System.Text;

namespace SatisfyRings.Core
{
    [Serializable]
    public sealed class LeaderboardEntry
    {
        public int Rank; // 1-based
        public string Name;
        public int Score;
        public bool IsMe;
    }

    [Serializable]
    public sealed class LeaderboardPage
    {
        public List<LeaderboardEntry> Top = new();
        public LeaderboardEntry Mine; // null when the player has no online score yet
    }

    /// <summary>
    /// Online score storage. Callbacks must run on the main thread, exactly once per call.
    /// LeaderboardService submits a score again only when it or the nickname changed.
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
        private readonly Action _saveNow;
        private readonly Random _random = new();
        private readonly List<Action> _syncWaiters = new();
        private bool _submitting;
        private bool _leaving;
        private Action<bool> _pendingLeave;

        /// <param name="saveNow">Writes the save at once, so closing the game cannot lose the player's answer.</param>
        public LeaderboardService(ILeaderboardBackend backend, Func<SaveData> data, Action markDirty, Action saveNow)
        {
            _backend = backend;
            _data = data;
            _markDirty = markDirty;
            _saveNow = saveNow;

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
        /// <summary>
        /// Game Center and Google Play Games show the score under the player's name there. Players who joined
        /// before the question said so have not agreed to that, until they join again.
        /// </summary>
        public bool MaySharePlatformScore => IsJoined && _data().PlatformScoreAgreed;
        /// <summary>True until the player has agreed or declined.</summary>
        public bool NeedsAnswer => IsAvailable && !IsJoined && !_data().LeaderboardOptedOut;

        public CatNickname Words => CatNickname.ForLanguage(_data().Language);
        public string Nickname => _data().LeaderboardName;

        /// <summary>The ranking from the last successful load, also after a restart. Null when there is none.</summary>
        public LeaderboardPage LastPage
        {
            get
            {
                var page = _data().LeaderboardLastPage;
                if (!IsJoined || page?.Top == null || page.Top.Count == 0) return null;
                if (page.Mine != null && page.Mine.Rank == 0) page.Mine = null; // JsonUtility turns null into an empty object
                return page;
            }
        }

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
            save.PlatformScoreAgreed = true;
            save.LeaderboardName = Words.Create(_random);
            _saveNow();
        }

        /// <summary>Changes the public name now and sends it with the next Sync.</summary>
        public void Rename(int firstWord, int secondWord)
        {
            if (!IsJoined || _leaving || _pendingLeave != null) return;
            string name = Words.Create(firstWord, secondWord);
            var save = _data();
            if (name == save.LeaderboardName) return;
            save.LeaderboardName = name;
            ResendAll(save);
            UseOwnName(save.LeaderboardLastPage);
            _saveNow();
        }

        private static void ResendAll(SaveData save)
        {
            save.LeaderboardNameSent = false;
            save.RankedSubmittedScore = 0;
        }

        private void UseOwnName(LeaderboardPage page)
        {
            if (page?.Top == null) return;
            string name = CatNickname.Display(Nickname);
            foreach (var entry in page.Top)
                if (entry.IsMe) entry.Name = name;
            if (page.Mine != null) page.Mine.Name = name;
        }

        public void Decline()
        {
            if (!NeedsAnswer) return;
            _data().LeaderboardOptedOut = true;
            _saveNow();
        }

        /// <summary>Sends the best score and nickname if the server does not have them yet.</summary>
        public void Sync(Action done = null)
        {
            var save = _data();
            if (_submitting)
            {
                if (done != null) _syncWaiters.Add(done);
                return;
            }
            if (!IsAvailable || !save.LeaderboardJoined || _leaving
                || save.RankedBestScore <= save.RankedSubmittedScore)
            {
                done?.Invoke();
                return;
            }

            if (done != null) _syncWaiters.Add(done);
            int score = save.RankedBestScore;
            string name = save.LeaderboardName;
            _submitting = true;
            _backend.Submit(name, score, ok =>
            {
                _submitting = false;
                var current = _data();
                if (current.LeaderboardName != name) ResendAll(current); // renamed meanwhile
                else if (ok) current.RankedSubmittedScore = score;
                _markDirty();

                if (_pendingLeave != null)
                {
                    var leave = _pendingLeave;
                    _pendingLeave = null;
                    NotifySyncWaiters();
                    Leave(leave);
                }
                else if (ok && current.RankedBestScore > current.RankedSubmittedScore) Sync(); // changed meanwhile
                else NotifySyncWaiters();
            });
        }

        private void NotifySyncWaiters()
        {
            var waiters = _syncWaiters.ToArray();
            _syncWaiters.Clear();
            foreach (var waiter in waiters) waiter();
        }

        /// <summary>Sends a pending score first, so the player sees their latest rank.</summary>
        public void Load(Action<LeaderboardPage> done)
        {
            if (!IsAvailable || !IsJoined)
            {
                done(null);
                return;
            }
            Sync(() => _backend.Fetch(TopCount, page =>
            {
                if (page != null && IsJoined)
                {
                    UseOwnName(page);
                    _data().LeaderboardLastPage = page;
                    _markDirty();
                }
                done(page);
            }));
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
                    save.LeaderboardLastPage = null;
                }
                _saveNow();
                done(ok);
            });
        }
    }

    /// <summary>
    /// Public names built from two ready-made words. Players cannot type free text, so there is
    /// nothing to moderate and no personal data in the ranking.
    /// </summary>
    public sealed class CatNickname
    {
        private static readonly CatNickname English = new(
            new[]
            {
                "Fluffy", "Sleepy", "Happy", "Tiny", "Brave", "Lucky", "Cosmic", "Fuzzy", "Speedy", "Sunny",
                "Jolly", "Mighty", "Cozy", "Bouncy", "Clever", "Gentle", "Golden", "Silver", "Sneaky", "Royal"
            },
            new[]
            {
                "Cat", "Kitten", "Tiger", "Whiskers", "Paws", "Tabby", "Mittens", "Ginger", "Calico", "Boss",
                "Biscuit", "Captain", "Noodle", "Pickle", "Muffin", "Cookie", "Button", "Pebble", "Waffle", "Mochi"
            });

        // Every noun is masculine, so any pair agrees.
        private static readonly CatNickname Russian = new(
            new[]
            {
                "Пушистый", "Сонный", "Весёлый", "Храбрый", "Хитрый", "Рыжий", "Ленивый", "Шустрый", "Космический", "Важный",
                "Счастливый", "Мягкий", "Усатый", "Полосатый", "Золотой", "Тихий", "Ловкий", "Грозный", "Добрый", "Быстрый"
            },
            new[]
            {
                "Кот", "Котик", "Барсик", "Мурзик", "Котёнок", "Тигр", "Пушок", "Рыжик", "Васька", "Босс",
                "Капитан", "Пельмень", "Пирожок", "Батон", "Кекс", "Мурлыка", "Персик", "Снежок", "Хвостик", "Барон"
            });

        public readonly string[] First;
        public readonly string[] Second;

        private CatNickname(string[] first, string[] second)
        {
            First = first;
            Second = second;
        }

        public static CatNickname ForLanguage(string language) => language == "ru" ? Russian : English;

        // Unity's documentation does not allow spaces in names, so they are stored without one.
        public string Create(int first, int second) => First[first] + Second[second];

        public string Create(Random random) => Create(random.Next(First.Length), random.Next(Second.Length));

        /// <summary>Finds the words of a name made here. Older names and other languages give false.</summary>
        public bool TryParse(string name, out int first, out int second)
        {
            second = -1;
            for (first = 0; first < First.Length; first++)
            {
                if (!name.StartsWith(First[first], StringComparison.Ordinal)) continue;
                second = Array.IndexOf(Second, name.Substring(First[first].Length));
                if (second >= 0) return true;
            }
            return false;
        }

        /// <summary>"SleepyWhiskers98" reads as "Sleepy Whiskers 98".</summary>
        public static string Display(string name)
        {
            var text = new StringBuilder(name.Length + 2);
            for (int i = 0; i < name.Length; i++)
            {
                bool newWord = i > 0 && char.IsLower(name[i - 1]) && (char.IsUpper(name[i]) || char.IsDigit(name[i]));
                if (newWord) text.Append(' ');
                text.Append(name[i]);
            }
            return text.ToString();
        }
    }
}
