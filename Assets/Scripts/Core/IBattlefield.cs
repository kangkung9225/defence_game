using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 전장의 유닛 목록과 조회를 담당한다.
    /// 규칙 클래스는 이 계약만 알고, 실제 목록은 Core의 Battlefield가 관리한다.
    /// </summary>
    public interface IBattlefield
    {
        void Register(IBattleUnit unit);
        void Unregister(IBattleUnit unit);

        /// <summary>자신의 진영을 제외하고, fromX에서 maxRange 안에 있는 가장 가까운 유닛.</summary>
        IBattleUnit FindNearestEnemy(BattleSide selfSide, float fromX, float maxRange);

        /// <summary>같은 진영 중 fromX에서 maxRange 안에 있는 HP가 가장 낮은 유닛.</summary>
        IBattleUnit FindLowestHpAlly(BattleSide selfSide, float fromX, float maxRange);

        /// <summary>
        /// fromX 기준 radius 안의 적 유닛을 순회한다.
        /// 콜백 안에서 목록을 등록/해제하지 않는다(파괴는 다음 프레임에 반영된다).
        /// </summary>
        void ForEachEnemyInRange(BattleSide selfSide, float fromX, float radius, Action<IBattleUnit> action);

        /// <summary>살아있는 모든 유닛을 순회한다(카메라·집계용).</summary>
        void ForEachUnit(Action<IBattleUnit> action);
    }
}
