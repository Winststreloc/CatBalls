using SatisfyRings.Core;
using UnityEngine;

namespace SatisfyRings.Presentation
{
    /// <summary>Jointed vector kitten shared by the main menu and the arena.</summary>
    public sealed class KittenPuppet : MonoBehaviour
    {
        private RectTransform _container;
        private RectTransform _art;
        private RectTransform _body;
        private RectTransform _head;
        private RectTransform _tail;
        private RectTransform _leftEar;
        private RectTransform _rightEar;
        private RectTransform _leftEye;
        private RectTransform _rightEye;
        private RectTransform _leftPaw;
        private RectTransform _rightPaw;
        private GameObject _smile;
        private GameObject _grin;
        private CatSkin _skin;
        private bool _useUnscaledTime;
        private float _clock;
        private float _celebration;
        private float _toss;
        private float _look;

        public void SetSkin(CatSkin skin, bool useUnscaledTime = false)
        {
            _useUnscaledTime = useUnscaledTime;
            if (_art != null && skin == _skin) return;
            _skin = skin;
            _container = (RectTransform)transform;
            if (_art != null)
            {
                _art.gameObject.SetActive(false);
                Destroy(_art.gameObject);
            }
            Build();
        }

        public void Celebrate() => _celebration = 1f;
        public void Toss() => _toss = 1f;
        public void Look(float direction) => _look = Mathf.Clamp(direction, -1f, 1f);

        private void LateUpdate()
        {
            if (_art == null) return;
            float dt = _useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            _clock += dt;
            _celebration = Mathf.Max(0f, _celebration - dt * 1.5f);
            _toss = Mathf.Max(0f, _toss - dt * 3.3f);

            float fit = Mathf.Min(_container.rect.width, _container.rect.height) / 300f;
            _art.localScale = Vector3.one * fit;
            float breath = Mathf.Sin(_clock * 3.2f) * 0.035f;
            float tossBounce = Mathf.Sin(_toss * Mathf.PI);
            float happyBounce = Mathf.Sin(_celebration * Mathf.PI);
            _body.localScale = new Vector3(1f - breath * 0.4f, 1f + breath, 1f);
            _body.anchoredPosition = new Vector2(0f, 14f * happyBounce - 8f * tossBounce);
            _head.anchoredPosition = new Vector2(7f * _look, 30f + breath * 74f + 9f * happyBounce);
            Rotate(_head, -9f * _look + Mathf.Sin(_clock * 2.1f) * 3f + 7f * happyBounce);
            Rotate(_tail, 15f * Mathf.Sin(_clock * 2.6f) + 24f * tossBounce - 16f * happyBounce);
            Rotate(_leftEar, 0f);
            Rotate(_rightEar, 0f);
            Rotate(_leftPaw, 24f * tossBounce + 16f * happyBounce);
            Rotate(_rightPaw, -24f * tossBounce - 16f * happyBounce);

            float blink = 1f - Mathf.Clamp01(1f - Mathf.Abs(_clock % 3.8f - 3.5f) / 0.105f);
            bool happy = _celebration > 0f;
            var eyeScale = new Vector3(1f, happy ? 0.15f : Mathf.Lerp(0.08f, 1f, blink), 1f);
            _leftEye.localScale = eyeScale;
            _rightEye.localScale = eyeScale;
            if (_grin.activeSelf != happy)
            {
                _grin.SetActive(happy);
                _smile.SetActive(!happy);
            }
        }

