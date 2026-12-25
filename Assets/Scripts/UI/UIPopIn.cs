using UnityEngine;

namespace SatisfyRings.UI
{
    /// <summary>Scales a card up quickly each time it appears. Uses unscaled time, so it also runs while paused.</summary>
    public sealed class UIPopIn : MonoBehaviour
    {
        private const float Duration = 0.18f;
        private const float StartScale = 0.92f;

        private float _time;

        private void OnEnable()
        {
            _time = 0f;
            Apply(0f);
        }

        private void Update()
        {
            if (_time >= Duration) return;
            _time = Mathf.Min(Duration, _time + Mathf.Min(Time.unscaledDeltaTime, 0.05f));
            Apply(_time / Duration);
        }

        private void Apply(float t)
        {
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);
            float scale = Mathf.Lerp(StartScale, 1f, eased);
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
