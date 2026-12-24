using System;
using System.Collections.Generic;
using UnityEngine;

namespace SatisfyRings.Core
{
    public enum GameState
    {
        MainMenu,
        Playing,
        LevelComplete,
        GameOver
    }

    /// <summary>
    /// Coordinates game flow, levels/stars, paw-coin economy, skill charges, pause and lifecycle.
    /// Persistence is delegated to SaveService (versioned JSON + debounced flush).
    /// </summary>
#if UNITY_6000_4_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public static void ResetStatic() => Instance = null;

        public GameState State { get; private set; } = GameState.MainMenu;
        public bool IsPaused { get; private set; }
        public int Score { get; private set; }
        public int Combo { get; private set; }
        public int CurrentLevelIndex { get; private set; } = -1;
        public bool IsLevelMode => CurrentLevelIndex >= 0;
        public LevelDef CurrentLevel => LevelCatalog.Get(CurrentLevelIndex);

        public int BestScore => SaveService.Data.BestEndlessScore;
        public bool OnboardingCompleted => SaveService.Data.OnboardingCompleted;
        public int ActiveCompanionIndex => CompanionProgress.ActiveIndex(SaveService.Data);
        public int GetCompanionLevel(int index) => CompanionProgress.Level(SaveService.Data, index);
        public CatSkin ActiveCatSkin => CatCatalog.Skins[ActiveCompanionIndex];
        public int PawCoins => SaveService.Data.PawCoins;
        public int RemoveCharges => SaveService.Data.RemoveCharges + SaveService.Data.BoughtRemoves;
        public int ShakeCharges => _freeShakes + SaveService.Data.BoughtShakes;
        public int BoughtShakes => SaveService.Data.BoughtShakes;
        public int SecondChances => SaveService.Data.SecondChances;
        public bool SecondChanceOffered { get; private set; }
        private int _freeShakes;
        private bool _secondChanceSpent;
        public int TotalStars
        {
            get
            {
                int sum = 0;
                var arr = SaveService.Data.LevelStars;
                for (int i = 0; i < arr.Length; i++) sum += arr[i];
                return sum;
            }
        }

        public int GetLevelStars(int index)
        {
            var arr = SaveService.Data.LevelStars;
            if (index < 0 || index >= arr.Length) return 0;
            return arr[index];
        }

        public bool IsLevelUnlocked(int index)
        {
            if (index <= 0) return true;
            if (index >= LevelCatalog.Count) return false;
            return GetLevelStars(index - 1) > 0;
        }

        public bool IsMuted
        {
            get => SaveService.Data.Muted;
            set
            {
                SaveService.Data.Muted = value;
                if (ProceduralAudio.Instance != null)
                    ProceduralAudio.Instance.Muted = value;
                SaveService.MarkDirty();
                SaveService.FlushImmediate();
            }
        }

        public bool MusicEnabled
        {
            get => SaveService.Data.MusicEnabled;
            set
            {
                SaveService.Data.MusicEnabled = value;
                if (ProceduralAudio.Instance != null)
                    ProceduralAudio.Instance.MusicEnabled = value;
                SaveService.MarkDirty();
                SaveService.FlushImmediate();
            }
        }

        public bool HapticsEnabled
        {
            get => SaveService.Data.HapticsEnabled;
            set
            {
                SaveService.Data.HapticsEnabled = value;
                HapticService.Enabled = value;
                SaveService.MarkDirty();
                SaveService.FlushImmediate();
            }
        }

