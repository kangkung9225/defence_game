#if UNITY_EDITOR
using System.Collections;
using System.IO;
using DefenceGame.Audio;
using DefenceGame.Bootstrap;
using DefenceGame.Data;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DefenceGame.Tests.Core.PlayMode
{
    /// <summary>
    /// #52: Battle 씬에 AudioPlayer가 실제로 배치되고 CompositionRoot가 초기화하는지 확인한다.
    /// </summary>
    public class BattleSceneAudioTests
    {
        private const string BattleScene = "Assets/Scenes/Battle.unity";

        private Scene _scene;
        private string _saveDirectory;

        [UnitySetUp]
        public IEnumerator LoadBattle()
        {
            BattleLaunch.Clear();
            CompositionRoot.SkipTitleOnBootForTests = true;
            _saveDirectory = Path.Combine(
                Application.temporaryCachePath,
                "battle-audio-" + System.Guid.NewGuid().ToString("N"));
            CompositionRoot.EditorProgressStoreOverride = new JsonProgressStore(_saveDirectory);
            CompositionRoot.SkipStoriesForTests = true;

            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                BattleScene,
                new LoadSceneParameters(LoadSceneMode.Additive));

            _scene = SceneManager.GetSceneByPath(BattleScene);
        }

        [UnityTearDown]
        public IEnumerator UnloadBattle()
        {
            CompositionRoot.SkipTitleOnBootForTests = false;
            CompositionRoot.EditorProgressStoreOverride = null;
            CompositionRoot.SkipStoriesForTests = false;

            if (_scene.IsValid() && _scene.isLoaded)
            {
                if (SceneManager.sceneCount == 1)
                {
                    SceneManager.CreateScene("BattleAudioTests cleanup");
                }

                yield return SceneManager.UnloadSceneAsync(_scene);
            }

            if (Directory.Exists(_saveDirectory))
            {
                Directory.Delete(_saveDirectory, true);
            }
        }

        [UnityTest]
        public IEnumerator BattleScene_HasInitializedAudioPlayer()
        {
            Assert.That(_scene.IsValid() && _scene.isLoaded, Is.True, "Battle 씬이 로드되어야 합니다.");

            // Awake/Start가 끝난 뒤 확인한다(CompositionRoot.SetupAudio는 Awake에서 실행).
            yield return null;

            AudioPlayer player = null;
            foreach (GameObject root in _scene.GetRootGameObjects())
            {
                player = root.GetComponentInChildren<AudioPlayer>(true);
                if (player != null)
                {
                    break;
                }
            }

            Assert.That(player, Is.Not.Null,
                "Battle.unity에 AudioPlayer 프리팹이 배치되어야 합니다(#52).");
            Assert.That(player.IsInitialized, Is.True,
                "CompositionRoot.SetupAudio가 씬의 AudioPlayer를 Initialize해야 합니다(#52).");
        }
    }
}
#endif