        private void Build()
        {
            Color ink = new Color32(102, 62, 50, 255);
            Color fur = _skin.FurColor;
            Color shade = Color.Lerp(fur, ink, 0.21f);
            Color cream = Color.Lerp(fur, new Color32(255, 249, 236, 255), 0.8f);
            Color accent = _skin.AccentColor;
            if (_skin.Breed == CatBreed.MeowDonalds)
            {
                BuildMeowDonalds(ink, fur, shade, accent);
                return;
            }

            _art = Joint("Kitten rig", _container, 0f, 0f);
            Oval("Ground shadow", _art, 0f, -123f, 91f, 12f, new Color(0.37f, 0.22f, 0.15f, 0.20f));
            _body = Joint("Body", _art, 0f, 0f);
            _tail = Joint("Tail hinge", _body, 43f, -83f);
            Stroke("Tail border", _tail, ink, 26f, (0, 0), (27, -8), (55, 4), (71, 25), (76, 51), (69, 69));
            Stroke("Tail fur", _tail, shade, 21f, (0, 0), (27, -8), (55, 4), (71, 25), (76, 51), (69, 69));
            Oval("Tail tip", _tail, 69f, 69f, 13f, 13f, ink);
            Oval("Tail tip fur", _tail, 69f, 69f, 10f, 10f, accent);

            Oval("Body outline", _body, 0f, -61f, 69f, 62f, ink);
            Oval("Body fur", _body, 0f, -60f, 65f, 58f, fur, shade);
            Oval("Chest", _body, 0f, -61f, 40f, 44f, cream);
            _leftPaw = Paw("Left paw", -35f, _body, ink, fur, cream);
            _rightPaw = Paw("Right paw", 35f, _body, ink, fur, cream);

            _head = Joint("Head", _body, 0f, 30f);
            _leftEar = Ear(_head, -1, ink, fur);
            _rightEar = Ear(_head, 1, ink, fur);
            Oval("Head outline", _head, 0f, 0f, 90f, 77f, ink);
            Oval("Head fur", _head, 0f, 1f, 86f, 73f, fur, shade);
            if (_skin.Breed == CatBreed.Calico)
            {
                Oval("Ginger patch", _head, -48f, 36f, 27f, 27f, accent);
                Oval("Brown patch", _head, 51f, 32f, 26f, 25f, ink);
            }
            else if (_skin.Breed == CatBreed.Siamese)
            {
                Oval("Siamese mask", _head, 0f, -12f, 62f, 42f, shade, accent);
            }
            else
            {
                Color markings = Color.Lerp(fur, accent, 0.65f);
                Stroke("Center stripe", _head, markings, 9f, (0, 63), (0, 51), (0, 42));
                Stroke("Left stripe", _head, markings, 7f, (-24, 60), (-20, 51), (-17, 45));
                Stroke("Right stripe", _head, markings, 7f, (24, 60), (20, 51), (17, 45));
            }

            Oval("Muzzle", _head, 0f, -31f, 51f, 29f, cream);
            Color pink = new Color32(237, 142, 150, 255);
            Oval("Left blush", _head, -58f, -23f, 13f, 7f, pink);
            Oval("Right blush", _head, 58f, -23f, 13f, 7f, pink);
            _leftEye = Eye(_head, -35f, ink);
            _rightEye = Eye(_head, 35f, ink);
            Oval("Nose", _head, 0f, -21f, 10f, 6f, ink);
            Oval("Nose highlight", _head, -1f, -20f, 7f, 3f, pink);
            var smile = Joint("Smile", _head, 0f, -26f);
            Stroke("Mouth", smile, ink, 3.5f, (-17, -6), (-12, -11), (-5, -11), (0, -6), (5, -11), (12, -11), (17, -6));
            _smile = smile.gameObject;
            var grin = Joint("Happy mouth", _head, 0f, -35f);
            Oval("Open smile", grin, 0f, 0f, 14f, 10f, ink);
            Oval("Tongue", grin, 2f, -4f, 8f, 4f, pink);
            _grin = grin.gameObject;
            _grin.SetActive(false);
            for (int side = -1; side <= 1; side += 2)
            {
                Stroke("Upper whisker", _head, ink, 2.5f, (side * 62, -23), (side * 89, -17));
                Stroke("Lower whisker", _head, ink, 2.5f, (side * 63, -31), (side * 91, -31));
            }
        }

