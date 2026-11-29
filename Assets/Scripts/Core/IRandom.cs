namespace DefenceGame.Core
{
    /// <summary>
    /// 난수를 주입해 규칙을 결정적으로 만든다.
    /// </summary>
    public interface IRandom
    {
        int Range(int minInclusive, int maxExclusive);
        float Value01();
    }
}
