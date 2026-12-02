namespace DefenceGame.Core
{
    /// <summary>한 번의 동기화 결과. UI는 NeedsChoice일 때 Local/Cloud를 비교해 방향을 묻는다.</summary>
    public readonly struct SaveSyncResult
    {
        public SaveSyncResult(SaveSyncDecision decision, SaveEnvelope local, SaveEnvelope cloud)
        {
            Decision = decision;
            Local = local;
            Cloud = cloud;
        }

        public SaveSyncDecision Decision { get; }
        public SaveEnvelope Local { get; }
        public SaveEnvelope Cloud { get; }

        public bool NeedsChoice => Decision == SaveSyncDecision.NeedsChoice;

        public bool Synced =>
            Decision == SaveSyncDecision.Upload ||
            Decision == SaveSyncDecision.Download ||
            Decision == SaveSyncDecision.UpToDate;
    }
}
