using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    // 광선은 컷인과 같은 Canvas에서 그린다. 전장의 암막은 광선 아래에 있다.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class IrisBeamGraphic : MaskableGraphic
    {
        public const float Seconds = 0.44f;
        public Vector2 Origin { get; private set; }
        public Vector2 Impact { get; private set; }
        private float _age;

        public void SetShot(Vector2 origin, Vector2 impact, float age)
        {
            if (origin == Origin && impact == Impact && age == _age) return;
            Origin = origin;
            Impact = impact;
            _age = age;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Vector2 path = Impact - Origin;
            if (path.sqrMagnitude < 1f) return;

            float scale = rectTransform.rect.height / 720f;
            float remaining = 1f - Mathf.Clamp01(_age / Seconds);
            float light = remaining * remaining;
            Vector2 direction = path.normalized;
            Vector2 across = new Vector2(-direction.y, direction.x);
            // 얇은 중심선이 타격 프레임에 닿고, 바로 뒤에서 가장 밝은 빛이 지나간다.
            float pulse = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_age / 0.11f));
            float width = (1.5f + 15f * light) * scale;
            const int sections = 18;
            for (int i = 0; i <= sections; i++)
            {
                float t = (float)i / sections;
                float flare = Mathf.Max(0f, 1f - Mathf.Abs(t - pulse) * 5f) * light;
                float taper = Mathf.Lerp(1f, 0.42f, t);
                if (i == sections) taper = 0.08f;
                Vector2 center = Origin + path * t;
                AddSection(mesh, center, across * width * (0.55f + flare) * taper, remaining);
            }

            float lensFlash = Mathf.Clamp01(1f - _age / 0.16f);
            AddGlint(mesh, Origin, 15f * scale * lensFlash, new Color(1f, 0.95f, 0.73f, lensFlash));
            float impactFlash = Mathf.Clamp01(1f - Mathf.Abs(_age - 0.11f) / 0.11f);
            AddGlint(mesh, Impact, 13f * scale * impactFlash, new Color(0.82f, 1f, 1f, impactFlash));
        }

        private static void AddSection(VertexHelper mesh, Vector2 center, Vector2 radius, float opacity)
        {
            var clear = new Color(0.2f, 0.78f, 1f, 0f);
            var halo = new Color(0.27f, 0.86f, 1f, opacity * 0.52f);
            var core = new Color(0.98f, 1f, 0.95f, opacity);
            int row = mesh.currentVertCount;
            mesh.AddVert(center - radius, clear, Vector2.zero);
            mesh.AddVert(center - radius * 0.46f, halo, Vector2.zero);
            mesh.AddVert(center - radius * 0.13f, core, Vector2.zero);
            mesh.AddVert(center + radius * 0.13f, core, Vector2.zero);
            mesh.AddVert(center + radius * 0.46f, halo, Vector2.zero);
            mesh.AddVert(center + radius, clear, Vector2.zero);
            if (row == 0) return;
            for (int i = row; i < row + 5; i++)
            {
                mesh.AddTriangle(i - 6, i - 5, i);
                mesh.AddTriangle(i, i - 5, i + 1);
            }
        }

        private static void AddGlint(VertexHelper mesh, Vector2 center, float radius, Color color)
        {
            if (radius < 0.1f) return;
            int start = mesh.currentVertCount;
            mesh.AddVert(center, color, Vector2.zero);
            color.a = 0;
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4;
                float r = i % 2 == 0 ? radius : radius * 0.28f;
                Vector2 point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r;
                mesh.AddVert(point, color, Vector2.zero);
            }
            for (int i = 0; i < 8; i++) mesh.AddTriangle(start, start + 1 + (i + 1) % 8, start + 1 + i);
        }
    }
}
