using DefenceGame.Core;
using DefenceGame.Data;
using UnityEngine;

namespace DefenceGame.Units
{
    /// <summary>
    /// 유닛의 표현(프리팹)과 데이터(UnitSpec)를 연결한다.
    /// 이동·공격 판정은 하지 않는다. 그 책임은 UnitRuntime에 있다.
    /// 4x4 모션 시트가 Resources/Sprites/Units/Motion/ 에 있으면 상태별 프레임과 발 추적 소프트 그림자, 피격 플래시/스쿼시를 재생한다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UnitView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private Animator _animator;

        private Vector3 _baseScale;
        private Vector3 _appliedScale;
        private Sprite _defaultSprite;
        private bool _hasDefaultSprite;
        private UnitMotionAsset _motion;
        private SpriteRenderer _softShadow;
        private SpriteRenderer _hitFlash;
        private float _animTime;
        private float _flashTimer;
        private float _squash;
        private float _hitPoseTimer;
        private float _recoilOffsetX;
        private float _attackSwingTimer;
        private int _visualAttackCount;
        private float _staticHeightWorld = 2.2f;
        private float _staticWidthWorld = 2.4f;
        private static int _nextSortSlot;
        private UnitState _lastState = UnitState.Idle;
        private const float AttackSwingDuration = 0.38f;
        private const int SortStride = 8;

        public float VisualOffsetX { get; private set; }
        public float VisualOffsetY { get; private set; }

        public UnitSpec Spec { get; private set; }
        public bool IsBound => !string.IsNullOrEmpty(Spec.Id);
        public SpriteRenderer SpriteRenderer => _spriteRenderer;
        public Animator Animator => _animator;

        public void Bind(UnitSpec spec)
        {
            Spec = spec;
            gameObject.name = "Unit_" + spec.Id;

            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (_animator == null)
            {
                _animator = GetComponentInChildren<Animator>();
            }

            ApplyArt(spec.Id);
            transform.localRotation = Quaternion.identity;
            _appliedScale = transform.localScale;
            _animTime = 0f;
            _flashTimer = 0f;
            _squash = 0f;
            _hitPoseTimer = 0f;
            _recoilOffsetX = 0f;
            _attackSwingTimer = 0f;
            _visualAttackCount = 0;
            VisualOffsetX = 0f;
            VisualOffsetY = 0f;
            _lastState = UnitState.Idle;
            _motion = UnitMotionLibrary.GetOrLoad(spec.Id, _spriteRenderer != null ? _spriteRenderer.sprite : null);
            if (_spriteRenderer != null)
            {
                int slot = _nextSortSlot++;
                _spriteRenderer.sortingOrder = spec.IsBoss
                    ? 800 + (slot % 12) * SortStride
                    : 16 + (slot % 96) * SortStride;
            }
            EnsureMotionChildren();
            if (_motion != null)
            {
                ApplyMotionFrame(0, 0);
            }
            else if (_hitFlash != null)
            {
                _hitFlash.color = new Color(1f, 1f, 1f, 0f);
            }
        }

        /// <summary>웹 v21 아트가 있으면 병종별 스프라이트로 바꾼다. 없으면 프리팹 기본 스프라이트를 유지·복원한다.</summary>
        public void ApplyArt(string unitId)
        {
            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (_spriteRenderer == null)
            {
                return;
            }

            if (!_hasDefaultSprite)
            {
                _defaultSprite = _spriteRenderer.sprite;
                _hasDefaultSprite = true;
            }

            Sprite art = GameArt.BattleUnit(unitId);
            _spriteRenderer.sprite = art != null ? art : _defaultSprite;

            _staticHeightWorld = _spriteRenderer.sprite != null
                ? _spriteRenderer.sprite.bounds.size.y
                : 2.2f;
            _staticWidthWorld = _spriteRenderer.sprite != null
                ? _spriteRenderer.sprite.bounds.size.x
                : 2.4f;

            if (_baseScale == Vector3.zero)
            {
                _baseScale = transform.localScale;
            }

            float scale = GameArt.BattleScale(unitId);
            if (scale > 0f)
            {
                transform.localScale = _baseScale * scale;
            }
        }

