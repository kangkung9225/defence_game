using UnityEngine;

namespace DefenceGame.UI
{
    /// <summary>느낌표의 투명한 여백은 뒤의 소환 카드로 입력을 보낸다.</summary>
    public sealed class BattleInfoHitArea : MonoBehaviour, ICanvasRaycastFilter
    {
        private RectTransform _mark;

        private void Awake() => _mark = (RectTransform)transform.Find("Mark");

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_mark, screenPoint, eventCamera, out var point))
                return false;

            Rect rect = _mark.rect;
            float radius = Mathf.Min(rect.width, rect.height) * 0.5f;
            return (point - rect.center).sqrMagnitude <= radius * radius;
        }
    }
}
