using System.Collections;
using DefenceGame.Core;
using DefenceGame.Units;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DefenceGame.Tests.PlayMode
{
    public class DraftDirectorTests
    {
        [UnityTest]
        public IEnumerator OpensDraftOnTime_PausesAndResumesClock()
        {
            var host = new GameObject("DraftHost");
            var clockBehaviour = host.AddComponent<BattleClockBehaviour>();

            var options = new[]
            {
                new DraftOption("a", new StatModifiers(1.2f, 1f, 1f, 1f)),
                new DraftOption("b", new StatModifiers(1.3f, 1f, 1f, 1f)),
                new DraftOption("c", new StatModifiers(1.4f, 1f, 1f, 1f))
            };
            var service = new DraftService(options, new SystemRandom(seed: 3));

            var director = host.AddComponent<DraftDirector>();
            director.Initialize(service, clockBehaviour.Clock, new[] { 0.05f });

            yield return new WaitForSeconds(0.2f);

            Assert.That(director.IsOpen, Is.True, "드래프트 시간이 되면 열려야 합니다.");
            Assert.That(clockBehaviour.Clock.IsPaused, Is.True, "드래프트 중에는 전투가 멈춰야 합니다.");

            string pickedId = service.CurrentChoices[0].Id;
            Assert.That(director.Choose(pickedId), Is.True);

            Assert.That(clockBehaviour.Clock.IsPaused, Is.False, "선택이 끝나면 전투가 재개되어야 합니다.");
            Assert.That(service.IsPending, Is.False);

            Object.Destroy(host);
            yield return null;
        }
    }
}
