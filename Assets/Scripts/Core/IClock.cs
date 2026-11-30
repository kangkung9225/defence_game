namespace DefenceGame.Core
{
    /// <summary>
    /// 프레임 시간을 규칙 계층에 주입한다. 테스트에서는 고정 시간을 넣는다.
    /// </summary>
    public interface IClock
    {
        float DeltaTime { get; }
        float Elapsed { get; }
    }
}
