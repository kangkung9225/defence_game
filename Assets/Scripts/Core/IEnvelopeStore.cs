namespace DefenceGame.Core
{
    /// <summary>
    /// 봉투 단위로 저장본을 읽고 쓰는 저장소. 클라우드 동기화가 메타데이터(revision 등)를
    /// 보존한 채 주고받기 위해 필요하다. 로컬 JSON 구현은 Bootstrap의 JsonProgressStore.
    /// </summary>
    public interface IEnvelopeStore
    {
        SaveEnvelope LoadEnvelope();
        void SaveEnvelope(SaveEnvelope envelope);
    }
}