        private RectTransform Ear(RectTransform head, int side, Color ink, Color fur)
        {
            var joint = Joint(side < 0 ? "Left ear" : "Right ear", head, side * 59f, 42f);
            float top = _skin.Breed == CatBreed.ScottishFold ? 29f : _skin.Breed == CatBreed.Sphynx ? 72f : 56f;
            Polygon("Ear outline", joint, ink, (-side * 37, 6), (side * 13, top), (side * 25, top - 4),
                (side * 32, top - 20), (side * 32, -17), (0, -21));
            Polygon("Ear fur", joint, fur, (-side * 30, 6), (side * 14, top - 6), (side * 22, top - 10),
                (side * 28, top - 23), (side * 28, -13), (0, -16));
            Polygon("Inner ear", joint, _skin.EarInnerColor, (-side * 12, 6), (side * 16, top - 15),
                (side * 22, top - 20), (side * 21, -8));
            return joint;
        }

        private RectTransform Eye(RectTransform head, float x, Color ink)
        {
            var eye = Joint(x < 0 ? "Left eye" : "Right eye", head, x, 3f);
            Oval("Eye outline", eye, 0f, 0f, 16f, 19f, ink);
            Oval("Iris", eye, 0f, -1f, 13f, 16f, _skin.EyeColor, Color.Lerp(_skin.EyeColor, Color.white, 0.32f));
            Oval("Pupil", eye, 0f, 1f, 8f, 12f, ink);
            Oval("Eye glint", eye, -5f, 6f, 4.5f, 5f, Color.white);
            return eye;
        }

