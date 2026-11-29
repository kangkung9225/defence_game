using System;
using DefenceGame.Core;
using UnityEngine;

namespace DefenceGame.Units
{
    /// <summary>
    /// 이동·공격 없이 피해만 받는 훈련용 더미. 첫 수직 슬라이스의 적 대상.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TrainingDummy : MonoBehaviour, IDamageable
    {
        private const int DefaultMaxHp = 300;

        [SerializeField, Min(1)] private int _maxHp = DefaultMaxHp;
        private int _hp;

        public int Hp => _hp;
        public int MaxHp => _maxHp;
        public bool IsAlive => _hp > 0;
        public float X => transform.position.x;

        private void Awake()
        {
            _hp = _maxHp;
        }

        public void Configure(int hp)
        {
            _maxHp = Math.Max(1, hp);
            _hp = _maxHp;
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
