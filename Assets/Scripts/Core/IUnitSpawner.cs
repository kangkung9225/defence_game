namespace DefenceGame.Core
{
    /// <summary>
    /// 유닛 생성은 규칙이 직접 하지 않는다. Units 계층이 구현한다.
    /// </summary>
    public interface IUnitSpawner
    {
        void Spawn(string unitId, int lane);
    }
}
