using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 전장 좌표의 단일 출처. 스폰·기지·정지선·카메라 범위를 한 곳에서 정한다.
    /// 프로토타입 v21 기준: 월드 36, 아군 기지 2.2, 적 기지 33.8, 화면 폭 16.5.
    /// </summary>
    public readonly struct BattleLayout
    {
        public const float DefaultWorldLength = 36f;
        public const float DefaultAllyBaseX = 2.2f;
        public const float DefaultEnemyBaseX = 33.8f;
        public const float DefaultViewSpan = 16.5f;
        public const float DefenseSlotSpacing = 0.55f;
        public const int DefenseFormationBands = 5;
        private const float MinDefenseOffsetFromBase = 0.6f;

        public float WorldLength { get; }
        public float AllyBaseX { get; }
        public float EnemyBaseX { get; }
        public float ViewSpan { get; }

        public static BattleLayout Default => new BattleLayout(
            DefaultWorldLength,
            DefaultAllyBaseX,
            DefaultEnemyBaseX,
            DefaultViewSpan);

        public BattleLayout(float worldLength, float allyBaseX, float enemyBaseX, float viewSpan)
        {
            if (worldLength <= 0f) throw new ArgumentOutOfRangeException(nameof(worldLength));
            if (allyBaseX < 0f) throw new ArgumentOutOfRangeException(nameof(allyBaseX));
            if (enemyBaseX <= allyBaseX) throw new ArgumentOutOfRangeException(nameof(enemyBaseX));
            if (enemyBaseX > worldLength) throw new ArgumentOutOfRangeException(nameof(enemyBaseX));
            if (viewSpan <= 0f || viewSpan > worldLength) throw new ArgumentOutOfRangeException(nameof(viewSpan));

            WorldLength = worldLength;
            AllyBaseX = allyBaseX;
            EnemyBaseX = enemyBaseX;
            ViewSpan = viewSpan;
        }

        // 웹 전투 원형의 방어선. 짧은 맵에서는 중앙을 넘지 않는다.
        public float AllyDefenseX(float range)
        {
            const float rangedThreshold = 2f;
            float offset = range > rangedThreshold ? 3f : 6.4f;
            return AllyBaseX + Math.Min(offset, (EnemyBaseX - AllyBaseX) * 0.5f);
        }

        /// <summary>방어 태세에서 유닛이 한 점에 겹치지 않도록 소환 순번별로 방어선 뒤쪽에 간격을 둔다.</summary>
        public float AllyDefenseX(float range, int formationSlot)
        {
            float front = AllyDefenseX(range);
            int band = ((formationSlot % DefenseFormationBands) + DefenseFormationBands) % DefenseFormationBands;
            float minFront = AllyBaseX + MinDefenseOffsetFromBase;
            return Math.Max(minFront, front - band * DefenseSlotSpacing);
        }

        // 황금빛 국경의 접선 지점에서 성소 앞까지 이어지는 수레 귀환로.
        public float EscortX(float progress)
        {
            float start = AllyBaseX + Math.Min(11.2f, (EnemyBaseX - AllyBaseX) * 0.5f);
            float end = Math.Min(AllyBaseX + 0.65f, start);
            return start + (end - start) * Math.Clamp(progress, 0f, 1f);
        }

        public float AllySpawnX => AllyBaseX;
        public float EnemySpawnX => EnemyBaseX;

        /// <summary>아군이 전진을 멈추는 지점 = 적 기지.</summary>
        public float AllyStopX => EnemyBaseX;

        /// <summary>적이 전진을 멈추는 지점 = 아군 기지.</summary>
        public float EnemyStopX => AllyBaseX;
    }
}
