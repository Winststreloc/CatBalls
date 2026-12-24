using UnityEngine;
using UnityEngine.EventSystems;

namespace SatisfyRings.UI
{
    /// <summary>
    /// Smooth Apple-style spring scale feedback on pointer press/release using unscaled time.
    /// </summary>
    public sealed class UIButtonSpring : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private float _scale = 1f;
        private float _velocity;
        private float _target = 1f;

        public void OnPointerDown(PointerEventData eventData)
        {
            _target = 0.94f;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _target = 1f;
            _velocity = Mathf.Max(_velocity, 1.4f);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _target = 1f;
        }

        public void Punch(float impulse = 2.6f)
        {
            _scale = 0.90f;
            _target = 1f;
            _velocity = impulse;
        }

        private void OnDisable()
        {
            _scale = 1f;
            _target = 1f;
            _velocity = 0f;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            if (Mathf.Approximately(_scale, _target) && Mathf.Abs(_velocity) < 0.001f)
                return;

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            const float stiffness = 360f;
            const float damping = 24f;
            float force = (_target - _scale) * stiffness;
            _velocity += force * dt;
            _velocity *= Mathf.Exp(-damping * dt);
            _scale += _velocity * dt;

            if (Mathf.Abs(_target - _scale) < 0.001f && Mathf.Abs(_velocity) < 0.01f)
            {
                _scale = _target;
                _velocity = 0f;
            }

            transform.localScale = new Vector3(_scale, _scale, 1f);
        }
    }
}
