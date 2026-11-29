using System;
using DefenceGame.Core;
using UnityEngine;

namespace DefenceGame.Units
{
    /// <summary>
    /// UnitRuntime(순수 규칙)을 Unity 컴포넌트·Transform과 연결하는 어댑터.
    /// 위치는 Runtime.X를 따라가고, 사망 시 전장 목록에서 스스로 빠진다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UnitAgent : MonoBehaviour
    {
        [SerializeField] private UnitView _view;

        private IBattlefield _battlefield;
        private IDamageable _enemyBase;
        private IClock _clock;
        private float _enemyStopX;
        private bool _deathReported;

        public UnitRuntime Runtime { get; private set; }

        /// <summary>사망이 확정된 프레임에 한 번 발생한다(출력기 회수 연결용).</summary>
        public event Action<UnitAgent> Died;

        public void Initialize(
            UnitSpec spec,
            BattleSide side,
            int lane,
            float startX,
            float enemyStopX,
            IDamageable enemyBase,
            IBattlefield battlefield,
            IAttackBehavior behavior = null,
            IClock clock = null)
        {
            Runtime = new UnitRuntime(spec, side, lane, startX, behavior);
            _enemyBase = enemyBase;
            _enemyStopX = enemyStopX;
            _battlefield = battlefield;
            _clock = clock;

            if (_view == null)
            {
                _view = GetComponent<UnitView>();
            }

            if (_view == null)
            {
                _view = gameObject.AddComponent<UnitView>();
            }

            _view.Bind(spec);
            _battlefield?.Register(Runtime);

            Vector3 position = transform.position;
            transform.position = new Vector3(startX, position.y, position.z);
        }

        private void Update()
        {
            if (Runtime == null)
            {
                return;
            }

            float deltaTime = _clock != null ? _clock.DeltaTime : Time.deltaTime;
            Runtime.Tick(deltaTime, _battlefield, _enemyStopX, _enemyBase);

            Vector3 position = transform.position;
            transform.position = new Vector3(Runtime.X, position.y, position.z);

            if (Runtime.IsDead && !_deathReported)
            {
                _deathReported = true;
                _battlefield?.Unregister(Runtime);
                Died?.Invoke(this);
                enabled = false;
            }
        }

        private void OnDestroy()
        {
            if (Runtime != null)
            {
                _battlefield?.Unregister(Runtime);
            }
        }
    }
}
