using SatisfyRings.Core;
using UnityEngine;

namespace SatisfyRings.CatMerge
{
    /// <summary>
    /// Cute bouncy cat sphere with real 2D physics, live facial expressions,
    /// and optional Sleepy Cat animation state (kept for future game modes).
    /// </summary>
    public class CatOrb : MonoBehaviour
    {
        private static int _nextOrbId;
        private static PhysicsMaterial2D _sharedMaterial;

        public static void ResetIds()
        {
            _nextOrbId = 0;
            _sharedMaterial = null;
        }

        /// <summary>One shared low-friction, bounceless material for every cat and jar wall.</summary>
        public static PhysicsMaterial2D SharedMaterial
        {
            get
            {
                if (_sharedMaterial == null)
                    _sharedMaterial = new PhysicsMaterial2D("CatPhysicsMat") { bounciness = 0f, friction = 0.06f };
                return _sharedMaterial;
            }
        }

        public int OrbId { get; private set; }
        public int Tier { get; private set; }
        public bool IsHeavy { get; private set; }
        public float Radius { get; private set; }
        public bool IsMerged { get; private set; }
        public bool IsSleepy { get; private set; }
        public float Age { get; private set; }
        public float TimeAboveDangerLine { get; set; }
        public Rigidbody2D Body { get; private set; }

        private CatMergeGame _owner;
        private CatSkin _skin;
        private SpriteRenderer _sr;
        private SpriteRenderer _earsSr;
        private GameObject _sleepBadge;
        private CatExpression _currentExpr = CatExpression.Normal;

        private float _baseDiameter;
        private float _popAnim;
        private float _squashAnim;
        private float _happyTimer;
        private float _nextBlinkTimer;
        private float _blinkDuration;
        private float _shakeGraceTimer;
        private bool _isPanicking;
        private bool _exploding;

        public void Initialize(CatMergeGame owner, int tier, float radius, float gravityScale, bool fromMerge, bool sleepy = false)
        {
            OrbId = ++_nextOrbId;
            _owner = owner;
            IsHeavy = tier < 0;
            Tier = tier;
            Radius = radius;
            IsSleepy = sleepy;
            _skin = CatCatalog.MergeTierCats[Mathf.Clamp(tier, 0, CatCatalog.MergeTierCats.Length - 1)];
            _sr = GetComponent<SpriteRenderer>();
            var earsTr = transform.Find("CatEars");
            _earsSr = earsTr != null ? earsTr.GetComponent<SpriteRenderer>() : null;

            _baseDiameter = radius * 2f;
            _popAnim = fromMerge ? 1f : 0f;
            _happyTimer = fromMerge ? 0.90f : 0f;
            _nextBlinkTimer = Random.Range(2.2f, 5.4f);

            Body = gameObject.AddComponent<Rigidbody2D>();
            Body.gravityScale = gravityScale;
            Body.mass = IsHeavy ? 2.8f : Mathf.Max(0.4f, radius * radius * 4.0f);
            Body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            Body.interpolation = RigidbodyInterpolation2D.Interpolate;
#if UNITY_6000_0_OR_NEWER
            Body.linearDamping = 0.22f;
            Body.angularDamping = 0.25f;
#else
            Body.drag = 0.22f;
            Body.angularDrag = 0.25f;
#endif

            var col = gameObject.AddComponent<CircleCollider2D>();
            col.radius = 0.48f; // Matches round cat head edge so cats sit flush against jar glass & each other
            col.sharedMaterial = SharedMaterial;

            transform.localScale = Vector3.one * _baseDiameter;

            if (IsSleepy)
            {
                SetTint(new Color(0.84f, 0.88f, 1.00f, 1f));
                CreateSleepBadge();
                UpdateExpression(CatExpression.Blink);
            }
            else
            {
                if (IsHeavy)
                {
                    SetTint(new Color(0.58f, 0.66f, 0.82f, 1f));
                    CreateHeavyBadge();
                }
                UpdateExpression(fromMerge ? CatExpression.Happy : CatExpression.Normal);
            }
        }

        private void SetTint(Color c)
        {
            if (_sr != null) _sr.color = c;
            if (_earsSr != null) _earsSr.color = c;
        }

        private void CreateHeavyBadge()
        {
            var badge = new GameObject("HeavyKg");
            badge.transform.SetParent(transform, false);
            badge.transform.localPosition = new Vector3(0f, 0.50f, -0.1f);
            badge.transform.localScale = Vector3.one * 0.20f;
            var tm = badge.AddComponent<TextMesh>();
            tm.text = "kg";
            tm.font = ProceduralSprites.DefaultFont;
            tm.fontSize = 56;
            tm.fontStyle = FontStyle.Bold;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = new Color(0.16f, 0.22f, 0.36f, 1f);
            var mr = badge.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 10;
        }

        private void CreateSleepBadge()
        {
            _sleepBadge = new GameObject("SleepZzz");
            _sleepBadge.transform.SetParent(transform, false);
            _sleepBadge.transform.localPosition = new Vector3(0.32f, 0.46f, -0.1f);
            _sleepBadge.transform.localScale = Vector3.one * 0.08f;
            var tm = _sleepBadge.AddComponent<TextMesh>();
            tm.text = "zZ";
            tm.font = ProceduralSprites.DefaultFont;
            tm.fontSize = 68;
            tm.fontStyle = FontStyle.Bold;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = new Color(0.36f, 0.48f, 0.88f, 1f);
            var mr = _sleepBadge.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 10;
        }

