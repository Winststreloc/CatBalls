#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using SatisfyRings.CatMerge;
using SatisfyRings.Core;
using SatisfyRings.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SatisfyRings.Editor
{
    public static class UiShots
    {
        const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
        class Fake : ILeaderboardBackend
        {
            public void Submit(string n, int s, Action<bool> d) => d(true);
            public void DeletePlayer(Action<bool> d) => d(true);
            public void Fetch(int c, Action<LeaderboardPage> d)
            {
                var p = new LeaderboardPage();
                string[] n = { "MightyWhiskers42", "CosmicNoodle17", "SneakyBiscuit88", "GoldenPounce31", "FuzzyWaffle64", "RoyalMittens12", "SpeedyPickle55", "LuckyMochi23", "SleepyTabby90", "JollyPebble71" };
                for (int i = 0; i < 10; i++) p.Top.Add(new LeaderboardEntry { Rank = i + 1, Name = n[i], Score = 24860 - i * 2130 });
                p.Mine = new LeaderboardEntry { Rank = 27, Name = "BraveCalico19", Score = 3480, IsMe = true };
                d(p);
            }
        }
        static IEnumerator _run; static double _until;
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
            _until = EditorApplication.timeSinceStartup + 8;
        }
        static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup < _until) return;
            try
            {
                _run ??= Steps();
                if (_run.MoveNext()) { _until = EditorApplication.timeSinceStartup + (_run.Current is float f ? f : 0.4f); return; }
                EditorApplication.update -= Tick;
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(3); }
        }
        static object Get(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
        static object Call(object o, string n, params object[] a) => o.GetType().GetMethod(n, F).Invoke(o, a);
        static GameUI ui; static GameManager gm; static CatMergeGame mg; static Camera cam;

        static void Size(int w, int h)
        {
            if (cam.targetTexture != null) cam.targetTexture.Release();
            cam.targetTexture = new RenderTexture(w, h, 24) { antiAliasing = 1 };
            float ortho = Mathf.Clamp(4.25f / ((float)w / h), 6.6f, 9.2f);
            cam.GetComponent<CameraJuice>().SetBaseOrthoSize(ortho);
            cam.orthographicSize = ortho;
            var bg = GameObject.Find("CozyWorldBackdrop");
            if (bg != null) { float s = Mathf.Max(ortho * 2.15f / 23.4f, ortho * 2.15f * w / h / 10.8f); bg.transform.localScale = new Vector3(s, s, 1); }
            Hook();
        }
        static void Hook()
        {
            var c = (Canvas)Get(ui, "_canvas");
            c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 5; c.sortingOrder = 100;
        }
        static void Shot(string name)
        {
            Hook();
            Canvas.ForceUpdateCanvases();
            cam.Render();
            var rt = cam.targetTexture; RenderTexture.active = rt;
            var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply(); RenderTexture.active = null;
            Directory.CreateDirectory("shots");
            File.WriteAllBytes($"shots/{name}.jpg", t.EncodeToJPG(88));
            Debug.Log("[Shot] " + name);
        }
        static IEnumerator Steps()
        {
            ui = UnityEngine.Object.FindAnyObjectByType<GameUI>(); gm = GameManager.Instance; mg = UnityEngine.Object.FindAnyObjectByType<CatMergeGame>(); cam = Camera.main;
            SaveService.ResetAll();
            SaveService.Data.LeaderboardJoined = false; SaveService.Data.OnboardingCompleted = false;
            gm.BindLeaderboard(new LeaderboardService(new Fake(), () => SaveService.Data, () => { }));
            Localization.Current = AppLanguage.English;
            Size(1080, 2160); yield return 1f;
            gm.OpenMainMenu(); yield return 0.6f; Shot("01_menu_new");
            Call(ui, "OpenLeaderboard"); yield return 0.6f; Shot("01b_join"); ((GameObject)Get(ui, "_leaderboardPopup")).SetActive(false);
            var d = SaveService.Data; d.LeaderboardJoined = true; d.LeaderboardName = "BraveCalico19"; d.BestEndlessScore = 12480; d.RankedBestScore = 100; d.PawCoins = 14;
            for (int i = 0; i < 5; i++) d.LevelStars[i] = 1 + (i * 2 + 1) % 3; d.SecondChances = 2; d.RemoveCharges = 3;
            gm.UnlockMemeTier(6); for (int i = 1; i < 7; i++) gm.UnlockMemeTier(i);
            gm.OpenMainMenu(); yield return 0.6f; Shot("02_menu");
            Call(ui, "OpenSettings"); yield return 0.6f; Shot("03_settings"); 
            ((GameObject)Get(ui, "_resetConfirmPopup")).SetActive(true); yield return 0.6f; Shot("04_reset");
            ((GameObject)Get(ui, "_resetConfirmPopup")).SetActive(false); ((GameObject)Get(ui, "_settingsPopup")).SetActive(false);
            Call(ui, "OpenLeaderboard"); yield return 0.6f; Shot("05_leaderboard"); ((GameObject)Get(ui, "_leaderboardPopup")).SetActive(false);
            Call(ui, "OpenShop"); yield return 1.2f; Shot("06_shop"); ((GameObject)Get(ui, "_shopPopup")).SetActive(false);
            Call(ui, "OpenCompanionPopup"); yield return 0.6f; Shot("07_kittens"); ((GameObject)Get(ui, "_companionPopup")).SetActive(false);
            Call(ui, "ShowCatInfo", 5); yield return 0.6f; Shot("08_cat"); ((GameObject)Get(ui, "_catInfoPopup")).SetActive(false);
            Call(ui, "OpenLevelSelect"); yield return 0.6f; Shot("09_levels"); Call(ui, "CloseLevelSelect");
            gm.StartGame(); yield return 0.5f; gm.SetPaused(false); yield return 0.5f; Shot("10_game_first");
            gm.CompleteOnboarding();
            float fy = (float)Get(mg, "_floorY");
            int[] tiers = { 6, 5, 4, 3, 2, 5, 1, 0, 3, 4, 2, 1, 0 };
            float[] xs = { -2.6f, 0f, 2f, 3.4f, -0.9f, 2.4f, 1.1f, -3.4f, -1.4f, 0.4f, 3.1f, -2.2f, 1.6f };
            for (int i = 0; i < tiers.Length; i++) { Call(mg, "SpawnPhysicalCat", tiers[i], new Vector3(xs[i], fy + 2.2f + i * 0.45f, 0), false); if (gm.IsPaused) gm.SetPaused(false); yield return 0.25f; }
            for (int i = 0; i < 8; i++) { if (gm.IsPaused) gm.SetPaused(false); yield return 0.3f; }
            mg.GetType().GetField("_highestTierReached", F).SetValue(mg, 6);
            gm.GrantFlatBonus(3480); yield return 0.3f; Shot("11_game");
            mg.ToggleRemoveMode(); yield return 0.5f; Shot("12_remove_mode"); mg.SetRemoveMode(false);
            gm.SetPaused(true); yield return 0.6f; Shot("13_pause");
            gm.SetPaused(false); gm.TryOfferSecondChance(); yield return 0.6f; Shot("14_second_chance");
            gm.AnswerSecondChance(false); gm.TriggerGameOver(); yield return 0.6f; Shot("15_gameover");
            gm.RestartCurrent(); yield return 0.3f; if (gm.IsPaused) gm.SetPaused(false); gm.GrantFlatBonus(15210); yield return 0.3f; gm.TriggerGameOver(); yield return 0.6f; Shot("16_record");
            gm.StartLevel(4); yield return 0.6f; if (gm.IsPaused) gm.SetPaused(false); yield return 0.6f; Shot("17_level");
            gm.GrantFlatBonus(240); gm.CompleteLevel(2); yield return 0.6f; Shot("18_level_done");
            // Russian and German, short 16:9 screen
            gm.OpenMainMenu(); Localization.Current = AppLanguage.Russian; Size(1080, 1920); yield return 1f;
            gm.OpenMainMenu(); yield return 0.6f; Shot("20_ru_menu");
            Call(ui, "OpenSettings"); yield return 0.6f; Shot("21_ru_settings"); ((GameObject)Get(ui, "_settingsPopup")).SetActive(false);
            Call(ui, "OpenShop"); yield return 0.6f; Shot("22_ru_shop"); ((GameObject)Get(ui, "_shopPopup")).SetActive(false);
            Call(ui, "OpenLevelSelect"); yield return 0.6f; Shot("23_ru_levels"); Call(ui, "CloseLevelSelect");
            gm.StartGame(); yield return 0.5f; if (gm.IsPaused) gm.SetPaused(false); yield return 0.5f; Shot("24_ru_game"); gm.SetPaused(true); yield return 0.6f; Shot("25_ru_pause");
            gm.TriggerGameOver(); yield return 0.6f; Shot("26_ru_over");
            gm.OpenMainMenu(); Localization.Current = AppLanguage.French; yield return 0.8f; gm.StartGame(); yield return 0.4f; gm.SetPaused(true); yield return 0.6f; Shot("27_fr_pause");
            gm.OpenMainMenu(); Localization.Current = AppLanguage.German; yield return 0.8f; Call(ui, "OpenCompanionPopup"); yield return 0.6f; Shot("28_de_kittens");
        }
    }
}
#endif
