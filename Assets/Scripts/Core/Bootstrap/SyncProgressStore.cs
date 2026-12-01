using System;
using System.Threading.Tasks;
using DefenceGame.Core;

namespace DefenceGame.Bootstrap
{
    /// <summary>
    /// 로컬 저장 + 선택적 클라우드 동기화.
    /// 게스트·오프라인이면 로컬만 쓰고, 클라우드가 준비됐을 때만 SyncAsync가 오간다.
    /// 양쪽에 데이터가 있고 다르면 자동으로 덮어쓰지 않고 NeedsChoice를 돌려준다.
    /// </summary>
    public sealed class SyncProgressStore : IProgressStore
    {
        private readonly IProgressStore _local;
        private readonly IEnvelopeStore _envelopes;
        private readonly ICloudSaveProvider _cloud;
        private string _accountId;

        public SyncProgressStore(
            IProgressStore local,
            IEnvelopeStore envelopes,
            ICloudSaveProvider cloud = null)
        {
            _local = local ?? throw new ArgumentNullException(nameof(local));
            _envelopes = envelopes ?? throw new ArgumentNullException(nameof(envelopes));
            _cloud = cloud;
        }

        /// <summary>연결된 클라우드 공급자 id. 없으면 빈 문자열.</summary>
        public string CloudProviderId => _cloud != null ? _cloud.Id : string.Empty;

        /// <summary>계정이 연결됐고 클라우드가 사용 가능한 상태인지.</summary>
        public bool IsCloudReady =>
            _cloud != null && _cloud.IsAvailable && !string.IsNullOrEmpty(_accountId);

        public string AccountId => _accountId;

        /// <summary>게스트/로그인 계정을 연결한다. null이면 게스트(로컬 전용).</summary>
        public void BindAccount(string accountId)
        {
            _accountId = string.IsNullOrWhiteSpace(accountId) ? null : accountId;
        }

        public ProgressData Load()
        {
            return _local.Load();
        }

        public void Save(ProgressData data)
        {
            _local.Save(data);
        }

        /// <summary>
        /// 로컬과 클라우드를 비교해 필요한 방향으로 한 번 동기화한다.
        /// 클라우드를 쓰지 않는 상태면 Guest를 돌려주고 아무것도 하지 않는다.
        /// </summary>
        public async Task<SaveSyncResult> SyncAsync()
        {
            SaveEnvelope local = _envelopes.LoadEnvelope();

            if (!IsCloudReady)
            {
                return new SaveSyncResult(SaveSyncDecision.Guest, local, default);
            }

            SaveEnvelope? loaded = await _cloud.LoadAsync(_accountId);
            SaveEnvelope cloud = loaded.GetValueOrDefault();
            SaveSyncDecision decision = SaveSyncPolicy.Decide(local, cloud);

            switch (decision)
            {
                case SaveSyncDecision.Upload:
                    await _cloud.SaveAsync(_accountId, local);
                    break;

                case SaveSyncDecision.Download:
                    _envelopes.SaveEnvelope(cloud);
                    break;
            }

            return new SaveSyncResult(decision, local, cloud);
        }

        /// <summary>사용자가 "로컬로 덮어쓰기"를 고른 경우. 로컬 → 클라우드.</summary>
        public async Task<bool> UploadAsync()
        {
            if (!IsCloudReady)
            {
                return false;
            }

            SaveEnvelope local = _envelopes.LoadEnvelope();
            if (local.IsEmpty)
            {
                return false;
            }

            await _cloud.SaveAsync(_accountId, local);
            return true;
        }

        /// <summary>사용자가 "클라우드로 덮어쓰기"를 고른 경우. 클라우드 → 로컬.</summary>
        public bool Download(SaveEnvelope cloud)
        {
            if (cloud.IsEmpty)
            {
                return false;
            }

            _envelopes.SaveEnvelope(cloud);
            return true;
        }
    }
}
