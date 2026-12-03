using System;
using UnityEditor;
using UnityEngine;

namespace DefenceGame.Audio.Editor
{
    /// <summary>
    /// SoundLibrary 인스펙터에 자동 채우기 버튼을 단다. 에디터 전용.
    /// 버튼을 누르면 바로 저장한다. Undo(Cmd+Z)로 되돌린 뒤에는 Cmd+S로 저장한다.
    /// 음원 동기화는 파일이 바뀔 때 자동으로도 돈다(SoundLibrarySync).
    /// </summary>
    [CustomEditor(typeof(SoundLibrary))]
    public sealed class SoundLibraryEditor : UnityEditor.Editor
    {
        private string _lastResult;
        private MessageType _lastType = MessageType.Info;

        public override void OnInspectorGUI()
        {
            EditorGUILayout.LabelField("자동 채우기", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "① SoundCues에 있는 cue 중 목록에 없는 것을 줄로 추가합니다.\n" +
                $"② {SoundLibrarySync.AudioFolder} 아래 음원 기준으로 맞춥니다. 파일 이름이 cue 이름인 음원" +
                "(예: base.ally.hit.wav, base.ally.hit_02.wav)을 연결하고, 삭제된 음원은 뺍니다. " +
                "직접 붙인 음원은 덮어쓰지 않습니다. 음원 파일이 바뀌면 자동으로도 실행됩니다.",
                MessageType.None);

            var library = (SoundLibrary)target;
            Action pending = null;
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("① 빠진 cue 줄 채우기"))
                {
                    pending = () =>
                    {
                        Undo.RecordObject(library, "빠진 cue 줄 채우기");
                        int added = SoundLibraryAuthoring.AddMissing(library, SoundLibraryAuthoring.KnownCueIds());
                        Finish(library, $"줄 {added}개를 추가했습니다.", MessageType.Info);
                    };
                }

                if (GUILayout.Button("② 음원 동기화"))
                {
                    pending = () =>
                    {
                        Undo.RecordObject(library, "음원 동기화");
                        ClipSyncResult result = SoundLibraryAuthoring.SyncClips(library, SoundLibrarySync.FindClips());
                        Finish(library, result.ToString(),
                            result.IgnoredNames.Count > 0 ? MessageType.Warning : MessageType.Info);
                    };
                }
            }

            if (pending != null)
            {
                // 인스펙터를 그리는 도중에 저장하면 GUI 짝이 어긋나므로, 그리기가 끝난 뒤 실행한다.
                EditorApplication.delayCall += () => pending();
            }

            if (!string.IsNullOrEmpty(_lastResult))
            {
                EditorGUILayout.HelpBox(_lastResult, _lastType);
            }

            EditorGUILayout.Space();
            DrawDefaultInspector();
        }

        private void Finish(SoundLibrary library, string message, MessageType type)
        {
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssetIfDirty(library);
            if (this != null)
            {
                serializedObject.Update();
                _lastResult = message + " 저장했습니다.";
                _lastType = type;
                Repaint();
            }
        }
    }
}
