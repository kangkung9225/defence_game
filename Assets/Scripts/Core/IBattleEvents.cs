using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 기지 HP, 유닛 사망, 전투 종료를 한 방향(규칙 → 표현)으로 알린다.
    /// </summary>
    public interface IBattleEvents
    {
        event Action<BattleSide, int> BaseHpChanged;
        event Action<string> UnitDied;
        event Action<BattleResult> BattleEnded;
    }
}
