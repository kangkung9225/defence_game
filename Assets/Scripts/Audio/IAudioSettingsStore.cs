namespace DefenceGame.Audio
{
    /// <summary>
    /// 볼륨·음소거 저장소. 볼륨은 진행 데이터가 아니라 기기 설정이라 ProgressData에 넣지 않는다(설계 §6-7).
    /// 실제 구현은 PlayerPrefs, 테스트는 가짜를 쓴다.
    /// </summary>
    public interface IAudioSettingsStore
    {
        /// <summary>저장된 값이 있으면 true.</summary>
        bool TryLoad(out float masterVolume, out bool muted);

        void Save(float masterVolume, bool muted);
    }
}
