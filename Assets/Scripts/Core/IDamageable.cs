namespace DefenceGame.Core
{
    /// <summary>
    /// 피해를 받을 수 있는 대상. 유닛과 기지가 같은 계약을 구현한다.
    /// </summary>
    public interface IDamageable
    {
        bool IsAlive { get; }
        float X { get; }
        void ApplyDamage(int amount);
    }
}
