using UnityEngine;
using UnityEngine.UI;

namespace SatisfyRings.Presentation
{
    [RequireComponent(typeof(RawImage))]
    public sealed class MenuKittenPreview : MonoBehaviour
    {
        private const string AssetFolder = "Art/MenuKitten/";
        private GameObject _stage;
        private Transform _pose;
        private Camera _camera;
        private RenderTexture _texture;
        private RawImage _image;
        private float _reaction;
        private float _idle;

        private void Awake()
        {
            _image = GetComponent<RawImage>();
            var model = Resources.Load<GameObject>(AssetFolder + "MintKitten");
            var material = Resources.Load<Material>(AssetFolder + "Kitten");
            int previewLayer = LayerMask.NameToLayer("KittenPreview");
            if (model == null || material == null || previewLayer < 0)
            {
                Debug.LogError("Missing menu kitten model, material or render layer.");
                _image.enabled = false;
                return;
            }

            _stage = new GameObject("Menu Kitten 3D Studio");
            _stage.transform.position = new Vector3(500f, 100f, 0f);
            _pose = new GameObject("Kitten Pose").transform;
            _pose.SetParent(_stage.transform, false);
            var kitten = Instantiate(model, _pose, false);
            var renderers = kitten.GetComponentsInChildren<MeshRenderer>();
            if (renderers.Length == 0)
            {
                Debug.LogError("The imported menu kitten has no static mesh.");
                _image.enabled = false;
                return;
            }
            Bounds bounds = renderers[0].bounds;
            foreach (var mesh in renderers)
            {
                mesh.gameObject.layer = previewLayer;
                mesh.sharedMaterial = material;
                bounds.Encapsulate(mesh.bounds);
            }
            float modelScale = 1f / Mathf.Max(bounds.size.y, bounds.size.x);
            kitten.transform.localScale *= modelScale;
            kitten.transform.localPosition -= (bounds.center - _pose.position) * modelScale;

            _texture = new RenderTexture(640, 640, 24, RenderTextureFormat.ARGB32);
            _texture.name = "Menu Kitten Portrait";
            _texture.antiAliasing = 2;
            _texture.wrapMode = TextureWrapMode.Clamp;
            _image.texture = _texture;

            _camera = new GameObject("Kitten Preview Camera").AddComponent<Camera>();
            _camera.transform.SetParent(_stage.transform, false);
            _camera.transform.localPosition = new Vector3(0f, 0.16f, -3f);
            _camera.transform.LookAt(_pose.position);
            _camera.orthographic = true;
            _camera.orthographicSize = 0.68f;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 8f;
            _camera.cullingMask = 1 << previewLayer;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Color.clear;
            _camera.allowHDR = false;
            _camera.targetTexture = _texture;
            AddStudioLight("Warm key", previewLayer, new Vector3(26f, -22f, 0f), new Color(1f, 0.95f, 0.9f), 1.15f);
            AddStudioLight("Soft fill", previewLayer, new Vector3(-14f, 35f, 0f), new Color(0.84f, 0.93f, 1f), 0.52f);
            FitPortrait();
        }

        private void AddStudioLight(string name, int layer, Vector3 angles, Color color, float intensity)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(_stage.transform, false);
            light.transform.localRotation = Quaternion.Euler(angles);
            light.gameObject.layer = layer;
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.cullingMask = 1 << layer;
        }

        private void OnEnable()
        {
            if (_stage != null) _stage.SetActive(true);
        }

        private void OnDisable()
        {
            if (_stage != null) _stage.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_camera != null) _camera.targetTexture = null;
            if (_stage != null) Destroy(_stage);
            if (_texture == null) return;
            _texture.Release();
            Destroy(_texture);
        }

        private void OnRectTransformDimensionsChange()
        {
            if (_image != null) FitPortrait();
        }

        private void FitPortrait()
        {
            Rect rect = _image.rectTransform.rect;
            if (rect.width <= 0f || rect.height <= 0f) return;
            float aspect = rect.width / rect.height;
            float u = Mathf.Max(1f, aspect);
            float v = Mathf.Max(1f, 1f / aspect);
            _image.uvRect = new Rect((1f - u) * 0.5f, (1f - v) * 0.5f, u, v);
        }

        public void Celebrate() => _reaction = 1f;

        private void LateUpdate()
        {
            if (_pose == null) return;
            _idle += Time.unscaledDeltaTime;
            _reaction = Mathf.Max(0f, _reaction - Time.unscaledDeltaTime * 1.6f);
            float hop = Mathf.Sin(_reaction * Mathf.PI);
            float sway = Mathf.Sin(_idle * 1.55f);
            _pose.localPosition = new Vector3(0f, hop * 0.13f + Mathf.Sin(_idle * 3.1f) * 0.013f, 0f);
            _pose.localRotation = Quaternion.Euler(0f, 180f + 14f + sway * 10f + hop * 15f, sway * 1.5f + hop * 5f);
        }
    }
}
