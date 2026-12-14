#if UNITY_EDITOR
using System.Collections;
using DefenceGame.Bootstrap;
using DefenceGame.Core;
using DefenceGame.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace DefenceGame.Tests.Core.PlayMode
{
    /// <summary>
    /// #79/#92: CompositionRoot가 드래프트 모달을 전투 메뉴에 연결하고,
    /// 카드 선택이 <see cref="DraftDirector.Choose"/>를 거쳐 배율 반영·시계 재개까지 이어지는지 확인한다.
    /// </summary>
    public class DraftWiringTests
    {
        private sealed class FixedRandom : IRandom
        {
            public int Range(int minInclusive, int maxExclusive) => minInclusive;

            public float Value01() => 0f;
        }

        private GameObject _host;

        [SetUp]
        public void SetUp()
        {
            CompositionRoot.EditorDraftOverride = CreateDrafts();
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            CompositionRoot.EditorDraftOverride = null;

            if (_host != null)
            {
                Object.Destroy(_host);
            }

            yield return null;
        }

        private static DraftService CreateDrafts()
        {
            return new DraftService(new[]
            {
                new DraftOption("mod_attack", new StatModifiers(1f, 1.2f, 1f, 1f), 1f,
                    "공격 강화", "아군 공격력 +20%"),
                new DraftOption("mod_hp", new StatModifiers(1.2f, 1f, 1f, 1f), 1f,
                    "체력 강화", "아군 체력 +20%"),
                new DraftOption("mod_mana", StatModifiers.Identity, 1.25f,
                    "마나 회복", "마나 회복 +25%"),
            }, new FixedRandom());
        }

        [UnityTest]
        public IEnumerator DraftModal_ShowsOnOpenAndChoosingRoutesThroughDirector()
        {
            _host = new GameObject("Draft wiring test");
            _host.SetActive(false);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/BattleHud.prefab");
            var hud = Object.Instantiate(prefab, _host.transform);
            var root = _host.AddComponent<CompositionRoot>();
            _host.SetActive(true);
            yield return null;

            var navigation = hud.GetComponentInChildren<BattlePauseNavigation>();
            Assert.That(root.Drafts, Is.Not.Null, "드래프트 서비스가 있어야 배선된다.");
            Assert.That(navigation, Is.Not.Null);
            Assert.That(navigation.Draft, Is.Not.Null, "BattlePauseNavigation이 DraftModalView를 만들어야 한다.");
            Assert.That(navigation.Draft.IsShown, Is.False);

            root.Clock.Pause();
            Assert.That(root.Clock.IsPaused, Is.True);

            Assert.That(root.Drafts.TryOpenDraft(), Is.True);
            yield return null;

            Assert.That(navigation.Draft.IsShown, Is.True, "드래프트가 열리면 모달이 보여야 한다.");
            var select = navigation.Draft.transform.Find("Panel/Card0/Select");
            Assert.That(select, Is.Not.Null);
            select.GetComponent<Button>().onClick.Invoke();
            yield return null;

            Assert.That(navigation.Draft.IsShown, Is.False, "선택하면 모달이 닫혀야 한다.");
            Assert.That(root.Drafts.IsPending, Is.False);
            Assert.That(root.Drafts.ChosenIds.Count, Is.EqualTo(1),
                "선택이 DraftDirector.Choose까지 전달돼야 한다.");
            Assert.That(root.Clock.IsPaused, Is.False, "선택 후 전투 시계가 재개돼야 한다.");
        }
    }
}
#endif
