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
            PlayerPrefs.SetString("CatMerge_SaveV6", "{\"SchemaVersion\":7,\"BestEndlessScore\":12480,\"PawCoins\":14,\"RemoveCharges\":3,\"LevelStars\":[3,3,3,2,1,0,0,0,0,0,0,0],\"LevelBestScore\":[90,80,70,0,0,0,0,0,0,0,0,0],\"CompanionLevels\":[1,0,0,3,0,0,0,0,0,0,0],\"BoughtRemoves\":5,\"BoughtShakes\":4,\"SecondChances\":2,\"HighestUnlockedTier\":6,\"Language\":\"en\"}");
            SaveService.Load(); SaveService.MarkDirty(); SaveService.FlushImmediate();
            Debug.Log("[Shot] MIGRATED " + PlayerPrefs.GetString("CatMerge_SaveV6"));
            gm.BindLeaderboard(new LeaderboardService(new Fake(), () => SaveService.Data, () => { }));
            Localization.Current = AppLanguage.English;
            Size(1080, 2160); yield return 1f;
            gm.OpenMainMenu(); yield return 0.6f; Shot("02_menu");
            Call(ui, "OpenShop"); yield return 1.2f; Shot("06_shop");
            int paws = gm.PawCoins, rem = gm.RemoveCharges; ((Button)Get(ui, "_shopPawButton")).onClick.Invoke(); yield return 0.3f;
            Debug.Log($"[Shot] BUY paws {paws}->{gm.PawCoins} removes {rem}->{gm.RemoveCharges} label={((Text[])Get(ui, "_shopOwned"))[3].text}");
            ((GameObject)Get(ui, "_shopPopup")).SetActive(false);
            gm.StartGame(); yield return 0.5f; gm.SetPaused(false); yield return 0.5f; Shot("10_game_first");
            for (int i = 0; i < 45 && gm.State == GameState.Playing; i++)
            {
                if (gm.SecondChanceOffered) mg.DeclineSecondChance();
                if (gm.IsPaused) gm.SetPaused(false);
                mg.GetType().GetField("_aimX", F).SetValue(mg, -3f + i * 2.3f % 6f); yield return 0.1f;
                Call(mg, "DropCurrentCat"); yield return 0.55f;
            }
            Debug.Log($"[Shot] PLAYED score={gm.Score} tier={mg.HighestTierReached}"); Shot("11_game");
            gm.SetPaused(true); yield return 0.6f; Shot("13_pause"); gm.StartGame(); yield return 0.5f; gm.SetPaused(false);
            Debug.Log($"[Shot] RESTARTED score={gm.Score} shakes={gm.ShakeCharges}");
            gm.GrantSupernovaBonus(3480); gm.TriggerGameOver(); yield return 0.6f; Debug.Log($"[Shot] OVER paws={gm.PawCoins}"); Shot("15_gameover");
            gm.OpenMainMenu(); Localization.Current = AppLanguage.Russian; Size(1080, 1920); yield return 1f;
            gm.OpenMainMenu(); yield return 0.6f; Shot("20_ru_menu");
            Call(ui, "OpenShop"); yield return 0.6f;
            var st = (Text)Get(ui, "_shopStatusText"); st.text = Localization.StoreStatus(BoostStoreStatus.Unavailable); st.gameObject.SetActive(true); Call(ui, "FitPopup", Get(ui, "_shopBody"), 1240f); yield return 0.3f; Shot("22_ru_shop");
            Localization.Current = AppLanguage.German; yield return 0.8f; Call(ui, "OpenShop"); yield return 0.6f; Shot("23_de_shop");
        }
    }
}
#endif
