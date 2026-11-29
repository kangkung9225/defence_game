using System;
using DefenceGame.Core;
using DefenceGame.Data;
using UnityEngine;

namespace DefenceGame.Units
{
    /// <summary>
    /// UnitDefinition(설정)을 실제 오브젝트로 만드는 유일한 지점.
    /// 스탯은 프리팹이 아니라 UnitDefinition에서 온다.
    /// </summary>
    public sealed class UnitFactory : MonoBehaviour
    {
        /// <summary>전투까지 포함한 유닛을 만든다. 현재 수직 슬라이스의 기본 경로.</summary>
        public UnitAgent Spawn(
            UnitDefinition definition,
            Vector3 position,
            BattleSide side,
            int lane,
            float enemyStopX,
            IDamageable target,
            Transform parent = null)
        {
            UnitView view = SpawnView(definition, position, parent);
            UnitAgent agent = view.GetComponent<UnitAgent>();
            if (agent == null)
            {
                agent = view.gameObject.AddComponent<UnitAgent>();
            }

            agent.Initialize(definition.ToSpec(), side, lane, position.x, enemyStopX, target);
            return agent;
        }

        /// <summary>표현만 필요한 경우(프리뷰·테스트)에 사용한다.</summary>
        public UnitView SpawnView(UnitDefinition definition, Vector3 position, Transform parent = null)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            if (definition.Prefab == null)
            {
                throw new InvalidOperationException("Unit prefab is missing: " + definition.UnitId);
            }

            GameObject instance = Instantiate(definition.Prefab, position, Quaternion.identity, parent);
            UnitView view = instance.GetComponent<UnitView>();
            if (view == null)
            {
                view = instance.AddComponent<UnitView>();
            }

            view.Bind(definition.ToSpec());
            return view;
        }
    }
}
