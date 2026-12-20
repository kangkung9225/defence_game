using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    // 전장 비율을 유지하고 필요 시 왼쪽 제목 영역만 어둡게 칠한다.
    internal sealed class FrontlinePanorama : RawImage
    {
        public bool UseVertexLeftFade = true;
        public Color Tint = Color.white;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            base.OnPopulateMesh(mesh);
            Rect rect = rectTransform.rect;
            if (texture == null || rect.width <= 0 || rect.height <= 0) return;

            float ratio = rect.width * texture.height / (rect.height * texture.width);
            var crop = new Vector2(Mathf.Min(1, ratio), Mathf.Min(1, 1 / ratio));
            UIVertex vertex = default;
            for (int i = 0; i < mesh.currentVertCount; i++)
            {
                mesh.PopulateUIVertex(ref vertex, i);
                Vector2 uv = vertex.uv0;
                vertex.color = UseVertexLeftFade
                    ? Color32.Lerp(new Color32(20, 38, 35, 255), (Color32)Tint, uv.x)
                    : (Color32)Tint;
                vertex.uv0 = Vector2.Scale(uv - Vector2.one * .5f, crop) + Vector2.one * .5f;
                mesh.SetUIVertex(vertex, i);
            }
        }
    }
}