        private void BuildMeowDonalds(Color ink, Color fur, Color shade, Color accent)
        {
            Color cream = new Color32(243, 231, 211, 255);
            Color pink = _skin.EarInnerColor;
            Color nose = new Color32(217, 127, 130, 255);
            Color bag = new Color32(245, 240, 230, 255);
            Color bagShade = new Color32(227, 217, 201, 255);
            Color red = new Color32(201, 33, 46, 255);
            Color redDark = new Color32(142, 22, 32, 255);
            Color yellow = new Color32(255, 199, 44, 255);
            Color gold = new Color32(247, 197, 49, 255);
            Color goldDark = new Color32(180, 125, 18, 255);
            Color mouthDark = new Color32(90, 44, 44, 255);

            _art = Joint("Kitten rig", _container, 0f, 0f);
            Oval("Ground shadow", _art, 0f, -137f, 96f, 11f, new Color(0.37f, 0.22f, 0.15f, 0.20f));

            _body = Joint("Body", _art, 0f, 0f);
            _tail = Joint("Tail hinge", _body, 86f, -112f);
            Stroke("Tail border", _tail, ink, 16f, (0f, 0f), (28f, 8f), (48f, 26f), (52f, 48f), (44f, 62f));
            Stroke("Tail fur", _tail, shade, 11f, (0f, 0f), (28f, 8f), (48f, 26f), (52f, 48f), (44f, 62f));
            Oval("Tail tip", _tail, 44f, 60f, 8f, 8f, ink);
            Oval("Tail tip fur", _tail, 44f, 60f, 5.5f, 5.5f, accent);

            Oval("Body outline", _body, 0f, -36f, 96f, 78f, ink);
            Oval("Body fur", _body, 0f, -35f, 92f, 74f, fur, shade);

            _head = Joint("Head", _body, 0f, 30f);
            _leftEar = MeowEar("Left ear", _head, -1, ink, fur);
            _rightEar = MeowEar("Right ear", _head, 1, ink, fur);
            Oval("Head outline", _head, 0f, 19f, 90f, 67f, ink);
            Oval("Head fur", _head, 0f, 20f, 86.5f, 63f, fur, shade);

            Stroke("Center stripe", _head, accent, 8f, (0f, 54f), (0f, 82f));
            Stroke("Left stripe", _head, accent, 7f, (-22f, 51f), (-29f, 79f));
            Stroke("Right stripe", _head, accent, 7f, (22f, 51f), (29f, 79f));
            Stroke("Left cheek stripe", _head, accent, 5f, (-82f, 13f), (-61f, 10f));
            Stroke("Left lower cheek stripe", _head, accent, 5f, (-82f, 1f), (-64f, -2f));
            Stroke("Right cheek stripe", _head, accent, 5f, (82f, 13f), (61f, 10f));
            Stroke("Right lower cheek stripe", _head, accent, 5f, (82f, 1f), (64f, -2f));

            Color blush = new Color(0.95f, 0.55f, 0.58f, 0.45f);
            Oval("Left blush", _head, -62f, -1f, 14f, 8f, blush);
            Oval("Right blush", _head, 62f, -1f, 14f, 8f, blush);

            Oval("Left muzzle", _head, -18f, -3f, 32f, 22f, cream);
            Oval("Right muzzle", _head, 18f, -3f, 32f, 22f, cream);
            Oval("Chin", _head, 0f, -19f, 25f, 14.5f, cream);

            _leftEye = MeowEye("Left eye", _head, -34f, 29f, ink);
            _rightEye = MeowEye("Right eye", _head, 34f, 29f, ink);

            Polygon("Nose outline", _head, ink, (-12.5f, 8f), (12.5f, 8f), (0f, -9.5f));
            Polygon("Nose", _head, nose, (-8.5f, 4.8f), (8.5f, 4.8f), (0f, -4.2f));
            Oval("Nose highlight", _head, -2.5f, 2.3f, 2.4f, 1.7f, new Color(1f, 0.92f, 0.92f, 0.8f));

            var smile = Joint("Smile", _head, 0f, -12.9f);
            Stroke("Mouth philtrum", smile, accent, 4.5f, (0f, 7.2f), (0f, 0f));
            Stroke("Mouth left", smile, accent, 4.5f, (0f, 0f), (-5.8f, -5.1f), (-15.2f, -4.3f));
            Stroke("Mouth right", smile, accent, 4.5f, (0f, 0f), (5.8f, -5.1f), (15.2f, -4.3f));
            _smile = smile.gameObject;
            var grin = Joint("Happy mouth", _head, 0f, -17f);
            Oval("Open smile", grin, 0f, 0f, 11f, 8.5f, mouthDark);
            Oval("Tongue", grin, 1.5f, -3.5f, 7f, 4f, pink);
            _grin = grin.gameObject;
            _grin.SetActive(false);

            for (int side = -1; side <= 1; side += 2)
            {
                Stroke("Upper whisker", _head, accent, 3.2f, (side * 52f, 2.6f), (side * 122f, 13.5f));
                Stroke("Lower whisker", _head, accent, 3.2f, (side * 54f, -6.8f), (side * 123f, -11.9f));
            }

            RoundedRect("Collar outline", _body, 0f, 8f, 67f, 11f, 9f, ink, ink);
            RoundedRect("Collar", _body, 0f, 8f, 64f, 8f, 6f, red, Color.Lerp(red, ink, 0.2f));

            RoundedRect("Bag outline", _body, 0f, -71f, 114.5f, 69.5f, 21.5f, ink, ink);
            RoundedRect("Bag", _body, 0f, -71f, 110f, 65f, 17f, bag, Color.Lerp(bag, ink, 0.08f));
            Color crease = new Color(bagShade.r, bagShade.g, bagShade.b, 0.75f);
            Stroke("Bag crease left", _body, crease, 2.5f, (-86f, -114f), (-84f, -14f));
            Stroke("Bag crease right", _body, crease, 2.5f, (86f, -114f), (84f, -14f));

            RoundedRect("Label outline", _body, 0f, -72.5f, 88.1f, 44.6f, 14.2f, redDark, redDark);
            RoundedRect("Label", _body, 0f, -72.5f, 84.1f, 40.6f, 10.2f, red, Color.Lerp(red, ink, 0.12f));

            float ox = -3.625f;
            float X(float nx) => nx * 145f + ox;
            float Y(float ny) => ny * 145f;
            Stroke("MEOW M", _body, yellow, 6.5f, (X(-0.40f), Y(-0.49f)), (X(-0.40f), Y(-0.30f)), (X(-0.31f), Y(-0.405f)), (X(-0.22f), Y(-0.30f)), (X(-0.22f), Y(-0.49f)));
            Stroke("MEOW E left", _body, yellow, 6.5f, (X(-0.15f), Y(-0.49f)), (X(-0.15f), Y(-0.30f)), (X(0f), Y(-0.30f)));
            Stroke("MEOW E middle", _body, yellow, 6.5f, (X(-0.15f), Y(-0.398f)), (X(-0.03f), Y(-0.398f)));
            Stroke("MEOW E bottom", _body, yellow, 6.5f, (X(-0.15f), Y(-0.49f)), (X(0f), Y(-0.49f)));
            var oPoints = new (float x, float y)[25];
            for (int i = 0; i < oPoints.Length; i++)
            {
                float a = i / (float)(oPoints.Length - 1) * Mathf.PI * 2f;
                oPoints[i] = (X(0.145f + 0.083f * Mathf.Cos(a)), Y(-0.397f + 0.095f * Mathf.Sin(a)));
            }
            Stroke("MEOW O", _body, yellow, 6.5f, oPoints);
            Stroke("MEOW W", _body, yellow, 6.5f, (X(0.27f), Y(-0.30f)), (X(0.315f), Y(-0.49f)), (X(0.37f), Y(-0.36f)), (X(0.425f), Y(-0.49f)), (X(0.47f), Y(-0.30f)));
            Stroke("Label small print", _body, yellow, 3.6f, (X(-0.29f), Y(-0.615f)), (X(0.29f), Y(-0.615f)));

            RoundedRect("Bag rim outline", _body, 0f, -3.6f, 120.5f, 13.2f, 11.5f, ink, ink);
            RoundedRect("Bag rim", _body, 0f, -3.6f, 116f, 8.7f, 7f, new Color32(251, 248, 241, 255), bagShade);
            Stroke("Rim line", _body, crease, 2.2f, (-103f, -7.3f), (103f, -7.3f));

            _leftPaw = MeowPaw("Left paw", _body, -64f, 2f, ink, cream, pink, nose);
            _rightPaw = MeowPaw("Right paw", _body, 64f, 2f, ink, cream, pink, nose);

            Oval("Bell outline", _body, 0f, -1f, 14.5f, 14.5f, goldDark);
            Oval("Bell", _body, 0f, -1f, 11.8f, 11.8f, gold, Color.Lerp(gold, Color.white, 0.25f));
            Oval("Bell highlight", _body, -4f, 3f, 3.8f, 2.8f, new Color(1f, 0.95f, 0.65f, 0.8f));
            Stroke("Bell slot", _body, accent, 3.5f, (0f, -1.5f), (0f, -9.5f));
        }

