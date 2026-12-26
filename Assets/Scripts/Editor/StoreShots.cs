#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    /// <summary>Temporary: plays the real game with a simple bot and saves pictures for the store pages.</summary>
    public static class StoreShots
    {
        const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
        const int HiddenTier = 4; // shows a third-party logo, so it stays out of the store pictures

        class SampleBoard : ILeaderboardBackend
        {
            public void Submit(string n, int s, Action<bool> d) => d(true);
            public void DeletePlayer(Action<bool> d) => d(true);
            public void Fetch(int c, Action<LeaderboardPage> d)
            {
                var p = new LeaderboardPage();
                string[] n = { "MightyWhiskers42", "CosmicNoodle17", "SneakyBiscuit88", "GoldenPounce31", "FuzzyWaffle64", "RoyalMittens12", "SpeedyPickle55", "LuckyMochi23", "SleepyTabby90", "JollyPebble71" };
                int[] s = { 24860, 22730, 20610, 18940, 17280, 15900, 14350, 12480, 11720, 10560 };
                for (int i = 0; i < 10; i++) p.Top.Add(new LeaderboardEntry { Rank = i + 1, Name = n[i], Score = s[i], IsMe = i == 7 });
                p.Mine = p.Top[7];
                d(p);
            }
        }

        static IEnumerator _run;
        static double _until, _deadline;
        static int _untilFrame;
        static GameUI ui; static GameManager gm; static CatMergeGame mg; static Camera cam;

        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
            _until = EditorApplication.timeSinceStartup + 8;
            _deadline = EditorApplication.timeSinceStartup + 1500;
        }

        // Steps yield a float for real seconds or an int for game frames.
        static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup < _until || Time.frameCount < _untilFrame) return;
            try
            {
                if (EditorApplication.timeSinceStartup > _deadline) { Debug.Log("[Shot] TIME IS UP"); EditorApplication.Exit(0); return; }
                _run ??= Steps();
                if (Advance(_run)) return;
                EditorApplication.update -= Tick;
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(3); }
        }

        static readonly Stack<IEnumerator> Nested = new();
        static bool Advance(IEnumerator root)
        {
            if (Nested.Count == 0) Nested.Push(root);
            while (Nested.Count > 0)
            {
                var top = Nested.Peek();
                if (!top.MoveNext()) { Nested.Pop(); continue; }
                if (top.Current is IEnumerator inner) { Nested.Push(inner); continue; }
                if (top.Current is float f) { _until = EditorApplication.timeSinceStartup + f; _untilFrame = Time.frameCount + 4; }
                else _untilFrame = Time.frameCount + (int)top.Current;
                return true;
            }
            return false;
        }

        static FieldInfo Field(object o, string n) => o.GetType().GetField(n, F);
        static object Get(object o, string n) => Field(o, n).GetValue(o);
        static void Set(object o, string n, object v) => Field(o, n).SetValue(o, v);
        static object Call(object o, string n, params object[] a) => o.GetType().GetMethod(n, F).Invoke(o, a);
        static List<CatOrb> Orbs => ((List<CatOrb>)Get(mg, "_orbs")).Where(o => o != null && !o.IsMerged).ToList();

        static void Size(int w, int h)
        {
            var old = cam.targetTexture;
            cam.targetTexture = new RenderTexture(w, h, 24) { antiAliasing = 1 };
            if (old != null) old.Release();
            float ortho = Mathf.Clamp(4.25f / ((float)w / h), 6.6f, 9.2f);
            cam.GetComponent<CameraJuice>().SetBaseOrthoSize(ortho);
            cam.orthographicSize = ortho;
            var bg = GameObject.Find("CozyWorldBackdrop");
            Vector2 size = bg.GetComponent<SpriteRenderer>().sprite.bounds.size;
            float worldH = ortho * 2.15f, s = Mathf.Max(worldH * Mathf.Max(0.6f, (float)w / h) / size.x, worldH / size.y);
            bg.transform.localScale = new Vector3(s, s, 1);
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
            cam.cullingMask = -1;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            if (gm.State == GameState.Playing) cam.cullingMask = 0; // no graphics card here, so draw only the pictures
            var rt = cam.targetTexture; RenderTexture.active = rt;
            var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply(); RenderTexture.active = null;
            Directory.CreateDirectory("shots");
            File.WriteAllBytes($"shots/{name}.jpg", t.EncodeToJPG(95));
            UnityEngine.Object.Destroy(t);
            Debug.Log($"[Shot] {name} score={gm.Score} tier={mg.HighestTierReached}");
        }

        static void Language(AppLanguage language)
        {
            if (Localization.Current != language) Localization.Current = language;
            Hook();
        }

        /// <summary>Freezes the running game and takes the same moment in both languages.</summary>
        static IEnumerator GameShot(string name)
        {
            Time.timeScale = 0f;
            var d = SaveService.Data;
            int highest = d.HighestUnlockedTier, mask = d.UnlockedMemeMask;
            d.HighestUnlockedTier = HiddenTier - 1;
            d.UnlockedMemeMask = ((1 << (mg.HighestTierReached + 1)) - 1) & ~(1 << HiddenTier);
            foreach (var language in new[] { AppLanguage.Russian, AppLanguage.English })
            {
                Language(language);
                Call(ui, "HandleNextCatChanged", mg.QueuedTier);
                Call(ui, "RefreshCatChain");
                if (mg.RemoveModeActive) gm.ShowToast(Localization.RemoveHint);
                yield return 0.7f;
                Shot($"{name}_{(language == AppLanguage.English ? "en" : "ru")}");
            }
            d.HighestUnlockedTier = highest; d.UnlockedMemeMask = mask;
            Time.timeScale = 1f;
        }

        static float ChooseX(bool careless)
        {
            int tier = (int)Get(mg, "_currentTier");
            float r = CatCatalog.MergeTierRadii[tier], half = (float)Get(mg, "_jarHalfWidth") - r, floor = (float)Get(mg, "_floorY");
            if (careless) return UnityEngine.Random.Range(-half, half);
            var orbs = Orbs;
            float bestX = 0f, best = float.MinValue;
            for (int i = 0; i <= 60; i++)
            {
                float x = Mathf.Lerp(-half, half, i / 60f), y = floor + r;
                CatOrb hit = null;
                foreach (var o in orbs)
                {
                    float dx = x - o.transform.position.x, reach = r + o.Radius;
                    if (Mathf.Abs(dx) >= reach) continue;
                    float top = o.transform.position.y + Mathf.Sqrt(reach * reach - dx * dx);
                    if (top > y) { y = top; hit = o; }
                }
                float value = -(y - floor) * 1.2f - x * 0.05f;
                if (hit != null)
                {
                    if (hit.Tier == tier) value += 30f - Mathf.Abs(x - hit.transform.position.x);
                    else if (hit.Tier < tier) value -= 5f;
                    else value += 3f - (hit.Tier - tier);
                }
                if (value > best) { best = value; bestX = x; }
            }
            return bestX;
        }

        static IEnumerator Play(string device, int seed, int calmMax, int mergeMax, int dangerMax, int carelessFrom)
        {
            UnityEngine.Random.InitState(seed);
            SaveService.Data.SecondChances = 0;
            gm.StartGame();
            yield return 5;
            cam.cullingMask = 0;
            int calm = 0, merge = 0, danger = 0, lastCalm = -99;
            for (int drop = 0; drop < 260 && (calm < calmMax || merge < mergeMax || danger < dangerMax) && gm.State == GameState.Playing; drop++)
            {
                if (gm.IsPaused) gm.SetPaused(false);
                if (!(bool)Get(mg, "_active")) { yield return 20; continue; }
                Set(mg, "_aimX", ChooseX(drop > carelessFrom && drop % 4 != 0));
                yield return 2;
                var orbs = Orbs;
                float rough = orbs.Where(o => o.Age > 1f).Select(o => o.transform.position.y + o.Radius).DefaultIfEmpty(-99f).Max();
                if (danger < dangerMax && drop > carelessFrom && mg.DangerWorldY - 0.48f - rough < 1.4f && orbs.Any(o => o.Tier == HiddenTier))
                {
                    // Like the Remove skill, without spending charges.
                    foreach (var o in orbs.Where(o => o.Tier == HiddenTier)) { o.MarkMerged(); ((List<CatOrb>)Get(mg, "_orbs")).Remove(o); UnityEngine.Object.Destroy(o.gameObject); }
                    yield return 45;
                    orbs = Orbs;
                }
                bool clean = orbs.All(o => o.Tier != HiddenTier) && orbs.Count > 0;
                int top = orbs.Count > 0 ? orbs.Max(o => o.Tier) : 0;
                float height = orbs.Where(o => o.Age > 1f).Select(o => o.transform.position.y + o.Radius).DefaultIfEmpty(-99f).Max();
                float line = mg.DangerWorldY - 0.48f;
                if (clean && calm < calmMax && top >= 5 && orbs.Count >= 8 && drop - lastCalm > 12)
                {
                    lastCalm = drop;
                    yield return GameShot($"{device}_calm{seed}_{++calm}");
                    if (calm == 2)
                    {
                        mg.SetRemoveMode(true); yield return 2;
                        yield return GameShot($"{device}_remove{seed}");
                        mg.SetRemoveMode(false); yield return 2;
                    }
                }
                else if (clean && danger < dangerMax && top >= 5 && line - height < 2.6f && line - height > -0.1f)
                    yield return GameShot($"{device}_danger{seed}_{++danger}");
                if (drop % 20 == 0) Debug.Log($"[Shot] drop {drop} score={gm.Score} cats={orbs.Count} top={top} room={line - height:F1}");

                int before = gm.Score;
                Call(mg, "DropCurrentCat");
                for (int f = 0; f < 38; f++)
                {
                    yield return 1;
                    int gained = gm.Score - before;
                    before = gm.Score;
                    if (gained < CatCatalog.MergePoints(5) || merge >= mergeMax) continue;
                    yield return 6;
                    if (Orbs.All(o => o.Tier != HiddenTier)) yield return GameShot($"{device}_merge{seed}_{++merge}");
                }
            }
            Debug.Log($"[Shot] SESSION {device} {seed} score={gm.Score} calm={calm} merge={merge} danger={danger}");
        }

        static readonly string[] Prices = { "$0.99", "$0.99", "$1.99", "$2.99" };

        static IEnumerator Screens(string device)
        {
            var d = SaveService.Data;
            d.HighestUnlockedTier = 5; d.UnlockedMemeMask = 63; d.BestEndlessScore = 12480; d.SecondChances = 2; d.PawCoins = 14;
            foreach (var language in new[] { AppLanguage.Russian, AppLanguage.English })
            {
                string l = language == AppLanguage.English ? "en" : "ru";
                gm.OpenMainMenu();
                Language(language);
                yield return 1.2f;
                Set(ui, "_menuLine", 1); Call(ui, "RefreshPortraits"); yield return 0.5f;
                Shot($"{device}_menu_{l}");
                Call(ui, "OpenLeaderboard"); yield return 1.5f; Shot($"{device}_leaderboard_{l}");
                ((GameObject)Get(ui, "_leaderboardPopup")).SetActive(false);
                Call(ui, "OpenCompanionPopup"); Call(ui, "BrowseCompanion", 2); yield return 1.5f; Shot($"{device}_kittens_{l}");
                ((GameObject)Get(ui, "_companionPopup")).SetActive(false);
                Call(ui, "OpenShop"); yield return 1.5f;
                // No store is connected here, so show the prices set in App Store Connect and Google Play.
                Set(Get(ui, "_store"), "<Status>k__BackingField", BoostStoreStatus.Ready);
                Call(ui, "RefreshShop");
                var buttons = (Button[])Get(ui, "_shopBuyButtons"); var texts = (Text[])Get(ui, "_shopPriceTexts");
                Debug.Log("[Shot] packs " + string.Join(",", BoostCatalog.Packs.Select(p => p.ProductId)) + " shown " + string.Join(",", texts.Select(t => t.text)));
                for (int i = 0; i < texts.Length; i++)
                    typeof(GameUI).GetMethod("SetButton", F).Invoke(null, new object[] { buttons[i], texts[i], Enum.Parse(typeof(GameUI).GetNestedType("ButtonStyle", F), "Primary"), true, Prices[i] });
                yield return 0.5f; Shot($"{device}_shop_{l}");
                ((GameObject)Get(ui, "_shopPopup")).SetActive(false);
            }
        }

        static IEnumerator Steps()
        {
            ui = UnityEngine.Object.FindAnyObjectByType<GameUI>(); gm = GameManager.Instance; mg = UnityEngine.Object.FindAnyObjectByType<CatMergeGame>(); cam = Camera.main;
            Time.captureDeltaTime = 1f / 50f;
            PlayerPrefs.SetString("CatMerge_SaveV6", "{\"SchemaVersion\":8,\"BestEndlessScore\":12480,\"PawCoins\":14,\"RemoveCharges\":3,\"CompanionLevels\":[2,0,0,3,3,0,0,0,0,0,0],\"BoughtRemoves\":0,\"BoughtShakes\":1,\"HighestUnlockedTier\":5,\"UnlockedMemeMask\":63,\"OnboardingCompleted\":true,\"LeaderboardJoined\":true,\"LeaderboardName\":\"LuckyMochi23\",\"Language\":\"en\"}");
            SaveService.Load(); SaveService.MarkDirty(); SaveService.FlushImmediate();
            gm.BindLeaderboard(new LeaderboardService(new SampleBoard(), () => SaveService.Data, () => { }));
            Localization.Current = AppLanguage.Russian; // rebuilds the interface with the leaderboard
            foreach (var (device, w, h) in new[] { ("phone", 1320, 2640), ("ipad", 2064, 2752) })
            {
                Size(w, h); yield return 1f;
                if (device == "ipad")
                {
                    yield return Screens(device);
                    yield return Play(device, 7, 3, 3, 0, 999);
                    gm.OpenMainMenu(); cam.cullingMask = -1; yield return 1f;
                }
                SaveService.Data.BestEndlessScore = 12480;
                yield return Play(device, 21, 0, 0, 4, 60);
                if (gm.State == GameState.Playing) gm.TriggerGameOver();
                cam.cullingMask = -1;
                SaveService.Data.BestEndlessScore = gm.Score;
                Language(AppLanguage.Russian); yield return 1.5f; Shot($"{device}_over_ru");
                Language(AppLanguage.English); yield return 1.5f; Shot($"{device}_over_en");
                SaveService.Data.BestEndlessScore = 12480;
                gm.OpenMainMenu(); yield return 1f;
            }
        }
    }
}
#endif
