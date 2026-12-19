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
        public int AttackCount { get; private set; }

        private float _shieldTime, _fortifyTime, _fortification, _stoppedTime;
        public int Shield { get; private set; }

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
        public float AttackRechargeMultiplier { get; set; } = 1f;
        public UnitState State { get; private set; }
        public bool IsAlive => State != UnitState.Dead;
        public bool IsDead => !IsAlive;

        /// <summary>공격을 실제로 발동한 순간 대상의 X 좌표와 함께 발생한다(표현 계층 연출용).</summary>
        public event Action<float> Attacked;

        internal void NotifyAttacked(float targetX)
        {
            AttackCount++;
            Attacked?.Invoke(targetX);
        }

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

        public void Tick(float deltaTime, IBattlefield battlefield, float enemyStopX, IDamageable enemyBase, float? defenseX = null)
        {
            if (deltaTime <= 0f || IsDead)
            {
                return;
            }

            _shieldTime -= deltaTime;
            if (_shieldTime <= 0) Shield = 0;
            _fortifyTime -= deltaTime;
            if (_stoppedTime > 0)
            {
                float held = Math.Min(deltaTime, _stoppedTime);
                _stoppedTime -= held;
                deltaTime -= held;
                State = UnitState.Idle;
                if (deltaTime <= 0) return;
            }

            if (_attackCooldown > 0f)
            {
                _attackCooldown = Math.Max(0f, _attackCooldown - deltaTime * AttackRechargeMultiplier);
            }

            if (defenseX.HasValue && X > defenseX.Value)
            {
                MoveTowards(defenseX.Value, deltaTime);
                return;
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

            if (defenseX.HasValue)
            {
                if (X < defenseX.Value) MoveTowards(defenseX.Value, deltaTime);
                else State = UnitState.Idle;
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

            MoveTowards(enemyStopX, deltaTime);
        }

        private void MoveTowards(float destination, float deltaTime)
        {
            State = UnitState.Advance;
            float distance = destination - X;
            float step = Spec.MoveSpeed * deltaTime;
            X = Math.Abs(distance) <= step ? destination : X + Math.Sign(distance) * step;
        }

        public void KnockBackTowards(float baseX, float distance)
        {
            if (IsDead || distance <= 0f) return;
            float offset = baseX - X;
            X += Math.Sign(offset) * Math.Min(Math.Abs(offset), distance);
        }

        /// <summary>공격자 진행 방향으로 넉백한다(아군은 오른쪽, 적군은 왼쪽으로 밀림).</summary>
        public void PushAwayFrom(BattleSide attackerSide, float distance)
        {
            if (IsDead || distance <= 0f) return;
            float dir = attackerSide == BattleSide.Ally ? 1f : -1f;
            float next = X + dir * distance;
            X = attackerSide == BattleSide.Enemy ? Math.Max(0.2f, next) : next;
        }

        public void Heal(int amount)
        {
            if (IsAlive && amount > 0) Hp = Math.Min(MaxHp, Hp + amount);
        }

        public void Protect(int shield, float seconds)
        {
            Shield = Math.Max(Shield, shield);
            _shieldTime = Math.Max(_shieldTime, seconds);
        }

        public void Fortify(float reduction, float seconds)
        {
            _fortification = reduction;
            _fortifyTime = seconds;
        }

        public void StopFor(float seconds) => _stoppedTime = Math.Max(_stoppedTime, seconds);

        public void ApplyDamage(int amount)
        {
            if (amount <= 0 || IsDead)
            {
                return;
            }

            if (_fortifyTime > 0) amount = (int)Math.Round(amount * (1f - _fortification));
            int absorbed = Math.Min(Shield, amount);
            Shield -= absorbed;
            Hp = Math.Max(0, Hp - (amount - absorbed));
            if (Hp == 0)
            {
                State = UnitState.Dead;
            }
        }
    }
}
