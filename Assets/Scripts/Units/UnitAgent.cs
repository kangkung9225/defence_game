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
        private float _spawnY;
        private int _lastHp;
        private ISoundOut _sound = NullSoundOut.Instance;

        public void SetSoundOut(ISoundOut sound)
        {
            _sound = sound ?? NullSoundOut.Instance;
        }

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
            _lastHp = Runtime.Hp;
            Runtime.Attacked += HandleAttacked;
            _battlefield?.Register(Runtime);

            Vector3 position = transform.position;
            _spawnY = position.y;
            transform.position = new Vector3(startX, _spawnY, position.z);
        }

        /// <summary>풀에 넣기 전에 런타임 참조와 이벤트를 정리한다.</summary>
        public void ResetForPool()
        {
            if (Runtime != null)
            {
                Runtime.Attacked -= HandleAttacked;
                _battlefield?.Unregister(Runtime);
            }

            _orders = null;
            _sound = NullSoundOut.Instance;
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

            bool tookDamage = Runtime.Hp < _lastHp;
            _lastHp = Runtime.Hp;
            if (tookDamage)
            {
                string unitId = Runtime.Spec.Id;
                string cueId = string.IsNullOrEmpty(unitId) ? SoundCues.UnitHit : SoundCues.Unit(unitId, "hit");
                _sound.PlayAt(cueId, Runtime.X);
            }

            _view?.SyncMotion(Runtime.State, deltaTime, tookDamage);

            Vector3 position = transform.position;
            float ox = _view != null ? _view.VisualOffsetX : 0f;
            float oy = _view != null ? _view.VisualOffsetY : 0f;
            transform.position = new Vector3(Runtime.X + ox, _spawnY + oy, position.z);

            if (Runtime.IsDead && !_deathReported)
            {
                _deathReported = true;
                _view?.SpawnDeathGhost();
                _battlefield?.Unregister(Runtime);
                Died?.Invoke(this);
                enabled = false;
            }
        }

        private void HandleAttacked(float targetX)
        {
            if (Runtime != null)
            {
                string unitId = Runtime.Spec.Id;
                string cueId = string.IsNullOrEmpty(unitId) ? SoundCues.UnitAttack : SoundCues.Unit(unitId, "attack");
                _sound.PlayAt(cueId, Runtime.X);
            }

            _view?.OnAttackFired(targetX);
        }

        private void OnDestroy()
        {
            if (Runtime != null)
            {
                Runtime.Attacked -= HandleAttacked;
                _battlefield?.Unregister(Runtime);
            }
        }
    }
}