        private RectTransform MeowEar(string name, RectTransform head, int side, Color ink, Color fur)
        {
            var joint = Joint(name, head, side * 58f, 50f);
            Polygon("Ear outline", joint, ink, (side * 32f, -8f), (side * -32f, 10f), (side * 17.4f, 62.8f));
            Polygon("Ear fur", joint, fur, (side * 28f, -3.6f), (side * -26.3f, 11.7f), (side * 15.7f, 56.6f));
            Polygon("Inner ear", joint, _skin.EarInnerColor, (side * 20.3f, 4.1f), (side * -14.5f, 15.7f), (side * 13f, 49.8f));
            return joint;
        }

        private RectTransform MeowEye(string name, RectTransform head, float x, float y, Color ink)
        {
            var eye = Joint(name, head, x, y);
            Color white = new Color32(251, 250, 245, 255);
            Color iris = _skin.EyeColor;
            Oval("Eye outline", eye, 0f, 0f, 16.5f, 16f, ink);
            Oval("Eye white", eye, 0f, 0f, 14.2f, 13.8f, white);
            Oval("Iris", eye, 0f, -0.5f, 11.3f, 11.8f, iris, Color.Lerp(iris, Color.white, 0.35f));
            Oval("Pupil", eye, 0f, -0.6f, 8.2f, 8.6f, new Color32(42, 31, 26, 255));
            Oval("Eye glint", eye, -4f, 4.6f, 3.7f, 3.7f, Color.white);
            Oval("Eye glint small", eye, 3.1f, -3.5f, 1.7f, 1.7f, Color.white);
            return eye;
        }

