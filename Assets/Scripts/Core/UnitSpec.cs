using System;

namespace DefenceGame.Core
{
    public enum UnitRole
    {
        Melee,
        Ranged,
        Support
    }

    /// <summary>
    /// 유닛 한 종의 불변 수치. ScriptableObject(Data)가 이 값으로 변환해 넘긴다.
    /// TrainingSeconds는 "훈련 시간"이 아니라 소환 후 카드 재사용 대기(쿨다운)다.
    /// </summary>
    public readonly struct UnitSpec
    {
        public string Id { get; }
        public int Hp { get; }
        public int Attack { get; }
        public float Range { get; }
        public float AttackInterval { get; }
        public float MoveSpeed { get; }
        public int MaterialCost { get; }
        public int EmitterCost { get; }
        public float TrainingSeconds { get; }
        public UnitRole Role { get; }
        public float DamageReduction { get; }
        public float SplashRadius { get; }
        public float Knockback { get; }
        public float ProjectileSpeed { get; }
        public float HpRegenPerSecond { get; }
        public int BarrierHp { get; }
        public float BarrierDurationSeconds { get; }
        public int ManaReward { get; }
        public int PointReward { get; }
        public bool IsBoss { get; }

        /// <summary>카드 재사용 대기 시간(초). TrainingSeconds와 같은 값이다.</summary>
        public float CooldownSeconds => TrainingSeconds;

        public UnitSpec(
            string id,
            int hp,
            int attack,
            float range,
            float attackInterval,
            float moveSpeed,
            int materialCost,
            int emitterCost,
            float trainingSeconds,
            UnitRole role = UnitRole.Melee,
            float damageReduction = 0f,
            float splashRadius = 0f,
            float knockback = 0f,
            float projectileSpeed = 0f,
            float hpRegenPerSecond = 0f,
            int barrierHp = 0,
            float barrierDurationSeconds = 0f,
            int manaReward = 0,
            int pointReward = 0,
            bool isBoss = false)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Unit id is required.", nameof(id));
            }

            if (hp <= 0) throw new ArgumentOutOfRangeException(nameof(hp));
            if (attack < 0) throw new ArgumentOutOfRangeException(nameof(attack));
            if (range <= 0f) throw new ArgumentOutOfRangeException(nameof(range));
            if (attackInterval <= 0f) throw new ArgumentOutOfRangeException(nameof(attackInterval));
            if (moveSpeed < 0f) throw new ArgumentOutOfRangeException(nameof(moveSpeed));
            if (materialCost < 0) throw new ArgumentOutOfRangeException(nameof(materialCost));
            if (emitterCost < 0) throw new ArgumentOutOfRangeException(nameof(emitterCost));
            if (trainingSeconds < 0f) throw new ArgumentOutOfRangeException(nameof(trainingSeconds));
            if (damageReduction < 0f || damageReduction >= 1f) throw new ArgumentOutOfRangeException(nameof(damageReduction));
            if (splashRadius < 0f) throw new ArgumentOutOfRangeException(nameof(splashRadius));
            if (knockback < 0f) throw new ArgumentOutOfRangeException(nameof(knockback));
            if (projectileSpeed < 0f) throw new ArgumentOutOfRangeException(nameof(projectileSpeed));
            if (hpRegenPerSecond < 0f) throw new ArgumentOutOfRangeException(nameof(hpRegenPerSecond));
            if (barrierHp < 0) throw new ArgumentOutOfRangeException(nameof(barrierHp));
            if (barrierDurationSeconds < 0f) throw new ArgumentOutOfRangeException(nameof(barrierDurationSeconds));
            if (manaReward < 0) throw new ArgumentOutOfRangeException(nameof(manaReward));
            if (pointReward < 0) throw new ArgumentOutOfRangeException(nameof(pointReward));

            Id = id;
            Hp = hp;
            Attack = attack;
            Range = range;
            AttackInterval = attackInterval;
            MoveSpeed = moveSpeed;
            MaterialCost = materialCost;
            EmitterCost = emitterCost;
            TrainingSeconds = trainingSeconds;
            Role = role;
            DamageReduction = damageReduction;
            SplashRadius = splashRadius;
            Knockback = knockback;
            ProjectileSpeed = projectileSpeed;
            HpRegenPerSecond = hpRegenPerSecond;
            BarrierHp = barrierHp;
            BarrierDurationSeconds = barrierDurationSeconds;
            ManaReward = manaReward;
            PointReward = pointReward;
            IsBoss = isBoss;
        }
    }
}
