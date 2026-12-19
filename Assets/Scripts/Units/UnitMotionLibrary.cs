using System;
using System.Collections.Generic;
using UnityEngine;

namespace DefenceGame.Units
{
    [Serializable]
    public struct UnitFootContact
    {
        public float cx;
        public float rx;
        public float yFoot;
    }

    [Serializable]
    public sealed class UnitMotionMetaJson
    {
        public int cellSize = 256;
        public float charHeightNorm = 0.67f;
        public UnitFootContact[] frames;
    }

    public sealed class UnitMotionAsset
    {
        public const int Grid = 4;
        public Sprite[,] Frames;
        public UnitFootContact[] Contacts;
        public float CellWorldSize;
        public float StaticWorldHeight;
    }

    /// <summary>
    /// Resources/Sprites/Units/Motion/{id}_motion_sheet (.png) 및 _motion_meta (.json)를
    /// 로드해 4x4 스프라이트로 슬라이싱·캐싱한다.
    /// </summary>
    public static class UnitMotionLibrary
    {
        private const string MotionRoot = "Sprites/Units/Motion/";
        private const string EnemyPrefix = "enemy_";

        private static readonly Dictionary<string, UnitMotionAsset> Cache = new Dictionary<string, UnitMotionAsset>();
        private static Sprite _softShadowSprite;
        private static Sprite _orbSprite;
        private static Sprite _sparkSprite;
        private static Sprite _slashSprite;
        private static Sprite _ringSprite;
        private static Shader _flashShader;
        private static bool _flashShaderSearched;

        public static UnitMotionAsset GetOrLoad(string unitId, Sprite staticSprite)
        {
            if (string.IsNullOrEmpty(unitId))
            {
                return null;
            }

            string normalized = NormalizeId(unitId);
            float staticHeightPx = staticSprite != null ? staticSprite.rect.height : 220f;
            float staticPpu = staticSprite != null && staticSprite.pixelsPerUnit > 0f ? staticSprite.pixelsPerUnit : 100f;
            // Boss portraits (vera/bruno) are 379px tall vs ~248px standard units; cap baseline so BattleScale controls size uniformly.
            float staticWorldHeight = Mathf.Min(staticHeightPx / staticPpu, 2.55f);
            string cacheKey = $"{normalized}_{Mathf.RoundToInt(staticWorldHeight * 100f)}";

            if (Cache.TryGetValue(cacheKey, out UnitMotionAsset cached))
            {
                return cached;
            }

            Texture2D tex = Resources.Load<Texture2D>(MotionRoot + normalized + "_motion_sheet");
            if (tex == null)
            {
                Cache[cacheKey] = null;
                return null;
            }

            TextAsset metaAsset = Resources.Load<TextAsset>(MotionRoot + normalized + "_motion_meta");
            UnitMotionMetaJson meta = metaAsset != null
                ? JsonUtility.FromJson<UnitMotionMetaJson>(metaAsset.text)
                : null;

            const int grid = UnitMotionAsset.Grid;
            if (meta == null || meta.frames == null || meta.frames.Length < grid * grid)
            {
                Cache[cacheKey] = null;
                return null;
            }

            int cellSize = meta.cellSize > 0 ? meta.cellSize : 256;
            float charHeightNorm = meta.charHeightNorm > 0.1f ? meta.charHeightNorm : 0.67f;
            float charHeightPx = charHeightNorm * cellSize;
            float ppu = charHeightPx / Mathf.Max(0.25f, staticWorldHeight);
            float cellWorldSize = cellSize / ppu;

            var frames = new Sprite[grid, grid];
            for (int r = 0; r < grid; r++)
            {
                int texY = (grid - 1 - r) * cellSize;
                for (int c = 0; c < grid; c++)
                {
                    UnitFootContact fc = meta.frames[r * grid + c];
                    // Anchor feet strictly at local y = 0f so BattleScale scales UP from the road with zero floating or sinking.
                    float pivotY = 1f - fc.yFoot;
                    var rect = new Rect(c * cellSize, texY, cellSize, cellSize);
                    frames[r, c] = Sprite.Create(tex, rect, new Vector2(0.5f, pivotY), ppu);
                }
            }

            var asset = new UnitMotionAsset
            {
                Frames = frames,
                Contacts = meta.frames,
                CellWorldSize = cellWorldSize,
                StaticWorldHeight = staticWorldHeight
            };
            Cache[cacheKey] = asset;
            return asset;
        }

