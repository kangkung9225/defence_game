namespace DefenceGame.Core.Economy
{
    /// <summary>
    /// Stage 01 기본 수치. 값은 상수로 두고, 이후 ScriptableObject로 옮긴다.
    /// </summary>
    public sealed class EconomyConfig
    {
        public const float DefaultInitialMaterial = 150f;
        public const float DefaultMaterialPerSecond = 5f;
        public const int DefaultInitialEmitters = 10;
        public const int DefaultMaxTrainingSlots = 2;
        public const int DefaultEmitterCraftCost = 60;
        public const float DefaultEmitterCraftSeconds = 8f;
        public const float DefaultEmitterRecoverySeconds = 5f;

        public float InitialMaterial { get; set; } = DefaultInitialMaterial;
        public float MaterialPerSecond { get; set; } = DefaultMaterialPerSecond;
        public int InitialEmitters { get; set; } = DefaultInitialEmitters;
        public int MaxTrainingSlots { get; set; } = DefaultMaxTrainingSlots;
        public int EmitterCraftCost { get; set; } = DefaultEmitterCraftCost;
        public float EmitterCraftSeconds { get; set; } = DefaultEmitterCraftSeconds;
        public float EmitterRecoverySeconds { get; set; } = DefaultEmitterRecoverySeconds;
    }
}
