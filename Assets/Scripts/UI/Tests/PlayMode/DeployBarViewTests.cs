using System.Collections;
using System.Collections.Generic;
using DefenceGame.Core;
using DefenceGame.Core.Economy;
using DefenceGame.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace DefenceGame.Tests.UI
{
    public class DeployBarViewTests
    {
        private const string UnitId = "warrior";
        private const int MaterialCost = 20;
        private const float AffordableWaitSeconds = 10f;

        [UnityTest]
        public IEnumerator Initialize_CreatesButtonPerSpec()
        {
            var barObject = new GameObject("DeployBar");
            var bar = barObject.AddComponent<DeployBarView>();

            bar.Initialize(new StageEconomy(new EconomyConfig()), new BattleState(), new[] { CreateSpec() });
            yield return null;

            Assert.That(bar.ButtonCount, Is.EqualTo(1));
            Assert.That(bar.GetLabel(UnitId), Does.Contain(UnitId));
            Assert.That(bar.GetLabel(UnitId), Does.Contain(MaterialCost.ToString()));

            Object.Destroy(barObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Initialize_AddsRaycasterAndEventSystem()
        {
            var barObject = new GameObject("DeployBar");
            var bar = barObject.AddComponent<DeployBarView>();

            bar.Initialize(new StageEconomy(new EconomyConfig()), new BattleState(), new[] { CreateSpec() });
            yield return null;

            GraphicRaycaster raycaster = barObject.GetComponentInChildren<GraphicRaycaster>();
            Assert.That(raycaster, Is.Not.Null, "Canvas에 GraphicRaycaster가 있어야 클릭이 됩니다.");
            Assert.That(EventSystem.current, Is.Not.Null, "EventSystem이 없으면 uGUI 입력이 동작하지 않습니다.");

            Object.Destroy(barObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Raycast_HitsDeployButton()
        {
            var barObject = new GameObject("DeployBar");
            var bar = barObject.AddComponent<DeployBarView>();
            bar.Initialize(new StageEconomy(new EconomyConfig()), new BattleState(), new[] { CreateSpec() });
            yield return null;

            Button button = barObject.GetComponentInChildren<Button>();
            GraphicRaycaster raycaster = barObject.GetComponentInChildren<GraphicRaycaster>();
            RectTransform rect = button.GetComponent<RectTransform>();
            Vector3 worldCenter = rect.TransformPoint(rect.rect.center);
            Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(null, worldCenter);

            var eventData = new PointerEventData(EventSystem.current) { position = screenPoint };
            var results = new List<RaycastResult>();
            raycaster.Raycast(eventData, results);

            bool hitButton = false;
            for (int i = 0; i < results.Count; i++)
            {
                if (results[i].gameObject == button.gameObject)
                {
                    hitButton = true;
                    break;
                }
            }

            Assert.That(hitButton, Is.True, "레이캐스트가 버튼을 맞히지 못하면 실제 클릭도 불가능합니다.");

            Object.Destroy(barObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TryClick_RaisesDeployRequested()
        {
            var barObject = new GameObject("DeployBar");
            var bar = barObject.AddComponent<DeployBarView>();
            bar.Initialize(new StageEconomy(new EconomyConfig()), new BattleState(), new[] { CreateSpec() });

            string requested = null;
            bar.DeployRequested += unitId => requested = unitId;

            bool clicked = bar.TryClick(UnitId);
            yield return null;

            Assert.That(clicked, Is.True);
            Assert.That(requested, Is.EqualTo(UnitId));

            Object.Destroy(barObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Interactable_FollowsMaterial()
        {
            var barObject = new GameObject("DeployBar");
            var bar = barObject.AddComponent<DeployBarView>();
            var economy = new StageEconomy(new EconomyConfig { InitialMaterial = 0f });
            bar.Initialize(economy, new BattleState(), new[] { CreateSpec() });
            yield return null;

            Assert.That(bar.IsInteractable(UnitId), Is.False, "재료가 없으면 버튼이 꺼져야 합니다.");

            economy.Tick(AffordableWaitSeconds);
            yield return null;

            Assert.That(bar.IsInteractable(UnitId), Is.True, "재료가 쌓이면 버튼이 켜져야 합니다.");

            Object.Destroy(barObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Interactable_FalseWithoutEmitters()
        {
            var barObject = new GameObject("DeployBar");
            var bar = barObject.AddComponent<DeployBarView>();
            var economy = new StageEconomy(new EconomyConfig { InitialEmitters = 0 });
            bar.Initialize(economy, new BattleState(), new[] { CreateSpec() });
            yield return null;

            Assert.That(bar.IsInteractable(UnitId), Is.False, "출력기가 없으면 버튼이 꺼져야 합니다.");

            Object.Destroy(barObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Interactable_FalseAfterBattleFinished()
        {
            var barObject = new GameObject("DeployBar");
            var bar = barObject.AddComponent<DeployBarView>();
            var state = new BattleState(durationSeconds: 1f);
            bar.Initialize(new StageEconomy(new EconomyConfig()), state, new[] { CreateSpec() });
            yield return null;

            Assert.That(bar.IsInteractable(UnitId), Is.True);

            state.ApplyBaseDamage(BattleSide.Enemy, state.MaxEnemyBaseHp);
            yield return null;

            Assert.That(bar.IsInteractable(UnitId), Is.False, "전투가 끝나면 소환 버튼이 꺼져야 합니다.");

            Object.Destroy(barObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Labels_UseBundledKoreanTmpFont()
        {
            var barObject = new GameObject("DeployBar");
            var bar = barObject.AddComponent<DeployBarView>();

            bar.Initialize(new StageEconomy(new EconomyConfig()), new BattleState(), new[] { CreateSpec() });
            yield return null;

            TMP_Text label = barObject.GetComponentInChildren<TMP_Text>();
            Assert.That(label, Is.Not.Null, "소환 버튼 라벨은 TMP여야 합니다.");
            Assert.That(label.font, Is.Not.Null, "한글 TMP 폰트 에셋이 연결되어야 합니다.");
            Assert.That(label.font.atlasPopulationMode, Is.EqualTo(AtlasPopulationMode.Static));
            Assert.That(label.font.fallbackFontAssetTable.Exists(font =>
                font != null && font.atlasPopulationMode == AtlasPopulationMode.Dynamic), Is.True);
            Assert.That(
                label.font.HasCharacters("재료성소적기지남은시간승리패배", out uint[] missing, searchFallbacks: false, tryAddCharacter: false),
                Is.True,
                "한글 글리프 누락: " + string.Join(", ", missing ?? new uint[0]));

            Object.Destroy(barObject);
            yield return null;
        }

        private static UnitSpec CreateSpec()
        {
            return new UnitSpec(UnitId, 100, 10, 1.2f, 0.8f, 1.5f, MaterialCost, 1, 2f);
        }
    }
}
