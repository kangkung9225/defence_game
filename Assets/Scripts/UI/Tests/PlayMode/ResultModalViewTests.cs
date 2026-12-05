using DefenceGame.Core;
using DefenceGame.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.Tests.UI
{
    public class ResultModalViewTests
    {
        private const float ShortDurationSeconds = 65f;
        private const string ExpectedShortElapsed = "전투 시간 01:05";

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
        public void Bind_BeforeFinish_KeepsModalHidden()
        {
            ResultModalView view = CreateView();

            view.Bind(new BattleState());

            Assert.That(view.IsShown, Is.False);
        }

        [Test]
        public void Finished_Victory_ShowsModalWithOutcome()
        {
            ResultModalView view = CreateView();
            var state = new BattleState();
            view.Bind(state);

            state.ApplyBaseDamage(BattleSide.Enemy, BattleState.DefaultEnemyBaseHp);

            Assert.That(view.IsShown, Is.True);
            Assert.That(view.OutcomeDisplay, Is.EqualTo(ResultModalView.VictoryText));
        }

        [Test]
        public void Finished_Defeat_ShowsDefeatOutcome()
        {
            ResultModalView view = CreateView();
            var state = new BattleState();
            view.Bind(state);

            state.ApplyBaseDamage(BattleSide.Ally, BattleState.DefaultAllyBaseHp);

            Assert.That(view.IsShown, Is.True);
            Assert.That(view.OutcomeDisplay, Is.EqualTo(ResultModalView.DefeatText));
        }

        [Test]
        public void Finished_ShowsElapsedAsMinutesAndSeconds()
        {
            ResultModalView view = CreateView();
            var state = new BattleState(durationSeconds: ShortDurationSeconds);
            view.Bind(state);

            state.Tick(ShortDurationSeconds);

            Assert.That(view.ElapsedDisplay, Is.EqualTo(ExpectedShortElapsed));
        }

        [Test]
        public void BindAfterFinished_ShowsImmediately()
        {
            ResultModalView view = CreateView();
            var state = new BattleState(durationSeconds: ShortDurationSeconds);
            state.Tick(ShortDurationSeconds);

            view.Bind(state);

            Assert.That(view.IsShown, Is.True);
            Assert.That(view.OutcomeDisplay, Is.EqualTo(ResultModalView.VictoryText));
            Assert.That(view.ElapsedDisplay, Is.EqualTo(ExpectedShortElapsed));
        }

        [Test]
        public void Disable_UnsubscribesFromFinished()
        {
            ResultModalView view = CreateView();
            var state = new BattleState();
            view.Bind(state);

            view.enabled = false;
            state.ApplyBaseDamage(BattleSide.Enemy, BattleState.DefaultEnemyBaseHp);

            Assert.That(view.IsShown, Is.False, "비활성 상태에서는 Finished를 받지 않아야 합니다.");
        }

        [Test]
        public void Enable_AfterFinishedWhileDisabled_ShowsResult()
        {
            ResultModalView view = CreateView();
            var state = new BattleState();
            view.Bind(state);
            view.enabled = false;
            state.ApplyBaseDamage(BattleSide.Ally, BattleState.DefaultAllyBaseHp);

            view.enabled = true;

            Assert.That(view.IsShown, Is.True);
            Assert.That(view.OutcomeDisplay, Is.EqualTo(ResultModalView.DefeatText));
        }

        [Test]
        public void Rebind_UnsubscribesPreviousState()
        {
            ResultModalView view = CreateView();
            var previous = new BattleState();
            view.Bind(previous);
            view.Bind(new BattleState());

            previous.ApplyBaseDamage(BattleSide.Enemy, BattleState.DefaultEnemyBaseHp);

            Assert.That(view.IsShown, Is.False, "이전 전투의 종료는 새 연결에 영향을 주지 않아야 합니다.");
        }

        [Test]
        public void Finished_MovesModalAboveHud()
        {
            ResultModalView view = CreateView();
            var state = new BattleState();
            view.Bind(state);
            view.transform.SetAsFirstSibling();

            state.ApplyBaseDamage(BattleSide.Enemy, BattleState.DefaultEnemyBaseHp);

            int lastIndex = _canvasObject.transform.childCount - 1;
            Assert.That(view.transform.GetSiblingIndex(), Is.EqualTo(lastIndex), "모달이 HUD보다 나중에 그려져야 합니다.");
        }

        [Test]
        public void RetryButton_RaisesRetryRequestedOnly()
        {
            ResultModalView view = CreateShownView();
            int retries = 0;
            int lobbies = 0;
            view.RetryRequested += () => retries++;
            view.LobbyRequested += () => lobbies++;

            FindButton(view, ResultModalView.RetryName).onClick.Invoke();

            Assert.That(retries, Is.EqualTo(1));
            Assert.That(lobbies, Is.EqualTo(0));
        }

        [Test]
        public void LobbyButton_RaisesLobbyRequestedOnly()
        {
            ResultModalView view = CreateShownView();
            int retries = 0;
            int lobbies = 0;
            view.RetryRequested += () => retries++;
            view.LobbyRequested += () => lobbies++;

            FindButton(view, ResultModalView.LobbyName).onClick.Invoke();

            Assert.That(lobbies, Is.EqualTo(1));
            Assert.That(retries, Is.EqualTo(0));
        }

        [Test]
        public void CreatedView_UsesExpectedChildNamesAndLabels()
        {
            ResultModalView view = CreateView();

            Transform panel = view.transform.Find(ResultModalView.PanelName);
            Assert.That(panel, Is.Not.Null);
            Assert.That(panel.Find(ResultModalView.OutcomeName), Is.Not.Null);
            Assert.That(panel.Find(ResultModalView.ElapsedName), Is.Not.Null);
            Assert.That(ButtonLabel(view, ResultModalView.RetryName), Is.EqualTo(ResultModalView.RetryLabel));
            Assert.That(ButtonLabel(view, ResultModalView.LobbyName), Is.EqualTo(ResultModalView.LobbyLabel));
        }

        [Test]
        public void Abandon_DoesNotShowResultModal()
        {
            ResultModalView view = CreateView();
            var state = new BattleState();
            view.Bind(state);

            state.Abandon();

            Assert.That(view.IsShown, Is.False, "포기는 결과 모달 경로를 타지 않아야 합니다.");
        }

        [Test]
        public void BindAfterAbandon_DoesNotShowResultModal()
        {
            ResultModalView view = CreateView();
            var state = new BattleState();
            state.Abandon();

            view.Bind(state);

            Assert.That(view.IsShown, Is.False, "포기한 전투를 연결해도 결과 모달이 뜨지 않아야 합니다.");
        }

        [Test]
        public void Enable_AfterAbandonWhileDisabled_DoesNotShowResultModal()
        {
            ResultModalView view = CreateView();
            var state = new BattleState();
            view.Bind(state);
            view.enabled = false;
            state.Abandon();

            view.enabled = true;

            Assert.That(view.IsShown, Is.False, "비활성 중 포기한 전투는 재활성화 시에도 모달이 뜨지 않아야 합니다.");
        }

        [Test]
        public void RetryButton_DoubleClick_RaisesRetryRequestedOnce()
        {
            ResultModalView view = CreateShownView();
            int retries = 0;
            view.RetryRequested += () => retries++;
            Button retry = FindButton(view, ResultModalView.RetryName);

            retry.onClick.Invoke();
            retry.onClick.Invoke();

            Assert.That(retries, Is.EqualTo(1));
        }

        [Test]
        public void LobbyButton_DoubleClick_RaisesLobbyRequestedOnce()
        {
            ResultModalView view = CreateShownView();
            int lobbies = 0;
            view.LobbyRequested += () => lobbies++;
            Button lobby = FindButton(view, ResultModalView.LobbyName);

            lobby.onClick.Invoke();
            lobby.onClick.Invoke();

            Assert.That(lobbies, Is.EqualTo(1));
        }

        [Test]
        public void RetryThenLobby_RaisesOnlyFirstRequest()
        {
            ResultModalView view = CreateShownView();
            int retries = 0;
            int lobbies = 0;
            view.RetryRequested += () => retries++;
            view.LobbyRequested += () => lobbies++;

            FindButton(view, ResultModalView.RetryName).onClick.Invoke();
            FindButton(view, ResultModalView.LobbyName).onClick.Invoke();

            Assert.That(retries, Is.EqualTo(1));
            Assert.That(lobbies, Is.EqualTo(0), "첫 클릭 이후에는 다른 버튼도 잠겨야 합니다.");
        }

        [Test]
        public void ButtonClick_DisablesBothButtons()
        {
            ResultModalView view = CreateShownView();

            FindButton(view, ResultModalView.RetryName).onClick.Invoke();

            Assert.That(FindButton(view, ResultModalView.RetryName).interactable, Is.False);
            Assert.That(FindButton(view, ResultModalView.LobbyName).interactable, Is.False);
        }

        [Test]
        public void ShowAgain_RestoresButtonsInteractable()
        {
            ResultModalView view = CreateShownView();
            FindButton(view, ResultModalView.RetryName).onClick.Invoke();
            var next = new BattleState();
            view.Bind(next);

            next.ApplyBaseDamage(BattleSide.Enemy, BattleState.DefaultEnemyBaseHp);

            Assert.That(FindButton(view, ResultModalView.NextStageName).interactable, Is.True);
            Assert.That(FindButton(view, ResultModalView.SanctumName).interactable, Is.True);
            Assert.That(FindButton(view, ResultModalView.RetryName).interactable, Is.True);
            Assert.That(FindButton(view, ResultModalView.LobbyName).interactable, Is.True);
        }

        [Test]
        public void Victory_ShowsNextStageAndHidesSanctum_AndRaisesNextStageRequestedOnce()
        {
            ResultModalView view = CreateShownView();
            int nextStageClicks = 0;
            view.NextStageRequested += () => nextStageClicks++;

            Button nextStage = FindButton(view, ResultModalView.NextStageName);
            Button sanctum = FindButton(view, ResultModalView.SanctumName);

            Assert.That(nextStage.gameObject.activeSelf, Is.True);
            Assert.That(ButtonLabel(view, ResultModalView.NextStageName), Is.EqualTo(ResultModalView.NextStageLabel));
            Assert.That(sanctum.gameObject.activeSelf, Is.False);

            nextStage.onClick.Invoke();
            nextStage.onClick.Invoke();
            FindButton(view, ResultModalView.RetryName).onClick.Invoke();

            Assert.That(nextStageClicks, Is.EqualTo(1));
            Assert.That(nextStage.interactable, Is.False);
            Assert.That(FindButton(view, ResultModalView.RetryName).interactable, Is.False);
            Assert.That(FindButton(view, ResultModalView.LobbyName).interactable, Is.False);
        }

        [Test]
        public void Victory_WithoutNextStage_HidesBothNextStageAndSanctum()
        {
            ResultModalView view = CreateView();
            var state = new BattleState();
            view.Bind(state, hasNextStage: false);

            state.ApplyBaseDamage(BattleSide.Enemy, BattleState.DefaultEnemyBaseHp);

            Assert.That(FindButton(view, ResultModalView.NextStageName).gameObject.activeSelf, Is.False);
            Assert.That(FindButton(view, ResultModalView.SanctumName).gameObject.activeSelf, Is.False);
            Assert.That(FindButton(view, ResultModalView.RetryName).gameObject.activeSelf, Is.True);
            Assert.That(FindButton(view, ResultModalView.LobbyName).gameObject.activeSelf, Is.True);
        }

        [Test]
        public void Defeat_ShowsSanctumAndHidesNextStage_AndRaisesSanctumRequestedOnce()
        {
            ResultModalView view = CreateView();
            var state = new BattleState();
            view.Bind(state, hasNextStage: true);
            int sanctumClicks = 0;
            int lobbyClicks = 0;
            view.SanctumRequested += () => sanctumClicks++;
            view.LobbyRequested += () => lobbyClicks++;

            state.ApplyBaseDamage(BattleSide.Ally, BattleState.DefaultAllyBaseHp);

            Button nextStage = FindButton(view, ResultModalView.NextStageName);
            Button sanctum = FindButton(view, ResultModalView.SanctumName);

            Assert.That(nextStage.gameObject.activeSelf, Is.False);
            Assert.That(sanctum.gameObject.activeSelf, Is.True);
            Assert.That(ButtonLabel(view, ResultModalView.SanctumName), Is.EqualTo(ResultModalView.SanctumLabel));

            sanctum.onClick.Invoke();
            sanctum.onClick.Invoke();
            FindButton(view, ResultModalView.LobbyName).onClick.Invoke();

            Assert.That(sanctumClicks, Is.EqualTo(1));
            Assert.That(lobbyClicks, Is.EqualTo(0));
            Assert.That(sanctum.interactable, Is.False);
            Assert.That(FindButton(view, ResultModalView.RetryName).interactable, Is.False);
            Assert.That(FindButton(view, ResultModalView.LobbyName).interactable, Is.False);
        }

        [TestCase(true, ResultModalView.NextStageName)]
        [TestCase(false, ResultModalView.SanctumName)]
        public void VisibleResultButtonsShareTypography(bool victory, string primaryName)
        {
            var state = new BattleState();
            var view = CreateView();
            view.Bind(state, hasNextStage: true);
            state.ApplyBaseDamage(victory ? BattleSide.Enemy : BattleSide.Ally, int.MaxValue);

            var retry = FindButton(view, ResultModalView.RetryName).GetComponentInChildren<TMPro.TMP_Text>();
            Assert.That(retry.fontSize, Is.EqualTo(24f));
            Assert.That(retry.fontStyle, Is.EqualTo(TMPro.FontStyles.Bold));
            foreach (var name in new[] { primaryName, ResultModalView.LobbyName })
            {
                var label = FindButton(view, name).GetComponentInChildren<TMPro.TMP_Text>();
                Assert.That(label.font, Is.SameAs(retry.font), name);
                Assert.That(label.fontSize, Is.EqualTo(retry.fontSize), name);
                Assert.That(label.fontStyle, Is.EqualTo(retry.fontStyle), name);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ResultLabelsHaveBakedGlyphPixels(bool victory)
        {
            var state = new BattleState();
            var view = CreateView();
            view.Bind(state);
            view.SetReport("황금빛 국경", "증기 정찰 요새",
                new BattleSettlement(victory ? BattleOutcome.Victory : BattleOutcome.Defeat, victory ? 3 : 0, 10, true));
            state.ApplyBaseDamage(victory ? BattleSide.Enemy : BattleSide.Ally, int.MaxValue);

            foreach (var label in view.GetComponentsInChildren<TMPro.TMP_Text>())
            {
                var font = label.font;
                Assert.That(font.atlasPopulationMode, Is.EqualTo(TMPro.AtlasPopulationMode.Static), label.name);
                var atlas = (Texture2D)label.fontSharedMaterial.mainTexture;
                Assert.That(atlas.width, Is.EqualTo(font.atlasWidth), label.name);
                Assert.That(atlas.height, Is.EqualTo(font.atlasHeight), label.name);
                foreach (char c in label.text)
                {
                    if (char.IsWhiteSpace(c)) continue;
                    Assert.That(font.characterLookupTable.TryGetValue(c, out var character), Is.True, c.ToString());
                    var rect = character.glyph.glyphRect;
                    var pixels = atlas.GetPixels(rect.x, rect.y, rect.width, rect.height);
                    Assert.That(System.Array.Exists(pixels, pixel => pixel.a > 0.5f), Is.True,
                        $"{label.name}에서 '{c}'를 그릴 픽셀이 없습니다.");
                }
            }
        }

        private ResultModalView CreateView()
        {
            var viewObject = new GameObject("ResultModal", typeof(RectTransform));
            viewObject.transform.SetParent(_canvasObject.transform, false);
            return viewObject.AddComponent<ResultModalView>();
        }

        private ResultModalView CreateShownView()
        {
            ResultModalView view = CreateView();
            var state = new BattleState();
            view.Bind(state);
            state.ApplyBaseDamage(BattleSide.Enemy, BattleState.DefaultEnemyBaseHp);
            return view;
        }

        private static Button FindButton(ResultModalView view, string name)
        {
            return view.transform.Find(ResultModalView.PanelName + "/" + name).GetComponent<Button>();
        }

        private static string ButtonLabel(ResultModalView view, string name)
        {
            return FindButton(view, name).transform.Find(ResultModalView.ButtonLabelName)
                .GetComponent<TMPro.TMP_Text>().text;
        }
    }
}
