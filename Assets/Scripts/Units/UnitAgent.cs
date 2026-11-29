using System;
using DefenceGame.Core;
using UnityEngine;

namespace DefenceGame.Units
{
    /// <summary>
    /// UnitRuntime(순수 규칙)를 Unity 프레임과 Transform에 연결하는 어댑터.
    /// 위치는 Runtime.X가 기준이고, Transform은 그 값을 따라간다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UnitAgent : MonoBehaviour
    {
        [SerializeField] private UnitView _view;

        private IDamageable _target;
        private float _enemyStopX;

        public UnitRuntime Runtime { get; private set; }

        public void Initialize(
            UnitSpec spec,
            BattleSide side,
            int lane,
            float startX,
            float enemyStopX,
            IDamageable target)
        {
            Runtime = new UnitRuntime(spec, side, lane, startX);
            _target = target;
            _enemyStopX = enemyStopX;

            if (_view == null)
            {
                _view = GetComponent<UnitView>();
            }

            if (_view == null)
            {
                _view = gameObject.AddComponent<UnitView>();
            }

            _view.Bind(spec);

            Vector3 position = transform.position;
            transform.position = new Vector3(startX, position.y, position.z);
        }

        private void Update()
        {
            if (Runtime == null)
            {
                return;
            }

            Runtime.Tick(Time.deltaTime, _enemyStopX, _target);

            Vector3 position = transform.position;
            transform.position = new Vector3(Runtime.X, position.y, position.z);

            if (Runtime.IsDead)
            {
                enabled = false;
            }
        }
    }
}
