using System;
using DefenceGame.Core;

namespace DefenceGame.Units
{
    /// <summary>
    /// 유닛 하나의 전투 상태(전진 → 공격 → 사망)와 HP를 관리하는 순수 규칙 객체.
    /// Transform·Animator·프리팹을 모른다. 표현은 UnitAgent/UnitView가 담당한다.
    /// </summary>
    public sealed class UnitRuntime : IDamageable
    {
        private float _attackCooldown;

        public UnitRuntime(UnitSpec spec, BattleSide side, int lane, float startX)
        {
            Spec = spec;
            Side = side;
            Lane = lane;
            X = startX;
            Hp = spec.Hp;
            State = UnitState.Idle;
        }

        public UnitSpec Spec { get; }
        public BattleSide Side { get; }
        public int Lane { get; }
        public float X { get; private set; }
        public int Hp { get; private set; }
        public UnitState State { get; private set; }
        public bool IsAlive => State != UnitState.Dead;
        public bool IsDead => !IsAlive;

        public void Tick(float deltaTime, float enemyStopX, IDamageable target)
        {
            if (deltaTime <= 0f || IsDead)
            {
                return;
            }

            if (_attackCooldown > 0f)
            {
                _attackCooldown = Math.Max(0f, _attackCooldown - deltaTime);
            }

            if (target != null && target.IsAlive && Math.Abs(target.X - X) <= Spec.Range)
            {
                State = UnitState.Attack;
                Strike(target);
                return;
            }

            if (Math.Abs(enemyStopX - X) <= Spec.Range)
            {
                State = UnitState.Attack;
                return;
            }

            State = UnitState.Advance;
            float direction = Math.Sign(enemyStopX - X);
            if (direction == 0)
            {
                return;
            }

            float next = X + direction * Spec.MoveSpeed * deltaTime;
            if ((enemyStopX - next) * direction < 0f)
            {
                next = enemyStopX;
            }

            X = next;
        }

        public void ApplyDamage(int amount)
        {
            if (amount <= 0 || IsDead)
            {
                return;
            }

            Hp = Math.Max(0, Hp - amount);
            if (Hp == 0)
            {
                State = UnitState.Dead;
            }
        }

        private void Strike(IDamageable target)
        {
            if (_attackCooldown > 0f)
            {
                return;
            }

            _attackCooldown = Spec.AttackInterval;
            target.ApplyDamage(Spec.Attack);
        }
    }
}
