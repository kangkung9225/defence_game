namespace DefenceGame.Core
{
    /// <summary>
    /// 진행 저장소. 구현(JSON, 파일 경로)은 Bootstrap이 맡고, Core는 데이터 형태만 안다.
    /// </summary>
    public interface IProgressStore
    {
        ProgressData Load();
        void Save(ProgressData data);
    }
}
