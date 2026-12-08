using UnityEditor;
using UnityEngine;

namespace DefenceGame.Audio.Editor
{
    /// <summary>
    /// 플레이 모드에서 AudioPlayer 인스펙터에 시험 재생 버튼을 띄운다. 에디터 전용이라 빌드에 들어가지 않는다.
    /// 전투 씬 연결(CompositionRoot) 없이도 소리를 들어 볼 수 있게 한다.
    /// </summary>
    [CustomEditor(typeof(AudioPlayer))]
    public sealed class AudioPlayerEditor : UnityEditor.Editor
    {
        private string _cueId = "ui.click";
        private string _fallbackCueId = string.Empty;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("시험 재생", EditorStyles.boldLabel);

            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("플레이 모드에서 사용할 수 있습니다.", MessageType.Info);
                return;
            }

            var player = (AudioPlayer)target;
            if (!player.IsInitialized)
            {
                EditorGUILayout.HelpBox("아직 Initialize 전입니다. 전투 씬에서는 CompositionRoot가 호출합니다.", MessageType.None);
                if (GUILayout.Button("Initialize"))
                {
                    player.Initialize();
                }

                return;
            }

            _cueId = EditorGUILayout.TextField("Cue Id", _cueId);
            _fallbackCueId = EditorGUILayout.TextField("Fallback (선택)", _fallbackCueId);
            string fallback = string.IsNullOrEmpty(_fallbackCueId) ? null : _fallbackCueId;

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Play"))
                {
                    player.Play(_cueId, fallback);
                }

                if (GUILayout.Button("Play Music"))
                {
                    player.PlayMusic(_cueId, fallback);
                }

                if (GUILayout.Button("Stop Music"))
                {
                    player.StopMusic();
                }
            }

            EditorGUILayout.LabelField("현재 BGM", player.CurrentMusicCueId ?? "(없음)");

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("볼륨 설정 (기기에 저장됨)", EditorStyles.boldLabel);
            var settings = player.Settings;
            bool muted = EditorGUILayout.Toggle("음소거", settings.Muted);
            if (muted != settings.Muted)
            {
                settings.SetMuted(muted);
            }

            float volume = EditorGUILayout.Slider("마스터 볼륨", settings.MasterVolume, 0f, 1f);
            if (!Mathf.Approximately(volume, settings.MasterVolume))
            {
                settings.SetMasterVolume(volume);
            }

            Repaint();
        }
    }
}