        public event Action<GameState> OnStateChanged;
        public event Action<bool> OnPauseChanged;
        public event Action<int, int> OnScoreChanged;   // score, combo
        public event Action<int> OnNextCatChanged;      // next queued tier index (-1 = heavy mini cat)
        public event Action<string> OnToast;            // non-blocking celebratory toast
        public event Action OnSkillsChanged;            // paw coins / remove / shake charges changed
        public event Action<int, int, int> OnLevelCompleted; // levelIndex, stars, coinsAwarded

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            SaveService.Load();
            HapticService.Enabled = SaveService.Data.HapticsEnabled;
        }

        private void Update()
        {
            SaveService.FlushIfDue(5f);
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                SaveService.FlushImmediate();
                if (State == GameState.Playing && !IsPaused)
                    SetPaused(true);
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                SaveService.FlushImmediate();
                if (State == GameState.Playing && !IsPaused)
                    SetPaused(true);
            }
        }

        private void OnApplicationQuit()
        {
            SaveService.FlushImmediate();
            TelemetryService.Shutdown();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Time.timeScale = 1f;
                Instance = null;
            }
        }

        // --- Navigation & Pause ---

        public void SetPaused(bool paused)
        {
            if (State != GameState.Playing) paused = false;
            if (!paused) SecondChanceOffered = false;
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            OnPauseChanged?.Invoke(IsPaused);
        }

        public void OpenMainMenu()
        {
            SetPaused(false);
            State = GameState.MainMenu;
            SaveService.FlushImmediate();
            OnStateChanged?.Invoke(State);
        }

        public void StartGame()
        {
            CurrentLevelIndex = -1;
            BeginSession();
            TelemetryService.TrackEvent("game_start");
        }

        public void StartLevel(int index)
        {
            if (!IsLevelUnlocked(index)) return;
            CurrentLevelIndex = Mathf.Clamp(index, 0, LevelCatalog.Count - 1);
            BeginSession();
            TelemetryService.TrackEvent("level_start", $"level={CurrentLevelIndex + 1}");
        }

        public void RestartCurrent()
        {
            if (IsLevelMode) StartLevel(CurrentLevelIndex);
            else StartGame();
        }

        private void BeginSession()
        {
            SetPaused(false);
            Score = 0;
            Combo = 0;
            var level = CurrentLevel;
            _secondChanceSpent = false;
            _freeShakes = level != null ? Mathf.Max(0, level.ShakeCharges) : 2;
            State = GameState.Playing;

            OnSkillsChanged?.Invoke();
            OnScoreChanged?.Invoke(Score, Combo);
            OnStateChanged?.Invoke(State);
        }

        public void CompleteOnboarding()
        {
            if (SaveService.Data.OnboardingCompleted) return;
            SaveService.Data.OnboardingCompleted = true;
            SaveService.MarkDirty();
        }

        public bool TrySelectCompanion(int index)
        {
            if (State != GameState.MainMenu || !CompanionProgress.TrySelect(SaveService.Data, index)) return false;
            SaveService.MarkDirty();
            OnSkillsChanged?.Invoke();
            return true;
        }

        public bool TryUpgradeCompanion(int index)
        {
            if (State != GameState.MainMenu || !CompanionProgress.TryUpgrade(SaveService.Data, index)) return false;
            SaveService.MarkDirty();
            OnSkillsChanged?.Invoke();
            return true;
        }

        public void ResetAllProgress()
        {
            SaveService.ResetAll();
            if (ProceduralAudio.Instance != null)
            {
                ProceduralAudio.Instance.Muted = SaveService.Data.Muted;
                ProceduralAudio.Instance.MusicEnabled = SaveService.Data.MusicEnabled;
            }
            HapticService.Enabled = SaveService.Data.HapticsEnabled;
            OnSkillsChanged?.Invoke();
            TelemetryService.TrackEvent("progress_reset");
        }

        // --- Level Result & Skills ---

        public void CompleteLevel(int stars)
        {
            if (State != GameState.Playing || !IsLevelMode) return;
            int idx = CurrentLevelIndex;
            int earnedStars = Mathf.Clamp(stars, 1, 3);
            var data = SaveService.Data;
            int prev = data.LevelStars[idx];
            int bestStars = Mathf.Max(prev, earnedStars);
            int coinsAwarded = Mathf.Max(0, bestStars - prev);
            data.LevelStars[idx] = bestStars;
            data.LevelBestScore[idx] = Mathf.Max(data.LevelBestScore[idx], Score);
            data.PawCoins += coinsAwarded;
            SaveService.MarkDirty();
            SetPaused(false);
            SaveService.FlushImmediate();

            State = GameState.LevelComplete;
            OnSkillsChanged?.Invoke();
            ProceduralAudio.Instance?.PlayVictory();
            HapticService.Trigger(HapticStrength.Success);
            TelemetryService.TrackEvent("level_complete", $"level={idx + 1},stars={bestStars},score={Score}");
            OnStateChanged?.Invoke(State);
            OnLevelCompleted?.Invoke(idx, earnedStars, coinsAwarded);
        }

        public bool TryUseRemoveCharge()
        {
            if (!BoostWallet.TrySpendRemove(SaveService.Data)) return false;
            SaveService.MarkDirty();
            SaveService.FlushImmediate();
            OnSkillsChanged?.Invoke();
            return true;
        }

        public bool TryUseShakeCharge()
        {
            if (_freeShakes > 0)
            {
                _freeShakes--;
            }
            else
            {
                if (!BoostWallet.TrySpendShake(SaveService.Data)) return false;
                SaveService.MarkDirty();
                SaveService.FlushImmediate();
            }
            OnSkillsChanged?.Invoke();
            return true;
        }

        /// <summary>Freezes the game and offers a second chance. At most one can be used per game.</summary>
        public bool TryOfferSecondChance()
        {
            if (State != GameState.Playing || _secondChanceSpent || SecondChances <= 0) return false;
            SecondChanceOffered = true;
            SetPaused(true);
            return true;
        }

        /// <summary>Closes the offer and resumes. Returns true if a second chance was spent.</summary>
        public bool AnswerSecondChance(bool use)
        {
            if (!SecondChanceOffered) return false;
            bool spent = use && BoostWallet.TrySpendSecondChance(SaveService.Data);
            if (spent)
            {
                _secondChanceSpent = true;
                SaveService.MarkDirty();
                SaveService.FlushImmediate();
                OnSkillsChanged?.Invoke();
                TelemetryService.TrackEvent("second_chance_used", $"score={Score}");
            }
            SetPaused(false);
            return spent;
        }

        /// <summary>
        /// Adds a paid order to the wallet. Returns true when the order is safely saved, including when it
        /// had been added earlier, so the caller may confirm it to the store.
        /// </summary>
        public bool DeliverPurchase(string orderId, IReadOnlyList<(string productId, int quantity)> items)
        {
            if (string.IsNullOrEmpty(orderId) || items.Count == 0) return false;
            var data = SaveService.Data;
            if (!BoostWallet.IsProcessed(data, orderId))
            {
                // Every order has one product: the shop never fills a cart with several.
                if (items.Count > 1 || !BoostWallet.TryGrant(data, orderId, BoostCatalog.Find(items[0].productId), items[0].quantity))
                {
                    TelemetryService.TrackEvent("purchase_unknown", items[0].productId);
                    return false;
                }
                TelemetryService.TrackEvent("purchase", $"product={items[0].productId}");
                HapticService.Trigger(HapticStrength.Success);
                OnSkillsChanged?.Invoke();
            }
            SaveService.MarkDirty();
            return SaveService.FlushImmediate();
        }

        public bool BuyRemoveCharge()
        {
            var data = SaveService.Data;
            if (data.PawCoins < SaveService.RemoveCostPawCoins) return false;
            if (data.RemoveCharges >= SaveService.MaxRemoveCharges) return false;
            data.PawCoins -= SaveService.RemoveCostPawCoins;
            data.RemoveCharges++;
            SaveService.MarkDirty();
            SaveService.FlushImmediate();
            OnSkillsChanged?.Invoke();
            HapticService.Trigger(HapticStrength.Success);
            return true;
        }

        // --- Gameplay Events ---

        private void UpdateBestScore()
        {
            if (IsLevelMode || Score <= SaveService.Data.BestEndlessScore) return;
            SaveService.Data.BestEndlessScore = Score;
            SaveService.MarkDirty();
        }

        public void GrantFlatBonus(int bonusScore)
        {
            Score += bonusScore;
            UpdateBestScore();
            OnScoreChanged?.Invoke(Score, Combo);
        }

        public void GrantSupernovaBonus(int bonusScore)
        {
            Combo++;
            Score += bonusScore;
            UpdateBestScore();

            OnScoreChanged?.Invoke(Score, Combo);
            ProceduralAudio.Instance?.PlayVictory();
            HapticService.Trigger(HapticStrength.Success);
            TelemetryService.TrackEvent("supernova_bonus", $"score={bonusScore}");
            OnToast?.Invoke(Localization.SupernovaToast(bonusScore));
        }

        public void NotifyCatMerged(int newTier)
        {
            Combo++;
            // Suika triangular scoring (10, 30, 60, 100, 150, 210, 280, 360, 450, 550)
            int tierPoints = ((newTier * (newTier + 1)) / 2) * 10;
            int mergeScore = tierPoints * Mathf.Min(3, Mathf.Max(1, Combo));
            if (!IsLevelMode)
                mergeScore += CompanionProgress.BonusPoints(mergeScore, GetCompanionLevel(ActiveCompanionIndex));
            Score += mergeScore;
            UpdateBestScore();

            OnScoreChanged?.Invoke(Score, Combo);
        }

        public void ResetCombo()
        {
            if (Combo == 0) return;
            Combo = 0;
            OnScoreChanged?.Invoke(Score, Combo);
        }

        public void NotifyNextCatChanged(int tier)
        {
            OnNextCatChanged?.Invoke(tier);
        }

        public void NotifySkillsChanged() => OnSkillsChanged?.Invoke();

        public void ShowToast(string message) => OnToast?.Invoke(message);

        public void TriggerGameOver()
        {
            if (State != GameState.Playing) return;
            SetPaused(false);
            UpdateBestScore();
            int pawReward = 0;
            if (!IsLevelMode && Score >= 1000)
            {
                pawReward = Score / 1000;
                SaveService.Data.PawCoins += pawReward;
            }
            SaveService.FlushImmediate();

            State = GameState.GameOver;
            ProceduralAudio.Instance?.PlayFail();
            HapticService.Trigger(HapticStrength.Error);
            TelemetryService.TrackEvent("game_over", $"score={Score},level={CurrentLevelIndex + 1}");
            OnSkillsChanged?.Invoke();
            OnStateChanged?.Invoke(State);
        }
    }
}
