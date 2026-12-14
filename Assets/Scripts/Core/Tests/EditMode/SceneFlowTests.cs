using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class SceneFlowTests
    {
        [Test]
        public void HappyPath_LobbyToBattleToResultToLobby()
        {
            var flow = new SceneFlow();

            Assert.That(flow.TryGoTo(SceneFlowStep.Briefing), Is.True);
            Assert.That(flow.TryGoTo(SceneFlowStep.Intro), Is.True);
            Assert.That(flow.TryGoTo(SceneFlowStep.Battle), Is.True);
            Assert.That(flow.TryGoTo(SceneFlowStep.Result), Is.True);
            Assert.That(flow.TryGoTo(SceneFlowStep.Lobby), Is.True);

            Assert.That(flow.Current, Is.EqualTo(SceneFlowStep.Lobby));
        }

        [Test]
        public void Lobby_CanGoStraightToIntro_ForPrologueFirstRun()
        {
            var flow = new SceneFlow();

            Assert.That(flow.TryGoTo(SceneFlowStep.Intro), Is.True);
            Assert.That(flow.Current, Is.EqualTo(SceneFlowStep.Intro));
        }

        [Test]
        public void InvalidTransition_DoesNotChangeStateOrRaiseEvent()
        {
            var flow = new SceneFlow();
            int changes = 0;
            flow.Changed += (_, __) => changes++;

            Assert.That(flow.TryGoTo(SceneFlowStep.Result), Is.False);

            Assert.That(flow.Current, Is.EqualTo(SceneFlowStep.Lobby));
            Assert.That(changes, Is.EqualTo(0));
        }

        [Test]
        public void Result_CanGoToEndingThenLobby()
        {
            var flow = new SceneFlow();
            flow.TryGoTo(SceneFlowStep.Intro);
            flow.TryGoTo(SceneFlowStep.Battle);
            flow.TryGoTo(SceneFlowStep.Result);

            Assert.That(flow.TryGoTo(SceneFlowStep.Ending), Is.True);
            Assert.That(flow.TryGoTo(SceneFlowStep.Lobby), Is.True);
            Assert.That(flow.Current, Is.EqualTo(SceneFlowStep.Lobby));
        }

        [Test]
        public void Changed_ReportsPreviousAndNextOnce()
        {
            var flow = new SceneFlow();
            SceneFlowStep reportedFrom = SceneFlowStep.Lobby;
            SceneFlowStep reportedTo = SceneFlowStep.Lobby;
            int changes = 0;

            flow.Changed += (from, to) =>
            {
                reportedFrom = from;
                reportedTo = to;
                changes++;
            };

            flow.TryGoTo(SceneFlowStep.Briefing);
            flow.TryGoTo(SceneFlowStep.Result);

            Assert.That(changes, Is.EqualTo(1));
            Assert.That(reportedFrom, Is.EqualTo(SceneFlowStep.Lobby));
            Assert.That(reportedTo, Is.EqualTo(SceneFlowStep.Briefing));
        }

        [Test]
        public void Reset_ReturnsToLobbyWithoutEvent()
        {
            var flow = new SceneFlow();
            flow.TryGoTo(SceneFlowStep.Intro);
            flow.TryGoTo(SceneFlowStep.Battle);
            int changes = 0;
            flow.Changed += (_, __) => changes++;

            flow.Reset();

            Assert.That(flow.Current, Is.EqualTo(SceneFlowStep.Lobby));
            Assert.That(changes, Is.EqualTo(0));
        }

        [Test]
        public void Battle_CanGoToLobby_ForAbandon()
        {
            var flow = new SceneFlow();
            flow.TryGoTo(SceneFlowStep.Intro);
            flow.TryGoTo(SceneFlowStep.Battle);

            Assert.That(flow.TryGoTo(SceneFlowStep.Lobby), Is.True);
            Assert.That(flow.Current, Is.EqualTo(SceneFlowStep.Lobby));
            Assert.That(flow.RequestedLobbyTab, Is.EqualTo(LobbyTab.Frontline));
        }

        [Test]
        public void Result_CanGoToBattle_ForRetry()
        {
            var flow = new SceneFlow();
            flow.TryGoTo(SceneFlowStep.Intro);
            flow.TryGoTo(SceneFlowStep.Battle);
            flow.TryGoTo(SceneFlowStep.Result);

            Assert.That(flow.TryGoTo(SceneFlowStep.Battle), Is.True);
            Assert.That(flow.IsInBattle, Is.True);
        }

        [Test]
        public void Battle_CanGoToVictoryThenResult()
        {
            var flow = new SceneFlow();
            flow.TryGoTo(SceneFlowStep.Intro);
            flow.TryGoTo(SceneFlowStep.Battle);

            Assert.That(flow.TryGoTo(SceneFlowStep.Victory), Is.True);
            Assert.That(flow.Current, Is.EqualTo(SceneFlowStep.Victory));
            Assert.That(flow.TryGoTo(SceneFlowStep.Result), Is.True);
            Assert.That(flow.Current, Is.EqualTo(SceneFlowStep.Result));
        }

        [Test]
        public void Victory_CanOnlyBeEnteredFromBattle()
        {
            var flow = new SceneFlow();

            Assert.That(flow.TryGoTo(SceneFlowStep.Victory), Is.False);
            flow.TryGoTo(SceneFlowStep.Intro);
            Assert.That(flow.TryGoTo(SceneFlowStep.Victory), Is.False);

            flow.TryGoTo(SceneFlowStep.Battle);
            Assert.That(flow.TryGoTo(SceneFlowStep.Victory), Is.True);
        }

        [Test]
        public void Victory_CannotSkipResult()
        {
            var flow = new SceneFlow();
            flow.TryGoTo(SceneFlowStep.Intro);
            flow.TryGoTo(SceneFlowStep.Battle);
            flow.TryGoTo(SceneFlowStep.Victory);

            Assert.That(flow.TryGoTo(SceneFlowStep.Lobby), Is.False);
            Assert.That(flow.TryGoTo(SceneFlowStep.Battle), Is.False);
            Assert.That(flow.Current, Is.EqualTo(SceneFlowStep.Victory));
        }

        [Test]
        public void Intro_CannotSkipStraightToResult()
        {
            var flow = new SceneFlow();
            flow.TryGoTo(SceneFlowStep.Intro);

            Assert.That(flow.TryGoTo(SceneFlowStep.Result), Is.False);
        }

        [Test]
        public void TryGoToLobby_SetsRequestedTab()
        {
            var flow = new SceneFlow();
            flow.TryGoTo(SceneFlowStep.Intro);
            flow.TryGoTo(SceneFlowStep.Battle);
            flow.TryGoTo(SceneFlowStep.Result);

            Assert.That(flow.TryGoToLobby(LobbyTab.Sanctum), Is.True);
            Assert.That(flow.Current, Is.EqualTo(SceneFlowStep.Lobby));
            Assert.That(flow.RequestedLobbyTab, Is.EqualTo(LobbyTab.Sanctum));
        }

        [Test]
        public void TryGoToLobby_InvalidStep_KeepsTab()
        {
            var flow = new SceneFlow();
            flow.TryGoTo(SceneFlowStep.Intro);
            flow.TryGoTo(SceneFlowStep.Battle);
            flow.TryGoTo(SceneFlowStep.Result);
            flow.TryGoToLobby(LobbyTab.Records);

            Assert.That(flow.TryGoToLobby(LobbyTab.Squad), Is.False);
            Assert.That(flow.RequestedLobbyTab, Is.EqualTo(LobbyTab.Records));
        }

        [Test]
        public void TryGoTo_LobbyWithoutTab_ResetsToFrontline()
        {
            var flow = new SceneFlow();
            flow.TryGoTo(SceneFlowStep.Intro);
            flow.TryGoTo(SceneFlowStep.Battle);
            flow.TryGoTo(SceneFlowStep.Result);
            flow.TryGoToLobby(LobbyTab.Sanctum);

            flow.TryGoTo(SceneFlowStep.Intro);
            flow.TryGoTo(SceneFlowStep.Battle);
            flow.TryGoTo(SceneFlowStep.Result);
            flow.TryGoTo(SceneFlowStep.Lobby);

            Assert.That(flow.RequestedLobbyTab, Is.EqualTo(LobbyTab.Frontline));
        }

        [Test]
        public void Resume_SetsStepWithoutEvent()
        {
            var flow = new SceneFlow();
            int changes = 0;
            flow.Changed += (_, __) => changes++;

            flow.Resume(SceneFlowStep.Battle);

            Assert.That(flow.Current, Is.EqualTo(SceneFlowStep.Battle));
            Assert.That(changes, Is.EqualTo(0));
        }

        [Test]
        public void Title_CanGoToSignInOrLobby()
        {
            var flow = new SceneFlow();
            flow.Resume(SceneFlowStep.Title);

            Assert.That(flow.CanGoTo(SceneFlowStep.SignIn), Is.True);
            Assert.That(flow.CanGoTo(SceneFlowStep.Lobby), Is.True, "게스트는 표지에서 바로 로비로 갈 수 있어야 합니다.");
        }

        [Test]
        public void SignIn_CanGoToLobby()
        {
            var flow = new SceneFlow();
            flow.Resume(SceneFlowStep.Title);
            flow.TryGoTo(SceneFlowStep.SignIn);

            Assert.That(flow.TryGoTo(SceneFlowStep.Lobby), Is.True);
            Assert.That(flow.Current, Is.EqualTo(SceneFlowStep.Lobby));
        }

        [Test]
        public void SignIn_CannotEnterBattleDirectly()
        {
            var flow = new SceneFlow();
            flow.Resume(SceneFlowStep.Title);
            flow.TryGoTo(SceneFlowStep.SignIn);

            Assert.That(flow.TryGoTo(SceneFlowStep.Battle), Is.False);
        }

        [Test]
        public void Lobby_CanGoBackToTitle()
        {
            var flow = new SceneFlow();

            Assert.That(flow.TryGoTo(SceneFlowStep.Title), Is.True);
            Assert.That(flow.Current, Is.EqualTo(SceneFlowStep.Title));
        }
    }
}
