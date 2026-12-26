using UnityEngine;

namespace SatisfyRings.UI
{
    /// <summary>
    /// Fills its parent. On a screen too short for the layout (iPad) it shrinks the whole content evenly,
    /// so nothing overlaps and the sides get wider margins.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class MinHeightScaler : MonoBehaviour
    {
        public float MinHeight;

        private RectTransform _rect;
        private RectTransform _parent;
        private Vector2 _lastSize;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _parent = (RectTransform)_rect.parent;
        }

        private void LateUpdate()
        {
            Vector2 size = _parent.rect.size;
            if (size == _lastSize || size.y <= 0f) return;
            _lastSize = size;

            float scale = Mathf.Min(1f, size.y / MinHeight);
            _rect.anchorMin = _rect.anchorMax = _rect.pivot = new Vector2(0.5f, 0.5f);
            _rect.anchoredPosition = Vector2.zero;
            _rect.sizeDelta = size / scale;
            _rect.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