        /// <summary>아군은 오른쪽, 적군은 왼쪽을 바라보도록 스프라이트 좌우를 맞춘다.</summary>
        public void ApplyFacing(BattleSide side)
        {
            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (_spriteRenderer != null)
            {
                _spriteRenderer.flipX = side == BattleSide.Enemy;
                if (_hitFlash != null)
                {
                    _hitFlash.flipX = _spriteRenderer.flipX;
                }
            }
        }

        /// <summary>실제 공격이 발동된 순간 호출되어 풀 스윙 모션·총구 섬광·투사체/타격 스파크를 재생한다.</summary>
        public void OnAttackFired(float targetX)
        {
            _attackSwingTimer = AttackSwingDuration;
            _visualAttackCount++;
            if (_spriteRenderer == null || !gameObject.activeInHierarchy)
            {
                return;
            }

            bool isEnemy = _spriteRenderer.flipX;
            float dir = isEnemy ? -1f : 1f;
            Vector3 scale = _appliedScale != Vector3.zero ? _appliedScale : transform.localScale;
            float unitH = (_motion != null ? _motion.StaticWorldHeight : _staticHeightWorld) * Mathf.Max(0.1f, scale.y);
            float unitW = _staticWidthWorld * Mathf.Max(0.1f, scale.x);
            float bodyY = transform.position.y + (_motion != null ? unitH * 0.45f : -unitH * 0.04f);
            string id = Spec.Id ?? "";
            if (id.StartsWith("enemy_", System.StringComparison.Ordinal))
            {
                id = id.Substring("enemy_".Length);
            }

            bool isGimmickHit = Spec.IsBoss && (_visualAttackCount % 3 == 0);

            if (Spec.Range > 2.2f || Spec.Role != UnitRole.Melee)
            {
                float fx = 0.45f;
                float fy = -0.04f;
                Color projColor = new Color(0.32f, 0.90f, 1f);
                float speed = Spec.ProjectileSpeed > 0f ? Spec.ProjectileSpeed : 14f;
                float arc = 0.06f;
                Vector2 projScale = new Vector2(0.55f, 0.22f);
                bool elongated = true;
                float burstScale = 0.9f;

                if (id == "archer")
                {
                    fx = 0.46f;
                    fy = -0.04f;
                }
                else if (id == "priest")
                {
                    fx = 0.28f;
                    fy = 0.34f;
                    projColor = new Color(0.65f, 0.95f, 1f);
                    speed = 11f;
                    arc = 0.48f;
                    projScale = new Vector2(0.34f, 0.34f);
                    elongated = false;
                    BattleProjectileFx.SpawnShockwaveRing(
                        new Vector3(transform.position.x, bodyY, transform.position.z),
                        new Color(0.95f, 0.90f, 0.48f, 0.85f),
                        0.42f,
                        1.45f,
                        0.32f,
                        _spriteRenderer.sortingLayerID,
                        _spriteRenderer.sortingOrder);
                }
                else if (id == "rifle")
                {
                    fx = 0.48f;
                    fy = 0.01f;
                    projColor = new Color(1f, 0.84f, 0.42f);
                    speed = Spec.ProjectileSpeed > 0f ? Spec.ProjectileSpeed : 16f;
                    arc = 0.03f;
                    projScale = new Vector2(0.50f, 0.16f);
                }
                else if (id == "cannon")
                {
                    fx = 0.48f;
                    fy = 0.14f;
                    projColor = new Color(1f, 0.56f, 0.18f);
                    speed = Spec.ProjectileSpeed > 0f ? Spec.ProjectileSpeed : 9.5f;
                    arc = 1.25f;
                    projScale = new Vector2(0.56f, 0.56f);
                    elongated = false;
                    burstScale = 1.85f;
                    _recoilOffsetX = -dir * 0.16f;
                }
                else if (id == "vera")
                {
                    fx = 0.42f;
                    fy = 0.12f;
                    projColor = isGimmickHit ? new Color(1f, 0.25f, 0.28f) : new Color(1f, 0.62f, 0.24f);
                    speed = Spec.ProjectileSpeed > 0f ? Spec.ProjectileSpeed : 11.5f;
                    arc = 1.35f;
                    projScale = new Vector2(0.52f, 0.52f);
                    elongated = false;
                    burstScale = isGimmickHit ? 2.15f : 1.75f;
                    _recoilOffsetX = -dir * 0.14f;
                    if (isGimmickHit)
                    {
                        BattleProjectileFx.SpawnShockwaveRing(
                            new Vector3(transform.position.x, bodyY, transform.position.z),
                            new Color(1f, 0.85f, 0.22f, 0.95f),
                            0.4f,
                            2.4f,
                            0.42f,
                            _spriteRenderer.sortingLayerID,
                            _spriteRenderer.sortingOrder);
                    }
                }
                else if (id == "spitter")
                {
                    fx = 0.22f;
                    fy = 0.36f;
                    projColor = new Color(0.58f, 1f, 0.35f);
                    speed = Spec.ProjectileSpeed > 0f ? Spec.ProjectileSpeed : 10f;
                    arc = 0.92f;
                    projScale = new Vector2(0.46f, 0.46f);
                    elongated = false;
                    burstScale = 1.45f;
                }

                float muzzleBaseY = _motion != null ? unitH * 0.48f : 0f;
                Vector3 muzzle = new Vector3(
                    transform.position.x + dir * unitW * fx,
                    transform.position.y + muzzleBaseY + unitH * fy,
                    transform.position.z);
                Vector3 endPos = new Vector3(targetX, bodyY, transform.position.z);

                BattleProjectileFx.SpawnMuzzleFlash(muzzle, projColor, _spriteRenderer.sortingLayerID, _spriteRenderer.sortingOrder);
                if (id == "cannon" || id == "vera")
                {
                    BattleProjectileFx.SpawnSteamBurst(muzzle, new Color(0.92f, 0.86f, 0.78f, 0.82f), _spriteRenderer.sortingLayerID, _spriteRenderer.sortingOrder);
                }
                BattleProjectileFx.SpawnProjectile(
                    muzzle,
                    endPos,
                    speed,
                    arc,
                    projColor,
                    projScale,
                    elongated,
                    burstScale,
                    _spriteRenderer.sortingLayerID,
                    _spriteRenderer.sortingOrder);
                if (id == "vera" && isGimmickHit)
                {
                    // 베라 '정지 신호' 2연발 시각 탄환
                    BattleProjectileFx.SpawnProjectile(
                        muzzle + new Vector3(-dir * 0.2f, 0.28f, 0f),
                        endPos + new Vector3(dir * 0.35f, 0f, 0f),
                        speed * 0.88f,
                        arc + 0.35f,
                        new Color(1f, 0.84f, 0.25f),
                        projScale * 1.05f,
                        false,
                        2.1f,
                        _spriteRenderer.sortingLayerID,
                        _spriteRenderer.sortingOrder);
                }
                return;
            }

            bool isEnforcer = id == "enforcer";
            bool isClockwork = id == "clockwork";
            bool isShield = id == "shield";
            bool isBruno = id == "bruno";
            Color meleeColor = isBruno
                ? new Color(1f, 0.65f, 0.20f)
                : (isEnforcer
                    ? new Color(0.36f, 0.92f, 1f)
                    : (isClockwork
                        ? new Color(1f, 0.78f, 0.32f)
                        : (isEnemy ? new Color(1f, 0.78f, 0.38f) : new Color(0.55f, 0.94f, 1f))));
            float impactScale = isBruno ? (isGimmickHit ? 2.45f : 1.95f) : (isEnforcer ? 1.68f : (isClockwork ? 1.32f : (isShield ? 1.25f : 1.12f)));
            float ringEnd = isBruno ? (isGimmickHit ? 2.85f : 2.15f) : (isEnforcer ? 1.65f : (isClockwork ? 1.25f : (isShield ? 1.2f : 1.02f)));
            const float strikeDelay = 0.08f;

            if (isClockwork || isBruno)
            {
                float cBaseY = _motion != null ? unitH * 0.48f : 0f;
                Vector3 eyePos = new Vector3(transform.position.x + dir * unitW * 0.28f, transform.position.y + cBaseY + unitH * 0.02f, transform.position.z);
                Vector3 chimneyPos = new Vector3(transform.position.x - dir * unitW * 0.08f, transform.position.y + cBaseY + unitH * 0.44f, transform.position.z);
                BattleProjectileFx.SpawnMuzzleFlash(eyePos, new Color(1f, 0.88f, 0.38f), _spriteRenderer.sortingLayerID, _spriteRenderer.sortingOrder);
                BattleProjectileFx.SpawnSteamBurst(chimneyPos, new Color(0.95f, 0.93f, 0.85f, 0.82f), _spriteRenderer.sortingLayerID, _spriteRenderer.sortingOrder, 0.04f);
            }

            Vector3 hitPos = new Vector3(targetX, bodyY, transform.position.z);
            if (isBruno && isGimmickHit)
            {
                BattleProjectileFx.SpawnArtilleryBlast(hitPos, 2.4f, meleeColor, false, _spriteRenderer.sortingLayerID, _spriteRenderer.sortingOrder);
            }
            else
            {
                BattleProjectileFx.SpawnImpactBurst(hitPos, meleeColor, _spriteRenderer.sortingLayerID, _spriteRenderer.sortingOrder, impactScale, strikeDelay);
                BattleProjectileFx.SpawnShockwaveRing(hitPos, new Color(meleeColor.r, meleeColor.g, meleeColor.b, 0.9f), 0.32f, ringEnd, 0.26f, _spriteRenderer.sortingLayerID, _spriteRenderer.sortingOrder, strikeDelay);
                BattleCameraShakeFx.Pulse(
                    isBruno ? 0.14f : (isEnforcer ? 0.085f : (isClockwork ? 0.055f : 0.042f)),
                    isBruno ? 0.18f : (isEnforcer ? 0.13f : 0.10f),
                    strikeDelay);
            }
        }

