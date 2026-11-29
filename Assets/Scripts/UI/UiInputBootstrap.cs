using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace DefenceGame.UI
{
    /// <summary>
    /// uGUI 입력에 필요한 EventSystem을 보장한다.
    /// 프로젝트가 New Input System을 사용하므로 InputSystemUIInputModule을 붙인다.
    /// </summary>
    public static class UiInputBootstrap
    {
        public const string EventSystemName = "EventSystem";

        public static void Ensure()
        {
            if (EventSystem.current != null)
            {
                return;
            }

            var eventSystemObject = new GameObject(
                EventSystemName,
                typeof(EventSystem),
                typeof(InputSystemUIInputModule));

            var module = eventSystemObject.GetComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }
    }
}
