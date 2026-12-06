using UnityEngine.UI;

namespace DefenceGame.UI
{
    internal static class BattleHudGlow
    {
        private const float RestingAlpha = 0.62f;
        private const float FadeSeconds = 0.4f;

        public static void SetLit(Image glow, bool lit)
        {
            if (glow == null || glow.enabled == lit) return;

            glow.enabled = lit;
            if (lit)
            {
                glow.canvasRenderer.SetAlpha(1f);
                glow.CrossFadeAlpha(RestingAlpha, FadeSeconds, true);
            }
        }
    }
}
