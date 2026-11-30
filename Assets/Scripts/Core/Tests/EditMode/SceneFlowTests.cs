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
    }
}
