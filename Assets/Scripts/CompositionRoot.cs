using UnityEngine;

namespace DefenceGame.Bootstrap
{
    /// <summary>
    /// 게임의 유일한 조립 지점.
    /// 시스템 생성과 연결은 여기서만 하고, 다른 계층은 서로를 직접 찾지 않는다.
    /// Stage 01 배선은 수직 슬라이스에서 추가한다.
    /// </summary>
    public sealed class CompositionRoot : MonoBehaviour
    {
    }
}
