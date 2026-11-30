using System.Collections;
using DefenceGame.Core;
using DefenceGame.Units;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DefenceGame.Tests.PlayMode
{
    public class BattleCameraControllerTests
    {
        [UnityTest]
        public IEnumerator FollowsAllyFront_AndFitsViewSpan()
        {
            var cameraObject = new GameObject("TestCamera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.aspect = 16f / 9f;
            cameraObject.transform.position = new Vector3(8.25f, 0f, -10f);

            var allyObject = new GameObject("Ally");
            allyObject.transform.position = new Vector3(20f, 0f, 0f);
            var ally = allyObject.AddComponent<TrainingDummy>();
            ally.Configure(100, BattleSide.Ally);

            var field = new Battlefield();
            field.Register(ally);

            var host = new GameObject("CameraController");
            var controller = host.AddComponent<BattleCameraController>();
            controller.Initialize(camera, BattleLayout.Default, field, null);

            float startX = camera.transform.position.x;

            yield return new WaitForSeconds(0.6f);

            Assert.That(startX, Is.EqualTo(8.25f).Within(0.01f), "초기에는 월드 왼쪽 끝을 보여야 합니다.");
            Assert.That(camera.transform.position.x, Is.GreaterThan(startX + 5f), "아군 전방을 따라가야 합니다.");
            Assert.That(camera.orthographicSize, Is.EqualTo(4.640625f).Within(0.01f), "화면 폭 16.5를 맞춰야 합니다.");
            Assert.That(camera.orthographic, Is.True);

            controller.SetMapFocus(1f);
            yield return null;
            Assert.That(camera.transform.position.x, Is.EqualTo(27.75f).Within(0.01f));
            controller.FollowFront();
            yield return new WaitForSeconds(0.6f);
            Assert.That(camera.transform.position.x, Is.InRange(21f, 25f));

            Object.Destroy(host);
            Object.Destroy(allyObject);
            Object.Destroy(cameraObject);
            yield return null;
        }
    }
}
