using DefenceGame.Core;
using UnityEngine;

namespace DefenceGame.Data
{
    public enum ModCategory
    {
        Offense,
        Supply,
        Defense,
        Tower,
        Mana
    }

    /// <summary>
    /// 드래프트에서 고르는 전술 모드. 한 판 동안만 유지되는 배율을 제공한다.
    /// 누적 적용은 RunModifierSet(Core)이 담당한다.
    /// </summary>
    [CreateAssetMenu(menuName = "DefenceGame/Tactical Mod", fileName = "Mod")]
    public sealed class ModDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField] private ModCategory _category;
        [SerializeField, TextArea] private string _description;

        [Header("Modifiers")]
        [SerializeField, Min(0.1f)] private float _hpMultiplier = 1f;
        [SerializeField, Min(0f)] private float _attackMultiplier = 1f;
        [SerializeField, Min(0f)] private float _moveSpeedMultiplier = 1f;
        [SerializeField, Min(0.1f)] private float _cooldownMultiplier = 1f;

        public string Id => _id;
        public string DisplayName => _displayName;
        public ModCategory Category => _category;
        public string Description => _description;

        public StatModifiers ToStatModifiers()
        {
            return new StatModifiers(
                _hpMultiplier,
                _attackMultiplier,
                _moveSpeedMultiplier,
                _cooldownMultiplier);
        }

        /// <summary>Core의 드래프트 규칙이 읽을 수 있는 형태로 변환한다. 카드 표기용 이름·설명도 함께 넘긴다.</summary>
        public DraftOption ToDraftOption()
        {
            return new DraftOption(_id, ToStatModifiers(), 1f, _displayName, _description);
        }
    }
}
