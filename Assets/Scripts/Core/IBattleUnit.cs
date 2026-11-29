namespace DefenceGame.Core
{
    /// <summary>
    /// 전장에 설 수 있는 피해 대상. 진영과 최대 HP, 피해 감소를 노출한다.
    /// 기지(BaseTarget)는 IBattleUnit이 아니며, 유닛만 이 계약을 구현한다.
    /// </summary>
    public interface IBattleUnit : IDamageable
    {
        BattleSide Side { get; }
        int Hp { get; }
        int MaxHp { get; }
        float DamageReduction { get; }
    }
}
