namespace DefenceGame.Audio
{
    /// <summary>
    /// 재생할 수 있는 cue id 목록. 실제 구현은 SoundLibrary(ScriptableObject)가 맡고,
    /// 테스트에서는 가짜 목록을 넣는다.
    /// </summary>
    public interface ICueCatalog
    {
        bool Contains(string cueId);
    }
}
