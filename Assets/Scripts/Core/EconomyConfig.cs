namespace DefenceGame.Core.Economy
{
    /// <summary>
    /// Stage 01 기본 수치. 기획서와 이 값이 어긋나면 여기만 고친다.
    /// </summary>
    public sealed class EconomyConfig
    {
        public float InitialMaterial { get; set; } = 150f;
        public float MaterialPerSecond { get; set; } = 5f;
        public int InitialEmitters { get; set; } = 10;
        public int MaxTrainingSlots { get; set; } = 2;
        public int EmitterCraftCost { get; set; } = 60;
        public float EmitterCraftSeconds { get; set; } = 8f;
        public float EmitterRecoverySeconds { get; set; } = 5f;
    }
}
