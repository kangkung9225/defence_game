namespace DefenceGame.Core
{
    /// <summary>
    /// 저장 데이터. SchemaVersion으로 마이그레이션 여부를 판단한다.
    /// </summary>
    public sealed class ProgressData
    {
        public int SchemaVersion { get; set; } = 1;
        public int ClearedStages { get; set; }
        public int TotalWins { get; set; }
        public int TotalLosses { get; set; }
    }

    /// <summary>
    /// 저장소 구현은 Bootstrap에서 제공한다(JSON + persistentDataPath).
    /// </summary>
    public interface IProgressStore
    {
        ProgressData Load();
        void Save(ProgressData data);
    }
}