        public void WakeUp()
        {
            if (!IsSleepy) return;
            IsSleepy = false;
            _happyTimer = 1.25f;
            _popAnim = 1f;
            SetTint(Color.white);
            if (_sleepBadge != null) Destroy(_sleepBadge);
            UpdateExpression(CatExpression.Happy);
        }

        public void BeginExplosionScatter()
        {
            _exploding = true;
            IsMerged = true;
            _isPanicking = true;
            UpdateExpression(CatExpression.Panic);
            if (Body != null)
            {
                Body.gravityScale = 0.55f;
#if UNITY_6000_0_OR_NEWER
                Body.linearDamping = 0.08f;
                Body.angularDamping = 0.05f;
#else
                Body.drag = 0.08f;
                Body.angularDrag = 0.05f;
#endif
            }
        }

        public void AllowShakeLift(float duration = 0.55f) => _shakeGraceTimer = duration;

        public void SetPanic(bool panic) => _isPanicking = panic;

        public void MarkMerged() => IsMerged = true;

        private void Update()
        {
            float dt = Time.deltaTime;
            Age += dt;

            float sx = 1f;
            float sy = 1f;

            if (_popAnim > 0f)
            {
                _popAnim = Mathf.Max(0f, _popAnim - dt * 5.0f);
                float bounce = 1f + Mathf.Sin(_popAnim * Mathf.PI) * 0.08f;
                sx *= bounce;
                sy *= bounce;
            }

            if (_squashAnim > 0f)
            {
                _squashAnim = Mathf.Max(0f, _squashAnim - dt * 7.5f);
                float s = Mathf.Sin(_squashAnim * Mathf.PI) * 0.06f;
                sx *= (1f + s);
                sy *= (1f - s);
            }

            transform.localScale = new Vector3(_baseDiameter * sx, _baseDiameter * sy, 1f);

            if (IsSleepy)
            {
                if (_sleepBadge != null)
                {
                    float bob = Mathf.Sin(Time.time * 3.5f) * 0.08f;
                    _sleepBadge.transform.localPosition = new Vector3(0.32f, 0.46f + bob, -0.1f);
                }
                UpdateExpression(CatExpression.Blink);
                return;
            }

            if (_happyTimer > 0f)
                _happyTimer -= dt;

            if (_isPanicking)
            {
                UpdateExpression(CatExpression.Panic);
            }
            else if (_happyTimer > 0f)
            {
                UpdateExpression(CatExpression.Happy);
            }
            else
            {
                if (_blinkDuration > 0f)
                {
                    _blinkDuration -= dt;
                    UpdateExpression(CatExpression.Blink);
                }
                else
                {
                    UpdateExpression(CatExpression.Normal);
                    _nextBlinkTimer -= dt;
                    if (_nextBlinkTimer <= 0f)
                    {
                        _blinkDuration = 0.14f;
                        _nextBlinkTimer = Random.Range(2.5f, 5.8f);
                    }
                }
            }
        }

        private void UpdateExpression(CatExpression expr)
        {
            if (_currentExpr == expr || _sr == null) return;
            _currentExpr = expr;
            _sr.sprite = ProceduralSprites.GetCatBodySprite(_skin, expr);
        }

        private void FixedUpdate()
        {
            if (_exploding || IsMerged || Body == null) return;

            if (_shakeGraceTimer > 0f)
            {
                _shakeGraceTimer -= Time.fixedDeltaTime;
                return;
            }

            // Strictly kill ALL upward velocity (from depenetration or impacts) so cats NEVER jump!
#if UNITY_6000_0_OR_NEWER
            Vector2 v = Body.linearVelocity;
            if (v.y > 0.10f)
            {
                v.y = 0.10f;
                Body.linearVelocity = v;
            }
#else
            Vector2 v = Body.velocity;
            if (v.y > 0.10f)
            {
                v.y = 0.10f;
                Body.velocity = v;
            }
#endif
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (IsMerged || IsSleepy || _owner == null) return;

            if (collision.relativeVelocity.magnitude > 2.2f)
                _squashAnim = 1f;

            var other = collision.collider.GetComponent<CatOrb>();
            if (other == null || other.IsMerged || other.IsSleepy) return;

            bool pair = IsHeavy ? other.IsHeavy : (!other.IsHeavy && other.Tier == Tier);
            if (!pair) return;

            if (OrbId < other.OrbId)
            {
                _owner.EnqueueMerge(this, other);
            }
        }
    }

    public class MergeSpark : MonoBehaviour
    {
        private Vector3 _vel;
        private float _spin;
        private float _life;
        private float _age;
        private SpriteRenderer _sr;
        private Color _startCol;
        private System.Action<MergeSpark> _onReturn;

        public void Launch(Vector3 velocity, float spin, float lifetime, System.Action<MergeSpark> onReturn = null)
        {
            _vel = velocity;
            _spin = spin;
            _life = lifetime;
            _age = 0f;
            _onReturn = onReturn;
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            if (_sr != null) _startCol = _sr.color;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (_age >= _life)
            {
                if (_onReturn != null)
                    _onReturn(this);
                else
                    Destroy(gameObject);
                return;
            }

            _vel.y -= 8.5f * dt;
            transform.position += _vel * dt;
            transform.Rotate(0f, 0f, _spin * dt);

            float t = _age / _life;
            if (_sr != null)
            {
                Color c = _startCol;
                c.a = Mathf.Lerp(1f, 0f, t * t);
                _sr.color = c;
            }
            transform.localScale *= (1f - dt * 0.7f);
        }
    }
}