        public static Sprite GetSoftShadowSprite()
        {
            if (_softShadowSprite != null)
            {
                return _softShadowSprite;
            }

            const int w = 128;
            const int h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w * 2f - 1f;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Clamp01(1f - dist);
                    a = a * a * (3f - 2f * a);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _softShadowSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 128f);
            return _softShadowSprite;
        }

        public static Shader GetFlashShader()
        {
            if (!_flashShaderSearched)
            {
                _flashShaderSearched = true;
                _flashShader = Shader.Find("GUI/Text Shader");
            }
            return _flashShader;
        }

        public static Sprite GetRingSprite()
        {
            if (_ringSprite != null) return _ringSprite;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 0.78f) / 0.16f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, ring * ring));
                }
            }
            tex.Apply();
            _ringSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
            return _ringSprite;
        }

        public static Sprite GetOrbSprite()
        {
            if (_orbSprite != null) return _orbSprite;
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Clamp01(1f - d);
                    float core = Mathf.Clamp01(1f - d * 1.8f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a * a * 0.85f + core * 0.45f)));
                }
            }
            tex.Apply();
            _orbSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
            return _orbSprite;
        }

        public static Sprite GetSparkSprite()
        {
            if (_sparkSprite != null) return _sparkSprite;
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                float ny = Mathf.Abs((y + 0.5f) / size * 2f - 1f);
                for (int x = 0; x < size; x++)
                {
                    float nx = Mathf.Abs((x + 0.5f) / size * 2f - 1f);
                    float d = Mathf.Sqrt(nx * nx * 0.45f + ny * ny * 1.4f);
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            }
            tex.Apply();
            _sparkSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
            return _sparkSprite;
        }

        public static Sprite GetSlashSprite()
        {
            if (_slashSprite != null) return _slashSprite;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                float ny = Mathf.Abs((y + 0.5f) / size * 2f - 1f);
                for (int x = 0; x < size; x++)
                {
                    float nx = Mathf.Abs((x + 0.5f) / size * 2f - 1f);
                    float hBar = Mathf.Clamp01(1f - ny * 7f) * Mathf.Clamp01(1f - nx);
                    float vBar = Mathf.Clamp01(1f - nx * 8f) * Mathf.Clamp01(1f - ny * 1.2f);
                    float core = Mathf.Clamp01(1f - Mathf.Sqrt(nx * nx + ny * ny) * 2.2f);
                    float a = Mathf.Clamp01(Mathf.Max(core, Mathf.Max(hBar, vBar)));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _slashSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
            return _slashSprite;
        }

        private static string NormalizeId(string unitId)
        {
            if (Resources.Load<Texture2D>(MotionRoot + unitId + "_motion_sheet") != null)
            {
                return unitId;
            }

            return unitId.StartsWith(EnemyPrefix, StringComparison.Ordinal)
                ? unitId.Substring(EnemyPrefix.Length)
                : unitId;
        }
    }

    /// <summary>사망 후 풀에 반환된 유닛 자리에서 피격 경직 후 쓰러짐(Row 3)을 재생하고 사라진다.</summary>
    public sealed class UnitDeathGhost : MonoBehaviour
    {
        private UnitMotionAsset _asset;
        private Sprite _preHitSprite;
        private SpriteRenderer _main;
        private SpriteRenderer _shadow;
        private bool _flipX;
        private float _elapsed;
        private float _duration = 0.68f;
        private float _windupDelay = 0.11f;
        private Vector3 _originPos;
        private float _knockDir;
        private bool _isStaticTip;

        public static void Spawn(
            UnitMotionAsset asset,
            Sprite preHitSprite,
            Vector3 worldPos,
            Vector3 worldScale,
            bool flipX,
            int sortingLayerId,
            int sortingOrder)
        {
            if (asset == null || asset.Frames == null)
            {
                return;
            }

            var go = new GameObject("UnitDeathGhost");
            go.transform.position = worldPos;
            go.transform.localScale = worldScale;

            var ghost = go.AddComponent<UnitDeathGhost>();
            ghost._asset = asset;
            ghost._preHitSprite = preHitSprite != null ? preHitSprite : asset.Frames[0, 0];
            ghost._flipX = flipX;
            ghost._duration = 0.68f;
            ghost._windupDelay = 0.11f;
            ghost._originPos = worldPos;
            ghost._knockDir = flipX ? 1f : -1f;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingLayerID = sortingLayerId;
            sr.sortingOrder = sortingOrder - 1;
            sr.flipX = flipX;
            sr.sprite = ghost._preHitSprite;
            ghost._main = sr;

            var shadowGo = new GameObject("SoftShadow");
            shadowGo.transform.SetParent(go.transform, false);
            var shadowSr = shadowGo.AddComponent<SpriteRenderer>();
            shadowSr.sprite = UnitMotionLibrary.GetSoftShadowSprite();
            shadowSr.color = new Color(0.03f, 0.05f, 0.10f, 0.45f);
            shadowSr.sortingLayerID = sortingLayerId;
            shadowSr.sortingOrder = sortingOrder - 2;
            ghost._shadow = shadowSr;
            ghost.UpdateShadow(0);
        }

        public static void SpawnStatic(
            Sprite sprite,
            float staticHeightWorld,
            Vector3 worldPos,
            Vector3 worldScale,
            bool flipX,
            int sortingLayerId,
            int sortingOrder)
        {
            if (sprite == null)
            {
                return;
            }

            var go = new GameObject("UnitDeathGhost");
            go.transform.position = worldPos;
            go.transform.localScale = worldScale;

            var ghost = go.AddComponent<UnitDeathGhost>();
            ghost._isStaticTip = true;
            ghost._flipX = flipX;
            ghost._duration = 0.56f;
            ghost._windupDelay = 0.11f;
            ghost._originPos = worldPos;
            ghost._knockDir = flipX ? 1f : -1f;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingLayerID = sortingLayerId;
            sr.sortingOrder = sortingOrder - 1;
            sr.flipX = flipX;
            sr.sprite = sprite;
            ghost._main = sr;

            var shadowGo = new GameObject("SoftShadow");
            shadowGo.transform.SetParent(go.transform, false);
            shadowGo.transform.localPosition = new Vector3(0f, -0.5f * staticHeightWorld, 0f);
            shadowGo.transform.localScale = new Vector3(Mathf.Max(0.9f, staticHeightWorld * 0.6f), 0.36f, 1f);
            var shadowSr = shadowGo.AddComponent<SpriteRenderer>();
            shadowSr.sprite = UnitMotionLibrary.GetSoftShadowSprite();
            shadowSr.color = new Color(0.03f, 0.05f, 0.10f, 0.4f);
            shadowSr.sortingLayerID = sortingLayerId;
            shadowSr.sortingOrder = sortingOrder - 2;
            ghost._shadow = shadowSr;
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            if (_elapsed >= _duration)
            {
                Destroy(gameObject);
                return;
            }

            // Wait for attacker's cleave windup before snapping into hit/collapse
            if (_elapsed < _windupDelay)
            {
                return;
            }

            float hitTime = _elapsed - _windupDelay;
            float activeSpan = Mathf.Max(0.1f, _duration - _windupDelay);
            float p = Mathf.Clamp01(hitTime / activeSpan);
            float knockSlide = Mathf.SmoothStep(0f, 0.24f, Mathf.Clamp01(hitTime / 0.16f));
            transform.position = _originPos + new Vector3(_knockDir * knockSlide, 0f, 0f);

            if (_isStaticTip)
            {
                float tipDeg = (_flipX ? -1f : 1f) * Mathf.Lerp(0f, 82f, p * p);
                transform.localRotation = Quaternion.Euler(0f, 0f, tipDeg);
                _main.color = hitTime < 0.08f
                    ? new Color(1f, 0.45f, 0.45f, 1f)
                    : new Color(1f, 1f, 1f, 1f - p);
                if (_shadow != null)
                {
                    Color sc = _shadow.color;
                    sc.a = 0.4f * (1f - p);
                    _shadow.color = sc;
                }
                return;
            }

            int col = Mathf.Min(3, Mathf.FloorToInt((hitTime / (activeSpan * 0.72f)) * 4f));
            _main.sprite = _asset.Frames[3, col];
            float alpha = hitTime > activeSpan * 0.65f
                ? 1f - (hitTime - activeSpan * 0.65f) / (activeSpan * 0.35f)
                : 1f;
            _main.color = hitTime < 0.08f
                ? new Color(1f, 0.45f, 0.45f, 1f)
                : new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
            UpdateShadow(col);
        }

        private void UpdateShadow(int col)
        {
            if (_shadow == null || _asset == null)
            {
                return;
            }

            UnitFootContact fc = _asset.Contacts[3 * 4 + col];
            float sign = _flipX ? -1f : 1f;
            _shadow.transform.localPosition = new Vector3(
                sign * fc.cx * _asset.CellWorldSize,
                0f,
                0f);
            float width = Mathf.Max(0.42f, fc.rx * 2.25f) * _asset.CellWorldSize;
            _shadow.transform.localScale = new Vector3(width, 0.36f, 1f);
            Color sc = _shadow.color;
            sc.a = 0.45f * _main.color.a;
            _shadow.color = sc;
        }
    }

    /// <summary>전투 씬용 총구 섬광, 투사체 비행, 착탄 스파크 비주얼.</summary>
    public sealed class BattleProjectileFx : MonoBehaviour
    {
        private Vector3 _start;
        private Vector3 _end;
        private float _duration;
        private float _arcHeight;
        private float _elapsed;
        private Color _color;
        private float _burstScale;
        private bool _isElongated;
        private int _sortingLayerId;
        private int _sortingOrder;
        private SpriteRenderer _sr;

        public static void SpawnMuzzleFlash(Vector3 pos, Color color, int sortingLayerId, int sortingOrder)
        {
            var go = new GameObject("MuzzleFlash");
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = UnitMotionLibrary.GetSlashSprite();
            sr.color = Color.Lerp(color, Color.white, 0.45f);
            sr.sortingLayerID = sortingLayerId;
            sr.sortingOrder = sortingOrder + 4;
            go.transform.localScale = Vector3.one * 0.42f;
            var fx = go.AddComponent<BattleSparkFx>();
            fx.Init(Vector2.zero, 0f, 0.08f, 0.42f, false, 0f);
        }

        public static void SpawnShockwaveRing(
            Vector3 pos,
            Color color,
            float startScale,
            float endScale,
            float duration,
            int sortingLayerId,
            int sortingOrder,
            float delay = 0f)
        {
            var go = new GameObject("ShockwaveRingFx");
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = UnitMotionLibrary.GetRingSprite();
            sr.color = color;
            sr.sortingLayerID = sortingLayerId;
            sr.sortingOrder = sortingOrder + 3;
            go.AddComponent<BattleRingFx>().Init(startScale, endScale, duration, color, delay);
        }

        public static void SpawnSteamBurst(Vector3 pos, Color color, int sortingLayerId, int sortingOrder, float delay = 0f)
        {
            for (int i = 0; i < 4; i++)
            {
                var go = new GameObject("SteamPuffFx");
                go.transform.position = pos + new Vector3(UnityEngine.Random.Range(-0.08f, 0.08f), 0f, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = UnitMotionLibrary.GetOrbSprite();
                sr.color = color;
                sr.sortingLayerID = sortingLayerId;
                sr.sortingOrder = sortingOrder + 4;
                go.AddComponent<BattleSparkFx>().Init(
                    new Vector2(UnityEngine.Random.Range(-0.45f, 0.45f), UnityEngine.Random.Range(0.9f, 1.6f)),
                    -1.2f,
                    UnityEngine.Random.Range(0.22f, 0.34f),
                    UnityEngine.Random.Range(0.16f, 0.24f),
                    false,
                    delay);
            }
        }

        public static void SpawnImpactBurst(Vector3 pos, Color color, int sortingLayerId, int sortingOrder, float scale = 1f, float delay = 0f)
        {
            var burst = new GameObject("HitSlashBurst");
            burst.transform.position = pos;
            burst.transform.rotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-25f, 25f));
            var bsr = burst.AddComponent<SpriteRenderer>();
            bsr.sprite = UnitMotionLibrary.GetSlashSprite();
            bsr.color = Color.Lerp(color, Color.white, 0.35f);
            bsr.sortingLayerID = sortingLayerId;
            bsr.sortingOrder = sortingOrder + 5;
            burst.AddComponent<BattleSparkFx>().Init(Vector2.zero, 0f, 0.13f, 0.52f * scale, false, delay);

            for (int i = 0; i < 6; i++)
            {
                float ang = UnityEngine.Random.Range(-130f, 130f) * Mathf.Deg2Rad;
                float spd = UnityEngine.Random.Range(1.6f, 3.2f) * scale;
                var sp = new GameObject("HitSpark");
                sp.transform.position = pos;
                var ssr = sp.AddComponent<SpriteRenderer>();
                ssr.sprite = UnitMotionLibrary.GetSparkSprite();
                ssr.color = color;
                ssr.sortingLayerID = sortingLayerId;
                ssr.sortingOrder = sortingOrder + 6;
                sp.AddComponent<BattleSparkFx>().Init(
                    new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd + 0.5f),
                    5.5f,
                    UnityEngine.Random.Range(0.14f, 0.24f),
                    0.18f * scale,
                    true,
                    delay);
            }
        }

        /// <summary>포탄·산성 박격포·베라 황동 포격의 실제 스플래시 반경에 맞춘 대폭발 연출.</summary>
        public static void SpawnArtilleryBlast(
            Vector3 pos,
            float splashRadius,
            Color color,
            bool isStopSignal,
            int sortingLayerId,
            int sortingOrder)
        {
            float visualScale = Mathf.Clamp(splashRadius * 0.92f, 0.9f, 2.4f);
            SpawnImpactBurst(pos, color, sortingLayerId, sortingOrder, 1.35f * visualScale);

            // 실제 스플래시 범위를 체감시키는 메인 충격파 링
            SpawnShockwaveRing(pos, new Color(color.r, color.g, color.b, 0.95f), 0.35f, splashRadius * 1.45f, 0.36f, sortingLayerId, sortingOrder);
            SpawnShockwaveRing(pos, new Color(1f, 0.94f, 0.72f, 0.85f), 0.22f, splashRadius * 0.95f, 0.22f, sortingLayerId, sortingOrder + 1);

            if (isStopSignal)
            {
                // 베라 '정지 신호' 전용 황금·적색 이중 경고 파동
                SpawnShockwaveRing(pos, new Color(1f, 0.86f, 0.22f, 0.95f), 0.45f, splashRadius * 1.85f, 0.52f, sortingLayerId, sortingOrder + 2);
                SpawnShockwaveRing(pos, new Color(1f, 0.24f, 0.26f, 0.90f), 0.65f, splashRadius * 1.5f, 0.44f, sortingLayerId, sortingOrder + 2, 0.08f);
            }

            // 두꺼운 포연 + 비산 파편
            int smokeCount = splashRadius >= 1.8f ? 8 : 5;
            for (int i = 0; i < smokeCount; i++)
            {
                var sm = new GameObject("BlastSmoke");
                sm.transform.position = pos + new Vector3(UnityEngine.Random.Range(-0.45f, 0.45f) * visualScale, UnityEngine.Random.Range(0f, 0.25f), 0f);
                var ssr = sm.AddComponent<SpriteRenderer>();
                ssr.sprite = UnitMotionLibrary.GetOrbSprite();
                ssr.color = isStopSignal
                    ? new Color(0.95f, 0.48f, 0.26f, 0.75f)
                    : new Color(0.18f, 0.16f, 0.15f, 0.72f);
                ssr.sortingLayerID = sortingLayerId;
                ssr.sortingOrder = sortingOrder + 3;
                sm.AddComponent<BattleSparkFx>().Init(
                    new Vector2(UnityEngine.Random.Range(-1.2f, 1.2f) * visualScale, UnityEngine.Random.Range(1.2f, 2.8f)),
                    1.6f,
                    UnityEngine.Random.Range(0.32f, 0.52f),
                    UnityEngine.Random.Range(0.35f, 0.58f) * visualScale,
                    false,
                    0f);
            }

            BattleCameraShakeFx.Pulse(Mathf.Clamp(0.085f + splashRadius * 0.045f, 0.1f, 0.22f), isStopSignal ? 0.28f : 0.18f);
        }

        /// <summary>보스 출현 순간의 강림 충격파와 화면 진동.</summary>
        public static void SpawnBossEntranceBurst(Vector3 pos, bool isVera, int sortingLayerId, int sortingOrder)
        {
            Color main = isVera ? new Color(1f, 0.28f, 0.30f) : new Color(1f, 0.70f, 0.22f);
            SpawnArtilleryBlast(pos, 2.3f, main, isVera, sortingLayerId, sortingOrder);
            SpawnSteamBurst(pos + new Vector3(-0.35f, 0.4f, 0f), new Color(0.95f, 0.92f, 0.85f, 0.85f), sortingLayerId, sortingOrder, 0f);
            SpawnSteamBurst(pos + new Vector3(0.35f, 0.4f, 0f), new Color(0.95f, 0.92f, 0.85f, 0.85f), sortingLayerId, sortingOrder, 0.08f);
            BattleCameraShakeFx.Pulse(0.24f, 0.42f);
        }

        public static void SpawnProjectile(
            Vector3 startPos,
            Vector3 endPos,
            float speed,
            float arcHeight,
            Color color,
            Vector2 scale,
            bool elongated,
            float burstScale,
            int sortingLayerId,
            int sortingOrder)
        {
            var go = new GameObject("ProjectileFx");
            go.transform.position = startPos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = elongated ? UnitMotionLibrary.GetSparkSprite() : UnitMotionLibrary.GetOrbSprite();
            sr.color = color;
            sr.sortingLayerID = sortingLayerId;
            sr.sortingOrder = sortingOrder + 4;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);

            var proj = go.AddComponent<BattleProjectileFx>();
            proj._start = startPos;
            proj._end = endPos;
            float dist = Vector3.Distance(startPos, endPos);
            proj._duration = Mathf.Clamp(dist / Mathf.Max(2f, speed), 0.08f, 1.2f);
            proj._arcHeight = arcHeight;
            proj._color = color;
            proj._burstScale = burstScale;
            proj._isElongated = elongated;
            proj._sortingLayerId = sortingLayerId;
            proj._sortingOrder = sortingOrder;
            proj._sr = sr;
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);
            Vector3 prev = transform.position;
            Vector3 next = Vector3.Lerp(_start, _end, t);
            next.y += Mathf.Sin(t * Mathf.PI) * _arcHeight;
            transform.position = next;

            if (_isElongated)
            {
                Vector3 d = next - prev;
                if (d.sqrMagnitude > 0.00001f)
                {
                    float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                    transform.rotation = Quaternion.Euler(0f, 0f, ang);
                }
            }

            if (t >= 1f)
            {
                SpawnImpactBurst(_end, _color, _sortingLayerId, _sortingOrder, _burstScale);
                BattleCameraShakeFx.Pulse(0.025f * _burstScale, 0.08f);
                Destroy(gameObject);
            }
        }
    }

    [DefaultExecutionOrder(500)]
    internal sealed class BattleCameraShakeFx : MonoBehaviour
    {
        private static BattleCameraShakeFx _instance;
        private float _timer;
        private float _duration;
        private float _intensity;
        private float _delay;
        private Vector3 _appliedOffset;

        public static void Pulse(float intensity, float duration, float delay = 0f)
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            if (_instance == null)
            {
                _instance = cam.GetComponent<BattleCameraShakeFx>() ?? cam.gameObject.AddComponent<BattleCameraShakeFx>();
            }
            if (intensity >= _instance._intensity || _instance._timer <= 0f)
            {
                _instance._intensity = intensity;
                _instance._duration = Mathf.Max(0.02f, duration);
                _instance._timer = _instance._duration;
                _instance._delay = Mathf.Max(0f, delay);
            }
        }

        private void Update()
        {
            // Remove previous frame's shake before BattleCameraController runs LateUpdate
            if (_appliedOffset != Vector3.zero)
            {
                transform.position -= _appliedOffset;
                _appliedOffset = Vector3.zero;
            }
        }

        private void LateUpdate()
        {
            if (_delay > 0f)
            {
                _delay -= Time.deltaTime;
                return;
            }

            if (_timer <= 0f)
            {
                return;
            }

            _timer = Mathf.Max(0f, _timer - Time.deltaTime);
            float mag = _intensity * (_timer / _duration);
            _appliedOffset = new Vector3(
                UnityEngine.Random.Range(-mag, mag),
                UnityEngine.Random.Range(-mag, mag),
                0f);
            transform.position += _appliedOffset;
        }
    }

    internal sealed class BattleRingFx : MonoBehaviour
    {
        private float _startScale;
        private float _endScale;
        private float _duration;
        private float _elapsed;
        private float _delay;
        private Color _baseColor;
        private SpriteRenderer _sr;

        public void Init(float startScale, float endScale, float duration, Color color, float delay)
        {
            _startScale = startScale;
            _endScale = endScale;
            _duration = Mathf.Max(0.05f, duration);
            _delay = delay;
            _baseColor = color;
            _sr = GetComponent<SpriteRenderer>();
            transform.localScale = Vector3.one * startScale;
            if (_delay > 0f && _sr != null)
            {
                _sr.enabled = false;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_delay > 0f)
            {
                _delay -= dt;
                if (_delay <= 0f && _sr != null)
                {
                    _sr.enabled = true;
                }
                return;
            }

            _elapsed += dt;
            if (_elapsed >= _duration)
            {
                Destroy(gameObject);
                return;
            }

            float p = Mathf.Clamp01(_elapsed / _duration);
            float ease = 1f - (1f - p) * (1f - p);
            transform.localScale = Vector3.one * Mathf.Lerp(_startScale, _endScale, ease);
            if (_sr != null)
            {
                Color c = _baseColor;
                c.a = _baseColor.a * (1f - p);
                _sr.color = c;
            }
        }
    }

    internal sealed class BattleSparkFx : MonoBehaviour
    {
        private Vector2 _vel;
        private float _gravity;
        private float _life;
        private float _maxLife;
        private float _baseScale;
        private bool _stretch;
        private float _delay;
        private SpriteRenderer _sr;

        public void Init(Vector2 vel, float gravity, float life, float baseScale, bool stretch, float delay)
        {
            _vel = vel;
            _gravity = gravity;
            _life = life;
            _maxLife = Mathf.Max(0.02f, life);
            _baseScale = baseScale;
            _stretch = stretch;
            _delay = delay;
            _sr = GetComponent<SpriteRenderer>();
            if (_delay > 0f && _sr != null)
            {
                _sr.enabled = false;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_delay > 0f)
            {
                _delay -= dt;
                if (_delay <= 0f && _sr != null)
                {
                    _sr.enabled = true;
                }
                return;
            }

            _life -= dt;
            if (_life <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            float t = Mathf.Clamp01(_life / _maxLife);
            _vel.y -= _gravity * dt;
            transform.position += new Vector3(_vel.x * dt, _vel.y * dt, 0f);

            if (_sr != null)
            {
                Color c = _sr.color;
                c.a = t;
                _sr.color = c;
            }

            if (_stretch && _vel.sqrMagnitude > 0.01f)
            {
                float ang = Mathf.Atan2(_vel.y, _vel.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, ang);
                transform.localScale = new Vector3(_baseScale * (1.1f + t), _baseScale * 0.45f, 1f);
            }
            else
            {
                float expand = 1f + (1f - t) * 0.55f;
                transform.localScale = Vector3.one * (_baseScale * expand);
            }
        }
    }
}
