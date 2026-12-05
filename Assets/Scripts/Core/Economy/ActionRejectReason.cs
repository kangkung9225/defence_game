namespace DefenceGame.Core.Economy
{
    /// <summary>
    /// 경제 액션이 거절된 이유. 표시 문구와 분리해 소리·연출이 문구 변경에 흔들리지 않게 한다.
    /// </summary>
    public enum ActionRejectReason
    {
        Unknown = 0,
        InvalidUnit,
        InvalidCooldown,
        UnitCoolingDown,
        InsufficientMaterial,
        InsufficientEmitters,
        InsufficientCraftMaterial
    }
}
