using System;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    public sealed class MenuVolumeSlider : Slider
    {
        public event Action<float> Committed;

        public override void OnPointerUp(PointerEventData eventData)
        {
            base.OnPointerUp(eventData);
            if (IsInteractable() && eventData.button == PointerEventData.InputButton.Left)
                Committed?.Invoke(value);
        }

        public override void OnMove(AxisEventData eventData)
        {
            float previous = value;
            base.OnMove(eventData);
            if (previous != value) Committed?.Invoke(value);
        }
    }
}
