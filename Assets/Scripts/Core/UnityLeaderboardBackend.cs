using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace SatisfyRings.Core
{
    /// <summary>
    /// Unity Leaderboards over its public web API, with an anonymous Unity player per install.
    /// The dashboard must hold a leaderboard with this exact id, sorted high to low, with the
    /// "Latest score" update strategy: LeaderboardService never sends a lower score, and deleting
    /// relies on being able to overwrite the score with zero.
    /// </summary>
    public sealed class UnityLeaderboardBackend : ILeaderboardBackend
    {
        // One board per rules version, so scores from different rules never meet.
        public static readonly string LeaderboardId = $"endless_best_v{LeaderboardService.ScoreRulesVersion}";

        private const string AuthUrl = "https://player-auth.services.api.unity.com/v1";
        private const string NamesUrl = "https://social.services.api.unity.com/v1/names";
        private const string BoardUrl = "https://leaderboards.services.api.unity.com/v1/projects";
        private const string DeletedName = "DeletedPlayer";
        private const int TimeoutSeconds = 15;

        private readonly string _projectId;
        private readonly Func<SaveData> _data;
        private readonly Action _saveNow;
        private readonly string _scoresUrl;

        private string _playerId;
        private string _idToken;
        private DateTime _idTokenExpiry;
        private List<Action<bool>> _signInWaiters;

        public UnityLeaderboardBackend(string projectId, Func<SaveData> data, Action saveNow)
        {
            _projectId = projectId;
            _data = data;
            _saveNow = saveNow;
            _scoresUrl = $"{BoardUrl}/{projectId}/leaderboards/{LeaderboardId}/scores";
        }

        public void Submit(string playerName, int score, Action<bool> done)
        {
            SignIn(signedIn =>
            {
                if (!signedIn) done(false);
                else if (_data().LeaderboardNameSent) PostScore(score, done);
                else PostName(playerName, named =>
                {
                    if (!named)
                    {
                        done(false);
                        return;
                    }
                    _data().LeaderboardNameSent = true;
                    _saveNow();
                    PostScore(score, done);
                });
            });
        }

        public void Fetch(int topCount, Action<LeaderboardPage> done)
        {
            SignIn(signedIn =>
            {
                if (!signedIn)
                {
                    done(null);
                    return;
                }
                ScoresResponse top = null;
                ScoreResponse mine = null;
                int waiting = 2; // both requests run at the same time
                void Finish()
                {
                    if (--waiting == 0) done(top?.results != null ? ToPage(top.results, mine) : null);
                }
                Send("GET", $"{_scoresUrl}?limit={topCount}", null, (status, body) =>
                {
                    if (IsOk(status)) top = Parse<ScoresResponse>(body);
                    Finish();
                });
                Send("GET", $"{_scoresUrl}/players/{_playerId}", null, (status, body) =>
                {
                    // 404 means the player has no score yet; the top list is still worth showing.
                    if (IsOk(status)) mine = Parse<ScoreResponse>(body);
                    Finish();
                });
            });
        }

        /// <summary>
        /// Players cannot remove a leaderboard row themselves (only the developer can), so this
        /// clears the score and name first and then deletes the anonymous player.
        /// </summary>
        public void DeletePlayer(Action<bool> done)
        {
            if (string.IsNullOrEmpty(_data().LeaderboardSessionToken))
            {
                done(true); // never reached the server
                return;
            }

            SignIn(signedIn =>
            {
                if (!signedIn)
                {
                    done(false);
                    return;
                }
                ClearScore(cleared =>
                {
                    if (!cleared)
                    {
                        done(false);
                        return;
                    }
                    _data().LeaderboardNameSent = false;
                    _saveNow();
                    PostName(DeletedName, renamed =>
                    {
                        if (!renamed)
                        {
                            done(false);
                            return;
                        }
                        Send("DELETE", $"{AuthUrl}/users/{_playerId}", null, (status, _) =>
                        {
                            if (IsOk(status)) ForgetPlayer();
                            done(IsOk(status));
                        });
                    });
                });
            });
        }

        /// <summary>A player who never had a score online must not get an empty row by leaving.</summary>
        private void ClearScore(Action<bool> done) =>
            Send("GET", $"{_scoresUrl}/players/{_playerId}", null, (status, _) =>
            {
                if (status == 404) done(true);
                else if (IsOk(status)) PostScore(0, done);
                else done(false);
            });

        private void PostScore(int score, Action<bool> done) =>
            Send("POST", $"{_scoresUrl}/players/{_playerId}", $"{{\"score\":{score}}}", (status, _) => done(IsOk(status)));

        private void PostName(string name, Action<bool> done) =>
            Send("POST", $"{NamesUrl}/{_playerId}", $"{{\"name\":\"{name}\"}}", (status, _) => done(IsOk(status)));

        // --- Anonymous sign-in ---

        private void SignIn(Action<bool> done)
        {
            if (_idToken != null && DateTime.UtcNow < _idTokenExpiry)
            {
                done(true);
                return;
            }
            if (_signInWaiters != null)
            {
                _signInWaiters.Add(done); // parallel sign-ups would create two players
                return;
            }

            _signInWaiters = new List<Action<bool>> { done };
            string session = _data().LeaderboardSessionToken;
            if (string.IsNullOrEmpty(session)) SignUp();
            else
            {
                string body = JsonUtility.ToJson(new SessionRequest { sessionToken = session });
                Send("POST", $"{AuthUrl}/authentication/session-token", body, (status, response) =>
                {
                    if (status is 401 or 403 or 404)
                    {
                        ForgetPlayer(); // the server no longer knows this player
                        SignUp();
                    }
                    else FinishSignIn(status, response);
                });
            }
        }

        private void SignUp() => Send("POST", $"{AuthUrl}/authentication/anonymous", "{}", FinishSignIn);

        private void FinishSignIn(long status, string body)
        {
            var response = IsOk(status) ? Parse<SignInResponse>(body) : null;
            bool ok = response != null && !string.IsNullOrEmpty(response.idToken) && !string.IsNullOrEmpty(response.userId);
            if (ok)
            {
                _playerId = response.userId;
                _idToken = response.idToken;
                _idTokenExpiry = DateTime.UtcNow.AddSeconds(response.expiresIn - 60);
                if (!string.IsNullOrEmpty(response.sessionToken))
                {
                    _data().LeaderboardSessionToken = response.sessionToken;
                    _saveNow();
                }
            }

            var waiters = _signInWaiters;
            _signInWaiters = null;
            foreach (var waiter in waiters) waiter(ok);
        }

        private void ForgetPlayer()
        {
            _playerId = null;
            _idToken = null;
            var save = _data();
            save.LeaderboardSessionToken = "";
            save.LeaderboardNameSent = false;
            save.RankedSubmittedScore = 0;
            _saveNow();
        }

        // --- Web requests ---

        private void Send(string method, string url, string json, Action<long, string> done)
        {
            var request = new UnityWebRequest(url, method)
            {
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = TimeoutSeconds
            };
            if (json != null)
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                request.SetRequestHeader("Content-Type", "application/json");
            }
            request.SetRequestHeader("ProjectId", _projectId);
            if (_idToken != null) request.SetRequestHeader("Authorization", $"Bearer {_idToken}");

            request.SendWebRequest().completed += _ =>
            {
                // A timeout can leave a status code behind, so check the result as well.
                bool answered = request.result is UnityWebRequest.Result.Success or UnityWebRequest.Result.ProtocolError;
                long status = answered ? request.responseCode : 0;
                string body = request.downloadHandler.text;
                request.Dispose();
                if (status == 401) _idToken = null;
                if (!IsOk(status) && status != 404)
                    TelemetryService.TrackEvent("leaderboard_request_failed", $"{method} status={status}");
                done(status, body);
            };
        }

        private static bool IsOk(long status) => status is >= 200 and < 300;

        private static T Parse<T>(string json) where T : class
        {
            try
            {
                return JsonUtility.FromJson<T>(json);
            }
            catch (ArgumentException e)
            {
                TelemetryService.LogException("UnityLeaderboardBackend.Parse", e);
                return null;
            }
        }

        private LeaderboardPage ToPage(ScoreResponse[] top, ScoreResponse mine)
        {
            var page = new LeaderboardPage();
            int firstRank = top.Length > 0 ? top[0].rank : 0; // the service counts from zero, players from one
            foreach (var row in top)
                if (row.score > 0) page.Top.Add(ToEntry(row, firstRank)); // zero marks a deleted score
            if (mine != null && mine.score > 0) page.Mine = ToEntry(mine, firstRank);
            return page;
        }

        private LeaderboardEntry ToEntry(ScoreResponse row, int firstRank)
        {
            // Unity appends "#12345" to every name.
            string name = row.playerName ?? "";
            int suffix = name.LastIndexOf('#');
            return new LeaderboardEntry
            {
                Rank = row.rank - firstRank + 1,
                Name = CatNickname.Display(suffix > 0 ? name.Substring(0, suffix) : name),
                Score = (int)Math.Min(int.MaxValue, row.score),
                IsMe = row.playerId == _playerId
            };
        }

#pragma warning disable 0649 // filled by JsonUtility
        [Serializable]
        private class SessionRequest
        {
            public string sessionToken;
        }

        [Serializable]
        private class SignInResponse
        {
            public int expiresIn;
            public string idToken;
            public string sessionToken;
            public string userId;
        }

        [Serializable]
        private class ScoresResponse
        {
            public ScoreResponse[] results;
        }

        [Serializable]
        private class ScoreResponse
        {
            public string playerId;
            public string playerName;
            public int rank;
            public double score;
        }
#pragma warning restore 0649
    }
}
