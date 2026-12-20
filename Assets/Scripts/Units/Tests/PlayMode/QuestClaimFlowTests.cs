#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using DefenceGame.Bootstrap;
using DefenceGame.Core;
using DefenceGame.Data;
using DefenceGame.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace DefenceGame.Tests.PlayMode
{
    /// <summary>
    /// 전선 기록 탭의 퀘스트 보상 수령(단일·모두 받기)이 BattlePauseNavigation을 거쳐
    /// QuestClaim 규칙과 저장소에 연결되는지 확인한다. 구성은 GoldenBorderHudFlowTests를 따른다.
    /// </summary>
    public class QuestClaimFlowTests
    {
        private const string BattleScene = "Assets/Scenes/Battle.unity";
        private Scene _scene;
        private CompositionRoot _root;
        private string _saveDirectory;
        private JsonProgressStore _disk;
        private FlakyStore _store;

        /// <summary>지정한 횟수만큼 저장에 성공한 뒤 실패하는 저장소.</summary>
        private sealed class FlakyStore : IProgressStore
        {
            private readonly IProgressStore _inner;
            private int _savesBeforeFailure = -1;

            public FlakyStore(IProgressStore inner) => _inner = inner;

            public int SaveCount { get; private set; }

            /// <summary>-1이면 실패하지 않는다. 0이면 다음 저장부터 실패한다.</summary>
            public void FailAfter(int successfulSaves) => _savesBeforeFailure = successfulSaves;

            public ProgressData Load() => _inner.Load();

            public void Save(ProgressData data)
            {
                if (_savesBeforeFailure == 0) throw new IOException("테스트용 저장 실패");
                if (_savesBeforeFailure > 0) _savesBeforeFailure--;
                _inner.Save(data);
                SaveCount++;
            }

            public void ResetCount() => SaveCount = 0;
        }

        [UnitySetUp]
        public IEnumerator LoadBattle()
        {
            BattleLaunch.Clear();
            CompositionRoot.SkipTitleOnBootForTests = true;
            _saveDirectory = Path.Combine(Application.temporaryCachePath, "quest-claim-" + System.Guid.NewGuid().ToString("N"));
            _disk = new JsonProgressStore(_saveDirectory);
            _store = new FlakyStore(_disk);
            CompositionRoot.EditorProgressStoreOverride = _store;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(BattleScene, new LoadSceneParameters(LoadSceneMode.Additive));
            _scene = SceneManager.GetSceneByPath(BattleScene);
            _root = _scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<CompositionRoot>()).Single();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator UnloadBattle()
        {
            CompositionRoot.SkipTitleOnBootForTests = false;
            CompositionRoot.EditorProgressStoreOverride = null;
            if (_scene.isLoaded)
            {
                if (SceneManager.sceneCount == 1) SceneManager.CreateScene("Test cleanup");
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            if (Directory.Exists(_saveDirectory)) Directory.Delete(_saveDirectory, true);
        }

        [Test]
        public void ClaimingReadyQuestPaysRewardSetsFlagAndDisablesButton()
        {
            _root.Progress.Stats.Wins = 1;
            var lobby = OpenRecords();
            int before = _root.Progress.Points;
            Assert.That(ClaimButton(lobby, "win_1").IsInteractable(), Is.True);

            ClaimButton(lobby, "win_1").onClick.Invoke();

            Assert.That(_root.Progress.Points, Is.EqualTo(before + 110));
            Assert.That(QuestClaim.IsClaimed(_root.Progress, "win_1"), Is.True);
            Assert.That(_root.Progress.Flags.HasScene(QuestClaim.ClaimedPrefix + "win_1"), Is.True);
            var saved = _disk.Load();
            Assert.That(saved.Points, Is.EqualTo(before + 110));
            Assert.That(QuestClaim.IsClaimed(saved, "win_1"), Is.True);
            var button = ClaimButton(lobby, "win_1");
            Assert.That(button.IsInteractable(), Is.False);
            Assert.That(button.GetComponentInChildren<TMP_Text>().text, Is.EqualTo("수령 완료"));
            Assert.That(lobby.PointsDisplay, Does.Contain((before + 110).ToString("N0")));
        }

        [Test]
        public void ClaimedQuestIsNotPaidTwice()
        {
            _root.Progress.Stats.Wins = 1;
            var lobby = OpenRecords();
            ClaimButton(lobby, "win_1").onClick.Invoke();
            int afterFirst = _root.Progress.Points;
            int saves = _store.SaveCount;

            // 비활성 버튼도 onClick.Invoke는 리스너를 부르므로 핸들러 자체의 중복 방지를 확인한다.
            ClaimButton(lobby, "win_1").onClick.Invoke();

            Assert.That(_root.Progress.Points, Is.EqualTo(afterFirst));
            Assert.That(_store.SaveCount, Is.EqualTo(saves));
            Assert.That(_disk.Load().Points, Is.EqualTo(afterFirst));
        }

        [Test]
        public void QuestBelowTargetIsNotClaimed()
        {
            _root.Progress.Stats.Kills = 19;
            var lobby = OpenRecords();
            int before = _root.Progress.Points;
            Assert.That(ClaimButton(lobby, "kill_20").IsInteractable(), Is.False);

            ClaimButton(lobby, "kill_20").onClick.Invoke();

            Assert.That(_root.Progress.Points, Is.EqualTo(before));
            Assert.That(QuestClaim.IsClaimed(_root.Progress, "kill_20"), Is.False);
            Assert.That(_store.SaveCount, Is.Zero);
        }

        [Test]
        public void SaveFailureShowsPopupAndRollsBackPointsAndFlag()
        {
            _root.Progress.Stats.Wins = 1;
            var lobby = OpenRecords();
            int before = _root.Progress.Points;
            _store.FailAfter(0);

            ClaimButton(lobby, "win_1").onClick.Invoke();

            Assert.That(lobby.IsInfoPopupShown, Is.True);
            Assert.That(PopupContains(lobby, "보상 수령 실패"), Is.True);
            Assert.That(_root.Progress.Points, Is.EqualTo(before));
            Assert.That(QuestClaim.IsClaimed(_root.Progress, "win_1"), Is.False);
            Assert.That(QuestClaim.IsClaimed(_disk.Load(), "win_1"), Is.False);
            Assert.That(ClaimButton(lobby, "win_1").IsInteractable(), Is.True);
        }

        [Test]
        public void ClaimAllClaimsEveryReadyQuestOnly()
        {
            SetThreeReadyQuests();
            var lobby = OpenRecords();
            int before = _root.Progress.Points;

            ClaimAllButton(lobby).onClick.Invoke();

            Assert.That(_root.Progress.Points, Is.EqualTo(before + 110 + 70 + 65));
            Assert.That(new[] { "win_1", "loss_1", "kill_20" }.All(id => QuestClaim.IsClaimed(_root.Progress, id)), Is.True);
            Assert.That(QuestClaim.IsClaimed(_root.Progress, "loss_3"), Is.False);
            Assert.That(QuestClaim.IsClaimed(_root.Progress, "kill_100"), Is.False);
            Assert.That(_disk.Load().Points, Is.EqualTo(before + 245));
            Assert.That(ClaimButton(lobby, "kill_20").IsInteractable(), Is.False);
            Assert.That(lobby.IsInfoPopupShown, Is.False);
        }

        [Test]
        public void ClaimAllStopsAtFirstSaveFailureAndKeepsEarlierClaims()
        {
            SetThreeReadyQuests();
            var lobby = OpenRecords();
            int before = _root.Progress.Points;
            _store.FailAfter(1); // win_1 저장 성공, loss_1 저장 실패

            ClaimAllButton(lobby).onClick.Invoke();

            Assert.That(_root.Progress.Points, Is.EqualTo(before + 110));
            Assert.That(QuestClaim.IsClaimed(_root.Progress, "win_1"), Is.True);
            Assert.That(QuestClaim.IsClaimed(_root.Progress, "loss_1"), Is.False);
            Assert.That(QuestClaim.IsClaimed(_root.Progress, "kill_20"), Is.False, "첫 실패 뒤에는 더 수령하지 않는다.");
            var saved = _disk.Load();
            Assert.That(saved.Points, Is.EqualTo(before + 110));
            Assert.That(QuestClaim.IsClaimed(saved, "win_1"), Is.True);
            Assert.That(lobby.IsInfoPopupShown, Is.True);
            Assert.That(PopupContains(lobby, "1개까지 받았습니다"), Is.True);
            Assert.That(ClaimButton(lobby, "win_1").IsInteractable(), Is.False, "이미 받은 보상은 화면에 반영된다.");
            Assert.That(ClaimButton(lobby, "loss_1").IsInteractable(), Is.True);
        }

        [UnityTest]
        public IEnumerator DestroyedNavigationNoLongerHandlesQuestClaims()
        {
            SetThreeReadyQuests();
            var lobby = OpenRecords();
            int before = _root.Progress.Points;
            var navigation = _root.Hud.GetComponentInChildren<BattlePauseNavigation>();
            Assert.That(navigation, Is.Not.Null);

            Object.Destroy(navigation);
            yield return null;
            ClaimButton(lobby, "win_1").onClick.Invoke();
            ClaimAllButton(lobby).onClick.Invoke();

            Assert.That(_root.Progress.Points, Is.EqualTo(before));
            Assert.That(QuestClaim.IsClaimed(_root.Progress, "win_1"), Is.False);
            Assert.That(_store.SaveCount, Is.Zero);
        }

        private void SetThreeReadyQuests()
        {
            // win_1(110) · loss_1(70) · kill_20(65) 만 목표에 도달한다.
            _root.Progress.Stats.Wins = 1;
            _root.Progress.Stats.Losses = 1;
            _root.Progress.Stats.Kills = 20;
        }

        private LobbyView OpenRecords()
        {
            Assert.That(_root.TryAbandonBattle(), Is.True);
            var lobby = _root.Hud.GetComponentInChildren<LobbyView>();
            Assert.That(lobby, Is.Not.Null);
            lobby.SelectTab(LobbyTab.Records);
            lobby.Refresh();
            _store.ResetCount();
            return lobby;
        }

        private static Button ClaimButton(LobbyView lobby, string questId) =>
            lobby.GetComponentsInChildren<Button>().Single(b => b.name == LobbyView.QuestClaimPrefix + questId);

        private static Button ClaimAllButton(LobbyView lobby) =>
            lobby.GetComponentsInChildren<Button>().Single(b => b.name == LobbyView.ClaimAllButtonName);

        private static bool PopupContains(LobbyView lobby, string text) =>
            lobby.GetComponentsInChildren<TMP_Text>().Any(t => t.text.Contains(text));
    }
}
#endif
