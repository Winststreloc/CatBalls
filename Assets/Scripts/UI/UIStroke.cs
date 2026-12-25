using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SatisfyRings.UI
{
    /// <summary>
    /// Even outline around a text, like a classic meme caption. Unity's Outline draws only four copies,
    /// which leaves gaps at this thickness.
    /// </summary>
    public sealed class UIStroke : BaseMeshEffect
    {
        private const int Directions = 12;

        public Color32 Color = new(0, 0, 0, 255);
        public float Width = 6f;

        private static readonly List<UIVertex> Source = new();
        private static readonly List<UIVertex> Result = new();

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            Source.Clear();
            Result.Clear();
            vh.GetUIVertexStream(Source);
            for (int i = 0; i < Directions; i++)
            {
                float angle = i * Mathf.PI * 2f / Directions;
                AddCopy(Mathf.Cos(angle) * Width, Mathf.Sin(angle) * Width);
            }
            AddCopy(0f, -Width * 1.6f); // a little heavier below, like the buttons
            Result.AddRange(Source);
            vh.Clear();
            vh.AddUIVertexTriangleStream(Result);
        }

        private void AddCopy(float x, float y)
        {
            foreach (var vertex in Source)
            {
                var copy = vertex;
                copy.position += new Vector3(x, y, 0f);
                copy.color = Color;
                Result.Add(copy);
            }
        }
    }
}
