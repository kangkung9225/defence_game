using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    // 투명한 중심을 가진 8톱니 아이콘. 글꼴과 관계없이 같은 형태로 표시한다.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class SettingsGear : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            float radius = Mathf.Min(rect.width, rect.height) * .5f;
            const int segments = 48;
            for (int i = 0; i < segments; i++)
            {
                float angle = 2 * Mathf.PI * i / segments;
                Vector2 axis = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                int tooth = i % 6;
                float outerRadius = tooth == 1 || tooth == 2 ? 1 : .78f;
                mesh.AddVert(rect.center + axis * outerRadius, color, Vector2.zero);
                mesh.AddVert(rect.center + axis * .36f, color, Vector2.zero);
                int outer = i * 2;
                int next = ((i + 1) % segments) * 2;
                mesh.AddTriangle(outer, outer + 1, next);
                mesh.AddTriangle(next, outer + 1, next + 1);
            }
        }
    }
}
