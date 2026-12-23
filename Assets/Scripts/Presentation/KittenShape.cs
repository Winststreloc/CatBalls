using UnityEngine;
using UnityEngine.UI;

namespace SatisfyRings.Presentation
{
    internal sealed class KittenShape : MaskableGraphic
    {
        private Vector2[] _outline;
        private float _lineWidth;
        private Color _shade;
        private float _bottom;
        private float _top;
        private const int JoinSegments = 12;

        public void SetShape(Vector2[] outline, Color fill, Color shade, float lineWidth = 0f)
        {
            _outline = outline;
            _lineWidth = lineWidth;
            _shade = shade;
            _bottom = _top = outline[0].y;
            foreach (var point in outline)
            {
                _bottom = Mathf.Min(_bottom, point.y);
                _top = Mathf.Max(_top, point.y);
            }
            color = fill;
            raycastTarget = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (_outline == null) return;

            if (_lineWidth > 0f)
            {
                for (int i = 1; i < _outline.Length; i++)
                {
                    Vector2 start = _outline[i - 1];
                    Vector2 end = _outline[i];
                    Vector2 normal = Vector2.Perpendicular((end - start).normalized) * _lineWidth * 0.5f;
                    int index = mesh.currentVertCount;
                    mesh.AddVert(start - normal, color, Vector2.zero);
                    mesh.AddVert(start + normal, color, Vector2.zero);
                    mesh.AddVert(end + normal, color, Vector2.zero);
                    mesh.AddVert(end - normal, color, Vector2.zero);
                    mesh.AddTriangle(index, index + 1, index + 2);
                    mesh.AddTriangle(index, index + 2, index + 3);
                }
                foreach (var point in _outline)
                    AddRoundJoin(mesh, point);
                return;
            }

            for (int i = 0; i < _outline.Length; i++)
                mesh.AddVert(_outline[i], Color.Lerp(_shade, color, Mathf.InverseLerp(_bottom, _top, _outline[i].y)), Vector2.zero);
            for (int i = 1; i < _outline.Length - 1; i++)
                mesh.AddTriangle(0, i, i + 1);
        }

        private void AddRoundJoin(VertexHelper mesh, Vector2 point)
        {
            int center = mesh.currentVertCount;
            mesh.AddVert(point, color, Vector2.zero);
            for (int i = 0; i < JoinSegments; i++)
            {
                float angle = i * (2f * Mathf.PI / JoinSegments);
                var offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (_lineWidth * 0.5f);
                mesh.AddVert(point + offset, color, Vector2.zero);
            }
            for (int i = 0; i < JoinSegments; i++)
                mesh.AddTriangle(center, center + i + 1, center + (i + 1) % JoinSegments + 1);
        }
    }
}
