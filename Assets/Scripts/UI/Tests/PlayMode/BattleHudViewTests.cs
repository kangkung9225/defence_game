using System.Collections;
using DefenceGame.Core;
using DefenceGame.Core.Economy;
using DefenceGame.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DefenceGame.Tests.UI
{
    public class BattleHudViewTests
    {
#if UNITY_EDITOR
        [Test]
        public void SharedHud_PacksVisibleGlyphsForResourcesHealthTimerAndResult()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/BattleHud.prefab");
            var labels = prefab.GetComponentsInChildren<TMPro.TMP_Text>(true);
            Assert.That(labels, Is.Not.Empty);
            foreach (var label in labels)
            {
                var atlas = label.fontSharedMaterial.mainTexture as Texture2D;
                Assert.That(atlas, Is.Not.Null, label.name);
                AssertGlyphPixels(label.font, atlas, "0123456789/:남은시간승리패배");
                if (label.name == "SpeedLabel")
                    AssertGlyphPixels(label.font, atlas, "1배속2");
            }
        }

        private static void AssertGlyphPixels(TMPro.TMP_FontAsset font, Texture2D atlas, string symbols)
        {
            var pixels = atlas.GetPixels32();
            // 글자 목록에 있어도 아틀라스의 해당 영역이 비어 있으면 실제 화면에서 사라진다.
            foreach (char symbol in symbols)
            {
                Assert.That(font.characterLookupTable.TryGetValue(symbol, out var character), Is.True, symbol.ToString());
                var bounds = character.glyph.glyphRect;
                Assert.That(bounds.x + bounds.width, Is.LessThanOrEqualTo(atlas.width));
                Assert.That(bounds.y + bounds.height, Is.LessThanOrEqualTo(atlas.height));
                bool hasInk = false;
                for (int y = bounds.y; y < bounds.y + bounds.height && !hasInk; y++)
                {
                    for (int x = bounds.x; x < bounds.x + bounds.width; x++)
                    {
                        if (pixels[y * atlas.width + x].a < 128) continue;
                        hasInk = true;
                        break;
                    }
                }
                Assert.That(hasInk, Is.True, $"폰트 아틀라스에서 '{symbol}' 획이 비어 있습니다.");
            }
        }
#endif

        [UnityTest]
        public IEnumerator Initialize_ShowsMaterialBaseHpAndTimer()
        {
            var hudObject = new GameObject("Hud");
            var hud = hudObject.AddComponent<BattleHudView>();
            var economy = new StageEconomy(new EconomyConfig());
            var state = new BattleState();

            hud.Initialize(economy, state);
            yield return null;

            Assert.That(hud.MaterialDisplay, Does.StartWith("재료"));
            Assert.That(hud.BaseHpDisplay, Does.Contain("1200/1200"));
            Assert.That(hud.EnemyBaseDisplay, Does.Contain("1200/1200"));
            Assert.That(hud.TimerDisplay, Does.Contain("05:00"));

            state.ApplyBaseDamage(BattleSide.Ally, 50);
            yield return null;
            Assert.That(hud.BaseHpDisplay, Does.Contain("1150/1200"));

            state.ApplyBaseDamage(BattleSide.Enemy, BattleState.DefaultEnemyBaseHp);
            yield return null;
            Assert.That(hud.ResultDisplay, Is.EqualTo("승리"));

            UnityEngine.Object.Destroy(hudObject);
            yield return null;
        }
        [UnityTest]
        public IEnumerator Initialize_ShowsCustomMaxBaseHp()
        {
            var hudObject = new GameObject("Hud");
            var hud = hudObject.AddComponent<BattleHudView>();
            var economy = new StageEconomy(new EconomyConfig());
            var state = new BattleState(allyBaseHp: 3400, enemyBaseHp: 1000, durationSeconds: 60f);

            hud.Initialize(economy, state);
            yield return null;

            Assert.That(hud.BaseHpDisplay, Does.Contain("3400/3400"));
            Assert.That(hud.EnemyBaseDisplay, Does.Contain("1000/1000"));

            state.ApplyBaseDamage(BattleSide.Ally, 1000);
            yield return null;

            Assert.That(hud.BaseHpDisplay, Does.Contain("2400/3400"), "최대 HP는 스테이지 값이어야 합니다.");

            UnityEngine.Object.Destroy(hudObject);
            yield return null;
        }
    }
}
