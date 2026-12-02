namespace DefenceGame.Core
{
    /// <summary>로컬과 클라우드 저장본의 관계.</summary>
    public enum SaveComparison
    {
        /// <summary>둘 다 없음.</summary>
        None,
        LocalOnly,
        CloudOnly,
        Same,
        LocalNewer,
        CloudNewer
    }

    /// <summary>동기화 시 할 일. NeedsChoice는 UI가 사용자에게 덮어쓸 방향을 물어야 한다.</summary>
    public enum SaveSyncDecision
    {
        /// <summary>양쪽 모두 저장본이 없다.</summary>
        None,
        /// <summary>클라우드를 쓰지 않는다(게스트·오프라인).</summary>
        Guest,
        Upload,
        Download,
        UpToDate,
        NeedsChoice
    }

    /// <summary>
    /// 저장 동기화 정책. revision이 다르면 자동으로 덮어쓰지 않고 사용자에게 확인한다.
    /// </summary>
    public static class SaveSyncPolicy
    {
        public static SaveComparison Compare(SaveEnvelope local, SaveEnvelope cloud)
        {
            if (local.IsEmpty && cloud.IsEmpty)
            {
                return SaveComparison.None;
            }

            if (cloud.IsEmpty)
            {
                return SaveComparison.LocalOnly;
            }

            if (local.IsEmpty)
            {
                return SaveComparison.CloudOnly;
            }

            if (local.Revision == cloud.Revision &&
                local.UpdatedAtUnixSeconds == cloud.UpdatedAtUnixSeconds)
            {
                return SaveComparison.Same;
            }

            return local.IsNewerThan(cloud) ? SaveComparison.LocalNewer : SaveComparison.CloudNewer;
        }

        /// <summary>동기화 방향. 양쪽에 데이터가 있고 다르면 사용자 선택(NeedsChoice).</summary>
        public static SaveSyncDecision Decide(SaveEnvelope local, SaveEnvelope cloud)
        {
            switch (Compare(local, cloud))
            {
                case SaveComparison.None:
                    return SaveSyncDecision.None;

                case SaveComparison.LocalOnly:
                    return SaveSyncDecision.Upload;

                case SaveComparison.CloudOnly:
                    return SaveSyncDecision.Download;

                case SaveComparison.Same:
                    return SaveSyncDecision.UpToDate;

                default:
                    return SaveSyncDecision.NeedsChoice;
            }
        }
    }
}