        private static RectTransform MeowPaw(string name, RectTransform parent, float x, float y, Color ink, Color cream, Color pink, Color nose)
        {
            var paw = Joint(name, parent, x, y);
            Oval("Paw outline", paw, 0f, -10f, 27f, 15.5f, ink);
            Oval("Paw fur", paw, 0f, -10f, 23.5f, 13f, cream);
            Oval("Paw highlight", paw, -6f, -5.5f, 10f, 4f, new Color(1f, 0.97f, 0.9f, 0.6f));
            for (int k = -1; k <= 1; k++)
                Oval("Toe bean", paw, k * 10.8f, -13.5f, 3.7f, 3.2f, pink, nose);
            return paw;
        }

        private static RectTransform RoundedRect(string name, RectTransform parent, float x, float y, float halfW, float halfH, float radius, Color fill, Color shade)
        {
            var joint = Joint(name, parent, x, y);
            joint.gameObject.AddComponent<KittenShape>().SetShape(RoundedRectPoints(halfW, halfH, radius), fill, shade);
            return joint;
        }

        private static Vector2[] RoundedRectPoints(float halfW, float halfH, float radius, int cornerSegments = 5)
        {
            var points = new Vector2[4 * (cornerSegments + 1)];
            int index = 0;
            for (int corner = 0; corner < 4; corner++)
            {
                float startAngle = corner * 90f;
                float cx = (corner == 0 || corner == 3) ? halfW - radius : -halfW + radius;
                float cy = (corner == 0 || corner == 1) ? halfH - radius : -halfH + radius;
                for (int i = 0; i <= cornerSegments; i++)
                {
                    float angle = (startAngle + 90f * i / cornerSegments) * Mathf.Deg2Rad;
                    points[index++] = new Vector2(cx + radius * Mathf.Cos(angle), cy + radius * Mathf.Sin(angle));
                }
            }
            return points;
        }

        private static RectTransform Paw(string name, float x, RectTransform parent, Color ink, Color fur, Color cream)
        {
            var paw = Joint(name, parent, x, -87f);
            Oval("Paw outline", paw, 0f, -18f, 23f, 22f, ink);
            Oval("Paw fur", paw, 0f, -17f, 20f, 19f, fur, cream);
            Stroke("Toe", paw, ink, 2f, (-5, -27), (-5, -34));
            Stroke("Toe", paw, ink, 2f, (5, -27), (5, -34));
            return paw;
        }

        private static void Rotate(RectTransform joint, float degrees) =>
            joint.localRotation = Quaternion.Euler(0f, 0f, degrees);

        private static RectTransform Joint(string name, RectTransform parent, float x, float y)
        {
            var joint = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            joint.SetParent(parent, false);
            joint.anchoredPosition = new Vector2(x, y);
            return joint;
        }

        private static void Oval(string name, RectTransform parent, float x, float y, float rx, float ry, Color fill, Color? shade = null)
        {
            var points = new Vector2[36];
            for (int i = 0; i < points.Length; i++)
            {
                float angle = 2f * Mathf.PI * i / points.Length;
                points[i] = new Vector2(rx * Mathf.Cos(angle), ry * Mathf.Sin(angle));
            }
            Joint(name, parent, x, y).gameObject.AddComponent<KittenShape>().SetShape(points, fill, shade ?? fill);
        }

        private static void Polygon(string name, RectTransform parent, Color fill, params (float x, float y)[] points) =>
            SetShape(name, parent, fill, 0f, points);

        private static void Stroke(string name, RectTransform parent, Color fill, float width, params (float x, float y)[] points) =>
            SetShape(name, parent, fill, width, points);

        private static void SetShape(string name, RectTransform parent, Color fill, float width, (float x, float y)[] points)
        {
            var outline = new Vector2[points.Length];
            for (int i = 0; i < points.Length; i++) outline[i] = new Vector2(points[i].x, points[i].y);
            Joint(name, parent, 0f, 0f).gameObject.AddComponent<KittenShape>().SetShape(outline, fill, fill, width);
        }
    }
}
