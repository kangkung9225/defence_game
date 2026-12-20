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
            BattleLaunch.Clear();
            CompositionRoot.SkipTitleOnBootForTests = true;
            _saveDirectory = Path.Combine(Application.temporaryCachePath, "golden-border-" + System.Guid.NewGuid().ToString("N"));
            _store = new JsonProgressStore(_saveDirectory);
            CompositionRoot.EditorProgressStoreOverride = _store;
            CompositionRoot.SkipStoriesForTests = true;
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
            CompositionRoot.SkipTitleOnBootForTests = false;
            CompositionRoot.EditorProgressStoreOverride = null;
            CompositionRoot.SkipStoriesForTests = false;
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
            Assert.That(_root.Abilities.Abilities.Select(a => a.Spec.Id), Is.EquivalentTo(new[] { "manifest" }));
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
        public IEnumerator EquippedIrisOpensCutInAndPiercesTheWholeLane()
        {
            _root.Mana.RegenMultiplier = 0;
            _root.Mana.Add(100);
            Assert.That(_root.Abilities.TryUse("manifest"), Is.False);
            Assert.That(_root.Mana.Current, Is.EqualTo(100));
            yield return new WaitForSeconds(2.4f);
            var ally = AddTestUnit(BattleSide.Ally, 5);
            var far = AddTestUnit(BattleSide.Enemy, 22);
            var first = _root.Enemies.GetComponentsInChildren<UnitAgent>().Select(a => a.Runtime).ToArray();
            var button = _root.Hud.transform.Find("Field/SkillsFrame/Skills/Manifest").GetComponent<Button>();
            Time.captureDeltaTime = 0.05f;
            button.onClick.Invoke();
            Assert.That(_root.Mana.Current, Is.EqualTo(45));
            Assert.That(far.Hp, Is.EqualTo(500));
            Assert.That(first.Length, Is.EqualTo(2));
            var layer = _root.Hud.transform.Find("HeroCutIn");
            var cutIn = layer.Find("Illustration").GetComponent<Image>();
            var backdrop = layer.GetComponent<Image>();
            Assert.That(layer.GetSiblingIndex(), Is.GreaterThan(_root.Hud.transform.Find("Field").GetSiblingIndex()));
            Assert.That(layer.GetSiblingIndex(), Is.LessThan(_root.Hud.transform.Find("BattleMenus").GetSiblingIndex()));
            Assert.That(backdrop.raycastTarget, Is.False);
            Assert.That(backdrop.color.a, Is.InRange(0.4f, 0.6f));
            Assert.That(cutIn.gameObject.activeSelf, Is.True);
            Assert.That(cutIn.sprite.name, Is.EqualTo("iris-piercing-cutin"));
            Assert.That(cutIn.raycastTarget, Is.False);
            Assert.That(layer.GetComponent<CanvasGroup>().blocksRaycasts, Is.False);
            Assert.That(cutIn.GetComponentsInChildren<Graphic>(), Is.EquivalentTo(new Graphic[] { cutIn }));
            var rect = cutIn.rectTransform;
            Assert.That(rect.anchoredPosition.x, Is.LessThan(0));
            _root.Clock.Pause();
            yield return new WaitForSeconds(0.4f);
            Assert.That(far.Hp, Is.EqualTo(500));
            Assert.That(rect.anchoredPosition.x, Is.LessThan(0));
            _root.Clock.Resume();
            yield return new WaitForSeconds(0.2f);
            Assert.That(rect.anchoredPosition.x, Is.EqualTo(0).Within(1));
            Assert.That(far.Hp, Is.EqualTo(500));
            float aimHeight = rect.anchoredPosition.y;
            var beam = layer.Find("PiercingBeam").GetComponent<IrisBeamGraphic>();
            Assert.That(beam.raycastTarget, Is.False);
            for (int i = 0; i < 8 && !beam.isActiveAndEnabled; i++)
            {
                Assert.That(far.Hp, Is.EqualTo(500));
                yield return null;
            }
            Assert.That(beam.isActiveAndEnabled, Is.True);
            Canvas.ForceUpdateCanvases();
            Assert.That(beam.canvasRenderer.GetMesh().vertexCount, Is.GreaterThan(0));
            Assert.That(rect.anchoredPosition.y, Is.EqualTo(aimHeight).Within(1f), "조준과 발사 높이가 같다.");
            AssertBeamAtLens(cutIn, beam);
            Vector2 actualImpact = RectTransformUtility.WorldToScreenPoint(null, beam.rectTransform.TransformPoint(beam.Impact));
            Vector2 expectedImpact = Camera.main.WorldToScreenPoint(new Vector3(_root.Layout.EnemyBaseX, 0.55f));
            Assert.That(Vector2.Distance(actualImpact, expectedImpact), Is.LessThan(1f));
            Assert.That(rect.anchoredPosition.x, Is.LessThan(0), "발사 프레임에 반동이 시작된다.");
            Assert.That(far.Hp, Is.EqualTo(365));
            Assert.That(far.X, Is.GreaterThan(22));
            Assert.That(ally.Hp, Is.EqualTo(472));
            Assert.That(first.All(enemy => enemy.IsDead), Is.True);
            _root.CameraController.SetMapFocus(0.9f);
            yield return null;
            Canvas.ForceUpdateCanvases();
            AssertBeamAtLens(cutIn, beam);
            yield return new WaitForSeconds(1f);
            Assert.That(layer.gameObject.activeSelf, Is.False);
            _root.BattleState.ToggleOrder();
            _root.Abilities.Tick(12f);
            _root.Mana.Add(100);
            Assert.That(_root.Abilities.TryUse("manifest"), Is.True);
            yield return new WaitForSeconds(0.45f);
            Assert.That(far.Hp, Is.EqualTo(230));
            Assert.That(ally.Hp, Is.EqualTo(472));
        }

        private static void AssertBeamAtLens(Image cutIn, IrisBeamGraphic beam)
        {
            Assert.That(beam.Origin.y, Is.EqualTo(beam.Impact.y).Within(0.01f), "전장을 수평으로 관통한다.");
            var rect = cutIn.GetPixelAdjustedRect();
            float scale = Mathf.Min(rect.width / 1024f, rect.height / 682f);
            Vector2 lens = rect.min + new Vector2(970f, 589f) * scale;
            Vector2 expected = RectTransformUtility.WorldToScreenPoint(null, cutIn.transform.TransformPoint(lens));
            Vector2 actual = RectTransformUtility.WorldToScreenPoint(null, beam.rectTransform.TransformPoint(beam.Origin));
            Assert.That(Vector2.Distance(actual, expected), Is.LessThan(1f), "광선 시작점과 렌즈 중심의 화면 픽셀 오차");
        }

        private UnitRuntime AddTestUnit(BattleSide side, float x)
        {
            var spec = new UnitSpec("target", 500, 1, 1f, 1f, 0, 0, 0, 0);
            var unit = new UnitRuntime(spec, side, 0, x);
            _root.Battlefield.Register(unit);
            return unit;
        }

        [UnityTest]
        public IEnumerator RecruitAndEquipRaulThenRescueWoundedAlliesOnSortie()
        {
            _root.Progress.Points = 480;
            Assert.That(_root.TryAbandonBattle(), Is.True);
            var lobby = _root.Hud.GetComponentInChildren<LobbyView>();
            lobby.SelectTab(LobbyTab.Sanctum);
            var offer = lobby.GetComponentsInChildren<Button>().Single(b => b.name == LobbyView.SanctumBuyPrefix + "hero_raul");
            offer.onClick.Invoke();
            Assert.That(_store.Load().Points, Is.Zero);
            lobby.SelectTab(LobbyTab.Squad);
            lobby.SelectHero("raul");
            var equip = lobby.GetComponentsInChildren<Button>().Single(b => b.name == LobbyView.HeroEquipButtonName);
            Assert.That(equip.IsInteractable(), Is.True);
            equip.onClick.Invoke();
            Assert.That(MainMenuCatalog.GetEquippedHeroId(_store.Load()), Is.EqualTo("raul"));
            lobby.SelectTab(LobbyTab.Frontline);
            lobby.GetComponentsInChildren<Button>().Single(b => b.name == LobbyView.DeployButtonName).onClick.Invoke();
            float deadline = Time.realtimeSinceStartup + 15f;
            while (_root != null && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(_root == null, Is.True);
            _scene = SceneManager.GetSceneByPath(BattleScene);
            _root = _scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<CompositionRoot>()).Single();

            _root.Mana.Add(100);
            Assert.That(_root.Abilities.TryUse("manifest"), Is.False);
            var allies = Enumerable.Range(0, 5).Select(i => AddTestUnit(BattleSide.Ally, 15)).ToArray();
            for (int i = 0; i < allies.Length; i++) allies[i].ApplyDamage(20 * i + 20);
            Assert.That(_root.Abilities.TryUse("manifest"), Is.True);
            Assert.That(allies[0].X, Is.EqualTo(15));
            Assert.That(allies[0].Hp, Is.EqualTo(500));
            Assert.That(allies.Skip(1).All(a => a.Shield == 65 && a.X < 15), Is.True);
            Assert.That(allies[4].Hp, Is.EqualTo(475));
            allies[4].ApplyDamage(20);
            Assert.That(allies[4].Hp, Is.EqualTo(475));
            allies[4].Tick(4.6f, null, 15f, null);
            Assert.That(allies[4].Shield, Is.Zero);
        }

        [Test]
        public void VeraStopsTheLeadAndDropsFiveShellsOnTheMarkedArea()
        {
            var settings = Resources.Load<HeroManifestDefinition>("HeroManifest");
            var skills = new AbilitySet(new ManaPool(initial: 100));
            var manifest = new HeroManifest("vera", settings, skills, _root.Battlefield, _root.BattleState,
                _root.Clock, _root.Layout, 0, 0);
            var enemy = AddTestUnit(BattleSide.Enemy, 15);
            var distant = AddTestUnit(BattleSide.Enemy, 26);
            int shells = 0;
            manifest.ShellImpact += _ => shells++;
            Assert.That(skills.TryUse("manifest"), Is.True);
            enemy.Tick(0.5f, null, 2, null);
            Assert.That(enemy.State, Is.EqualTo(UnitState.Idle));
            manifest.Tick(0.31f);
            Assert.That(shells, Is.Zero);
            manifest.Tick(0.02f);
            Assert.That(shells, Is.EqualTo(1));
            Assert.That(enemy.Hp, Is.EqualTo(442));
            manifest.Tick(1.1f);
            Assert.That(shells, Is.EqualTo(5));
            Assert.That(distant.Hp, Is.EqualTo(500));
        }

        [Test]
        public void BrunoPushesEnemiesAndFortifiesAlliesForFourAndAHalfSeconds()
        {
            var skills = new AbilitySet(new ManaPool(initial: 100));
            _ = new HeroManifest("bruno", Resources.Load<HeroManifestDefinition>("HeroManifest"),
                skills, _root.Battlefield, _root.BattleState, _root.Clock, _root.Layout, 0, 0);
            var enemy = AddTestUnit(BattleSide.Enemy, 20);
            var ally = AddTestUnit(BattleSide.Ally, 7);
            Assert.That(skills.TryUse("manifest"), Is.True);
            Assert.That(enemy.Hp, Is.EqualTo(415));
            Assert.That(enemy.X, Is.EqualTo(28.5f));
            ally.ApplyDamage(100);
            Assert.That(ally.Hp, Is.EqualTo(430));
            ally.Tick(4.6f, null, 7, null);
            ally.ApplyDamage(100);
            Assert.That(ally.Hp, Is.EqualTo(330));
        }

        [UnityTest]
        public IEnumerator VictoryBuysBlastAndNextSortieHitsEnemiesOnce()
        {
            Assert.That(_root.Abilities.Abilities.Select(a => a.Spec.Id), Is.EquivalentTo(new[] { "manifest" }));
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
