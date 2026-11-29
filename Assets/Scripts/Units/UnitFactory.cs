using System;
using DefenceGame.Core;
using DefenceGame.Data;
using UnityEngine;

namespace DefenceGame.Units
{
    /// <summary>
    /// UnitDefinition(데이터)이나 해석된 UnitSpec으로 게임 오브젝트를 만든다.
    /// 스탯은 프리팹이 아니라 Spec에서 온다.
    /// </summary>
    public sealed class UnitFactory : MonoBehaviour
    {
        public UnitAgent Spawn(
            UnitDefinition definition,
            Vector3 position,
            BattleSide side,
            int lane,
            float enemyStopX,
            IDamageable enemyBase,
            IBattlefield battlefield,
            IAttackBehavior behavior = null,
            Transform parent = null,
            IClock clock = null)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            return Spawn(definition.ToSpec(), definition.Prefab, position, side, lane, enemyStopX, enemyBase, battlefield, behavior, parent, clock);
        }

        /// <summary>난이도·업그레이드가 적용된 Spec으로 소환한다.</summary>
        public UnitAgent Spawn(
            UnitSpec spec,
            GameObject prefab,
            Vector3 position,
            BattleSide side,
            int lane,
            float enemyStopX,
            IDamageable enemyBase,
            IBattlefield battlefield,
            IAttackBehavior behavior = null,
            Transform parent = null,
            IClock clock = null)
        {
            UnitView view = SpawnView(spec, prefab, position, parent);
            UnitAgent agent = view.GetComponent<UnitAgent>();
            if (agent == null)
            {
                agent = view.gameObject.AddComponent<UnitAgent>();
            }

            agent.Initialize(spec, side, lane, position.x, enemyStopX, enemyBase, battlefield, behavior, clock);
            return agent;
        }

        /// <summary>표시가 필요 없는 뷰(훈련·테스트)를 만든다.</summary>
        public UnitView SpawnView(UnitDefinition definition, Vector3 position, Transform parent = null)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            return SpawnView(definition.ToSpec(), definition.Prefab, position, parent);
        }

        public UnitView SpawnView(UnitSpec spec, GameObject prefab, Vector3 position, Transform parent = null)
        {
            if (prefab == null)
            {
                throw new InvalidOperationException("Unit prefab is missing: " + spec.Id);
            }

            GameObject instance = Instantiate(prefab, position, Quaternion.identity, parent);
            UnitView view = instance.GetComponent<UnitView>();
            if (view == null)
            {
                view = instance.AddComponent<UnitView>();
            }

            view.Bind(spec);
            return view;
        }
    }
}
