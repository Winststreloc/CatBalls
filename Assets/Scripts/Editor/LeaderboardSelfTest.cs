#if UNITY_EDITOR
using System;
using SatisfyRings.Core;

namespace SatisfyRings.Editor
{
    /// <summary>Checks what the game sends to the online ranking, without using the network.</summary>
    public static class LeaderboardSelfTest
    {
        private sealed class FakeBackend : ILeaderboardBackend
        {
            public bool Online = true;
            public int Submits;
            public int Score;
            public string Name;

            public void Submit(string playerName, int score, Action<bool> done)
            {
                Submits++;
                if (Online)
                {
                    Score = score;
                    Name = playerName;
                }
                done(Online);
            }

            public void Fetch(int topCount, Action<LeaderboardPage> done) => done(Online ? new LeaderboardPage() : null);

            public void DeletePlayer(Action<bool> done)
            {
                if (Online) Score = 0;
                done(Online);
            }
        }

        public static void Run(Action<bool, string> assert)
        {
            var save = new SaveData { BestEndlessScore = 9000, RankedBestScore = 9000 };
            var backend = new FakeBackend { Online = false };
            var board = new LeaderboardService(backend, () => save, () => { }, () => { });
            assert(save.RankedBestScore == 0 && save.BestEndlessScore == 9000, "Leaderboard ignores scores from older rules");

            board.RecordScore(500);
            board.Sync();
            assert(board.NeedsAnswer && backend.Submits == 0, "Leaderboard asks first and sends nothing before the answer");

            var declined = new SaveData();
            var declinedBoard = new LeaderboardService(backend, () => declined, () => { }, () => { });
            declinedBoard.Decline();
            declinedBoard.RecordScore(500);
            declinedBoard.Sync();
            assert(!declinedBoard.NeedsAnswer && !declinedBoard.IsJoined && backend.Submits == 0, "Declining is remembered and sends nothing");

            board.Join();
            board.Sync();
            assert(backend.Submits == 1 && save.RankedSubmittedScore == 0, "Offline leaderboard score stays pending");

            backend.Online = true;
            board.Sync();
            board.RecordScore(400);
            board.Sync();
            assert(backend.Submits == 2 && backend.Score == 500, "Leaderboard sends the best score once");

            board.Rename(1, 2);
            board.Sync();
            assert(backend.Submits == 3 && backend.Score == 500 && backend.Name == board.Words.Create(1, 2), "A new nickname is sent with the same score");

            bool left = false;
            board.Leave(ok => left = ok);
            board.RecordScore(600);
            board.Sync();
            assert(left && !board.IsJoined && backend.Score == 0 && backend.Submits == 3, "Leaving deletes the online score and stops sending");

            board = new LeaderboardService(backend, () => save, () => { }, () => { });
            board.Sync();
            assert(!board.IsJoined && !board.NeedsAnswer && backend.Submits == 3, "Players who left are not asked or added back on the next launch");

            board.Join();
            board.Sync();
            assert(board.IsJoined && !save.LeaderboardOptedOut && backend.Score == 600, "Joining again sends the best score");

            var early = new SaveData { LeaderboardJoined = true };
            var earlyBoard = new LeaderboardService(backend, () => early, () => { }, () => { });
            assert(board.MaySharePlatformScore && !earlyBoard.MaySharePlatformScore,
                "Players who joined before the question named Game Center and Play Games do not share their score there");
        }
    }
}
#endif
