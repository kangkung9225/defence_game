using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 유닛 수치. ScriptableObject(Data)가 이 불변 값으로 변환해 넘긴다.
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

        public UnitSpec(
            string id,
            int hp,
            int attack,
            float range,
            float attackInterval,
            float moveSpeed,
            int materialCost,
            int emitterCost,
            float trainingSeconds)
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

            Id = id;
            Hp = hp;
            Attack = attack;
            Range = range;
            AttackInterval = attackInterval;
            MoveSpeed = moveSpeed;
            MaterialCost = materialCost;
            EmitterCost = emitterCost;
            TrainingSeconds = trainingSeconds;
        }
    }
}
