#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Deadline4Sec.Dev.Trailer
{
    // Promo trailer renderer (editor only): a UI graphic made of convex
    // polygons (each a triangle fan, a colour per vertex), so diagonal panels,
    // slash blades, stripes and speed lines need no sprites. Points are in the
    // canvas' pixel space (x right, y down from the top-left corner); the
    // graphic's RectTransform sits on the canvas origin with no offset.
    public sealed class TrailerPoly : MaskableGraphic
    {
        private readonly List<Vector2> points = new List<Vector2>();
        private readonly List<Color32> colors = new List<Color32>();
        // Where each polygon starts in points (one fan per polygon).
        private readonly List<int> starts = new List<int>();
        private Vector2 canvasSize = new Vector2(1920f, 1080f);

        public void Begin(Vector2 size)
        {
            canvasSize = size;
            points.Clear();
            colors.Clear();
            starts.Clear();
        }

        public void Add(IReadOnlyList<Vector2> polygon, Color color)
        {
            starts.Add(points.Count);
            for (int i = 0; i < polygon.Count; i++)
            {
                points.Add(polygon[i]);
                colors.Add(color);
            }
        }

        public void Add(IReadOnlyList<Vector2> polygon, IReadOnlyList<Color> vertexColors)
        {
            starts.Add(points.Count);
            for (int i = 0; i < polygon.Count; i++)
            {
                points.Add(polygon[i]);
                colors.Add(vertexColors[Mathf.Min(i, vertexColors.Count - 1)]);
            }
        }

        public void End() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            for (int p = 0; p < starts.Count; p++)
            {
                int start = starts[p];
                int end = p + 1 < starts.Count ? starts[p + 1] : points.Count;
                if (end - start < 3)
                    continue;
                int first = vh.currentVertCount;
                for (int i = start; i < end; i++)
                {
                    // Canvas pixels (top-left origin) → this rect's local space.
                    Vector2 local = new Vector2(rect.xMin + points[i].x / canvasSize.x * rect.width,
                        rect.yMax - points[i].y / canvasSize.y * rect.height);
                    vh.AddVert(local, colors[i], Vector4.zero);
                }
                for (int i = 1; i < end - start - 1; i++)
                    vh.AddTriangle(first, first + i, first + i + 1);
            }
        }
    }
}
#endif
