using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 기지 HP, 유닛 사망, 전투 종료를 단방향(규칙 → 표현)으로 알린다.
    /// 표현 계층(오디오 등)은 이 계약만 구독하고 규칙 타입을 직접 찾지 않는다.
    /// </summary>
    public interface IBattleEvents
    {
        event Action<BattleSide, int> BaseHpChanged;

        /// <summary>유닛이 죽었다. 순서는 유닛 id, 진영, 전장 X 좌표.</summary>
        event Action<string, BattleSide, float> UnitDied;

        event Action<BattleResult> BattleEnded;
    }
}
