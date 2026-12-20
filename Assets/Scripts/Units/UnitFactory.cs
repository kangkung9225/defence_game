using System;
using System.Collections.Generic;
using DefenceGame.Core;
using DefenceGame.Data;
using UnityEngine;

namespace DefenceGame.Units
{
    /// <summary>
    /// UnitDefinition(데이터)이나 해석된 UnitSpec으로 게임 오브젝트를 만든다.
    /// 스탯은 프리팹이 아니라 Spec에서 오고, 사망한 유닛은 Destroy 대신 풀에 반환한다.
    /// </summary>
    public sealed class UnitFactory : MonoBehaviour
    {
        private const int MaxPooledPerPrefab = 64;

        private readonly Dictionary<GameObject, Stack<UnitView>> _pools =
            new Dictionary<GameObject, Stack<UnitView>>();

        private Transform _poolRoot;
        private BattleState _projectileBattle;
        private IClock _projectileClock;
        private ProjectileSystem _projectiles;
        private ProjectileAttackBehavior _projectileAttack;
        private ISoundOut _sound = NullSoundOut.Instance;

        public void SetSoundOut(ISoundOut sound)
        {
            _sound = sound ?? NullSoundOut.Instance;
        }

        internal void ConfigureProjectileCombat(BattleState battle, IBattlefield battlefield, IClock clock)
        {
            if (battle == null || battlefield == null)
            {
                return;
            }

            // 아군 컨트롤러와 적 스포너가 같은 전투의 팩토리를 초기화한다.
            if (ReferenceEquals(_projectileBattle, battle))
            {
                _projectileClock ??= clock;
                return;
            }

            _projectiles?.Dispose();
            _projectileBattle = battle;
            _projectileClock = clock;
            _projectiles = new ProjectileSystem(battle, battlefield);
            _projectiles.Impacted += HandleProjectileImpacted;
            _projectileAttack = new ProjectileAttackBehavior(_projectiles);
        }

        private void HandleProjectileImpacted(float impactX, BattleSide side, float splashRadius, bool isStopSignal, string attackerId)
        {
            if (splashRadius <= 0f)
            {
                return;
            }

            bool isAcid = attackerId == "spitter";
            bool isVera = attackerId == "vera";
            Color blastColor = isAcid
                ? new Color(0.55f, 1f, 0.30f)
                : (isVera ? new Color(1f, 0.36f, 0.28f) : new Color(1f, 0.56f, 0.18f));
            BattleProjectileFx.SpawnArtilleryBlast(
                new Vector3(impactX, EnemySpawner.GroundY + 0.15f, 0f),
                splashRadius,
                blastColor,
                isStopSignal,
                0,
                920);
        }

        private void LateUpdate()
        {
            _projectiles?.Tick(_projectileClock?.DeltaTime ?? Time.deltaTime);
        }

        private void OnDestroy()
        {
            if (_projectiles != null)
            {
                _projectiles.Impacted -= HandleProjectileImpacted;
            }
            _projectiles?.Dispose();
        }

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
            UnitView view = RentView(spec, prefab, position, parent);
            view.ApplyFacing(side);
            UnitAgent agent = view.GetComponent<UnitAgent>();
            if (agent == null)
            {
                agent = view.gameObject.AddComponent<UnitAgent>();
            }

            if (behavior == null && ProjectileAttackBehavior.Supports(spec))
            {
                behavior = _projectileAttack;
            }

            agent.SourcePrefab = prefab;
            agent.SetSoundOut(_sound);
            agent.Initialize(spec, side, lane, position.x, enemyStopX, enemyBase, battlefield, behavior, clock);
            return agent;
        }

        /// <summary>사망한 유닛을 풀로 돌려보낸다. 풀이 가득 차면 파괴한다.</summary>
        public void Despawn(UnitAgent agent)
        {
            if (agent == null)
            {
                return;
            }

            GameObject prefab = agent.SourcePrefab;
            UnitView view = agent.View;

            if (view == null)
            {
                Destroy(agent.gameObject);
                return;
            }

            agent.ResetForPool();
            view.gameObject.SetActive(false);

            if (prefab == null)
            {
                Destroy(view.gameObject);
                return;
            }

            view.transform.SetParent(PoolRoot, false);
            Stack<UnitView> pool = GetPool(prefab);
            if (pool.Count >= MaxPooledPerPrefab)
            {
                Destroy(view.gameObject);
                return;
            }

            pool.Push(view);
        }

        public int GetPooledCount(GameObject prefab)
        {
            return _pools.TryGetValue(prefab, out Stack<UnitView> pool) ? pool.Count : 0;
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

        private UnitView RentView(UnitSpec spec, GameObject prefab, Vector3 position, Transform parent)
        {
            if (prefab == null)
            {
                throw new InvalidOperationException("Unit prefab is missing: " + spec.Id);
            }

            if (_pools.TryGetValue(prefab, out Stack<UnitView> pool) && pool.Count > 0)
            {
                UnitView pooled = pool.Pop();
                pooled.transform.SetParent(parent, false);
                pooled.transform.position = position;
                pooled.gameObject.SetActive(true);
                pooled.Bind(spec);
                return pooled;
            }

            return SpawnView(spec, prefab, position, parent);
        }

        private Stack<UnitView> GetPool(GameObject prefab)
        {
            if (!_pools.TryGetValue(prefab, out Stack<UnitView> pool))
            {
                pool = new Stack<UnitView>();
                _pools[prefab] = pool;
            }

            return pool;
        }

        private Transform PoolRoot
        {
            get
            {
                if (_poolRoot == null)
                {
                    var root = new GameObject("UnitPool");
                    root.transform.SetParent(transform, false);
                    root.SetActive(false);
                    _poolRoot = root.transform;
                }

                return _poolRoot;
            }
        }
    }
}
