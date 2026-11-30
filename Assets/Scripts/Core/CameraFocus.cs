using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 카메라가 비출 중심 좌표를 계산한다. 월드 밖으로 나가지 않게 클램프한다.
    /// 표시 계층은 이 결과만 사용하고 좌표 규칙을 다시 계산하지 않는다.
    /// </summary>
    public static class CameraFocus
    {
        public const float LookAhead = 2f;

        public static float ComputeCenter(float allyFrontX, bool hasAlly, BattleLayout layout)
        {
            float focus = hasAlly ? allyFrontX + LookAhead : layout.AllyBaseX + LookAhead;
            float halfSpan = layout.ViewSpan * 0.5f;
            float minCenter = halfSpan;
            float maxCenter = layout.WorldLength - halfSpan;

            if (maxCenter < minCenter)
            {
                return layout.WorldLength * 0.5f;
            }

            return Math.Clamp(focus, minCenter, maxCenter);
        }

        /// <summary>화면 폭(ViewSpan)을 보여주는 직교 카메라 크기.</summary>
        public static float OrthographicSize(BattleLayout layout, float aspect)
        {
            float safeAspect = Math.Max(0.1f, aspect);
            return layout.ViewSpan / (2f * safeAspect);
        }
    }
}
