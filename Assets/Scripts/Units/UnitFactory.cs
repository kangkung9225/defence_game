using System;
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
        public UnitView Spawn(UnitDefinition definition, Vector3 position, Transform parent = null)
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
