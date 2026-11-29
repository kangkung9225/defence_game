using DefenceGame.Core;
using UnityEngine;

namespace DefenceGame.Units
{
    /// <summary>
    /// 유닛의 표현(프리팹)과 데이터(UnitSpec)를 연결한다.
    /// 이동·공격 판정은 하지 않는다. 그 책임은 UnitRuntime(다음 단계)에 있다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UnitView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;

        public UnitSpec Spec { get; private set; }
        public bool IsBound => !string.IsNullOrEmpty(Spec.Id);
        public SpriteRenderer SpriteRenderer => spriteRenderer;
        public Animator Animator => animator;

        public void Bind(UnitSpec spec)
        {
            Spec = spec;
            gameObject.name = "Unit_" + spec.Id;

            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
        }
    }
}
