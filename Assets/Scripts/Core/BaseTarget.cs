using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 기지를 IDamageable로 감싸 유닛이 공격할 수 있게 한다.
    /// 실제 HP/승패는 BattleState가 소유한다.
    /// </summary>
    public sealed class BaseTarget : IDamageable
    {
        private readonly BattleState _state;
        private readonly BattleSide _side;

        public BaseTarget(BattleState state, BattleSide side, float positionX)
        {
            _state = state ?? throw new ArgumentNullException(nameof(state));
            _side = side;
            X = positionX;
        }

        public float X { get; }
        public bool IsAlive => !_state.IsFinished && Hp > 0;
        public int Hp => _side == BattleSide.Ally ? _state.AllyBaseHp : _state.EnemyBaseHp;

        public void ApplyDamage(int amount)
        {
            if (!IsAlive)
            {
                return;
            }

            _state.ApplyBaseDamage(_side, amount);
        }
    }
}
