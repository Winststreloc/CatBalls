using UnityEngine;

namespace SatisfyRings.Core
{
    /// <summary>
    /// Subtle trauma-based screen shake and micro zoom punch for satisfying ring breaks.
    /// </summary>
    public class CameraJuice : MonoBehaviour
    {
        public static CameraJuice Instance { get; private set; }

        public static void ResetStatic() => Instance = null;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private Camera _cam;
        private Vector3 _basePosition;
        private float _baseOrthoSize = 7.5f;
        private float _trauma;
        private float _zoomPunch;

        private void Awake()
        {
            Instance = this;
            _cam = GetComponent<Camera>();
            _basePosition = transform.position;
            if (_cam != null)
            {
                _baseOrthoSize = _cam.orthographicSize;
            }
        }

        public void SetBaseOrthoSize(float size)
        {
            _baseOrthoSize = size;
            if (_cam != null)
                _cam.orthographicSize = size;
        }

        public void AddShake(float amount)
        {
            _trauma = Mathf.Clamp01(_trauma + amount);
        }

        public void AddZoomPunch(float amount)
        {
            _zoomPunch = Mathf.Clamp(_zoomPunch + amount, 0f, 0.6f);
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;

            if (_trauma > 0.001f)
            {
                float shake = _trauma * _trauma * 0.28f;
                float ox = (Mathf.PerlinNoise(Time.unscaledTime * 35f, 0.1f) * 2f - 1f) * shake;
                float oy = (Mathf.PerlinNoise(0.2f, Time.unscaledTime * 35f) * 2f - 1f) * shake;
                transform.position = _basePosition + new Vector3(ox, oy, 0f);
                _trauma = Mathf.Max(0f, _trauma - dt * 2.8f);
            }
            else
            {
                transform.position = _basePosition;
            }

            if (_cam != null)
            {
                if (_zoomPunch > 0.001f)
                {
                    _cam.orthographicSize = _baseOrthoSize - _zoomPunch;
                    _zoomPunch = Mathf.Lerp(_zoomPunch, 0f, dt * 12f);
                }
                else
                {
                    _cam.orthographicSize = _baseOrthoSize;
                }
            }
        }
    }
}
