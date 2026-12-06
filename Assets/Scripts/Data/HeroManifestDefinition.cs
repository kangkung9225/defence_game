using UnityEngine;

namespace DefenceGame.Data
{
    [CreateAssetMenu(menuName = "DefenceGame/Hero Manifest")]
    public sealed class HeroManifestDefinition : ScriptableObject
    {
        [Min(1)] public int manaCost = 55;
        [Min(1)] public float orderCooldown = 12, empireCooldown = 13;
        [Min(1)] public int irisDamage = 135, advancingPenalty = 12, chargedPenalty = 28;
        [Min(0)] public float irisWindupSeconds = 0.34f;
        [Min(0)] public float irisKnockback = 3.3f;
        [Min(1)] public int rescueCount = 4, healing = 75, shield = 65;
        [Min(0)] public float rescueDistance = 3.4f, protectionSeconds = 4.5f;
        [Min(1)] public int shells = 5, shellDamage = 58;
        [Min(0)] public float stopSeconds = 3.2f, stopRadius = 4, shellRadius = 2.2f;
        [Min(0)] public float firstShellDelay = 0.32f, shellInterval = 0.19f, shellSpacing = 0.85f;
        [Min(1)] public int shockDamage = 85;
        [Min(0)] public float shockKnockback = 8.5f;
        [Range(0, 1)] public float fortification = 0.3f;
        public Material effectMaterial;
        public Sprite irisCutInSprite;
    }
}
