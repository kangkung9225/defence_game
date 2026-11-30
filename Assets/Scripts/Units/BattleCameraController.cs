using DefenceGame.Core;
using UnityEngine;

namespace DefenceGame.Units
{
    /// <summary>
    /// 아군 전방 유닛을 따라가는 카메라. 전장 폭(ViewSpan)이 항상 화면에 차도록 크기를 맞춘다.
    /// 좌표 계산은 Core의 CameraFocus가 담당하고, 여기서는 보간·적용만 한다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BattleCameraController : MonoBehaviour
    {
        private const float FollowSharpness = 3.5f;
        private const float MinAspect = 0.1f;

        private Camera _camera;
        private BattleLayout _layout;
        private IBattlefield _battlefield;
        private IClock _clock;
        private float _centerX;

        private float? _manualCenter;

        public void SetMapFocus(float ratio)
        {
            float halfSpan = _layout.ViewSpan * 0.5f;
            _manualCenter = Mathf.Clamp(ratio * _layout.WorldLength, halfSpan, _layout.WorldLength - halfSpan);
        }

        public void FollowFront() => _manualCenter = null;

        public void Initialize(Camera targetCamera, BattleLayout layout, IBattlefield battlefield, IClock clock)
        {
            _camera = targetCamera;
            _layout = layout;
            _battlefield = battlefield;
            _clock = clock;

            if (_camera == null)
            {
                return;
            }

            _camera.orthographic = true;
            _centerX = CameraFocus.ComputeCenter(layout.AllyBaseX, false, layout);
            Apply(_centerX);
        }

        private void LateUpdate()
        {
            if (_camera == null)
            {
                return;
            }

            float deltaTime = _clock != null ? _clock.DeltaTime : Time.deltaTime;
            if (_manualCenter.HasValue)
            {
                _centerX = _manualCenter.Value;
                Apply(_centerX);
                return;
            }

            float allyFrontX = 0f;
            bool hasAlly = false;

            _battlefield?.ForEachUnit(unit =>
            {
                if (unit.Side != BattleSide.Ally || !unit.IsAlive)
                {
                    return;
                }

                if (!hasAlly || unit.X > allyFrontX)
                {
                    allyFrontX = unit.X;
                    hasAlly = true;
                }
            });

            float targetX = CameraFocus.ComputeCenter(allyFrontX, hasAlly, _layout);
            float t = 1f - Mathf.Exp(-FollowSharpness * Mathf.Max(0f, deltaTime));
            _centerX = Mathf.Lerp(_centerX, targetX, t);
            Apply(_centerX);
        }

        private void Apply(float centerX)
        {
            Vector3 position = _camera.transform.position;
            _camera.transform.position = new Vector3(centerX, position.y, position.z);
            _camera.orthographicSize = CameraFocus.OrthographicSize(
                _layout,
                Mathf.Max(MinAspect, _camera.aspect));
        }
    }
}
