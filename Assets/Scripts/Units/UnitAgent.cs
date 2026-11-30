using System;
using DefenceGame.Core;
using UnityEngine;

namespace DefenceGame.Units
{
    /// <summary>
    /// UnitRuntime(순수 규칙)을 Unity 컴포넌트·Transform과 연결하는 어댑터.
    /// 위치는 Runtime.X를 따라가고, 사망 시 전장 목록에서 스스로 빠진다.
    /// 오브젝트 반환은 UnitFactory.Despawn이 담당한다(풀링).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UnitAgent : MonoBehaviour
    {
        [SerializeField] private UnitView _view;

        private IBattlefield _battlefield;
        private IDamageable _enemyBase;
        private IClock _clock;
        private float _enemyStopX;
        private BattleState _orders;
        private float _defenseX;

        public void FollowOrders(BattleState orders, float defenseX)
        {
            _orders = orders;
            _defenseX = defenseX;
        }
        private bool _deathReported;

        public UnitRuntime Runtime { get; private set; }

        /// <summary>풀에서 재사용할 때 원본 프리팹을 식별하는 키.</summary>
        public GameObject SourcePrefab { get; internal set; }

        public UnitView View => _view;

        /// <summary>사망이 확정된 프레임에 한 번 발생한다(출력기 회수·풀 반환 연결용).</summary>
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
            _deathReported = false;
            enabled = true;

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

        /// <summary>풀에 넣기 전에 런타임 참조와 이벤트를 정리한다.</summary>
        public void ResetForPool()
        {
            if (Runtime != null)
            {
                _battlefield?.Unregister(Runtime);
            }

            _orders = null;
            Runtime = null;
            Died = null;
            _deathReported = false;
            enabled = false;
        }

        private void Update()
        {
            if (Runtime == null)
            {
                return;
            }

            float deltaTime = _clock != null ? _clock.DeltaTime : Time.deltaTime;
            float? defenseX = _orders != null && _orders.IsDefending ? _defenseX : (float?)null;
            Runtime.Tick(deltaTime, _battlefield, _enemyStopX, _enemyBase, defenseX);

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
