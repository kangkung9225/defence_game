using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    public sealed class BaseHealthBar : MonoBehaviour
    {
        [SerializeField, Min(1)] private int _startingHealth;
        [SerializeField] private RectTransform _fill;
        [SerializeField] private Text _value;

        private void Awake() => SetHealth(_startingHealth, _startingHealth);

        public void SetHealth(int current, int maximum)
        {
            maximum = Mathf.Max(0, maximum);
            current = Mathf.Clamp(current, 0, maximum);
            float fraction = maximum > 0 ? (float)current / maximum : 0f;
            _fill.localScale = new Vector3(fraction, 1f, 1f);
            _value.text = $"{current} / {maximum}";
        }
    }
}
