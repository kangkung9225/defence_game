using System;
using DefenceGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    // A single mesh for moving unit ticks avoids one GameObject per combatant.
    public sealed class BattleMapUnits : MaskableGraphic
    {
        private IBattlefield _field;
        private float _length;
        private Action<IBattleUnit> _drawUnit;
        private VertexHelper _mesh;
        private float _nextRefresh;

        public void Bind(IBattlefield field, float length)
        {
            _field = field;
            _length = length;
            _drawUnit = DrawUnit;
            SetVerticesDirty();
        }

        private void Update()
        {
            if (_field == null || Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + 0.1f;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_field == null) return;
            _mesh = vh;
            _field.ForEachUnit(_drawUnit);
            _mesh = null;
        }

        private void DrawUnit(IBattleUnit unit)
        {
            if (!unit.IsAlive) return;
            Rect rect = rectTransform.rect;
            float x = Mathf.Lerp(rect.xMin + 1, rect.xMax - 1, unit.X / _length);
            float y = rect.center.y;
            Color32 tint = unit.Side == BattleSide.Ally ? new Color32(125, 236, 225, 255) : new Color32(251, 160, 94, 255);
            int index = _mesh.currentVertCount;
            _mesh.AddVert(new Vector3(x - 1, y - 4), tint, Vector2.zero);
            _mesh.AddVert(new Vector3(x - 1, y + 4), tint, Vector2.zero);
            _mesh.AddVert(new Vector3(x + 1, y + 4), tint, Vector2.zero);
            _mesh.AddVert(new Vector3(x + 1, y - 4), tint, Vector2.zero);
            _mesh.AddTriangle(index, index + 1, index + 2);
            _mesh.AddTriangle(index, index + 2, index + 3);
        }
    }
}
