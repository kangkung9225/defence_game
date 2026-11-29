using System;
using DefenceGame.Core;
using UnityEngine;

namespace DefenceGame.Units
{
    /// <summary>
    /// 이동하지 않고 피해만 받는 훈련용 더미. 첫 수직 슬라이스의 적 대상.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TrainingDummy : MonoBehaviour, IBattleUnit
    {
        private const int DefaultMaxHp = 300;

        [SerializeField, Min(1)] private int _maxHp = DefaultMaxHp;
        [SerializeField] private BattleSide _side = BattleSide.Enemy;

        private int _hp;

        public int Hp => _hp;
        public int MaxHp => _maxHp;
        public BattleSide Side => _side;
        public float DamageReduction => 0f;
        public bool IsAlive => _hp > 0;
        public float X => transform.position.x;

        private void Awake()
        {
            _hp = _maxHp;
        }

        public void Configure(int hp, BattleSide side = BattleSide.Enemy)
        {
            _maxHp = Math.Max(1, hp);
            _hp = _maxHp;
            _side = side;
        }

        public void ApplyDamage(int amount)
        {
            if (amount <= 0 || _hp <= 0)
            {
                return;
            }

            _hp = Math.Max(0, _hp - amount);
        }
    }
}
