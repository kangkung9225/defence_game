#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using DefenceGame.Bootstrap;
using DefenceGame.Core;
using DefenceGame.Data;
using DefenceGame.UI;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace DefenceGame.Tests.PlayMode
{
    public class SharedBattleHudTests
    {
        private GameObject _host;

        [UnitySetUp]
        public IEnumerator SetUpEntryOverride()
        {
            CompositionRoot.SkipTitleOnBootForTests = true;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            CompositionRoot.ForceTitleOnBootForTests = false;
            CompositionRoot.SkipTitleOnBootForTests = false;
            CompositionRoot.SkipStoriesForTests = false;
            if (_host != null) Object.Destroy(_host);
            yield return null;
        }

        [Test]
        public void Boot_WhenTitleFirstEnabled_StartsOnTitleAndNavigatesToLobby()
        {
            CompositionRoot.SkipTitleOnBootForTests = false;
            CompositionRoot.ForceTitleOnBootForTests = true;
            CompositionRoot.SkipStoriesForTests = true;
            _host = new GameObject("Title first boot test");
            _host.SetActive(false);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/BattleHud.prefab");
            var hud = Object.Instantiate(prefab, _host.transform);
            var root = _host.AddComponent<CompositionRoot>();
            _host.SetActive(true);

            var title = hud.GetComponentInChildren<TitleView>(true);
            var lobby = hud.GetComponentInChildren<LobbyView>(true);
            Assert.That(root.Flow.Current, Is.EqualTo(SceneFlowStep.Title));
            Assert.That(root.Clock.IsPaused, Is.True);
            Assert.That(title.IsShown, Is.True);
            Assert.That(lobby.IsShown, Is.False);

            title.transform.Find(TitleView.PanelName + "/" + TitleView.GuestStartName).GetComponent<Button>().onClick.Invoke();

            Assert.That(root.Flow.Current, Is.EqualTo(SceneFlowStep.Lobby));
            Assert.That(title.IsShown, Is.False);
            Assert.That(lobby.IsShown, Is.True);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void BattleFinish_ShowsResultAndRoutesActionToCorrectLobby(bool victory)
        {
            _host = new GameObject("Battle result navigation test");
            _host.SetActive(false);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/BattleHud.prefab");
            var hud = Object.Instantiate(prefab, _host.transform);
            var root = _host.AddComponent<CompositionRoot>();
            _host.SetActive(true);

            var modal = hud.GetComponentInChildren<ResultModalView>();
            Assert.That(modal.IsShown, Is.False);
            root.BattleState.ApplyBaseDamage(victory ? BattleSide.Enemy : BattleSide.Ally, int.MaxValue);
            Assert.That(root.Flow.IsResult && root.Clock.IsPaused && modal.IsShown, Is.True);
            Assert.That(modal.OutcomeDisplay, Is.EqualTo(victory ? "승리" : "패배"));
            var action = victory ? ResultModalView.NextStageName : ResultModalView.SanctumName;
            modal.transform.Find("Panel/" + action).GetComponent<Button>().onClick.Invoke();

            var lobby = hud.GetComponentInChildren<LobbyView>();
            Assert.That(root.Flow.Current, Is.EqualTo(SceneFlowStep.Lobby));
            Assert.That(lobby.ActiveTab, Is.EqualTo(victory ? LobbyTab.Frontline : LobbyTab.Sanctum));
            Assert.That(modal.gameObject.activeInHierarchy, Is.False);
            if (victory) Assert.That(lobby.SelectedStageId, Is.EqualTo(2));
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
            Assert.That(speed.transform.Find("SpeedArrows").GetComponent<Text>().text, Is.EqualTo("▶"));
            Assert.That(label.text, Is.EqualTo("1배속"));
            speed.onClick.Invoke();
            Assert.That(root.Clock.TimeScale, Is.EqualTo(2f));
            Assert.That(speed.transform.Find("SpeedArrows").GetComponent<Text>().text, Is.EqualTo("▶▶"));
            Assert.That(label.text, Is.EqualTo("2배속"));
            speed.onClick.Invoke();
            Assert.That(root.Clock.TimeScale, Is.EqualTo(1f));
            Assert.That(speed.transform.Find("SpeedArrows").GetComponent<Text>().text, Is.EqualTo("▶"));
            Assert.That(label.text, Is.EqualTo("1배속"));

            var orders = hud.transform.Find("Field/Order");
            var advance = orders.Find("Advance").GetComponent<Button>();
            var defend = orders.Find("Defend").GetComponent<Button>();
            var advanceSelected = advance.transform.Find("Selected").gameObject;
            var defendSelected = defend.transform.Find("Selected").gameObject;
            Assert.That(advanceSelected.activeSelf && !defendSelected.activeSelf, Is.True);
            advance.onClick.Invoke();
            Assert.That(root.BattleState.IsDefending, Is.False);
            defend.onClick.Invoke();
            Assert.That(root.BattleState.IsDefending, Is.True);
            Assert.That(defendSelected.activeSelf && !advanceSelected.activeSelf, Is.True);
            defend.onClick.Invoke();
            Assert.That(root.BattleState.IsDefending, Is.True);
            advance.onClick.Invoke();
            Assert.That(root.BattleState.IsDefending, Is.False);
            Assert.That(advanceSelected.activeSelf && !defendSelected.activeSelf, Is.True);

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
        public IEnumerator BadgeHitFollowsVisibleCircleAndOrderReadsCurrentSpec()
        {
            _host = new GameObject("Summon order");
            _host.SetActive(false);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/BattleHud.prefab");
            var hud = Object.Instantiate(prefab, _host.transform);
            var root = _host.AddComponent<CompositionRoot>();
            _host.SetActive(true);
            var definition = AssetDatabase.LoadAssetAtPath<UnitDefinition>("Assets/Data/Units/Warrior.asset");
            root.RegisterDefinition(definition);
            root.Clock.Pause();
            yield return null;
            Canvas.ForceUpdateCanvases();

            var badge = hud.transform.Find("Dock/Slot1/warrior/Info");
            var mark = (RectTransform)badge.Find("Mark");
            var filter = badge.GetComponent<BattleInfoHitArea>();
            bool Hit(Vector2 offset) => filter.IsRaycastLocationValid(RectTransformUtility.WorldToScreenPoint(null,
                mark.TransformPoint(mark.rect.center + offset)), null);
            float radius = Mathf.Min(mark.rect.width, mark.rect.height) * 0.5f;
            Assert.That(Hit(Vector2.zero), Is.True);
            Assert.That(Hit(Vector2.right * radius * 0.9f), Is.True);
            Assert.That(Hit(Vector2.one * radius * 0.85f), Is.False);
            Assert.That(Hit(Vector2.left * (radius + 3)), Is.False);

            var before = root.Economy.Material;
            badge.GetComponent<Button>().onClick.Invoke();
            var panel = hud.transform.Find("UnitInfo/Panel");
            var spec = definition.ToSpec();
            Assert.That(panel.gameObject.activeInHierarchy, Is.True);
            Assert.That(panel.Find("Health").GetComponent<Text>().text, Is.EqualTo(spec.Hp.ToString()));
            Assert.That(panel.Find("Attack").GetComponent<Text>().text, Is.EqualTo(spec.Attack.ToString()));
            Assert.That(panel.Find("Cooldown").GetComponent<Text>().text, Is.EqualTo($"{spec.CooldownSeconds:0.#}초"));
            Assert.That(root.Economy.Material, Is.EqualTo(before));
            Assert.That(root.Controller.Agents, Is.Empty);
            panel.Find("Close").GetComponent<Button>().onClick.Invoke();
            Assert.That(panel.gameObject.activeInHierarchy, Is.False);
        }

        [UnityTest]
        public IEnumerator SkillTouchTargetsIncludeRimPaddingAndLeaveAGap()
        {
            _host = new GameObject("Skill touch targets");
            _host.SetActive(false);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/BattleHud.prefab");
            var hud = Object.Instantiate(prefab, _host.transform);
            _host.AddComponent<CompositionRoot>();
            _host.SetActive(true);
            yield return null;
            Canvas.ForceUpdateCanvases();

            var skills = (RectTransform)hud.transform.Find("Field/SkillsFrame/Skills");
            var blast = skills.Find("Blast");
            var manifest = skills.Find("Manifest");
            var results = new List<RaycastResult>();
            var raycaster = hud.GetComponent<GraphicRaycaster>();
            Button FirstButtonAt(float x)
            {
                var point = skills.TransformPoint(new Vector2(skills.rect.xMin + x, skills.rect.center.y));
                var pointer = new PointerEventData(EventSystem.current)
                {
                    position = RectTransformUtility.WorldToScreenPoint(raycaster.eventCamera, point)
                };
                results.Clear();
                raycaster.Raycast(pointer, results);
                return results.Count == 0 ? null : results[0].gameObject.GetComponentInParent<Button>();
            }

            Assert.That(FirstButtonAt(2), Is.SameAs(blast.GetComponent<Button>()));
            Assert.That(FirstButtonAt(102), Is.SameAs(blast.GetComponent<Button>()));
            Assert.That(FirstButtonAt(108), Is.Null);
            Assert.That(FirstButtonAt(114), Is.SameAs(manifest.GetComponent<Button>()));
            Assert.That(FirstButtonAt(214), Is.SameAs(manifest.GetComponent<Button>()));
        }

        [UnityTest]
        public IEnumerator SkillSlotsReflectRegistrationManaCooldownAndBattleState()
        {
            _host = new GameObject("Skill slots");
            _host.SetActive(false);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/BattleHud.prefab");
            var hud = Object.Instantiate(prefab, _host.transform);
            var root = _host.AddComponent<CompositionRoot>();
            _host.SetActive(true);
            var slot = hud.transform.Find("Field/SkillsFrame/Skills/Blast");
            var button = slot.GetComponent<Button>();
            var lockIcon = slot.Find("WorkshopLock").gameObject;
            var cost = slot.Find("Gate").GetComponent<Text>();
            var recharge = slot.Find("Recharge").GetComponent<Image>();
            var glow = slot.Find("ReadyGlow").GetComponent<Image>();
            var art = slot.Find("Core/Mark").GetComponent<Image>();
            Assert.That(art.sprite.name, Is.EqualTo("icon-sanctuary-volley"));
            var manifestLock = (RectTransform)slot.parent.Find("Manifest/WorkshopLock");
            Assert.That(((RectTransform)lockIcon.transform).sizeDelta, Is.EqualTo(new Vector2(16, 20)));
            var manifest = manifestLock.parent;
            Assert.That(manifest.Find("Rim").GetComponent<Image>().color, Is.EqualTo(slot.Find("Rim").GetComponent<Image>().color));
            foreach (string layer in new[] { "Rim", "Core" })
                Assert.That(((RectTransform)manifest.Find(layer)).sizeDelta, Is.EqualTo(((RectTransform)slot.Find(layer)).sizeDelta));
            Assert.That(manifestLock.sizeDelta, Is.EqualTo(((RectTransform)lockIcon.transform).sizeDelta));
            Assert.That(prefab.transform.Find("Field/SkillsFrame/Skills/Blast/Core/Mark").GetComponent<Image>().enabled, Is.False);
            yield return null;
            Assert.That(lockIcon.activeSelf, Is.True);
            Assert.That(art.enabled || cost.gameObject.activeSelf, Is.False);
            Assert.That(glow.enabled, Is.False);
            Assert.That(button.IsInteractable(), Is.False);

            root.Mana.RegenMultiplier = 0f;
            var cast = root.Abilities.Add(new AbilitySpec("blast", 70, 4f));
            int casts = 0;
            cast.Used += _ => casts++;
            // Let the slot refresh in LateUpdate before asserting, including in batch mode.
            yield return null;
            yield return null;
            Assert.That(lockIcon.activeSelf, Is.False);
            Assert.That(art.enabled, Is.True);
            Assert.That(cost.text, Is.EqualTo("70"));
            Assert.That(button.IsInteractable(), Is.False);
            Assert.That(glow.enabled, Is.False);
            root.Mana.Add(45f); // Exactly the cost; the mana pool is still below its cap.
            yield return null;
            yield return null;
            Assert.That(button.IsInteractable(), Is.True);
            Assert.That(glow.enabled, Is.True);
            var readyColor = cost.color;
            root.Mana.Add(30f);
            root.Clock.Pause();
            button.onClick.Invoke();
            Assert.That(casts, Is.Zero);
            root.Clock.Resume();
            button.onClick.Invoke();
            button.onClick.Invoke();
            Assert.That(casts, Is.EqualTo(1));
            Assert.That(root.Mana.Current, Is.EqualTo(30f).Within(0.01f));
            Assert.That(cost.color, Is.Not.EqualTo(readyColor));
            Assert.That(recharge.fillAmount, Is.EqualTo(1f));
            Assert.That(glow.enabled, Is.False);
            cast.Tick(2f);
            root.Clock.Pause();
            yield return null;
            yield return null;
            Assert.That(recharge.fillAmount, Is.EqualTo(0.5f).Within(0.01f));
            cast.Tick(2f);
            root.Mana.Add(100f);
            yield return null;
            yield return null;
            Assert.That(glow.enabled, Is.False);
            root.Clock.Resume();
            yield return null;
            yield return null;
            Assert.That(glow.enabled, Is.True);
            root.BattleState.ApplyBaseDamage(BattleSide.Enemy, root.BattleState.MaxEnemyBaseHp);
            button.onClick.Invoke();
            Assert.That(casts, Is.EqualTo(1));
            Assert.That(glow.enabled, Is.False);
            Assert.That(hud.transform.Find("Field/SkillsFrame/Skills/Manifest/WorkshopLock").gameObject.activeSelf, Is.True);
        }

        [UnityTest]
        public IEnumerator ManifestHidesIdentityUntilRegisteredAndRechargesAroundTheFace()
        {
            var hud = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/BattleHud.prefab");
            _host = Object.Instantiate(hud.transform.Find("Field/SkillsFrame/Skills/Manifest").gameObject);
            var slot = _host.GetComponent<BattleSkillSlot>();
            var face = _host.transform.Find("Core/Mark").GetComponent<Image>();
            var ring = _host.transform.Find("Recharge").GetComponent<Image>();
            var seal = _host.transform.Find("WorkshopLock").gameObject;
            var cost = _host.transform.Find("Gate").GetComponent<Text>();
            var button = _host.GetComponent<Button>();
            var mana = new ManaPool(initial: 10f);
            var set = new AbilitySet(mana);
            var battle = new BattleState();
            slot.Bind(set, battle, null, "iris");
            Assert.That(seal.activeSelf && !face.enabled && !cost.gameObject.activeSelf, Is.True);
            Assert.That(button.IsInteractable(), Is.False);

            var ability = set.Add(new AbilitySpec("manifest", 55, 12f));
            yield return null;
            yield return null;
            Assert.That(face.enabled && !seal.activeSelf && cost.gameObject.activeSelf, Is.True);
            Assert.That(button.IsInteractable(), Is.False);
            var shortage = cost.color;
            mana.Add(90f);
            foreach (string hero in new[] { "iris", "raul", "vera", "bruno" })
            {
                slot.Bind(set, battle, null, hero);
                Assert.That(face.sprite, Is.EqualTo(Resources.Load<Sprite>($"BattleHeroes/{hero}")));
                Assert.That(face.rectTransform.rect.height, Is.GreaterThan(face.transform.parent.GetComponent<RectTransform>().rect.height * 2f));
                Assert.That(button.IsInteractable(), Is.True);
            }
            Assert.That(cost.color, Is.Not.EqualTo(shortage));
            button.onClick.Invoke();
            Assert.That(mana.Current, Is.EqualTo(45f));
            Assert.That(ring.fillAmount, Is.Zero);
            ability.Tick(6f);
            yield return null;
            yield return null;
            Assert.That(ring.fillAmount, Is.EqualTo(.5f).Within(.001f));
            Assert.That(face.enabled && !seal.activeSelf, Is.True);
            slot.Bind(set, battle, null, "");
            Assert.That(seal.activeSelf && !face.enabled && !button.IsInteractable(), Is.True);
            Assert.That(cost.gameObject.activeSelf, Is.False);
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
            var meter = root.Hud.transform.Find("Field/SupplyFrame/ManaMeter");
            var fill = (RectTransform)meter.Find("Track/Fill");
            var glow = meter.Find("Track/FullGlow").GetComponent<Image>();
            var fillColor = fill.GetComponent<Image>().color;
            Assert.That(glow.enabled, Is.False);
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
            Assert.That(glow.enabled, Is.True);
            Assert.That(meter.Find("Value").GetComponent<TMPro.TMP_Text>().fontSize, Is.EqualTo(15f));
            Assert.That(meter.Find("Capacity").GetComponent<TMPro.TMP_Text>().fontSize, Is.EqualTo(11f));
            Assert.That(fill.rect.height, Is.EqualTo(9f).Within(0.001f));
            Assert.That(glow.rectTransform.rect.height, Is.EqualTo(fill.rect.height + 2f).Within(0.001f));
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.That(glow.enabled, Is.True);
            Assert.That(glow.canvasRenderer.GetAlpha(), Is.EqualTo(0.62f).Within(0.02f));
            Assert.That(fill.GetComponent<Image>().color, Is.Not.EqualTo(fillColor));
            Assert.That(root.Mana.TrySpend(1), Is.True);
            yield return null;
            Assert.That(fill.GetComponent<Image>().color, Is.EqualTo(fillColor));
            root.Mana.Add(1);
            yield return null;
            Assert.That(glow.enabled, Is.True);
            Assert.That(root.Mana.TrySpend(1), Is.True);
            yield return null;
            Assert.That(glow.enabled, Is.False);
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

        [UnityTest]
        public IEnumerator CardsWithoutTemplateHideFallbackLabelWhenArtExistsAndKeepItWithoutArt()
        {
            _host = new GameObject("Card fallback label test");
            _host.SetActive(false);
            var hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/BattleHud.prefab");
            var hud = Object.Instantiate(hudPrefab, _host.transform);
            var root = _host.AddComponent<CompositionRoot>();
            _host.SetActive(true);
            root.Clock.Pause();

            var priest = AssetDatabase.LoadAssetAtPath<UnitDefinition>("Assets/Data/Units/Priest.asset");
            var noArt = ScriptableObject.CreateInstance<UnitDefinition>();
            noArt.Configure(new UnitSpec("no_art_unit", 100, 10, 1f, 1f, 1f, 10, 1, 2f));
            try
            {
                root.RegisterDefinition(priest);
                root.RegisterDefinition(noArt);
                yield return null;

                Transform priestCard = hud.transform.Find("Dock/Slot1/priest");
                Assert.That(priestCard, Is.Not.Null);
                var priestPortrait = priestCard.Find("Portrait").GetComponent<Image>();
                Assert.That(priestPortrait.enabled, Is.True);
                Assert.That(priestPortrait.sprite, Is.Not.Null);
                Assert.That(priestCard.Find("UnitId").gameObject.activeSelf, Is.False);

                Transform noArtCard = hud.transform.Find("Dock/Slot2/no_art_unit");
                Assert.That(noArtCard, Is.Not.Null);
                var noArtPortrait = noArtCard.Find("Portrait").GetComponent<Image>();
                Assert.That(noArtPortrait.enabled, Is.False);
                Assert.That(noArtPortrait.sprite, Is.Null);
                Assert.That(noArtCard.Find("UnitId").gameObject.activeSelf, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(noArt);
            }
        }
    }
}
#endif
