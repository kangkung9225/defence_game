using DefenceGame.Core;

namespace DefenceGame.Units
{
    /// <summary>
    /// 유닛의 공격 방식을 분리하는 계약.
    /// 이동·쿨다운은 UnitRuntime이, 타깃 선택은 UnitRuntime이 IBattlefield로 수행하고,
    /// 이 클래스는 "때리는 방법"만 담당한다.
    /// </summary>
    public interface IAttackBehavior
    {
        /// <summary>쿨다운이 준비됐으면 공격하고 true. 대상이 없거나 쿨다운이면 false.</summary>
        bool TryAttack(UnitRuntime self, IDamageable target, IBattlefield battlefield);
    }
}
