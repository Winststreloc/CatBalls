using System.Collections;
using System.Collections.Generic;
using SatisfyRings.Core;
using SatisfyRings.Presentation;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SatisfyRings.CatMerge
{
    /// <summary>
    /// Cozy Cat Drop-Merge gameplay: endless mode plus tutorial levels with goals,
    /// limited drops, special flasks (narrow neck, tilted, divided, swaying),
    /// heavy mini cats, removal skill and shake skill.
    /// </summary>
    public class CatMergeGame : MonoBehaviour
    {
        public const float TopHudCanvasHeight = 236f;
        public const float BottomPanelCanvasHeight = 352f;

        private const float BaseFloorY = -5.45f;
        private const float BaseJarHalfWidth = 4.05f;
        private const float BaseJarHeight = 10.30f;
        private const float BaseSpawnY = 4.85f;
        private const float MascotY = 6.80f;
        private const float OverflowGraceSeconds = 1.7f;
        private const float GravityScale = 1.40f;
        private const float HeavyGravityScale = 2.25f;
        private const float HeavyRadius = 0.25f;
        private const float BaseDropCooldown = 0.48f;
        private const float OutOfDropsGrace = 2.6f;
        private const float NeckHalfWidth = 1.15f;
        private const int AimDotCount = 22;
        private const float TiltAngle = 17f;
        private const float WallThickness = 0.26f;
        private const float WallGlowWidth = 0.30f;

        private Transform _arenaRoot;
        private Transform _jarRoot;
        private KittenPuppet _mascot;
        private GameObject _previewOrb;
        private SpriteRenderer _previewSr;
        private SpriteRenderer _previewEarsSr;
        private SpriteRenderer _previewGlowSr;
        private LineRenderer _aimLine;
        private SpriteRenderer[] _aimDots;
        private SpriteRenderer _dangerLineRenderer;
        private Camera _mainCam;
        private Coroutine _explosionRoutine;
        private bool _slowMoActive;
        private float _sessionTime;

        private readonly List<CatOrb> _orbs = new();
        private readonly Queue<(CatOrb a, CatOrb b)> _pendingMerges = new();
        private readonly Stack<MergeSpark> _sparkPool = new();

        private bool _active;
        private bool _aiming;
        private float _aimX;
        private float _dropCooldown;
        private float _dropCooldownMax;
        private int _currentTier;
        private int _queuedTier;
        private int _highestTierReached;

        // Level session state
        private bool _isLevel;
        private LevelDef _level;
        private int _dropsUsed;
        private bool _levelEnded;
        private float _outOfDropsTimer;
        private bool _waitingOutOfDrops;
        private bool _removeMode;
        private Vector3 _overflowCenter;
        private float _jarHalfWidth = BaseJarHalfWidth;
        private float _jarHeight = BaseJarHeight;
        private float _floorY = BaseFloorY;
        private float _spawnY = BaseSpawnY;
        private float _dangerLocalY;
        private float _swayTime;
        private float _spawnClampHalf = 1.75f;

        public float DangerWorldY => _jarRoot != null ? _jarRoot.TransformPoint(new Vector3(0f, _dangerLocalY, 0f)).y : (_floorY + _jarHeight - 0.58f);

        public int HighestTierReached => _highestTierReached;
        public bool IsLevelMode => _isLevel;
        public LevelDef CurrentLevelDef => _level;
        public int DropsUsed => _dropsUsed;
        public int QueuedTier => _queuedTier;
        public int DropsLeft => _isLevel && _level != null ? Mathf.Max(0, _level.MaxDrops - _dropsUsed) : -1;
        public float SessionSeconds => _sessionTime;
        public bool RemoveModeActive => _removeMode;
        public bool CanRemoveNow => _removeMode && _active;

        private void Start()
        {
            _mainCam = Camera.main;
            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChanged += HandleStateChanged;
        }

        private void OnDestroy()
        {
            RestoreTimeScale();
            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
        }

        private void RestoreTimeScale()
        {
            if (_explosionRoutine != null)
            {
                StopCoroutine(_explosionRoutine);
                _explosionRoutine = null;
            }
            if (_slowMoActive)
            {
                _slowMoActive = false;
                Time.fixedDeltaTime = 0.02f;
                if (GameManager.Instance == null || !GameManager.Instance.IsPaused)
                    Time.timeScale = 1f;
            }
        }

        private void HandleStateChanged(GameState state)
        {
            if (state == GameState.Playing)
                StartSession();
            else if (state == GameState.MainMenu || state == GameState.GameOver || state == GameState.LevelComplete)
                Cleanup();
        }

        public void StartSession()
        {
            Cleanup();
            _active = true;

            var gm = GameManager.Instance;
            _dropCooldownMax = BaseDropCooldown;
            _dropCooldown = 0f;
            _aimX = 0f;
            _highestTierReached = 0;
            _dropsUsed = 0;
            _levelEnded = false;
            _waitingOutOfDrops = false;
            _outOfDropsTimer = 0f;
            _removeMode = false;
            _swayTime = 0f;
            _sessionTime = 0f;

            _isLevel = gm.CurrentLevelIndex >= 0;
            _level = _isLevel ? gm.CurrentLevel : null;
            float scale = _level != null ? Mathf.Max(0.7f, _level.JarScale) : 1f;
            if (_mainCam == null) _mainCam = Camera.main;
            float camHalfW = _mainCam != null ? _mainCam.orthographicSize * _mainCam.aspect : BaseJarHalfWidth;
            _jarHalfWidth = Mathf.Max(2.6f, (camHalfW - 0.04f) * scale);

            // Sync Play Zone floor & top spawn directly to SafeArea + HUD heights so there is ZERO dead gap on any phone!
            if (_mainCam != null && _mainCam.pixelWidth > 0 && _mainCam.pixelHeight > 0)
            {
                int viewW = _mainCam.pixelWidth;
                int viewH = _mainCam.pixelHeight;
                Rect safe = _mainCam.targetTexture != null ? new Rect(0f, 0f, viewW, viewH) : Screen.safeArea;
                float pxPerCanvasUnit = viewW / 1080f;
                float floorScreenY = safe.yMin + BottomPanelCanvasHeight * pxPerCanvasUnit;
                float topHudBottomScreenY = safe.yMax - TopHudCanvasHeight * pxPerCanvasUnit;
                _floorY = _mainCam.ScreenToWorldPoint(new Vector3(0f, floorScreenY, 0f)).y;
                float topWorldY = _mainCam.ScreenToWorldPoint(new Vector3(0f, topHudBottomScreenY, 0f)).y;
                _spawnY = topWorldY - 1.50f;
                float availableH = Mathf.Max(6.5f, (_spawnY - 0.04f) - _floorY);
                _jarHeight = availableH * scale;
            }
            else
            {
                _floorY = BaseFloorY;
                _spawnY = BaseSpawnY;
                _jarHeight = BaseJarHeight * scale;
            }
            float jarCenterY = _floorY + _jarHeight * 0.5f;
            FitSpecialJar();
            _spawnClampHalf = _jarHalfWidth - 0.2f;

            _arenaRoot = new GameObject("CatMergeArena").transform;
            _jarRoot = new GameObject("JarRoot").transform;
            _jarRoot.SetParent(_arenaRoot, false);
            _jarRoot.localPosition = new Vector3(0f, jarCenterY, 0f);
            _dangerLocalY = _jarHeight * 0.5f - 0.56f;
            if (_level != null && _level.Jar == JarKind.Tilted)
                _jarRoot.localRotation = Quaternion.Euler(0f, 0f, TiltAngle);

            BuildJar();

            _currentTier = RollNextTier();
            _queuedTier = RollNextTier();
            BuildPreview();

            gm.NotifyNextCatChanged(_queuedTier);
        }

        /// <summary>Shrinks jars with visible walls so the walls stay inside the full-width play zone.</summary>
        private void FitSpecialJar()
        {
            if (_level == null) return;

            if (_level.Jar == JarKind.NarrowNeck)
            {
                _jarHalfWidth -= WallGlowWidth * 0.5f;
            }
            else if (_level.Jar == JarKind.Tilted || _level.Jar == JarKind.Sway)
            {
                float angle = _level.Jar == JarKind.Tilted ? TiltAngle : _level.SwayAngle;
                float wallExtent = (WallThickness + WallGlowWidth) * 0.5f;
                Vector2 half = FitRotatedBox(_jarHalfWidth, _jarHeight * 0.5f, angle);
                _jarHalfWidth = half.x - wallExtent;
                _jarHeight = (half.y - wallExtent) * 2f;
            }
        }

        /// <summary>
        /// Half-size of a box that, rotated by the angle, still fits inside maxHalfW x maxHalfH.
        /// Never wider than tall, so short screens don't get a shallow jar.
        /// </summary>
        public static Vector2 FitRotatedBox(float maxHalfW, float maxHalfH, float angleDeg)
        {
            float rad = Mathf.Abs(angleDeg) * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);
            // Largest box touching both limits: w*cos + h*sin = maxHalfW, w*sin + h*cos = maxHalfH.
            float w = (maxHalfW * cos - maxHalfH * sin) / (cos * cos - sin * sin);
            w = Mathf.Min(w, maxHalfH / (cos + sin));
            return new Vector2(w, (maxHalfH - w * sin) / cos);
        }

        public void Cleanup()
        {
            RestoreTimeScale();
            _active = false;
            _aiming = false;
            _removeMode = false;
            _jarRoot = null;
            _mascot = null;
            _previewOrb = null;
            _previewSr = null;
            _previewEarsSr = null;
            _previewGlowSr = null;
            _aimDots = null;
            _pendingMerges.Clear();
            _orbs.Clear();
            if (_arenaRoot != null)
            {
                Destroy(_arenaRoot.gameObject);
                _arenaRoot = null;
            }
        }

        private void BuildJar()
        {
            float halfW = _jarHalfWidth;
            float h = _jarHeight;
            float halfH = h * 0.5f;
            JarKind kind = _level != null ? _level.Jar : JarKind.Classic;

            if (kind == JarKind.NarrowNeck)
            {
                float bottom = -halfH;
                float shoulderBottom = 0.20f;
                float shoulderTop = 1.45f;
                float neckHalf = NeckHalfWidth;
                float neckTop = halfH + 1.2f;

                // Soft milky glass fill behind the lower chamber
                var fillObj = new GameObject("NarrowGlassFill");
                fillObj.transform.SetParent(_jarRoot, false);
                fillObj.transform.localPosition = new Vector3(0f, (bottom + shoulderBottom) * 0.5f, 0f);
                fillObj.transform.localScale = new Vector3((halfW * 1.92f) / 1.28f, (shoulderBottom - bottom + 0.15f) / 1.28f, 1f);
                var fillSr = fillObj.AddComponent<SpriteRenderer>();
                fillSr.sprite = ProceduralSprites.RoundedRect;
                fillSr.color = new Color(1f, 1f, 1f, 0.3f);
                fillSr.sortingOrder = 0;

                var segs = new List<(Vector2, Vector2)>
                {
                    (new Vector2(-halfW, bottom), new Vector2(halfW, bottom)),
                    (new Vector2(-halfW, bottom), new Vector2(-halfW, shoulderBottom)),
                    (new Vector2(-halfW, shoulderBottom), new Vector2(-neckHalf, shoulderTop)),
                    (new Vector2(-neckHalf, shoulderTop), new Vector2(-neckHalf, neckTop)),
                    (new Vector2(halfW, bottom), new Vector2(halfW, shoulderBottom)),
                    (new Vector2(halfW, shoulderBottom), new Vector2(neckHalf, shoulderTop)),
                    (new Vector2(neckHalf, shoulderTop), new Vector2(neckHalf, neckTop))
                };
                BuildSegments("NarrowWall", segs, 0.22f, true);
                _spawnClampHalf = NeckHalfWidth;
            }
            else
            {
                // Bottom edge of the play zone, flush with the HUD deck
                var floorBar = new GameObject("FloorTrayLine");
                floorBar.transform.SetParent(_jarRoot, false);
                floorBar.transform.localPosition = new Vector3(0f, -halfH - 0.02f, 0f);
                floorBar.transform.localScale = new Vector3((halfW * 2.04f) / 1.28f, 0.045f / 1.28f, 1f);
                var floorSr = floorBar.AddComponent<SpriteRenderer>();
                floorSr.sprite = ProceduralSprites.RoundedRect;
                floorSr.color = new Color(0.09f, 0.07f, 0.12f, 1f);
                floorSr.sortingOrder = 3;

                float wallThick = WallThickness;
                float halfThick = wallThick * 0.5f;
                var segs = new List<(Vector2, Vector2)>
                {
                    (new Vector2(-halfW - halfThick, -halfH - halfThick), new Vector2(halfW + halfThick, -halfH - halfThick)),
                    (new Vector2(-halfW - halfThick, -halfH - halfThick), new Vector2(-halfW - halfThick, halfH + 1.4f)),
                    (new Vector2(halfW + halfThick, -halfH - halfThick), new Vector2(halfW + halfThick, halfH + 1.4f))
                };
                BuildSegments("JarWall", segs, wallThick, false);

                if (kind == JarKind.Tilted || kind == JarKind.Sway)
                {
                    // These walls sit inside the screen, so draw them up to the rim (colliders reach higher).
                    float x = halfW + halfThick;
                    float y = -halfH - halfThick;
                    DrawWall(_jarRoot, new Vector2(-x, y), new Vector2(x, y));
                    DrawWall(_jarRoot, new Vector2(-x, y), new Vector2(-x, halfH));
                    DrawWall(_jarRoot, new Vector2(x, y), new Vector2(x, halfH));
                }

                if (kind == JarKind.Divided)
                {
                    var divider = new List<(Vector2, Vector2)>
                    {
                        (new Vector2(0f, -halfH), new Vector2(0f, -halfH + 1.85f))
                    };
                    BuildSegments("Divider", divider, 0.24f, true);
                }
            }

            // Dashed coral danger line
            var lineObj = new GameObject("DangerLine");
            lineObj.transform.SetParent(_jarRoot, false);
            var dangerSpr = ProceduralSprites.GetUiSprite("danger_line");
            float sprW = dangerSpr != null ? dangerSpr.bounds.size.x : 10.24f;
            lineObj.transform.localPosition = new Vector3(0f, _dangerLocalY - 0.48f, 0f);
            lineObj.transform.localScale = new Vector3((halfW * 2.02f) / Mathf.Max(0.1f, sprW), 0.92f, 1f);
            _dangerLineRenderer = lineObj.AddComponent<SpriteRenderer>();
            _dangerLineRenderer.sprite = dangerSpr;
            _dangerLineRenderer.color = new Color(1f, 1f, 1f, 0.92f);
            _dangerLineRenderer.sortingOrder = 2;
        }

        private void BuildSegments(string prefix, List<(Vector2 a, Vector2 b)> segments, float thickness, bool draw)
        {
            for (int i = 0; i < segments.Count; i++)
            {
                var (a, b) = segments[i];
                Vector2 mid = (a + b) * 0.5f;
                Vector2 d = b - a;
                float len = d.magnitude;
                float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;

                var wall = new GameObject($"{prefix}_{i}");
                wall.transform.SetParent(_jarRoot, false);
                wall.transform.localPosition = mid;
                wall.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
                var col = wall.AddComponent<BoxCollider2D>();
                col.size = new Vector2(len + thickness * 0.6f, thickness);
                col.sharedMaterial = CatOrb.SharedMaterial;

                if (draw)
                    DrawWall(wall.transform, new Vector2(-len * 0.5f, 0f), new Vector2(len * 0.5f, 0f));
            }
        }

        private static void DrawWall(Transform parent, Vector2 a, Vector2 b)
        {
            AddWallLine(parent, "WallLine", a, b, 0.14f, Color.white, 3);
            AddWallLine(parent, "WallGlow", a, b, WallGlowWidth, new Color(0.09f, 0.07f, 0.12f, 1f), 2);
        }

        // One object per line: Unity allows only one LineRenderer on a GameObject.
        // Local space keeps the line attached to the jar while it sways.
        private static void AddWallLine(Transform parent, string name, Vector2 a, Vector2 b, float width, Color color, int order)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            var lr = obj.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.positionCount = 2;
            lr.SetPosition(0, a);
            lr.SetPosition(1, b);
            lr.startWidth = width;
            lr.endWidth = width;
            lr.numCapVertices = 4;
            lr.startColor = color;
            lr.endColor = color;
            lr.sortingOrder = order;
            lr.sharedMaterial = ProceduralSprites.DefaultSpriteMaterial;
        }

        private void BuildMascotCat(CatSkin companionSkin)
        {
            var mascot = new GameObject("MascotCompanionCat", typeof(RectTransform), typeof(Canvas));
            mascot.transform.SetParent(_arenaRoot, false);
            mascot.transform.position = new Vector3(0f, MascotY, 0f);
            mascot.transform.localScale = Vector3.one * 0.0044f;
            ((RectTransform)mascot.transform).sizeDelta = new Vector2(300f, 300f);
            var canvas = mascot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = _mainCam;
            canvas.sortingOrder = 8;
            _mascot = mascot.AddComponent<KittenPuppet>();
            _mascot.SetSkin(companionSkin);
        }

        private void BuildPreview()
        {
            _previewOrb = CreateCatOrbVisual("PreviewCat", _currentTier, new Vector3(_aimX, _spawnY, 0f));
            _previewSr = _previewOrb.GetComponent<SpriteRenderer>();
            var earsTr = _previewOrb.transform.Find("CatEars");
            _previewEarsSr = earsTr != null ? earsTr.GetComponent<SpriteRenderer>() : null;
            var glowTr = _previewOrb.transform.Find("SoftGlow");
            _previewGlowSr = glowTr != null ? glowTr.GetComponent<SpriteRenderer>() : null;

            // Crisp White vertical dashed Trajectory Guide (exact CORE GAME SCREEN!)
            _aimDots = new SpriteRenderer[AimDotCount];
            for (int i = 0; i < AimDotCount; i++)
            {
                var dotObj = new GameObject($"AimDash_{i}");
                dotObj.transform.SetParent(_arenaRoot, false);
                dotObj.transform.localScale = new Vector3(0.034f / 1.28f, 0.145f / 1.28f, 1f);
                var dsr = dotObj.AddComponent<SpriteRenderer>();
                dsr.sprite = ProceduralSprites.RoundedRect;
                dsr.color = new Color(1f, 1f, 1f, 0.9f);
                dsr.sortingOrder = 2;
                _aimDots[i] = dsr;
            }
            UpdatePreviewPosition();
        }

        private float GetDropRadius(int tier) => tier < 0 ? HeavyRadius : CatCatalog.MergeTierRadii[Mathf.Clamp(tier, 0, CatCatalog.MaxTier)];

        private int RollNextTier()
        {
            if (_level != null && _level.HeavyChance > 0f && Random.value < _level.HeavyChance)
                return -1;

            if (_level == null)
                return Random.Range(0, CatCatalog.EndlessDropTiers);

            int maxTier = Mathf.Clamp(_level.MaxDropTier, 0, CatCatalog.MaxTier);
            float roll = Random.value;
            if (roll < 0.45f) return 0;
            if (roll < 0.77f) return Mathf.Min(1, maxTier);
            if (roll < 0.92f) return Mathf.Min(2, maxTier);
            if (maxTier <= 3) return Mathf.Min(3, maxTier);
            return Random.Range(3, maxTier + 1);
        }

        private void RefreshPreviewVisual()
        {
            if (_previewOrb == null)
            {
                _previewOrb = CreateCatOrbVisual("PreviewCat", _currentTier, new Vector3(_aimX, _spawnY, 0f));
                _previewSr = _previewOrb.GetComponent<SpriteRenderer>();
                var earsTr = _previewOrb.transform.Find("CatEars");
                _previewEarsSr = earsTr != null ? earsTr.GetComponent<SpriteRenderer>() : null;
                var glowTr = _previewOrb.transform.Find("SoftGlow");
                _previewGlowSr = glowTr != null ? glowTr.GetComponent<SpriteRenderer>() : null;
            }
            else
            {
                float r = GetDropRadius(_currentTier);
                _previewOrb.transform.localScale = Vector3.one * (r * 2f);
                if (GetDropRadius(_currentTier) > 0f && _previewSr != null)
                {
                    int clamped = Mathf.Clamp(_currentTier, 0, CatCatalog.MaxTier);
                    var skin = CatCatalog.MergeTierCats[clamped];
                    Color tint = _currentTier < 0 ? new Color(0.58f, 0.66f, 0.82f, 1f) : Color.white;
                    _previewSr.sprite = ProceduralSprites.GetCatBodySprite(skin, CatExpression.Normal);
                    _previewSr.color = tint;
                    if (_previewEarsSr != null)
                    {
                        _previewEarsSr.sprite = ProceduralSprites.GetCatEarsSprite(skin);
                        _previewEarsSr.color = tint;
                    }
                }
                if (_previewGlowSr != null) _previewGlowSr.color = new Color(0.28f, 0.20f, 0.16f, 0.14f);
            }
            UpdatePreviewPosition();
        }

        private void UpdatePreviewPosition()
        {
            float r = GetDropRadius(_currentTier);

            if (_jarRoot != null)
            {
                if (_level != null && _level.Jar == JarKind.Tilted)
                    _jarRoot.localRotation = Quaternion.Euler(0f, 0f, TiltAngle);
                else if (_level != null && _level.Jar == JarKind.Sway)
                {
                    _swayTime += Time.deltaTime;
                    float angle = Mathf.Sin(_swayTime * 1.15f) * _level.SwayAngle;
                    _jarRoot.localRotation = Quaternion.Euler(0f, 0f, angle);
                }
            }

            float orbEdge = r * 0.96f;
            if (_level != null && _level.Jar == JarKind.NarrowNeck)
            {
                float limit = Mathf.Max(0.15f, NeckHalfWidth - 0.11f - orbEdge - 0.015f);
                _aimX = Mathf.Clamp(_aimX, -limit, limit);
            }
            else
            {
                float rotZ = 0f;
                if (_jarRoot != null)
                {
                    rotZ = _jarRoot.localEulerAngles.z;
                    if (rotZ > 180f) rotZ -= 360f;
                }
                float rad = rotZ * Mathf.Deg2Rad;
                float openCenterX = -Mathf.Sin(rad) * (_jarHeight * 0.5f + 0.6f);
                float halfSpan = Mathf.Max(0.4f, _jarHalfWidth * Mathf.Cos(rad) - orbEdge - 0.015f);
                _aimX = Mathf.Clamp(_aimX, openCenterX - halfSpan, openCenterX + halfSpan);
            }

            if (_previewOrb != null)
                _previewOrb.transform.position = new Vector3(_aimX, _spawnY, 0f);

            if (_mascot != null)
            {
                _mascot.transform.position = new Vector3(_aimX, MascotY, 0f);
                _mascot.Look(_aimX / _spawnClampHalf);
            }

            bool canDrop = CanDropNow();
            bool showAim = canDrop && !_removeMode;
            if (_aimDots != null)
            {
                float topY = _spawnY - r - 0.12f;
                float botY = _floorY + 0.15f;
                for (int i = 0; i < _aimDots.Length; i++)
                {
                    var d = _aimDots[i];
                    if (d == null) continue;
                    d.enabled = showAim;
                    if (showAim)
                    {
                        float t = (float)i / Mathf.Max(1, _aimDots.Length - 1);
                        d.transform.position = new Vector3(_aimX, Mathf.Lerp(topY, botY, t), 0f);
                    }
                }
            }
        }

        private bool CanDropNow()
        {
            if (_dropCooldown > 0f || _levelEnded || _removeMode) return false;
            if (_isLevel && _level != null && _dropsUsed >= _level.MaxDrops) return false;
            return true;
        }

        private void Update()
        {
            if (!_active || GameManager.Instance == null || GameManager.Instance.State != GameState.Playing || GameManager.Instance.IsPaused)
                return;

            float dt = Time.deltaTime;
            _sessionTime += dt;
            if (_dropCooldown > 0f) _dropCooldown -= dt;

            if (_previewOrb != null)
                _previewOrb.SetActive(CanDropNow() || _dropCooldown > 0f);

            HandleInput();
            UpdatePreviewPosition();
            CheckOverflowDanger(dt);
            if (GameManager.Instance.IsPaused) return; // a second chance is being offered
            UpdateOutOfDrops(dt);
        }

        private void UpdateOutOfDrops(float dt)
        {
            if (!_isLevel || _level == null || _levelEnded || !_waitingOutOfDrops) return;
            _outOfDropsTimer += dt;
            if (_outOfDropsTimer >= OutOfDropsGrace)
            {
                Vector3 center = _jarRoot != null ? _jarRoot.position + new Vector3(0f, -0.45f, 0f) : Vector3.zero;
                StartGameOverExplosion(center);
            }
        }

        private void HandleInput()
        {
            if (_removeMode)
            {
                if (Input.GetMouseButtonDown(0) && !IsPointerOverUI())
                    TryRemoveAtPointer();
                return;
            }

            float h = Input.GetAxisRaw("Horizontal");
            if (Mathf.Abs(h) > 0.01f)
                _aimX += h * 4.5f * Time.deltaTime;

            if (Input.GetKeyDown(KeyCode.Space) && CanDropNow())
                DropCurrentCat();

            if (Input.GetMouseButtonDown(0))
            {
                if (IsPointerOverUI()) return;
                _aiming = true;
                UpdateAimFromPointer();
            }
            else if (Input.GetMouseButton(0) && _aiming)
            {
                UpdateAimFromPointer();
            }
            else if (Input.GetMouseButtonUp(0) && _aiming)
            {
                _aiming = false;
                if (CanDropNow())
                    DropCurrentCat();
            }
        }

        private void UpdateAimFromPointer()
        {
            if (_mainCam == null) _mainCam = Camera.main;
            if (_mainCam == null) return;
            Vector3 wp = _mainCam.ScreenToWorldPoint(Input.mousePosition);
            _aimX = wp.x;
        }

        private void TryRemoveAtPointer()
        {
            Debug.Log($"[Game] TryRemoveAtPointer screen={Input.mousePosition}");
            if (_mainCam == null) _mainCam = Camera.main;
            if (_mainCam == null) return;
            Vector3 wp = _mainCam.ScreenToWorldPoint(Input.mousePosition);
            Vector2 point = new Vector2(wp.x, wp.y);

            CatOrb best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < _orbs.Count; i++)
            {
                var orb = _orbs[i];
                if (orb == null || orb.IsMerged) continue;
                float d = Vector2.Distance(point, orb.transform.position);
                if (d <= orb.Radius + 0.30f && d < bestDist)
                {
                    bestDist = d;
                    best = orb;
                }
            }

            Debug.Log($"[Game] Remove hit best={(best != null ? best.name : "null")} world={point}");
            if (best == null) return;
            var gm = GameManager.Instance;
            if (gm == null || !gm.TryUseRemoveCharge()) { SetRemoveMode(false); return; }

            Vector3 pos = best.transform.position;
            best.MarkMerged();
            _orbs.Remove(best);
            Destroy(best.gameObject);
            SpawnMergeStars(pos, new Color(0.74f, 0.86f, 1f, 1f), 4);
            ProceduralAudio.Instance?.PlayRemoveBonk();
            HapticService.Trigger(HapticStrength.Medium);
            SetRemoveMode(false);
        }

        public void SetRemoveMode(bool on)
        {
            if (!_active || GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) on = false;
            _removeMode = on;
            _aiming = false;
        }

        public void ToggleRemoveMode()
        {
            Debug.Log($"[Game] ToggleRemoveMode active={_active} current={_removeMode}");
            if (!_active) return;
            if (_removeMode) { _removeMode = false; return; }
            if (GameManager.Instance == null) return;
            if (GameManager.Instance.RemoveCharges <= 0)
            {
                GameManager.Instance.ShowToast(Localization.RemoveSkill + " ×0");
                return;
            }
            _removeMode = true;
            _aiming = false;
            GameManager.Instance.ShowToast(Localization.RemoveHint);
        }

        public void UseShake()
        {
            Debug.Log($"[Game] UseShake active={_active}");
            if (!_active || _levelEnded || GameManager.Instance == null) return;
            if (!GameManager.Instance.TryUseShakeCharge())
            {
                GameManager.Instance.ShowToast(Localization.ShakeSkill + " ×0");
                return;
            }

            for (int i = 0; i < _orbs.Count; i++)
            {
                var orb = _orbs[i];
                if (orb == null || orb.IsMerged || orb.Body == null) continue;
                float side = Random.Range(0f, 1f) < 0.5f ? -1f : 1f;
                Vector2 impulse = new Vector2(side * Random.Range(2.6f, 4.4f), Random.Range(1.2f, 2.4f));
                orb.Body.AddForce(impulse, ForceMode2D.Impulse);
                orb.Body.AddTorque(Random.Range(-1.5f, 1.5f), ForceMode2D.Impulse);
            }
            CameraJuice.Instance?.AddShake(0.48f);
            ProceduralAudio.Instance?.PlayShakeBoing();
            HapticService.Trigger(HapticStrength.Heavy);
        }

        private void DropCurrentCat()
        {
            if (!CanDropNow()) return;
            _dropCooldown = _dropCooldownMax;
            _mascot?.Toss();
            GameManager.Instance?.CompleteOnboarding();

            float jitterX = Random.Range(-0.012f, 0.012f);
            SpawnPhysicalCat(_currentTier, new Vector3(_aimX + jitterX, _spawnY, 0f), Vector2.zero, false);
            ProceduralAudio.Instance?.PlayBounce(0.85f);
            HapticService.Trigger(HapticStrength.Light);

            _currentTier = _queuedTier;
            _queuedTier = RollNextTier();
            GameManager.Instance?.NotifyNextCatChanged(_queuedTier);
            RefreshPreviewVisual();

            if (_isLevel && _level != null)
            {
                _dropsUsed++;
                if (_dropsUsed >= _level.MaxDrops && !_levelEnded)
                {
                    _waitingOutOfDrops = true;
                    _outOfDropsTimer = 0f;
                }
            }
        }

        private CatOrb SpawnPhysicalCat(int tier, Vector3 pos, Vector2 velocity, bool fromMerge)
        {
            if (tier >= 0)
                GameManager.Instance?.UnlockMemeTier(tier);
            float radius = GetDropRadius(tier);
            float startRadius = fromMerge ? GetDropRadius(tier - 1) : radius;
            var obj = new GameObject($"CatOrb_{tier}");
            obj.transform.SetParent(_arenaRoot, false);
            obj.transform.position = pos;
            var visual = CreateCatOrbVisual("Visual", tier, pos);
            visual.transform.SetParent(obj.transform, true);
            var orb = obj.AddComponent<CatOrb>();
            orb.Initialize(this, visual.transform, tier, radius, startRadius, tier < 0 ? HeavyGravityScale : GravityScale, velocity, fromMerge);
            _orbs.Add(orb);
            return orb;
        }

        private GameObject CreateCatOrbVisual(string name, int tier, Vector3 pos)
        {
            float radius = GetDropRadius(tier);
            int clamped = Mathf.Clamp(tier, 0, CatCatalog.MaxTier);
            var skin = CatCatalog.MergeTierCats[clamped];
            Color tint = tier < 0 ? new Color(0.58f, 0.66f, 0.82f, 1f) : Color.white;

            var obj = new GameObject(name);
            obj.transform.SetParent(_arenaRoot, false);
            obj.transform.position = pos;
            obj.transform.localScale = Vector3.one * (radius * 2f);

            var sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetCatBodySprite(skin, CatExpression.Normal);
            sr.color = tint;
            sr.sortingOrder = 6;

            var ears = new GameObject("CatEars");
            ears.transform.SetParent(obj.transform, false);
            ears.transform.localPosition = Vector3.zero;
            ears.transform.localScale = Vector3.one;
            var esr = ears.AddComponent<SpriteRenderer>();
            esr.sprite = ProceduralSprites.GetCatEarsSprite(skin);
            esr.color = tint;
            esr.sortingOrder = 4;

            var glow = new GameObject("SoftGlow");
            glow.transform.SetParent(obj.transform, false);
            glow.transform.localPosition = new Vector3(0.04f, -0.06f, 0f);
            glow.transform.localScale = Vector3.one * 1.10f;
            var gsr = glow.AddComponent<SpriteRenderer>();
            gsr.sprite = ProceduralSprites.SoftGlow;
            gsr.color = new Color(0.28f, 0.20f, 0.16f, 0.14f);
            gsr.sortingOrder = 3;

            return obj;
        }

        public void EnqueueMerge(CatOrb a, CatOrb b)
        {
            if (!_active || _levelEnded || a == null || b == null || a.IsMerged || b.IsMerged) return;
            _pendingMerges.Enqueue((a, b));
        }

        private void FixedUpdate()
        {
            if (!_active || GameManager.Instance == null || GameManager.Instance.IsPaused) return;
            while (_pendingMerges.Count > 0)
            {
                var (a, b) = _pendingMerges.Dequeue();
                HandleOrbMerge(a, b);
                if (!_active) break;
            }
        }

        private void HandleOrbMerge(CatOrb a, CatOrb b)
        {
            if (!_active || _levelEnded || a == null || b == null || a.IsMerged || b.IsMerged)
                return;

            var gm = GameManager.Instance;
            if (gm == null) return;

            // Two heavy minis bump and vanish, freeing space + small score reward.
            if (a.IsHeavy && b.IsHeavy)
            {
                a.MarkMerged();
                b.MarkMerged();
                Vector3 burstPos = (a.transform.position + b.transform.position) * 0.5f;
                _orbs.Remove(a);
                _orbs.Remove(b);
                Destroy(a.gameObject);
                Destroy(b.gameObject);
                SpawnMergeStars(burstPos, new Color(0.66f, 0.78f, 0.98f, 1f), 5);
                gm.GrantFlatBonus(60);
                gm.ShowToast(Localization.HeavyDiedToast);
                ProceduralAudio.Instance?.PlayMergeChime(1);
                HapticService.Trigger(HapticStrength.Medium);
                return;
            }
            if (a.IsHeavy || b.IsHeavy || a.Tier != b.Tier)
                return;

            // Two Emperors merge into a Supernova that clears both and frees space.
            if (a.Tier >= CatCatalog.MaxTier)
            {
                a.MarkMerged();
                b.MarkMerged();
                Vector3 burstPos = (a.transform.position + b.transform.position) * 0.5f;
                _orbs.Remove(a);
                _orbs.Remove(b);
                Destroy(a.gameObject);
                Destroy(b.gameObject);

                SpawnMergeStars(burstPos, new Color(1f, 0.86f, 0.22f, 1f), 8);
                gm.GrantSupernovaBonus(350);
                CameraJuice.Instance?.AddShake(0.32f);
                CameraJuice.Instance?.AddZoomPunch(0.22f);
                CheckLevelGoal();
                return;
            }

            a.MarkMerged();
            b.MarkMerged();

            int newTier = a.Tier + 1;
            Vector3 mid = (a.transform.position + b.transform.position) * 0.5f;

            // Equal cats have equal mass, so the average velocity keeps their momentum.
            Vector2 velocity = (a.Body.linearVelocity + b.Body.linearVelocity) * 0.5f;

            _orbs.Remove(a);
            _orbs.Remove(b);
            Destroy(a.gameObject);
            Destroy(b.gameObject);

            SpawnPhysicalCat(newTier, mid, velocity, true);
            SpawnMergeStars(mid, CatCatalog.MergeTierCats[newTier].FurColor, newTier);

            _mascot?.Celebrate();
            if (newTier > _highestTierReached)
                _highestTierReached = newTier;

            gm.NotifyCatMerged(newTier);
            ProceduralAudio.Instance?.PlayCatMeme(newTier);

            HapticService.Trigger(newTier >= 6 ? HapticStrength.Heavy : (newTier >= 3 ? HapticStrength.Medium : HapticStrength.Light));
            CameraJuice.Instance?.AddZoomPunch(0.07f + newTier * 0.016f);
            CameraJuice.Instance?.AddShake(0.05f + newTier * 0.018f);

            CheckLevelGoal();
        }

        private void CheckLevelGoal()
        {
            if (!_isLevel || _level == null || _levelEnded) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Playing) return;

            bool reached = _level.GoalKind == LevelGoalKind.MergeTier
                ? _highestTierReached >= _level.TargetTier
                : gm.Score >= _level.TargetScore;
            if (!reached) return;

            _levelEnded = true;
            _waitingOutOfDrops = false;
            int stars = _level.StarsFor(_dropsUsed, gm.Score);
            gm.CompleteLevel(stars);
        }

        private void CheckOverflowDanger(float dt)
        {
            float maxDangerRatio = 0f;
            Vector3 jarPos = _jarRoot != null ? _jarRoot.position : Vector3.zero;

            for (int i = _orbs.Count - 1; i >= 0; i--)
            {
                var orb = _orbs[i];
                if (orb == null || orb.IsMerged)
                {
                    _orbs.RemoveAt(i);
                    continue;
                }

                if (orb.Age < 1.3f) continue;

                float localY = _jarRoot != null
                    ? _jarRoot.InverseTransformPoint(orb.transform.position).y
                    : orb.transform.position.y - jarPos.y;
                float topEdge = localY + orb.Radius * 0.7f;
                bool nearDanger = topEdge > _dangerLocalY - 0.55f;
                orb.SetPanic(nearDanger);

                if (topEdge > _dangerLocalY)
                {
                    orb.TimeAboveDangerLine += dt;
                    float ratio = orb.TimeAboveDangerLine / OverflowGraceSeconds;
                    if (ratio > maxDangerRatio) maxDangerRatio = ratio;

                    if (orb.TimeAboveDangerLine >= OverflowGraceSeconds)
                    {
                        Vector3 blastCenter = _jarRoot != null
                            ? Vector3.Lerp(_jarRoot.position + new Vector3(0f, -0.55f, 0f), orb.transform.position, 0.35f)
                            : orb.transform.position;
                        _overflowCenter = blastCenter;
                        if (!GameManager.Instance.TryOfferSecondChance())
                            StartGameOverExplosion(blastCenter);
                        return;
                    }
                }
                else
                {
                    orb.TimeAboveDangerLine = Mathf.Max(0f, orb.TimeAboveDangerLine - dt * 2f);
                }
            }

            if (_dangerLineRenderer != null)
            {
                if (maxDangerRatio > 0.05f)
                {
                    float flash = 0.55f + 0.45f * Mathf.Sin(Time.time * 14f);
                    _dangerLineRenderer.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.65f, 1f, maxDangerRatio) * flash);
                }
                else
                {
                    _dangerLineRenderer.color = new Color(1f, 1f, 1f, 0.86f);
                }
            }
        }

        public void AcceptSecondChance()
        {
            var gm = GameManager.Instance;
            if (!_active || gm == null || !gm.SecondChanceOffered) return;
            if (!gm.AnswerSecondChance(true))
            {
                StartGameOverExplosion(_overflowCenter);
                return;
            }

            float clearAbove = _dangerLocalY - _jarHeight * BoostCatalog.SecondChanceClearShare;
            for (int i = _orbs.Count - 1; i >= 0; i--)
            {
                var orb = _orbs[i];
                if (orb == null || orb.IsMerged) continue;
                orb.TimeAboveDangerLine = 0f;
                if (_jarRoot.InverseTransformPoint(orb.transform.position).y + orb.Radius * 0.7f <= clearAbove) continue;
                SpawnMergeStars(orb.transform.position, new Color(1f, 0.86f, 0.22f, 1f), 2);
                orb.MarkMerged();
                _orbs.RemoveAt(i);
                Destroy(orb.gameObject);
            }
            ProceduralAudio.Instance?.PlayVictory();
            HapticService.Trigger(HapticStrength.Success);
            CameraJuice.Instance?.AddShake(0.32f);
        }

        public void DeclineSecondChance()
        {
            var gm = GameManager.Instance;
            if (!_active || gm == null || !gm.SecondChanceOffered) return;
            gm.AnswerSecondChance(false);
            StartGameOverExplosion(_overflowCenter);
        }

        private void StartGameOverExplosion(Vector3 epicenter)
        {
            if (_levelEnded) return;
            _active = false;
            _levelEnded = true;
            _aiming = false;
            _removeMode = false;
            _pendingMerges.Clear();

            if (_explosionRoutine != null) StopCoroutine(_explosionRoutine);
            _explosionRoutine = StartCoroutine(GameOverExplosionRoutine(epicenter));
        }

        private IEnumerator GameOverExplosionRoutine(Vector3 epicenter)
        {
            if (_previewOrb != null) _previewOrb.SetActive(false);
            if (_aimDots != null)
            {
                for (int i = 0; i < _aimDots.Length; i++)
                    if (_aimDots[i] != null) _aimDots[i].enabled = false;
            }

            // Disable jar wall colliders so cats blast freely outward across the screen.
            if (_jarRoot != null)
            {
                var walls = _jarRoot.GetComponentsInChildren<Collider2D>();
                for (int i = 0; i < walls.Length; i++)
                    walls[i].enabled = false;
            }

            ProceduralAudio.Instance?.PlayExplosion();
            HapticService.Trigger(HapticStrength.Heavy);
            CameraJuice.Instance?.AddShake(0.85f);
            CameraJuice.Instance?.AddZoomPunch(0.26f);

            // Spawn explosion flash & shockwave ring.
            SpriteRenderer flashSr = null;
            Transform flashTr = null;
            SpriteRenderer ringSr = null;
            Transform ringTr = null;
            if (_arenaRoot != null)
            {
                var flashObj = new GameObject("ExplosionFlash");
                flashObj.transform.SetParent(_arenaRoot, false);
                flashObj.transform.position = epicenter;
                flashObj.transform.localScale = Vector3.one * 0.6f;
                flashSr = flashObj.AddComponent<SpriteRenderer>();
                flashSr.sprite = ProceduralSprites.SoftGlow;
                flashSr.color = new Color(1.00f, 0.78f, 0.34f, 0.96f);
                flashSr.sortingOrder = 11;
                flashTr = flashObj.transform;

                var ringObj = new GameObject("ExplosionRing");
                ringObj.transform.SetParent(_arenaRoot, false);
                ringObj.transform.position = epicenter;
                ringObj.transform.localScale = Vector3.one * 0.4f;
                ringSr = ringObj.AddComponent<SpriteRenderer>();
                ringSr.sprite = ProceduralSprites.Circle;
                ringSr.color = new Color(1.00f, 0.95f, 0.78f, 0.85f);
                ringSr.sortingOrder = 10;
                ringTr = ringObj.transform;
            }

            // Burst of celebratory/fiery sparks.
            for (int i = 0; i < 34; i++)
            {
                MergeSpark spark = _sparkPool.Count > 0 ? _sparkPool.Pop() : CreatePooledSpark();
                if (spark == null) continue;
                spark.transform.position = epicenter;
                spark.transform.localScale = Vector3.one * Random.Range(0.20f, 0.44f);
                var sr = spark.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.color = i % 3 == 0
                        ? new Color(1.00f, 0.46f, 0.24f, 1f)
                        : (i % 3 == 1 ? new Color(1.00f, 0.86f, 0.30f, 1f) : new Color(1.00f, 0.96f, 0.82f, 1f));
                }
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                spark.Launch(new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * Random.Range(5.5f, 12.5f), Random.Range(-480f, 480f), Random.Range(0.55f, 1.05f), ReturnSparkToPool);
            }

            // Blast every cat radially outward & upward with dramatic spin.
            for (int i = 0; i < _orbs.Count; i++)
            {
                var orb = _orbs[i];
                if (orb == null || orb.Body == null) continue;
                orb.BeginExplosionScatter();

                Vector2 delta = (Vector2)(orb.transform.position - epicenter);
                if (delta.sqrMagnitude < 0.04f)
                    delta = Random.insideUnitCircle.normalized;
                Vector2 dir = (delta.normalized + new Vector2(Random.Range(-0.28f, 0.28f), Random.Range(0.25f, 0.65f))).normalized;
                float distFactor = Mathf.Clamp(1.35f - delta.magnitude * 0.12f, 0.70f, 1.35f);
                float impulseMag = Random.Range(10.5f, 15.5f) * distFactor * Mathf.Max(0.75f, orb.Body.mass);
                orb.Body.AddForce(dir * impulseMag, ForceMode2D.Impulse);
                orb.Body.AddTorque(Random.Range(-18f, 18f) * Mathf.Max(0.6f, orb.Body.mass), ForceMode2D.Impulse);
            }

            // Short full-speed impact punch, then slow-motion scatter.
            _slowMoActive = true;
            float elapsed = 0f;
            const float punchDuration = 0.07f;
            const float totalDuration = 1.55f;
            const float slowScale = 0.22f;

            while (elapsed < totalDuration)
            {
                float udt = Time.unscaledDeltaTime;
                elapsed += udt;

                if (elapsed >= punchDuration)
                {
                    Time.timeScale = slowScale;
                    Time.fixedDeltaTime = 0.02f * slowScale;
                }

                float tFlash = Mathf.Clamp01(elapsed / 0.42f);
                if (flashTr != null && flashSr != null)
                {
                    flashTr.localScale = Vector3.one * Mathf.Lerp(0.8f, 7.2f, 1f - (1f - tFlash) * (1f - tFlash));
                    flashSr.color = new Color(1.00f, 0.72f, 0.28f, Mathf.Lerp(0.95f, 0f, tFlash));
                }

                float tRing = Mathf.Clamp01(elapsed / 0.58f);
                if (ringTr != null && ringSr != null)
                {
                    ringTr.localScale = Vector3.one * Mathf.Lerp(0.5f, 8.8f, 1f - (1f - tRing) * (1f - tRing));
                    ringSr.color = new Color(1.00f, 0.94f, 0.74f, Mathf.Lerp(0.75f, 0f, tRing * tRing));
                }

                yield return null;
            }

            _explosionRoutine = null;
            RestoreTimeScale();
            GameManager.Instance?.TriggerGameOver();
        }

        private void SpawnMergeStars(Vector3 pos, Color color, int tier)
        {
            int count = Mathf.Min(18, 6 + tier * 2);
            for (int i = 0; i < count; i++)
            {
                MergeSpark spark = _sparkPool.Count > 0 ? _sparkPool.Pop() : CreatePooledSpark();
                if (spark == null) continue;

                spark.transform.position = pos;
                spark.transform.localScale = Vector3.one * Random.Range(0.14f, 0.28f);
                var sr = spark.GetComponent<SpriteRenderer>();
                if (sr != null)
                    sr.color = Color.Lerp(color, new Color(1f, 0.94f, 0.65f, 1f), Random.Range(0.2f, 0.6f));

                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                spark.Launch(new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * Random.Range(2.4f, 6.0f), Random.Range(-360f, 360f), Random.Range(0.38f, 0.65f), ReturnSparkToPool);
            }
        }

        private MergeSpark CreatePooledSpark()
        {
            var p = new GameObject("MergeStar");
            var sr = p.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.Star;
            sr.sortingOrder = 9;
            return p.AddComponent<MergeSpark>();
        }

        private void ReturnSparkToPool(MergeSpark spark)
        {
            if (spark == null) return;
            spark.gameObject.SetActive(false);
            if (_sparkPool.Count < 64)
                _sparkPool.Push(spark);
            else
                Destroy(spark.gameObject);
        }

        private bool IsPointerOverUI()
        {
            if (_mainCam != null)
            {
                float wy = _mainCam.ScreenToWorldPoint(Input.mousePosition).y;
                if (wy < _floorY || wy > _spawnY + 1.55f)
                    return true;
            }
            if (EventSystem.current == null) return false;
            if (EventSystem.current.IsPointerOverGameObject()) return true;
            if (Input.touchCount > 0)
                return EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId);
            return false;
        }
    }
}
