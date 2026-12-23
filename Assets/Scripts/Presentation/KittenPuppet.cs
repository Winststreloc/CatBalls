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
            float ears = Mathf.Sin(_clock * 4.6f) * 3f;
            Rotate(_leftEar, ears + 14f * happyBounce - 18f * tossBounce);
            Rotate(_rightEar, -ears - 14f * happyBounce + 18f * tossBounce);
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
