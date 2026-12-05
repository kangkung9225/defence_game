using DefenceGame.Core;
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
