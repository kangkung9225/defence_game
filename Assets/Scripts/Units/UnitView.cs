using DefenceGame.Core;
using DefenceGame.Data;
using UnityEngine;

namespace DefenceGame.Units
{
    /// <summary>
    /// 유닛의 표현(프리팹)과 데이터(UnitSpec)를 연결한다.
    /// 이동·공격 판정은 하지 않는다. 그 책임은 UnitRuntime에 있다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UnitView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private Animator _animator;

        private Vector3 _baseScale;
        private Sprite _defaultSprite;
        private bool _hasDefaultSprite;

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
            }
        }
    }
}
