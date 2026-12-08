using UnityEngine;

namespace DefenceGame.Data
{
    [CreateAssetMenu(menuName = "DefenceGame/Sanctuary Blast")]
    public sealed class SanctuaryBlastDefinition : ScriptableObject
    {
        [field: SerializeField, Min(0)] public int ManaCost { get; private set; } = 35;
        [field: SerializeField, Min(0)] public float Cooldown { get; private set; } = 9f;
        [field: SerializeField, Min(0)] public float AimSeconds { get; private set; } = 0.55f;
        [field: SerializeField, Min(0)] public float Radius { get; private set; } = 3.4f;
        [field: SerializeField, Min(1)] public int Damage { get; private set; } = 80;
        [field: SerializeField, Min(0)] public float KnockbackDistance { get; private set; } = 2f;
        [field: SerializeField] public Material BeamMaterial { get; private set; }
    }
}
