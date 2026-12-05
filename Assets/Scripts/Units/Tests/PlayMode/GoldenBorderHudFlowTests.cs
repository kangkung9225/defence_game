#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using DefenceGame.Bootstrap;
using DefenceGame.Core;
using DefenceGame.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace DefenceGame.Tests.PlayMode
{
    public class GoldenBorderHudFlowTests
    {
        private const string BattleScene = "Assets/Scenes/Battle.unity";
        private Scene _scene;
        private CompositionRoot _root;
        private float _previousCaptureDelta;

        [UnitySetUp]
        public IEnumerator LoadBattle()
        {
            _previousCaptureDelta = Time.captureDeltaTime;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(BattleScene, new LoadSceneParameters(LoadSceneMode.Additive));
            _scene = SceneManager.GetSceneByPath(BattleScene);
            _root = _scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<CompositionRoot>()).Single();
            Time.captureDeltaTime = 0.125f;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator UnloadBattle()
        {
            Time.captureDeltaTime = _previousCaptureDelta;
            if (_scene.isLoaded) yield return SceneManager.UnloadSceneAsync(_scene);
        }

        [UnityTest]
        public IEnumerator CardReadiesWhileWarriorLivesAndEmitterReturnsOnlyAfterDeathAndRecovery()
        {
            var warrior = AssetDatabase.LoadAssetAtPath<UnitDefinition>("Assets/Data/Units/Warrior.asset").ToSpec();
            var stage = AssetDatabase.LoadAssetAtPath<StageDefinition>("Assets/Data/GoldenBorder.asset");
            var counter = _root.Hud.transform.Find("Field/SupplyFrame/Supply/Emitters").GetComponent<Text>();
            var economy = _root.Economy;
            int capacity = economy.TotalEmitters;
            int available = economy.AvailableEmitters;
            float material = economy.Material;

            Assert.That(_root.DeployBar.TryClick(warrior.Id), Is.True);
            var agent = _root.Controller.Agents.Single();
            Assert.That(economy.Material, Is.EqualTo(material - warrior.MaterialCost));
            yield return null;
            Assert.That(_root.DeployBar.IsInteractable(warrior.Id), Is.False);
            string inUse = $"{available - warrior.EmitterCost}/{capacity}";
            Assert.That(counter.text, Is.EqualTo(inUse));

            yield return new WaitForSeconds(warrior.CooldownSeconds + Time.captureDeltaTime);
            Assert.That(_root.DeployBar.IsInteractable(warrior.Id), Is.True);
            Assert.That(agent.Runtime.IsDead, Is.False);
            Assert.That(counter.text, Is.EqualTo(inUse));

            agent.Runtime.ApplyDamage(int.MaxValue);
            yield return null;
            Assert.That(economy.RecoveringEmitters, Is.EqualTo(warrior.EmitterCost));
            float recovery = stage.ToEconomyConfig().EmitterRecoverySeconds;
            float margin = 4 * Time.captureDeltaTime;
            yield return new WaitForSeconds(recovery - margin);
            Assert.That(counter.text, Is.EqualTo(inUse));
            yield return new WaitForSeconds(margin + Time.captureDeltaTime);
            Assert.That(economy.RecoveringEmitters, Is.Zero);
            Assert.That(counter.text, Is.EqualTo($"{available}/{capacity}"));
        }

        [UnityTest]
        public IEnumerator PreviewMenuUnlocksBothSlotsAndRefillsWithoutResettingCooldowns()
        {
            const string menu = "Tools/전투 HUD/스킬 열기 및 마나 충전";
            var slots = _root.Hud.transform.Find("Field/SkillsFrame/Skills");
            var blast = slots.Find("Blast").GetComponent<Button>();
            var manifest = slots.Find("Manifest").GetComponent<Button>();
            Assert.That(_root.Abilities.Count, Is.Zero);
            Assert.That(EditorApplication.ExecuteMenuItem(menu), Is.True);
            yield return null;
            Assert.That(blast.IsInteractable() && manifest.IsInteractable(), Is.True);
            blast.onClick.Invoke();
            manifest.onClick.Invoke();
            Assert.That(_root.Mana.Current, Is.EqualTo(10));
            Assert.That(EditorApplication.ExecuteMenuItem(menu), Is.True);
            yield return null;
            Assert.That(_root.Abilities.Count, Is.EqualTo(2));
            Assert.That(_root.Mana.Current, Is.EqualTo(100));
            Assert.That(blast.IsInteractable(), Is.False);
            Assert.That(manifest.IsInteractable(), Is.False);
        }

        [UnityTest]
        public IEnumerator CallingCartSpendsMaterialAndReturningCartRewardsHudOnce()
        {
            var button = _root.Hud.transform.Find("Field/EscortStatus").GetComponent<Button>();
            var status = button.transform.Find("Status").GetComponent<Text>();
            var config = _root.Escort.Config;
            Assert.That(status.text, Is.EqualTo("귀환 신호 대기"));
            Assert.That(button.IsInteractable(), Is.False);
            yield return new WaitForSeconds(config.ContactAtSeconds + Time.captureDeltaTime);
            Assert.That(status.text, Is.EqualTo("06번 수레 호출"));
            Assert.That(button.IsInteractable(), Is.True);

            // Leave room for both rewards and account for passive material income separately.
            _root.Mana.TrySpend(Mathf.FloorToInt(_root.Mana.Current));
            _root.Mana.RegenMultiplier = 0;
            _root.BattleState.ApplyBaseDamage(BattleSide.Ally, (int)config.BaseHeal + 1);
            int hp = _root.BattleState.AllyBaseHp;
            float mana = _root.Mana.Current;
            float material = _root.Economy.Material;
            float timeCalled = _root.Clock.Elapsed;
            button.onClick.Invoke();
            Assert.That(_root.Economy.Material, Is.EqualTo(material - EscortRunner.CallCost));
            Assert.That(status.text, Does.StartWith("수레 호위 중"));

            yield return new WaitForSeconds(config.DurationSeconds / 2f);
            Assert.That(_root.Escort.Progress01, Is.InRange(0.4f, 0.6f));
            Assert.That(_root.EscortRunner.RewardCount, Is.Zero);
            yield return new WaitForSeconds(config.DurationSeconds / 2f + 1f);
            Assert.That(status.text, Is.EqualTo("수레 귀환 완료"));
            Assert.That(button.IsInteractable(), Is.False);
            button.onClick.Invoke();
            _root.Clock.Pause();
            yield return null;
            Assert.That(_root.EscortRunner.RewardCount, Is.EqualTo(1));
            float passiveMaterial = (_root.Clock.Elapsed - timeCalled) * _root.Economy.MaterialPerSecond;
            float expected = material - EscortRunner.CallCost + passiveMaterial + config.MaterialReward;
            Assert.That(_root.Economy.Material, Is.EqualTo(expected).Within(.01f));
            Assert.That(_root.Hud.MaterialDisplay, Is.EqualTo(Mathf.FloorToInt(expected).ToString()));
            Assert.That(_root.Hud.ManaDisplay, Is.EqualTo($"{Mathf.FloorToInt(mana + config.ManaReward)}/{_root.Mana.Max}"));
            Assert.That(_root.Hud.BaseHpDisplay, Is.EqualTo($"{hp + (int)config.BaseHeal}/{_root.BattleState.MaxAllyBaseHp}"));
        }
    }
}
#endif
