using System;
using System.Collections.Generic;

namespace DefenceGame.Core
{
    /// <summary>
    /// IBattlefield의 기본 구현. 1차선(x축) 거리만 사용한다.
    /// UnityEngine을 참조하지 않으므로 EditMode 테스트에서 그대로 검증한다.
    /// </summary>
    public sealed class Battlefield : IBattlefield
    {
        private readonly List<IBattleUnit> _units = new List<IBattleUnit>();

        public int Count => _units.Count;

        public void Register(IBattleUnit unit)
        {
            if (unit == null)
            {
                throw new ArgumentNullException(nameof(unit));
            }

            if (!_units.Contains(unit))
            {
                _units.Add(unit);
            }
        }

        public void Unregister(IBattleUnit unit)
        {
            if (unit != null)
            {
                _units.Remove(unit);
            }
        }

        public IBattleUnit FindNearestEnemy(BattleSide selfSide, float fromX, float maxRange)
        {
            IBattleUnit nearest = null;
            float nearestDistance = float.MaxValue;

            for (int i = 0; i < _units.Count; i++)
            {
                IBattleUnit unit = _units[i];
                if (unit == null || !unit.IsAlive || unit.Side == selfSide)
                {
                    continue;
                }

                float distance = Math.Abs(unit.X - fromX);
                if (distance > maxRange || distance >= nearestDistance)
                {
                    continue;
                }

                nearest = unit;
                nearestDistance = distance;
            }

            return nearest;
        }

        public IBattleUnit FindLowestHpAlly(BattleSide selfSide, float fromX, float maxRange)
        {
            IBattleUnit lowest = null;
            int lowestHp = int.MaxValue;

            for (int i = 0; i < _units.Count; i++)
            {
                IBattleUnit unit = _units[i];
                if (unit == null || !unit.IsAlive || unit.Side != selfSide)
                {
                    continue;
                }

                if (Math.Abs(unit.X - fromX) > maxRange || unit.Hp >= lowestHp)
                {
                    continue;
                }

                lowest = unit;
                lowestHp = unit.Hp;
            }

            return lowest;
        }

        public void ForEachEnemyInRange(BattleSide selfSide, float fromX, float radius, Action<IBattleUnit> action)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            int count = _units.Count;
            for (int i = 0; i < count; i++)
            {
                IBattleUnit unit = _units[i];
                if (unit == null || !unit.IsAlive || unit.Side == selfSide)
                {
                    continue;
                }

                if (Math.Abs(unit.X - fromX) <= radius)
                {
                    action(unit);
                }
            }
        }

        public void ForEachUnit(Action<IBattleUnit> action)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            int count = _units.Count;
            for (int i = 0; i < count; i++)
            {
                IBattleUnit unit = _units[i];
                if (unit != null && unit.IsAlive)
                {
                    action(unit);
                }
            }
        }
    }
}
