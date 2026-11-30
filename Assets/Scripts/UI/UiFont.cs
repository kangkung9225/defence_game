using TMPro;
using UnityEngine;

namespace DefenceGame.UI
{
    /// <summary>
    /// 프로젝트에 포함한 한글 폰트(NanumGothic)의 TMP 폰트 에셋을 찾는다.
    /// 에셋이 없으면 TMP 기본 폰트로 넘어가므로, 에디터에서
    /// Tools/DefenceGame/Setup TMP Korean Font를 먼저 실행한다.
    /// </summary>
    public static class UiFont
    {
        private const string ResourcePath = "Fonts/NanumGothic SDF";
        private static TMP_FontAsset _korean;

        public static TMP_FontAsset Korean
        {
            get
            {
                if (_korean == null)
                {
                    _korean = Resources.Load<TMP_FontAsset>(ResourcePath);
                }

                if (_korean == null)
                {
                    _korean = TMP_Settings.defaultFontAsset;
                }

                return _korean;
            }
        }
    }
}
