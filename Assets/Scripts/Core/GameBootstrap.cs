using SatisfyRings.CatMerge;
using SatisfyRings.UI;
using UnityEngine;

namespace SatisfyRings.Core
{
    /// <summary>
    /// Auto-bootstraps the Cat Merge game with cozy illustrated world backdrop.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        /// <summary>
        /// Null hides the leaderboard: the project is not linked in Project Settings > Services.
        /// </summary>
        private static ILeaderboardBackend CreateLeaderboardBackend()
        {
            string projectId = Application.cloudProjectId;
            return string.IsNullOrEmpty(projectId)
                ? null
                : new UnityLeaderboardBackend(projectId, () => SaveService.Data, SaveService.SaveNow);
        }

        /// <summary>Null hides the achievements button.</summary>
        private static IPlatformGamesBackend CreatePlatformGamesBackend()
        {
#if UNITY_IOS && !UNITY_EDITOR
            return new GameCenterBackend();
#elif UNITY_ANDROID && !UNITY_EDITOR
            return PlayGamesBackend.TryCreate();
#else
            return null;
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ProceduralSprites.ResetCache();
            GameManager.ResetStatic();
            SaveService.ResetStatic();
            ProceduralAudio.ResetStatic();
            CameraJuice.ResetStatic();
            CatOrb.ResetIds();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (GameManager.Instance != null)
                return;

            var root = new GameObject("CatMergeBootstrap");
            root.AddComponent<GameBootstrap>();
        }

        private void Awake()
        {
            if (GameManager.Instance != null)
            {
                Destroy(gameObject);
                return;
            }

            Application.targetFrameRate = 120;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Physics2D.gravity = new Vector2(0f, -10.5f);

            SaveService.Load();
            TelemetryService.Initialize();

            Camera cam = SetupCamera();
            BuildWorldBackdrop(cam);

            var gm = new GameObject("GameManager").AddComponent<GameManager>();
            gm.BindLeaderboard(new LeaderboardService(CreateLeaderboardBackend(), () => SaveService.Data, SaveService.MarkDirty, SaveService.SaveNow));
            gm.BindPlatformGames(new PlatformGamesService(CreatePlatformGamesBackend(), () => SaveService.Data, () => gm.Leaderboard.MaySharePlatformScore));
            var audio = new GameObject("ProceduralAudio").AddComponent<ProceduralAudio>();
            audio.Muted = SaveService.Data.Muted;
            audio.MusicEnabled = SaveService.Data.MusicEnabled;
            var mergeGame = new GameObject("CatMergeGame").AddComponent<CatMergeGame>();
            var ui = new GameObject("GameUI").AddComponent<GameUI>();

            var store = new GameObject("BoostStore").AddComponent<BoostStore>();
            store.Bind(gm);

            ui.Bind(gm, mergeGame, store);
            gm.OpenMainMenu();
        }

        private static Camera SetupCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                cam = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }

            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.231f, 0.627f, 0.816f, 1f); // bottom of the background, #3BA0D0
            cam.transform.position = new Vector3(0f, 0f, -10f);

            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            // Keep the jar at a consistent fraction of screen width across tall/wide phones.
            float ortho = Mathf.Clamp(4.25f / Mathf.Max(0.35f, aspect), 6.6f, 9.2f);
            cam.orthographicSize = ortho;

            var juice = cam.GetComponent<CameraJuice>();
            if (juice == null)
                juice = cam.gameObject.AddComponent<CameraJuice>();
            juice.SetBaseOrthoSize(ortho);
            return cam;
        }

        private static void SetupStudio3DLighting()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.76f, 0.72f, 0.74f, 1f);

            if (FindAnyObjectByType<Light>() != null) return;

            var lightObj = new GameObject("StudioKeyLight");
            var light = lightObj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1.00f, 0.96f, 0.88f, 1f);
            light.intensity = 1.15f;
            lightObj.transform.rotation = Quaternion.Euler(34f, -32f, 0f);
        }

        private static void BuildWorldBackdrop(Camera cam)
        {
            Sprite bgSprite = ProceduralSprites.CozyBackground;
            if (bgSprite == null || cam == null) return;

            var bgObj = new GameObject("CozyWorldBackdrop");
            var sr = bgObj.AddComponent<SpriteRenderer>();
            sr.sprite = bgSprite;
            sr.sortingOrder = -20;

            float worldH = cam.orthographicSize * 2.15f;
            float worldW = worldH * Mathf.Max(0.6f, (float)Screen.width / Mathf.Max(1, Screen.height));
            Vector2 spriteSize = bgSprite.bounds.size;
            float scale = Mathf.Max(worldW / spriteSize.x, worldH / spriteSize.y);
            bgObj.transform.localScale = new Vector3(scale, scale, 1f);
            bgObj.transform.position = new Vector3(0f, 0f, 5f);
        }
    }
}