        /// <summary>UnitAgent.Update()에서 호출해 현재 상태 애니메이션·소프트 그림자·피격 반응을 갱신한다.</summary>
        public void SyncMotion(UnitState state, float deltaTime, bool tookDamage)
        {
            if (_spriteRenderer == null)
            {
                return;
            }

            float rawDt = Time.deltaTime;
            _flashTimer = Mathf.Max(0f, _flashTimer - rawDt * 11f);
            _squash = Mathf.Max(0f, _squash - rawDt * 8f);
            _hitPoseTimer = Mathf.Max(0f, _hitPoseTimer - Mathf.Max(0f, deltaTime));
            _recoilOffsetX *= Mathf.Exp(-rawDt * 14f);
            if (_attackSwingTimer > 0f)
            {
                _attackSwingTimer = Mathf.Max(0f, _attackSwingTimer - Mathf.Max(0f, deltaTime));
            }

            float facingDir = _spriteRenderer.flipX ? -1f : 1f;
            if (tookDamage)
            {
                _flashTimer = 1f;
                _squash = 1f;
                _hitPoseTimer = 0.18f;
                _recoilOffsetX = -facingDir * (Spec.IsBoss ? 0.12f : 0.22f);
            }

            if (_squash > 0.001f)
            {
                transform.localScale = new Vector3(
                    _appliedScale.x * (1f + _squash * 0.09f),
                    _appliedScale.y * (1f - _squash * 0.08f),
                    _appliedScale.z);
            }
            else if (transform.localScale != _appliedScale && _appliedScale != Vector3.zero)
            {
                transform.localScale = _appliedScale;
            }

            UnitState visualState = _attackSwingTimer > 0f ? UnitState.Attack : state;
            if (visualState != _lastState)
            {
                _lastState = visualState;
                _animTime = 0f;
            }
            else
            {
                _animTime += Mathf.Max(0f, deltaTime);
            }

            if (_motion == null)
            {
                SyncProceduralMotion(visualState);
                VisualOffsetX += _recoilOffsetX;
                if (_hitFlash != null)
                {
                    _hitFlash.sprite = _spriteRenderer.sprite;
                    _hitFlash.flipX = _spriteRenderer.flipX;
                    _hitFlash.color = new Color(1f, 1f, 1f, Mathf.Clamp01(_flashTimer) * 0.8f);
                }
                return;
            }

            transform.localRotation = Quaternion.identity;
            VisualOffsetY = 0f;
            if (_attackSwingTimer > 0f && Spec.Range <= 2.2f)
            {
                float p = 1f - (_attackSwingTimer / AttackSwingDuration);
                float lungeAmt = Spec.Id == "bruno" ? 0.44f
                    : (Spec.Id == "enforcer" ? 0.36f
                    : (Spec.Id == "warrior" ? 0.34f
                    : (Spec.Id == "creeper" ? 0.32f
                    : (Spec.Id == "clockwork" ? 0.30f
                    : (Spec.Id == "shield" ? 0.28f : 0.24f)))));
                VisualOffsetX = p < 0.14f
                    ? -facingDir * 0.08f
                    : (p < 0.65f ? facingDir * lungeAmt * Mathf.Sin(((p - 0.14f) / 0.51f) * Mathf.PI) : 0f);
            }
            else
            {
                VisualOffsetX = 0f;
            }
            VisualOffsetX += _recoilOffsetX;

            int row = 0;
            int col;
            if (_attackSwingTimer > 0f)
            {
                row = 2;
                float p = 1f - (_attackSwingTimer / AttackSwingDuration);
                col = p < 0.22f ? 0 : (p < 0.54f ? 1 : (p < 0.80f ? 2 : 3));
            }
            else if (_hitPoseTimer > 0f)
            {
                // Play live Hit recoil frame (Row 3 Col 0) briefly on damage
                row = 3;
                col = 0;
            }
            else if (visualState == UnitState.Advance)
            {
                row = 1;
                col = Mathf.FloorToInt(_animTime * 8f) % 4;
            }
            else if (visualState == UnitState.Attack)
            {
                row = 2;
                float cycle = Mathf.Max(0.4f, Spec.AttackInterval > 0f ? Spec.AttackInterval : 0.65f);
                float t = (_animTime % cycle) / cycle;
                col = Mathf.Min(3, Mathf.FloorToInt(t * 4f));
            }
            else if (visualState == UnitState.Dead)
            {
                row = 3;
                col = Mathf.Min(3, Mathf.FloorToInt(_animTime * 7f));
            }
            else
            {
                row = 0;
                col = Mathf.FloorToInt(_animTime * 5.5f) % 4;
            }

            ApplyMotionFrame(row, col);
        }

