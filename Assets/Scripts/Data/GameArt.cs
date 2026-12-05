using System;
using System.Collections.Generic;
using UnityEngine;

namespace DefenceGame.Data
{
    /// <summary>
    /// 웹 프로토타입(v21) 아트를 id로 조회한다. 파일은 Assets/Resources/Sprites 아래에 있고,
    /// Editor/WebArtImporter가 Sprite로 임포트한다. 없는 파일은 null을 돌려주고 화면은 기존 스프라이트를 유지한다.
    /// UI와 Units가 같은 표를 보도록 Data 층에 둔다(Core는 UnityEngine을 모르므로 여기 둘 수 없다).
    /// </summary>
    public static class GameArt
    {
        private const string UnitRoot = "Sprites/Units/";
        private const string HeroRoot = "Sprites/Heroes/";
        private const string EnemyPrefix = "enemy_";

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite Unit(string unitId) => Load(UnitRoot + unitId);

        public static Sprite Hero(string heroId) => Load(HeroRoot + heroId);

        /// <summary>전투 유닛 id → 스프라이트. enemy_ 접두는 떼고, 없으면 영웅 초상(보스)을 쓴다.</summary>
        public static Sprite BattleUnit(string unitId)
        {
            if (string.IsNullOrEmpty(unitId))
            {
                return null;
            }

            Sprite direct = Load(UnitRoot + unitId);
            if (direct != null)
            {
                return direct;
            }

            Sprite hero = Load(HeroRoot + unitId);
            if (hero != null)
            {
                return hero;
            }

            return unitId.StartsWith(EnemyPrefix, StringComparison.Ordinal)
                ? Load(UnitRoot + unitId.Substring(EnemyPrefix.Length))
                : null;
        }

        public static Sprite Load(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            if (Cache.TryGetValue(path, out Sprite cached))
            {
                return cached;
            }

            Sprite sprite = Resources.Load<Sprite>(path);
            Cache[path] = sprite;
            return sprite;
        }
    }
}
