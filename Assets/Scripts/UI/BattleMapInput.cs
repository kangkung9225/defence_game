using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DefenceGame.UI
{
    public sealed class BattleMapInput : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public event Action<float> FocusRequested;

        public void OnPointerDown(PointerEventData data) => Seek(data);
        public void OnDrag(PointerEventData data) => Seek(data);

        private void Seek(PointerEventData data)
        {
            var area = (RectTransform)transform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(area, data.position, data.pressEventCamera, out var point))
                FocusRequested?.Invoke(Mathf.InverseLerp(area.rect.xMin, area.rect.xMax, point.x));
        }
    }
}
