using TMPro;
using UnityEngine;

namespace DefenceGame.UI
{
    /// <summary>
    /// UI 문구는 미리 구운 아틀라스에서 읽고, 추가 글자는 동적 한글 폰트에서 찾는다.
    /// </summary>
    public static class UiFont
    {
        private const string ResourcePath = "Fonts/Korean UI";
        private static TMP_FontAsset _korean;

        public static TMP_FontAsset Korean
        {
            get
            {
                if (_korean == null)
                {
                    _korean = Resources.Load<TMP_FontAsset>(ResourcePath)
                        ?? Resources.Load<TMP_FontAsset>("Fonts/NanumGothic SDF");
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
