using DefenceGame.Core;
using UnityEngine;

namespace DefenceGame.UI
{
    public sealed class SanctuaryBlastView : MonoBehaviour
    {
        private const int RingSegments = 48;
        private const float ShotSpacing = 0.065f;
        private const float ShotLife = 0.26f;
        private const float ImpactLife = 0.42f;
        private readonly LineRenderer[] _beams = new LineRenderer[3];
        private readonly LineRenderer[] _halos = new LineRenderer[3];
        private LineRenderer _ring, _ringShadow;
        private Vector3 _muzzle;
        private Vector3 _target;
        private float _radius;
        private float _elapsed;
        private bool _striking;

        public void Initialize(BattleLayout layout, float radius, Material material)
        {
            _muzzle = new Vector3(layout.AllyBaseX + 1.0f, 1.35f);
            _radius = radius;
            _ring = CreateLine("Target", material, new Color32(255, 214, 109, 235), 0.05f);
            _ringShadow = CreateLine("Target outline", material, new Color32(86, 52, 25, 200), 0.10f);
            _ringShadow.sortingOrder = 11;
            _ringShadow.loop = true;
            _ringShadow.positionCount = RingSegments;
            _ring.loop = true;
            _ring.positionCount = RingSegments;
            for (int i = 0; i < _beams.Length; i++)
            {
                _beams[i] = CreateLine("Ray " + (i + 1), material, Color.white, 0.12f);
                _halos[i] = CreateLine("Ray halo " + (i + 1), material, new Color32(30, 194, 255, 135), 0.28f);
                _halos[i].sortingOrder = 11;
            }
            enabled = false;
        }

        private LineRenderer CreateLine(string label, Material material, Color tint, float width)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            var line = child.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.sortingOrder = 12;
            line.startColor = tint;
            line.endColor = tint;
            line.widthMultiplier = width;
            line.numCapVertices = 3;
            line.enabled = false;
            return line;
        }

        public void Aim(float x)
        {
            _striking = false;
            _elapsed = 0;
            _target = new Vector3(x, -0.28f);
            _ring.startColor = _ring.endColor = new Color32(255, 214, 109, 235);
            DrawRing(_radius);
            _ring.enabled = _ringShadow.enabled = true;
            enabled = true;
        }

        public void Strike(float x)
        {
            _target.x = x;
            _striking = true;
            _ringShadow.enabled = false;
            _elapsed = 0;
            DrawImpact();
        }

        public void Tick(float deltaTime)
        {
            if (!enabled || !_striking || deltaTime <= 0) return;
            _elapsed += deltaTime;
            DrawImpact();
            if (_elapsed >= ImpactLife) Clear();
        }

        private void DrawRing(float radius)
        {
            for (int i = 0; i < RingSegments; i++)
            {
                float angle = i * 2f * Mathf.PI / RingSegments;
                var position = _target + new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius * 0.17f);
                _ring.SetPosition(i, position);
                if (!_striking) _ringShadow.SetPosition(i, position);
            }
        }

        private void DrawImpact()
        {
            float t = Mathf.Clamp01(_elapsed / ImpactLife);
            _ring.startColor = _ring.endColor = new Color(0.56f, 0.96f, 1f, 1f - t);
            DrawRing(_radius * Mathf.Lerp(0.45f, 1f, t));
            for (int i = 0; i < _beams.Length; i++)
            {
                float age = _elapsed - i * ShotSpacing;
                var beam = _beams[i];
                var halo = _halos[i];
                beam.enabled = halo.enabled = age >= 0 && age < ShotLife;
                if (!beam.enabled) continue;
                float offset = i - 1;
                var start = _muzzle + Vector3.up * offset * 0.06f;
                var end = _target + new Vector3(offset * 0.54f, 0.38f + offset * 0.24f);
                beam.SetPosition(0, start);
                beam.SetPosition(1, end);
                halo.SetPosition(0, start);
                halo.SetPosition(1, end);
                float fade = 1f - age / ShotLife;
                beam.startColor = new Color(0.63f, 0.95f, 1f, fade);
                beam.endColor = new Color(1f, 1f, 1f, fade);
                beam.widthMultiplier = 0.10f * fade;
                halo.widthMultiplier = 0.30f * fade;
            }
        }

        public void Clear()
        {
            _ring.enabled = _ringShadow.enabled = false;
            foreach (var halo in _halos) halo.enabled = false;
            foreach (var beam in _beams) beam.enabled = false;
            enabled = false;
        }
    }
}
