using System.Threading.Tasks;

namespace DefenceGame.Core
{
    /// <summary>
    /// 클라우드 저장 어댑터. Google Play Games Saved Games / 크레타스가 각각 구현한다.
    /// 계정이 없거나 오프라인이면 호출하지 않는다(게스트는 로컬 저장만 사용).
    /// </summary>
    public interface ICloudSaveProvider
    {
        /// <summary>"google", "kertas" 같은 공급자 id. 로그/표시용.</summary>
        string Id { get; }

        /// <summary>SDK 초기화·로그인·네트워크 준비가 끝났는지.</summary>
        bool IsAvailable { get; }

        /// <summary>계정의 저장본. 없으면 null.</summary>
        Task<SaveEnvelope?> LoadAsync(string accountId);

        Task SaveAsync(string accountId, SaveEnvelope envelope);
    }
}
