using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    // Taper the two ends into the battlefield without an extra texture.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class HeroCutInRibbon : MaskableGraphic
    {
        public Color Accent { get; set; }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            var ink = new Color32(17, 38, 42, 240);
            AddStrip(mesh, rect, 0, 1, ink);
            AddStrip(mesh, rect, 0, 0.025f, Accent);
            AddStrip(mesh, rect, 0.986f, 1, new Color32(224, 196, 137, 225));
        }

        private static void AddStrip(VertexHelper mesh, Rect r, float bottom, float top, Color tint)
        {
            int start = mesh.currentVertCount;
            for (int i = 0; i < 4; i++)
            {
                float t = i == 0 ? 0 : i == 1 ? 0.12f : i == 2 ? 0.84f : 1;
                Color color = tint;
                if (i == 0 || i == 3) color.a = 0;
                float x = Mathf.Lerp(r.xMin, r.xMax - 16, t);
                mesh.AddVert(new Vector3(x + bottom * 16, Mathf.Lerp(r.yMin, r.yMax, bottom)), color, Vector2.zero);
                mesh.AddVert(new Vector3(x + top * 16, Mathf.Lerp(r.yMin, r.yMax, top)), color, Vector2.zero);
                if (i == 0) continue;
                int v = start + i * 2;
                mesh.AddTriangle(v - 2, v - 1, v);
                mesh.AddTriangle(v, v - 1, v + 1);
            }
        }
    }
}
