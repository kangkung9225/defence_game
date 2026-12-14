using DefenceGame.Core;
using DefenceGame.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.Tests.UI
{
    public class DraftModalViewTests
    {
        private const int PoolSize = 4;

        /// <summary>항상 최솟값을 돌려 후보가 풀 순서대로(mod0, mod1, mod2) 뽑히게 한다.</summary>
        private sealed class FixedRandom : IRandom
        {
            public int Range(int minInclusive, int maxExclusive)
            {
                return minInclusive;
            }

            public float Value01()
            {
                return 0f;
            }
        }

        private GameObject _canvasObject;
        private GameObject _hudObject;

        [SetUp]
        public void SetUp()
        {
            // 모달은 자체 Canvas가 없으므로, 실제 씬처럼 Canvas를 먼저 만들고 그 아래에 붙인다.
            _canvasObject = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas));
            _hudObject = new GameObject("Hud", typeof(RectTransform));
            _hudObject.transform.SetParent(_canvasObject.transform, false);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_canvasObject);
        }

        [Test]
        public void Bind_BeforeOpen_KeepsModalHidden()
        {
            DraftModalView view = CreateView();

            view.Bind(CreateDrafts());

            Assert.That(view.IsShown, Is.False);
        }

        [TestCase(3)]
        [TestCase(2)]
        public void TryOpenDraft_ShowsOneCardPerChoiceWithTitleAndDescription(int choicesPerDraft)
        {
            DraftModalView view = CreateView();
            DraftService drafts = CreateDrafts(choicesPerDraft);
            view.Bind(drafts);

            drafts.TryOpenDraft();

            Assert.That(view.IsShown, Is.True);
            Assert.That(ActiveCardCount(view), Is.EqualTo(choicesPerDraft));
            for (int i = 0; i < choicesPerDraft; i++)
            {
                DraftOption option = drafts.CurrentChoices[i];
                Assert.That(CardText(view, i, DraftModalView.CardTitleName), Is.EqualTo(option.DisplayName));
                Assert.That(CardText(view, i, DraftModalView.CardDescriptionName), Is.EqualTo(option.Description));
                Assert.That(ButtonLabel(view, i), Is.EqualTo(DraftModalView.SelectLabel));
                Assert.That(FindSelect(view, i).interactable, Is.True);
            }
        }

        [Test]
        public void TryOpenDraft_DescriptionWrapsAndHandlesOverflow()
        {
            DraftModalView view = CreateView();
            DraftService drafts = CreateDrafts();
            view.Bind(drafts);

            drafts.TryOpenDraft();

            TMP_Text description = FindCard(view, 0).Find(DraftModalView.CardDescriptionName).GetComponent<TMP_Text>();
            Assert.That(description.textWrappingMode, Is.EqualTo(TextWrappingModes.Normal));
            Assert.That(description.overflowMode, Is.EqualTo(TextOverflowModes.Ellipsis));
        }

        [Test]
        public void ThreeCards_FitWithin1280Width()
        {
            DraftModalView view = CreateView();
            DraftService drafts = CreateDrafts();
            view.Bind(drafts);

            drafts.TryOpenDraft();

            var first = (RectTransform)FindCard(view, 0);
            var last = (RectTransform)FindCard(view, 2);
            float left = first.anchoredPosition.x - first.sizeDelta.x * 0.5f;
            float right = last.anchoredPosition.x + last.sizeDelta.x * 0.5f;
            Assert.That(left, Is.GreaterThanOrEqualTo(-640f));
            Assert.That(right, Is.LessThanOrEqualTo(640f));
        }

        [Test]
        public void Open_MovesModalAboveHud()
        {
            DraftModalView view = CreateView();
            DraftService drafts = CreateDrafts();
            view.Bind(drafts);
            view.transform.SetAsFirstSibling();

            drafts.TryOpenDraft();

            int lastIndex = _canvasObject.transform.childCount - 1;
            Assert.That(view.transform.GetSiblingIndex(), Is.EqualTo(lastIndex), "모달이 HUD보다 나중에 그려져야 합니다.");
        }

        [Test]
        public void SelectClick_RaisesOptionSelectedWithThatIdOnce()
        {
            DraftModalView view = CreateView();
            DraftService drafts = CreateDrafts();
            view.Bind(drafts);
            drafts.TryOpenDraft();
            string expectedId = drafts.CurrentChoices[1].Id;
            int calls = 0;
            string selectedId = null;
            view.OptionSelected += id =>
            {
                calls++;
                selectedId = id;
            };

            FindSelect(view, 1).onClick.Invoke();

            Assert.That(calls, Is.EqualTo(1));
            Assert.That(selectedId, Is.EqualTo(expectedId));
        }

        [Test]
        public void SelectClick_SameButtonTwice_RaisesOnceAndLocksAllButtons()
        {
            DraftModalView view = CreateView();
            DraftService drafts = CreateDrafts();
            view.Bind(drafts);
            drafts.TryOpenDraft();
            int calls = 0;
            view.OptionSelected += id =>
            {
                calls++;
                drafts.TryChoose(id);
            };

            FindSelect(view, 0).onClick.Invoke();
            FindSelect(view, 0).onClick.Invoke();

            Assert.That(calls, Is.EqualTo(1));
            AssertAllSelectsInteractable(view, 3, false);
        }

        [Test]
        public void SelectClick_ThenOtherButton_RaisesOnlyFirst()
        {
            DraftModalView view = CreateView();
            DraftService drafts = CreateDrafts();
            view.Bind(drafts);
            drafts.TryOpenDraft();
            string firstId = drafts.CurrentChoices[0].Id;
            var selected = new System.Collections.Generic.List<string>();
            view.OptionSelected += id =>
            {
                selected.Add(id);
                drafts.TryChoose(id);
            };

            FindSelect(view, 0).onClick.Invoke();
            FindSelect(view, 2).onClick.Invoke();

            Assert.That(selected, Is.EqualTo(new[] { firstId }));
            AssertAllSelectsInteractable(view, 3, false);
        }

        [Test]
        public void SelectClick_WhileHandling_LocksAllButtonsAndIgnoresOtherClicks()
        {
            DraftModalView view = CreateView();
            DraftService drafts = CreateDrafts();
            view.Bind(drafts);
            drafts.TryOpenDraft();
            int calls = 0;
            bool lockedDuringHandling = false;
            view.OptionSelected += id =>
            {
                calls++;
                lockedDuringHandling = !FindSelect(view, 0).interactable
                    && !FindSelect(view, 1).interactable
                    && !FindSelect(view, 2).interactable;
                // 처리 도중 다른 버튼 입력이 들어와도 무시돼야 한다.
                FindSelect(view, 1).onClick.Invoke();
            };

            FindSelect(view, 0).onClick.Invoke();

            Assert.That(calls, Is.EqualTo(1));
            Assert.That(lockedDuringHandling, Is.True, "OptionSelected 처리 중에는 모든 버튼이 잠겨 있어야 합니다.");
        }

        [Test]
        public void Chosen_HidesModal()
        {
            DraftModalView view = CreateView();
            DraftService drafts = CreateDrafts();
            view.Bind(drafts);
            drafts.TryOpenDraft();

            drafts.TryChoose(drafts.CurrentChoices[0].Id);

            Assert.That(view.IsShown, Is.False);
        }

        [Test]
        public void ChooseFails_UnlocksButtonsAndAllowsSelectingAgain()
        {
            DraftModalView view = CreateView();
            DraftService drafts = CreateDrafts();
            view.Bind(drafts);
            drafts.TryOpenDraft();
            int calls = 0;
            // 구독자가 Chosen을 발생시키지 못한 경우(잘못된 id로 선택 실패).
            view.OptionSelected += id =>
            {
                calls++;
                drafts.TryChoose("unknown");
            };

            FindSelect(view, 0).onClick.Invoke();

            Assert.That(drafts.IsPending, Is.True);
            Assert.That(view.IsShown, Is.True);
            AssertAllSelectsInteractable(view, 3, true);

            FindSelect(view, 1).onClick.Invoke();

            Assert.That(calls, Is.EqualTo(2), "잠금이 풀린 뒤에는 다시 선택할 수 있어야 합니다.");
        }

        [Test]
        public void SelectClick_WithoutSubscriber_UnlocksButtons()
        {
            DraftModalView view = CreateView();
            DraftService drafts = CreateDrafts();
            view.Bind(drafts);
            drafts.TryOpenDraft();

            FindSelect(view, 0).onClick.Invoke();

            Assert.That(view.IsShown, Is.True);
            AssertAllSelectsInteractable(view, 3, true);
        }

        [Test]
        public void ReopenAfterChosen_RestoresButtonsInteractable()
        {
            DraftModalView view = CreateView();
            DraftService drafts = CreateDrafts(poolSize: 6);
            view.Bind(drafts);
            view.OptionSelected += id => drafts.TryChoose(id);
            drafts.TryOpenDraft();
            FindSelect(view, 0).onClick.Invoke();

            drafts.TryOpenDraft();

            Assert.That(view.IsShown, Is.True);
            AssertAllSelectsInteractable(view, 3, true);
        }

        [Test]
        public void BackRouter_WhileOpen_ConsumesBackAndKeepsModalOpen()
        {
            DraftModalView view = CreateView();
            DraftService drafts = CreateDrafts();
            var router = new BackRouter();
            view.Bind(drafts, router);

            Assert.That(router.Depth, Is.EqualTo(0), "닫혀 있는 동안에는 핸들러를 등록하지 않아야 합니다.");

            drafts.TryOpenDraft();

            Assert.That(router.Depth, Is.EqualTo(1));
            Assert.That(router.HandleBack(), Is.True);
            Assert.That(view.IsShown, Is.True, "뒤로 가기로 선택 없이 닫히면 안 됩니다.");
        }

        [Test]
        public void BackRouter_AfterChosen_RemovesHandler()
        {
            DraftModalView view = CreateView();
            DraftService drafts = CreateDrafts();
            var router = new BackRouter();
            view.Bind(drafts, router);
            drafts.TryOpenDraft();

            drafts.TryChoose(drafts.CurrentChoices[0].Id);

            Assert.That(router.Depth, Is.EqualTo(0));
            Assert.That(router.HandleBack(), Is.False);
        }

        [Test]
        public void BackRouter_BindNullWhileOpen_RemovesHandlerAndHides()
        {
            DraftModalView view = CreateView();
            DraftService drafts = CreateDrafts();
            var router = new BackRouter();
            view.Bind(drafts, router);
            drafts.TryOpenDraft();

            view.Bind(null);

            Assert.That(view.IsShown, Is.False);
            Assert.That(router.Depth, Is.EqualTo(0));
        }

        [Test]
        public void Destroy_WhileOpen_RemovesHandlerAndUnsubscribes()
        {
            DraftModalView view = CreateView();
            DraftService drafts = CreateDrafts(poolSize: 6);
            var router = new BackRouter();
            view.Bind(drafts, router);
            drafts.TryOpenDraft();

            Object.DestroyImmediate(view.gameObject);

            Assert.That(router.Depth, Is.EqualTo(0));
            Assert.DoesNotThrow(() => drafts.TryChoose(drafts.CurrentChoices[0].Id));
            Assert.DoesNotThrow(() => drafts.TryOpenDraft());
        }

        [Test]
        public void BindTwice_DoesNotDuplicateEventsOrHandlers()
        {
            DraftModalView view = CreateView();
            DraftService drafts = CreateDrafts();
            var router = new BackRouter();
            view.Bind(drafts, router);
            view.Bind(drafts, router);
            int calls = 0;
            view.OptionSelected += id => calls++;

            drafts.TryOpenDraft();
            FindSelect(view, 0).onClick.Invoke();

            Assert.That(calls, Is.EqualTo(1));
            Assert.That(ActiveCardCount(view), Is.EqualTo(3));
            Assert.That(router.Depth, Is.EqualTo(1));
        }

        [Test]
        public void Rebind_UnsubscribesPreviousService()
        {
            DraftModalView view = CreateView();
            DraftService previous = CreateDrafts();
            view.Bind(previous);
            view.Bind(CreateDrafts());

            previous.TryOpenDraft();

            Assert.That(view.IsShown, Is.False, "이전 서비스의 드래프트는 새 연결에 영향을 주지 않아야 합니다.");
        }

        [Test]
        public void BindWhilePending_ShowsImmediately()
        {
            DraftModalView view = CreateView();
            DraftService drafts = CreateDrafts();
            var router = new BackRouter();
            drafts.TryOpenDraft();

            view.Bind(drafts, router);

            Assert.That(view.IsShown, Is.True);
            Assert.That(ActiveCardCount(view), Is.EqualTo(3));
            Assert.That(CardText(view, 0, DraftModalView.CardTitleName),
                Is.EqualTo(drafts.CurrentChoices[0].DisplayName));
            Assert.That(router.Depth, Is.EqualTo(1));
        }

        private DraftModalView CreateView()
        {
            var viewObject = new GameObject("DraftModal", typeof(RectTransform));
            viewObject.transform.SetParent(_canvasObject.transform, false);
            return viewObject.AddComponent<DraftModalView>();
        }

        private static DraftService CreateDrafts(int choicesPerDraft = DraftService.DefaultChoicesPerDraft,
            int poolSize = PoolSize)
        {
            var pool = new DraftOption[poolSize];
            for (int i = 0; i < poolSize; i++)
            {
                pool[i] = new DraftOption("mod" + i, new StatModifiers(1.1f, 1f, 1f, 1f),
                    displayName: "보정 " + i, description: "아군 체력이 " + (10 + i) + "% 증가합니다.");
            }

            return new DraftService(pool, new FixedRandom(), choicesPerDraft);
        }

        private static Transform FindCard(DraftModalView view, int index)
        {
            return view.transform.Find(DraftModalView.PanelName + "/" + DraftModalView.CardNamePrefix + index);
        }

        private static int ActiveCardCount(DraftModalView view)
        {
            int count = 0;
            Transform panel = view.transform.Find(DraftModalView.PanelName);
            foreach (Transform child in panel)
            {
                if (child.name.StartsWith(DraftModalView.CardNamePrefix) && child.gameObject.activeSelf)
                {
                    count++;
                }
            }

            return count;
        }

        private static string CardText(DraftModalView view, int index, string childName)
        {
            return FindCard(view, index).Find(childName).GetComponent<TMP_Text>().text;
        }

        private static Button FindSelect(DraftModalView view, int index)
        {
            return FindCard(view, index).Find(DraftModalView.SelectName).GetComponent<Button>();
        }

        private static string ButtonLabel(DraftModalView view, int index)
        {
            return FindSelect(view, index).transform.Find(DraftModalView.ButtonLabelName)
                .GetComponent<TMP_Text>().text;
        }

        private static void AssertAllSelectsInteractable(DraftModalView view, int count, bool expected)
        {
            for (int i = 0; i < count; i++)
            {
                Assert.That(FindSelect(view, i).interactable, Is.EqualTo(expected), "Card" + i);
            }
        }
    }
}