        /// <summary>사망 직전(풀 반환 전) 쓰러짐 연출용 고스트를 남긴다.</summary>
        public void SpawnDeathGhost()
        {
            if (_spriteRenderer == null || !gameObject.activeInHierarchy)
            {
                return;
            }

            Vector3 scale = _appliedScale != Vector3.zero ? _appliedScale : transform.localScale;
            if (_motion != null)
            {
                UnitDeathGhost.Spawn(
                    _motion,
                    _spriteRenderer.sprite,
                    transform.position,
                    scale,
                    _spriteRenderer.flipX,
                    _spriteRenderer.sortingLayerID,
                    _spriteRenderer.sortingOrder);
            }
            else
            {
                UnitDeathGhost.SpawnStatic(
                    _spriteRenderer.sprite,
                    _staticHeightWorld,
                    transform.position,
                    scale,
                    _spriteRenderer.flipX,
                    _spriteRenderer.sortingLayerID,
                    _spriteRenderer.sortingOrder);
            }
        }

        private void SyncProceduralMotion(UnitState state)
        {
            if (_appliedScale == Vector3.zero) return;

            float dir = _spriteRenderer.flipX ? -1f : 1f;
            float sx = 1f + _squash * 0.09f;
            float sy = 1f - _squash * 0.08f;
            float tiltDeg = 0f;
            VisualOffsetX = 0f;
            VisualOffsetY = 0f;

            if (state == UnitState.Advance)
            {
                float wave = Mathf.Sin(_animTime * 11f);
                tiltDeg = dir * wave * 8.5f;
                VisualOffsetY = Mathf.Abs(wave) * 0.048f;
                sy *= 1f + Mathf.Abs(wave) * 0.05f;
                sx *= 1f - Mathf.Abs(wave) * 0.03f;
            }
            else if (state == UnitState.Attack)
            {
                float p = _attackSwingTimer > 0f
                    ? 1f - (_attackSwingTimer / AttackSwingDuration)
                    : ((_animTime % Mathf.Max(0.4f, Spec.AttackInterval > 0f ? Spec.AttackInterval : 0.65f))
                        / Mathf.Max(0.4f, Spec.AttackInterval > 0f ? Spec.AttackInterval : 0.65f));
                if (p < 0.25f)
                {
                    float u = p / 0.25f;
                    tiltDeg = dir * Mathf.Lerp(0f, 12f, u);
                    VisualOffsetX = -dir * 0.05f * u;
                    sx *= 0.94f;
                    sy *= 1.06f;
                }
                else if (p < 0.55f)
                {
                    float s = (p - 0.25f) / 0.30f;
                    tiltDeg = -dir * Mathf.Lerp(-12f, 15f, s);
                    VisualOffsetX = dir * 0.16f * Mathf.Sin(s * Mathf.PI);
                    sx *= 1.10f;
                    sy *= 0.92f;
                }
                else
                {
                    float r = (p - 0.55f) / 0.45f;
                    tiltDeg = -dir * Mathf.Lerp(15f, 0f, r);
                }
            }
            else
            {
                float breath = Mathf.Sin(_animTime * 3.8f);
                sy *= 1f + breath * 0.035f;
                sx *= 1f - breath * 0.02f;
            }

            transform.localRotation = Quaternion.Euler(0f, 0f, tiltDeg);
            transform.localScale = new Vector3(_appliedScale.x * sx, _appliedScale.y * sy, _appliedScale.z);
        }

