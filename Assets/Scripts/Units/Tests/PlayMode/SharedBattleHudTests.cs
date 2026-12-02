#if UNITY_EDITOR
using System.Collections;
using DefenceGame.Bootstrap;
using DefenceGame.Core;
using DefenceGame.Data;
using DefenceGame.UI;
using UnityEngine.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace DefenceGame.Tests.PlayMode
{
    public class SharedBattleHudTests
    {
        private GameObject _host;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Object.Destroy(_host);
            yield return null;
        }

        [UnityTest]
        public IEnumerator HeaderPause_CancelResumeAndAbandonToFrontline()
        {
            _host = new GameObject("Pause navigation test");
            _host.SetActive(false);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/BattleHud.prefab");
            var hud = Object.Instantiate(prefab, _host.transform);
            var root = _host.AddComponent<CompositionRoot>();
            _host.SetActive(true);
            yield return null;

            var headerPause = System.Array.Find(hud.GetComponentsInChildren<Button>(), b => b.name == "Pause");
            var pause = hud.GetComponentInChildren<PauseModalView>();
            var confirm = hud.GetComponentInChildren<QuitConfirmView>();
            Button MenuButton(Component view, string name) =>
                view.transform.Find("Panel/" + name).GetComponent<Button>();

            var speed = System.Array.Find(hud.GetComponentsInChildren<Button>(), b => b.name == "Speed");
            var label = speed.GetComponentInChildren<TMPro.TMP_Text>();
            Assert.That(label.text, Is.EqualTo("1배속"));
            speed.onClick.Invoke();
            Assert.That(root.Clock.TimeScale, Is.EqualTo(2f));
            Assert.That(label.text, Is.EqualTo("2배속"));
            speed.onClick.Invoke();
            Assert.That(root.Clock.TimeScale, Is.EqualTo(1f));
            Assert.That(label.text, Is.EqualTo("1배속"));

            headerPause.onClick.Invoke();
            Assert.That(pause.IsShown && root.Clock.IsPaused, Is.True);
            Assert.That(headerPause.IsInteractable(), Is.False);
            var quit = MenuButton(pause, PauseModalView.QuitName);
            quit.onClick.Invoke();
            Assert.That(confirm.IsShown, Is.False, "열기 입력으로 포기 확인창이 열리면 안 됩니다.");
            yield return null;
            yield return null;
            Assert.That(quit.IsInteractable(), Is.True);
            Assert.That(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject,
                Is.SameAs(MenuButton(pause, PauseModalView.ResumeName).gameObject));
            quit.onClick.Invoke();
            Assert.That(quit.IsInteractable(), Is.False);
            MenuButton(confirm, QuitConfirmView.CancelName).onClick.Invoke();
            float elapsed = root.BattleState.Elapsed;
            yield return null;
            Assert.That(root.BattleState.Elapsed, Is.EqualTo(elapsed));
            Assert.That(quit.IsInteractable(), Is.True);
            MenuButton(pause, PauseModalView.ResumeName).onClick.Invoke();
            Assert.That(root.Clock.IsPaused, Is.False);

            headerPause.onClick.Invoke();
            yield return null;
            yield return null;
            quit.onClick.Invoke();
            MenuButton(confirm, QuitConfirmView.ConfirmName).onClick.Invoke();
            Assert.That(root.BattleState.Result.Outcome, Is.EqualTo(BattleOutcome.Abandoned));
            Assert.That(root.Flow.Current, Is.EqualTo(SceneFlowStep.Lobby));
            var lobby = hud.GetComponentInChildren<LobbyView>();
            Assert.That(lobby.IsShown, Is.True);
            Assert.That(lobby.ActiveTab, Is.EqualTo(LobbyTab.Frontline));
            Assert.That(headerPause.gameObject.activeInHierarchy, Is.False);
        }

        [UnityTest]
        public IEnumerator SharedManaMeterShowsRecoverySpendingAndEmptyPool()
        {
            _host = new GameObject("Shared mana HUD test");
            _host.SetActive(false);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/BattleHud.prefab");
            Object.Instantiate(prefab, _host.transform);
            var root = _host.AddComponent<CompositionRoot>();
            _host.SetActive(true);
            root.Clock.Pause();
            var meter = root.Hud.transform.Find("Field/SkillsFrame/ManaMeter");
            var fill = (RectTransform)meter.Find("Track/Fill");
            Assert.That(meter.gameObject.activeInHierarchy, Is.True);
            Assert.That(root.Hud.ManaDisplay, Is.EqualTo("25/100"));

            root.Mana.Tick(1f);
            yield return null;
            Assert.That(root.Hud.ManaDisplay, Is.EqualTo("30/100"));
            Assert.That(fill.anchorMax.x, Is.EqualTo(0.3f).Within(0.001f));
            Assert.That(root.Mana.TrySpend(30), Is.True);
            yield return null;
            Assert.That(root.Hud.ManaDisplay, Is.EqualTo("0/100"));
            Assert.That(fill.anchorMax.x, Is.Zero);
            root.Mana.Add(120);
            yield return null;
            Assert.That(root.Hud.ManaDisplay, Is.EqualTo("100/100"));
            Assert.That(fill.anchorMax.x, Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator PrefabUsesBattleEconomyForImmediateDeploymentAndFeedback()
        {
            _host = new GameObject("Shared HUD test");
            _host.SetActive(false);
            var hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/BattleHud.prefab");
            Object.Instantiate(hudPrefab, _host.transform);
            var root = _host.AddComponent<CompositionRoot>();
            _host.SetActive(true);
            var definition = AssetDatabase.LoadAssetAtPath<UnitDefinition>("Assets/Data/Units/Warrior.asset");
            root.RegisterDefinition(definition);
            root.RegisterDefinition(definition);
            root.Clock.Pause();
            yield return null;

            var spec = definition.ToSpec();
            float material = root.Economy.Material;
            int emitters = root.Economy.AvailableEmitters;
            Assert.That(root.Hud.gameObject, Is.SameAs(root.DeployBar.gameObject));
            Assert.That(_host.GetComponentsInChildren<Canvas>().Length, Is.EqualTo(1));
            Assert.That(root.DeployBar.ButtonCount, Is.EqualTo(1));

            root.DeployBar.TryClick(spec.Id);
            root.DeployBar.TryClick(spec.Id);
            Assert.That(root.Controller.Agents.Count, Is.EqualTo(1));
            Assert.That(root.Economy.Material, Is.EqualTo(material - spec.MaterialCost));
            Assert.That(root.Economy.AvailableEmitters, Is.EqualTo(emitters - spec.EmitterCost));
            Assert.That(root.Economy.GetCooldownRemaining(spec.Id), Is.EqualTo(spec.CooldownSeconds));
            yield return null;
            Assert.That(root.DeployBar.IsInteractable(spec.Id), Is.False);

            root.Economy.Tick(spec.CooldownSeconds);
            root.BattleState.ApplyBaseDamage(BattleSide.Ally, 30);
            yield return null;
            Assert.That(root.DeployBar.IsInteractable(spec.Id), Is.True);
            Assert.That(root.Hud.BaseHpDisplay, Is.EqualTo($"{root.BattleState.AllyBaseHp}/{root.BattleState.MaxAllyBaseHp}"));

            root.BattleState.ApplyBaseDamage(BattleSide.Enemy, root.BattleState.MaxEnemyBaseHp);
            yield return null;
            Assert.That(root.DeployBar.IsInteractable(spec.Id), Is.False);
            Assert.That(root.Hud.ResultDisplay, Is.EqualTo("승리"));
        }
    }
}
#endif
