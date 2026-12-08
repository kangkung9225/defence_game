using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    // 전장 비율을 유지하고 제목 아래만 어둡게 칠한다.
    internal sealed class FrontlinePanorama : RawImage
    {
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
                vertex.color = Color32.Lerp(new Color32(24, 37, 36, 255), Color.white, uv.x);
                vertex.uv0 = Vector2.Scale(uv - Vector2.one * .5f, crop) + Vector2.one * .5f;
                mesh.SetUIVertex(vertex, i);
            }
        }
    }
}