        private void EnsureMotionChildren()
        {
            if (_spriteRenderer == null)
            {
                return;
            }

            if (_softShadow == null)
            {
                Transform existing = transform.Find("SoftContactShadow");
                GameObject go = existing != null ? existing.gameObject : new GameObject("SoftContactShadow");
                if (existing == null)
                {
                    go.transform.SetParent(transform, false);
                }
                _softShadow = go.GetComponent<SpriteRenderer>();
                if (_softShadow == null)
                {
                    _softShadow = go.AddComponent<SpriteRenderer>();
                }
                _softShadow.sprite = UnitMotionLibrary.GetSoftShadowSprite();
                _softShadow.color = new Color(0.03f, 0.05f, 0.10f, 0.45f);
            }

            _softShadow.sortingLayerID = _spriteRenderer.sortingLayerID;
            _softShadow.sortingOrder = _spriteRenderer.sortingOrder - 1;
            _softShadow.transform.localPosition = new Vector3(0f, _motion != null ? 0f : -0.5f * _staticHeightWorld, 0f);
            _softShadow.transform.localScale = new Vector3(Mathf.Max(0.9f, _staticHeightWorld * 0.6f), 0.36f, 1f);

            if (_hitFlash == null)
            {
                Transform existing = transform.Find("HitFlashOverlay");
                GameObject go = existing != null ? existing.gameObject : new GameObject("HitFlashOverlay");
                if (existing == null)
                {
                    go.transform.SetParent(transform, false);
                }
                _hitFlash = go.GetComponent<SpriteRenderer>();
                if (_hitFlash == null)
                {
                    _hitFlash = go.AddComponent<SpriteRenderer>();
                }
                Shader shader = UnitMotionLibrary.GetFlashShader();
                if (shader != null)
                {
                    _hitFlash.sharedMaterial = new Material(shader);
                }
            }

            _hitFlash.sortingLayerID = _spriteRenderer.sortingLayerID;
            _hitFlash.sortingOrder = _spriteRenderer.sortingOrder + 1;
            _hitFlash.transform.localPosition = Vector3.zero;
            _hitFlash.transform.localScale = Vector3.one;
            _hitFlash.color = new Color(1f, 1f, 1f, 0f);
        }

        private void ApplyMotionFrame(int row, int col)
        {
            if (_spriteRenderer == null || _motion == null || _motion.Frames == null)
            {
                return;
            }

            Sprite frame = _motion.Frames[row, col];
            if (frame != null)
            {
                _spriteRenderer.sprite = frame;
            }

            if (_hitFlash != null)
            {
                _hitFlash.sprite = frame;
                _hitFlash.flipX = _spriteRenderer.flipX;
                _hitFlash.color = new Color(1f, 1f, 1f, Mathf.Clamp01(_flashTimer) * 0.85f);
            }

            if (_softShadow != null)
            {
                UnitFootContact fc = _motion.Contacts[row * UnitMotionAsset.Grid + col];
                float sign = _spriteRenderer.flipX ? -1f : 1f;
                _softShadow.transform.localPosition = new Vector3(
                    sign * fc.cx * _motion.CellWorldSize,
                    0f,
                    0f);
                float width = Mathf.Max(0.42f, fc.rx * 2.25f) * _motion.CellWorldSize;
                _softShadow.transform.localScale = new Vector3(width, 0.36f, 1f);
            }
        }
    }
}
