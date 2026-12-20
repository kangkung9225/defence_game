using DefenceGame.Core;
using UnityEngine;

namespace DefenceGame.UI
{
    // 카메라 이동과 화면비가 바뀌어도 발밑의 길이 전투 레인과 만나는 위치를 유지한다.
    [DefaultExecutionOrder(100)]
    public sealed class BattlefieldScenery : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _land;
        [SerializeField] private Transform _sanctuary;
        [SerializeField] private Transform _fortress;
        [SerializeField] private Transform _cart;
        private Camera _camera;
        private BattleLayout _layout;
        private EscortSignal _escort;
        private float _roadFromBottom = 0.255f;

        public void Bind(Camera camera, BattleLayout layout, EscortSignal escort, int stageId = 1)
        {
            ApplyStageBackground(stageId);
            _camera = camera;
            _layout = layout;
            _escort = escort;
            Place(_sanctuary, layout.AllyBaseX);
            Place(_fortress, layout.EnemyBaseX);
            _cart.gameObject.SetActive(false);
        }

        // 전장 번호에 맞는 배경(BattleMenus/Frontline/StageNN)으로 교체한다. 없으면 씬 기본 배경 유지.
        // 길(도로) 중심이 화면 아래에서 차지하는 비율은 배경 그림마다 다르다.
        private void ApplyStageBackground(int stageId)
        {
            _roadFromBottom = 0.255f;
            if (_land == null) return;
            int id = Mathf.Clamp(stageId, 1, 5);
            Texture2D tex = Resources.Load<Texture2D>($"BattleMenus/Frontline/Stage{id:00}");
            if (tex == null) return;
            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "StageBackground" + id;
            _land.sprite = sprite;
            switch (id)
            {
                case 2: _roadFromBottom = 0.23f; break;
                case 3: _roadFromBottom = 0.26f; break;
                case 4: _roadFromBottom = 0.31f; break;
                case 5: _roadFromBottom = 0.44f; break;
                default: _roadFromBottom = 0.25f; break;
            }
        }

        private static void Place(Transform item, float x)
        {
            var p = item.position;
            item.position = new Vector3(x, p.y, p.z);
        }

        private void LateUpdate()
        {
            if (_camera == null) return;
            float roadFromBottom = _roadFromBottom;
            const float roadY = -0.45f;
            var size = _land.sprite.bounds.size;
            float top = _camera.transform.position.y + _camera.orthographicSize;
            float bottom = top - 2 * _camera.orthographicSize;
            float height = Mathf.Max((top - roadY) / (1 - roadFromBottom), (roadY - bottom) / roadFromBottom);
            float scale = Mathf.Max(height / size.y, _layout.WorldLength / size.x);
            _land.transform.localScale = new Vector3(scale, scale, 1);
            _land.transform.position = new Vector3(_layout.WorldLength / 2, roadY + (0.5f - roadFromBottom) * scale * size.y, 0);
            bool visible = _escort != null && (_escort.State == EscortState.Ready || _escort.IsEscorting);
            _cart.gameObject.SetActive(visible);
            if (visible) Place(_cart, _layout.EscortX(_escort.Progress01));
        }
    }
}
