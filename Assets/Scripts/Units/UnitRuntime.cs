using System;
using DefenceGame.Core;

namespace DefenceGame.Units
{
    /// <summary>
    /// 유닛 하나의 이동·HP·공격 쿨다운 규칙. Transform·Animator·UI는 모른다.
    /// 타깃은 매 Tick마다 IBattlefield에 질의한다(스폰 시 고정하지 않는다).
    /// 표시는 UnitAgent/UnitView가 맡는다.
    /// </summary>
    public sealed class UnitRuntime : IBattleUnit
    {
        private readonly IAttackBehavior _behavior;
        private float _attackCooldown;

        public UnitRuntime(
            UnitSpec spec,
            BattleSide side,
            int lane,
            float startX,
            IAttackBehavior behavior = null)
        {
            Spec = spec;
            Side = side;
            Lane = lane;
            X = startX;
            Hp = spec.Hp;
            State = UnitState.Idle;
            _behavior = behavior ?? new MeleeAttackBehavior();
        }

        public UnitSpec Spec { get; }
        public BattleSide Side { get; }
        public int Lane { get; }
        public float X { get; private set; }
        public int Hp { get; private set; }
        public int MaxHp => Spec.Hp;
        public float DamageReduction => Spec.DamageReduction;
        public UnitState State { get; private set; }
        public bool IsAlive => State != UnitState.Dead;
        public bool IsDead => !IsAlive;

        /// <summary>공격 쿨다운이 준비됐으면 소모하고 true.</summary>
        public bool TryConsumeAttackCooldown()
        {
            if (_attackCooldown > 0f || IsDead)
            {
                return false;
            }

            _attackCooldown = Spec.AttackInterval;
            return true;
        }

        public void Tick(float deltaTime, IBattlefield battlefield, float enemyStopX, IDamageable enemyBase)
        {
            if (deltaTime <= 0f || IsDead)
            {
                return;
            }

            if (_attackCooldown > 0f)
            {
                _attackCooldown = Math.Max(0f, _attackCooldown - deltaTime);
            }

            IBattleUnit enemy = battlefield != null
                ? battlefield.FindNearestEnemy(Side, X, Spec.Range)
                : null;

            if (enemy != null)
            {
                State = UnitState.Attack;
                _behavior.TryAttack(this, enemy, battlefield);
                return;
            }

            if (enemyBase != null && enemyBase.IsAlive && Math.Abs(enemyBase.X - X) <= Spec.Range)
            {
                State = UnitState.Attack;
                _behavior.TryAttack(this, enemyBase, battlefield);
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
    }
}
