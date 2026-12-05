#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using DefenceGame.Bootstrap;
using DefenceGame.Core;
using DefenceGame.Data;
using DefenceGame.UI;
using DefenceGame.Units;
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
        private string _saveDirectory;
        private JsonProgressStore _store;

        [UnitySetUp]
        public IEnumerator LoadBattle()
        {
            _previousCaptureDelta = Time.captureDeltaTime;
            _saveDirectory = Path.Combine(Application.temporaryCachePath, "golden-border-" + System.Guid.NewGuid().ToString("N"));
            _store = new JsonProgressStore(_saveDirectory);
            CompositionRoot.EditorProgressStoreOverride = _store;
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
            CompositionRoot.EditorProgressStoreOverride = null;
            if (_scene.isLoaded)
            {
                if (SceneManager.sceneCount == 1) SceneManager.CreateScene("Test cleanup");
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            if (Directory.Exists(_saveDirectory)) Directory.Delete(_saveDirectory, true);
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
            Assert.That(blast.IsInteractable(), Is.False);
            yield return new WaitForSeconds(2.4f);
            var enemies = _root.Enemies.GetComponentsInChildren<UnitAgent>().Select(agent => agent.Runtime).ToArray();
            Assert.That(enemies.Length, Is.EqualTo(2));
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
            yield return new WaitForSeconds(0.8f);
            Assert.That(enemies.All(enemy => enemy.IsDead), Is.True);
            Assert.That(MainMenuCatalog.IsSkillUnlocked(_store.Load(), MainMenuCatalog.SkillBlastId), Is.False);
        }

        [UnityTest]
        public IEnumerator VictoryBuysBlastAndNextSortieHitsEnemiesOnce()
        {
            Assert.That(_root.Abilities.Count, Is.Zero);
            // Start with an empty save and earn the purchase price in normal combat.
            for (int frame = 0; frame < 2500 && !_root.BattleState.IsFinished; frame++)
            {
                if (_root.DeployBar.IsInteractable("warrior")) _root.DeployBar.TryClick("warrior");
                yield return null;
            }
            Assert.That(_root.BattleState.Result.Outcome, Is.EqualTo(BattleOutcome.Victory));
            Assert.That(_store.Load().Points, Is.EqualTo(200));
            var result = _root.Hud.GetComponentInChildren<ResultModalView>(true);
            var back = result.GetComponentsInChildren<Button>(true).Single(b => b.name == ResultModalView.LobbyName);
            back.onClick.Invoke();
            var lobby = _root.Hud.GetComponentInChildren<LobbyView>();
            lobby.SelectTab(LobbyTab.Sanctum);
            var buy = lobby.GetComponentsInChildren<Button>().Single(b => b.name == LobbyView.SanctumBuyPrefix + MainMenuCatalog.SkillBlastId);
            Assert.That(buy.IsInteractable(), Is.True);
            buy.onClick.Invoke();
            buy.onClick.Invoke();
            yield return null;
            Assert.That(_store.Load().Points, Is.Zero);
            Assert.That(MainMenuCatalog.IsSkillUnlocked(_store.Load(), MainMenuCatalog.SkillBlastId), Is.True);
            buy = lobby.GetComponentsInChildren<Button>().Single(b => b.name == LobbyView.SanctumBuyPrefix + MainMenuCatalog.SkillBlastId);
            Assert.That(buy.IsInteractable(), Is.False);

            lobby.SelectTab(LobbyTab.Frontline);
            lobby.GetComponentsInChildren<Button>().Single(b => b.name == LobbyView.DeployButtonName).onClick.Invoke();
            float deadline = Time.realtimeSinceStartup + 15f;
            while (_root != null && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(_root == null, Is.True, "Sortie must unload the previous battle.");
            _scene = SceneManager.GetSceneByPath(BattleScene);
            _root = _scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<CompositionRoot>()).Single();
            var button = _root.Hud.transform.Find("Field/SkillsFrame/Skills/Blast").GetComponent<Button>();
            _root.Mana.Add(100);
            _root.Mana.RegenMultiplier = 0;
            Assert.That(_root.Abilities.TryUse("blast"), Is.False, "An empty lane must not consume mana.");
            Assert.That(_root.Mana.Current, Is.EqualTo(100));
            yield return new WaitForSeconds(2.4f);
            Assert.That(_root.Enemies.SpawnedCount, Is.EqualTo(2));
            var agents = _root.GetComponentsInChildren<UnitAgent>().Where(a => a.Runtime?.Side == BattleSide.Enemy).ToArray();
            Assert.That(agents.Length, Is.EqualTo(2));
            Assert.That(agents[0].View.SpriteRenderer.sprite, Is.Not.Null);
            var enemies = agents.Select(a => a.Runtime).ToArray();
            var spec = AssetDatabase.LoadAssetAtPath<UnitDefinition>("Assets/Data/Units/Warrior.asset").ToSpec();
            float center = enemies[0].X;
            var durable = new UnitRuntime(spec, BattleSide.Enemy, 0, center);
            var outside = new UnitRuntime(spec, BattleSide.Enemy, 0, center - 6f);
            var ally = new UnitRuntime(spec, BattleSide.Ally, 0, center + 3f);
            foreach (var unit in new[] { durable, outside, ally }) _root.Battlefield.Register(unit);

            Assert.That(button.IsInteractable(), Is.True);
            button.onClick.Invoke();
            var ring = _root.transform.Find("Target").GetComponent<LineRenderer>();
            Assert.That(ring.enabled, Is.True);
            Assert.That(ring.sharedMaterial, Is.Not.Null);
            Assert.That(_root.Mana.Current, Is.EqualTo(65));
            Assert.That(durable.Hp, Is.EqualTo(spec.Hp));
            _root.Clock.Pause();
            yield return new WaitForSeconds(0.8f);
            Assert.That(durable.Hp, Is.EqualTo(spec.Hp));
            _root.Clock.Resume();
            yield return new WaitForSeconds(1.4f);
            Assert.That(enemies.All(enemy => enemy.IsDead), Is.True);
            Assert.That(durable.Hp, Is.EqualTo(spec.Hp - 80));
            Assert.That(durable.X, Is.GreaterThan(center));
            Assert.That(outside.Hp, Is.EqualTo(spec.Hp));
            Assert.That(ally.Hp, Is.EqualTo(spec.Hp));
            Assert.That(_root.Abilities.TryUse("blast"), Is.False);
        }

        [UnityTest]
        public IEnumerator CallingCartSpendsMaterialAndReturningCartRewardsHudOnce()
        {
            _root.Waves.Stop(); // Isolate the unobstructed escort route.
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
