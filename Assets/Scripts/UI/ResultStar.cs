using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    // 별점과 섬광을 화면 배율에 맞춰 그린다. 폰트의 별표 글리프에 의존하지 않는다.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ResultStar : MaskableGraphic
    {
        public int Tips { get; set; } = 5;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            mesh.AddVert(rect.center, color, Vector2.zero);
            int count = Tips * 2;
            for (int i = 0; i < count; i++)
            {
                float angle = Mathf.PI * (0.5f + i * 2f / count);
                float radius = i % 2 == 0 ? .5f : Tips == 4 ? .08f : .23f;
                var point = new Vector2(Mathf.Cos(angle) * rect.width, Mathf.Sin(angle) * rect.height);
                mesh.AddVert(rect.center + point * radius, color, Vector2.zero);
            }
            for (int i = 0; i < count; i++)
                mesh.AddTriangle(0, (i + 1) % count + 1, i + 1);
        }
    }
}
