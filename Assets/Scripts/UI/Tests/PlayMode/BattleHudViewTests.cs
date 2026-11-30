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
