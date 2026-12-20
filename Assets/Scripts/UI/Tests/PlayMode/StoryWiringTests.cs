#if UNITY_EDITOR
using System.Collections;
using System.IO;
using DefenceGame.Bootstrap;
using DefenceGame.Core;
using DefenceGame.Data;
using DefenceGame.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace DefenceGame.Tests.UI
{
    /// <summary>
    /// #80: Battle 씬에서 승리하면 결과 화면 전에 승리 VN이 뜨고, 건너뛰면 결과로 이어지는지 확인한다.
    /// </summary>
    public class StoryVictoryWiringTests
    {
        private const string BattleScene = "Assets/Scenes/Battle.unity";

        private Scene _scene;
        private string _saveDirectory;

        [UnitySetUp]
        public IEnumerator LoadBattle()
        {
            BattleLaunch.Clear();
            CompositionRoot.SkipStoriesForTests = true;
            CompositionRoot.SkipTitleOnBootForTests = true;
            _saveDirectory = Path.Combine(
                Application.temporaryCachePath, "story-victory-" + System.Guid.NewGuid().ToString("N"));
            CompositionRoot.EditorProgressStoreOverride = new JsonProgressStore(_saveDirectory);

            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                BattleScene, new LoadSceneParameters(LoadSceneMode.Additive));

            _scene = SceneManager.GetSceneByPath(BattleScene);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator UnloadBattle()
        {
            CompositionRoot.SkipStoriesForTests = false;
            CompositionRoot.SkipTitleOnBootForTests = false;
            CompositionRoot.EditorProgressStoreOverride = null;

            if (_scene.IsValid() && _scene.isLoaded)
            {
                if (SceneManager.sceneCount == 1)
                {
                    SceneManager.CreateScene("StoryVictoryTests cleanup");
                }

                yield return SceneManager.UnloadSceneAsync(_scene);
            }

            if (Directory.Exists(_saveDirectory))
            {
                Directory.Delete(_saveDirectory, true);
            }
        }

        [UnityTest]
        public IEnumerator Victory_ShowsVictoryStoryThenResult()
        {
            var root = Object.FindFirstObjectByType<CompositionRoot>();
            var overlay = Object.FindFirstObjectByType<StoryOverlayView>();
            Assert.That(root, Is.Not.Null);
            Assert.That(overlay, Is.Not.Null, "CompositionRoot가 StoryOverlayView를 조립해야 한다.");
            Assert.That(overlay.IsShown, Is.False);

            // 부팅 VN만 건너뛰고 승리 VN은 실제로 재생한다.
            CompositionRoot.SkipStoriesForTests = false;
            root.BattleState.ApplyBaseDamage(BattleSide.Enemy, int.MaxValue);
            yield return null;

            Assert.That(root.Flow.Current, Is.EqualTo(SceneFlowStep.Victory), "승리는 Victory 단계를 거친다.");
            Assert.That(overlay.IsShown, Is.True, "결과 화면 전에 승리 VN이 떠야 한다.");
            Assert.That(overlay.CurrentSceneId, Is.EqualTo("stage01_victory"));

            var skip = overlay.transform.Find("Panel/DialogueBox/SkipButton");
            Assert.That(skip, Is.Not.Null);
            skip.GetComponent<Button>().onClick.Invoke();
            yield return null;

            Assert.That(overlay.IsShown, Is.False);
            Assert.That(root.Flow.Current, Is.EqualTo(SceneFlowStep.Result), "VN이 끝나면 결과 화면으로 간다.");
            Assert.That(root.Clock.IsPaused, Is.True, "승리 후 결과 화면에서는 전투 시계가 멈춰 있어야 한다.");
        }
    }

    /// <summary>
    /// #80: 전투 씬에 처음 들어오면 인트로 VN이 한 번 재생되고, 건너뛰면 전투 시계가 다시 흐르는지 확인한다.
    /// </summary>
    public class StoryIntroWiringTests
    {
        private const string BattleScene = "Assets/Scenes/Battle.unity";

        private Scene _scene;
        private string _saveDirectory;

        [UnitySetUp]
        public IEnumerator LoadBattle()
        {
            BattleLaunch.Clear();
            CompositionRoot.SkipStoriesForTests = false;
            CompositionRoot.SkipTitleOnBootForTests = true;
            _saveDirectory = Path.Combine(
                Application.temporaryCachePath, "story-intro-" + System.Guid.NewGuid().ToString("N"));
            CompositionRoot.EditorProgressStoreOverride = new JsonProgressStore(_saveDirectory);

            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                BattleScene, new LoadSceneParameters(LoadSceneMode.Additive));

            _scene = SceneManager.GetSceneByPath(BattleScene);
            // Start(=인트로 재생)와 첫 프레임을 기다린다.
            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator UnloadBattle()
        {
            CompositionRoot.SkipStoriesForTests = false;
            CompositionRoot.SkipTitleOnBootForTests = false;
            CompositionRoot.EditorProgressStoreOverride = null;

            if (_scene.IsValid() && _scene.isLoaded)
            {
                if (SceneManager.sceneCount == 1)
                {
                    SceneManager.CreateScene("StoryIntroTests cleanup");
                }

                yield return SceneManager.UnloadSceneAsync(_scene);
            }

            if (Directory.Exists(_saveDirectory))
            {
                Directory.Delete(_saveDirectory, true);
            }
        }

        [UnityTest]
        public IEnumerator Boot_ShowsIntroOnceAndSkippingResumesClock()
        {
            var root = Object.FindFirstObjectByType<CompositionRoot>();
            var overlay = Object.FindFirstObjectByType<StoryOverlayView>();
            Assert.That(root, Is.Not.Null);
            Assert.That(overlay, Is.Not.Null);
            Assert.That(overlay.IsShown, Is.True, "전투 씬 진입 시 인트로 VN이 떠야 한다.");
            Assert.That(overlay.CurrentSceneId, Is.EqualTo("stage01_intro"));
            Assert.That(root.Flow.Current, Is.EqualTo(SceneFlowStep.Battle));
            Assert.That(root.Clock.IsPaused, Is.True, "인트로를 보는 동안 전투 시계는 멈춘다.");

            var skip = overlay.transform.Find("Panel/DialogueBox/SkipButton");
            Assert.That(skip, Is.Not.Null);
            skip.GetComponent<Button>().onClick.Invoke();
            yield return null;

            Assert.That(overlay.IsShown, Is.False);
            Assert.That(root.Clock.IsPaused, Is.False, "인트로가 끝나면 전투 시계가 다시 흐른다.");
        }

        [UnityTest]
        public IEnumerator BackKey_SkipsIntroStoryAndResumesClock()
        {
            var root = Object.FindFirstObjectByType<CompositionRoot>();
            var overlay = Object.FindFirstObjectByType<StoryOverlayView>();
            var navigation = Object.FindFirstObjectByType<BattlePauseNavigation>();
            Assert.That(navigation, Is.Not.Null);
            Assert.That(overlay.IsShown, Is.True);
            Assert.That(navigation.Back, Is.Not.Null);

            Assert.That(navigation.Back.HandleBack(), Is.True, "VN이 열려 있으면 뒤로 가기를 소비한다.");
            yield return null;

            Assert.That(overlay.IsShown, Is.False);
            Assert.That(root.Clock.IsPaused, Is.False, "뒤로 가기로 닫아도 전투 시계는 재개된다.");
        }
    }
    /// <summary>
    /// #80: 프롤로그는 첫 진입(Title → Lobby)에서 한 번 재생되고, 건너뛰면 로비에 그대로 남는다.
    /// </summary>
    public class StoryPrologueWiringTests
    {
        private const string BattleScene = "Assets/Scenes/Battle.unity";

        private Scene _scene;
        private string _saveDirectory;

        [UnitySetUp]
        public IEnumerator LoadBattle()
        {
            BattleLaunch.Clear();
            CompositionRoot.SkipStoriesForTests = false;
            CompositionRoot.SkipTitleOnBootForTests = false;
            CompositionRoot.ForceTitleOnBootForTests = true;
            _saveDirectory = Path.Combine(
                Application.temporaryCachePath, "story-prologue-" + System.Guid.NewGuid().ToString("N"));
            CompositionRoot.EditorProgressStoreOverride = new JsonProgressStore(_saveDirectory);

            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                BattleScene, new LoadSceneParameters(LoadSceneMode.Additive));

            _scene = SceneManager.GetSceneByPath(BattleScene);
            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator UnloadBattle()
        {
            CompositionRoot.SkipStoriesForTests = false;
            CompositionRoot.SkipTitleOnBootForTests = false;
            CompositionRoot.ForceTitleOnBootForTests = false;
            CompositionRoot.EditorProgressStoreOverride = null;

            if (_scene.IsValid() && _scene.isLoaded)
            {
                if (SceneManager.sceneCount == 1)
                {
                    SceneManager.CreateScene("StoryPrologueTests cleanup");
                }

                yield return SceneManager.UnloadSceneAsync(_scene);
            }

            if (Directory.Exists(_saveDirectory))
            {
                Directory.Delete(_saveDirectory, true);
            }
        }

        [UnityTest]
        public IEnumerator GuestStart_PlaysPrologueOnceThenLeavesLobby()
        {
            var root = Object.FindFirstObjectByType<CompositionRoot>();
            var overlay = Object.FindFirstObjectByType<StoryOverlayView>();
            Assert.That(root, Is.Not.Null);
            Assert.That(overlay, Is.Not.Null);
            Assert.That(root.Flow.Current, Is.EqualTo(SceneFlowStep.Title));
            Assert.That(overlay.IsShown, Is.False, "타이틀에서는 프롤로그를 아직 띄우지 않는다.");

            var start = Object.FindFirstObjectByType<TitleView>(FindObjectsInactive.Include)
                .transform.Find(TitleView.PanelName + "/" + TitleView.GuestStartName);
            Assert.That(start, Is.Not.Null);
            start.GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return null;

            Assert.That(root.Flow.Current, Is.EqualTo(SceneFlowStep.Lobby));
            Assert.That(overlay.IsShown, Is.True, "게스트 시작 후 프롤로그가 떠야 한다.");
            Assert.That(overlay.CurrentSceneId, Is.EqualTo("prologue_01"));

            var skip = overlay.transform.Find("Panel/DialogueBox/SkipButton");
            skip.GetComponent<Button>().onClick.Invoke();
            yield return null;

            Assert.That(overlay.IsShown, Is.False);
            Assert.That(root.Flow.Current, Is.EqualTo(SceneFlowStep.Lobby), "프롤로그가 끝나도 로비에 남는다.");
        }
    }
}
#endif
