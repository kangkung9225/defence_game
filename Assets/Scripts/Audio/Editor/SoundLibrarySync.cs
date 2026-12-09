using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DefenceGame.Audio.Editor
{
    /// <summary>
    /// Assets/Audio 아래 음원 파일이 추가·삭제·이동되면 모든 SoundLibrary를 파일 기준으로 맞추고 저장한다.
    /// 규칙은 <see cref="SoundLibraryAuthoring.SyncClips"/>. 에디터 전용.
    /// </summary>
    public sealed class SoundLibrarySync : AssetPostprocessor
    {
        public const string AudioFolder = "Assets/Audio";

        private static readonly HashSet<string> AudioExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".wav", ".ogg", ".mp3", ".aif", ".aiff", ".flac",
        };

        private static bool _scheduled;

        public static IEnumerable<AudioClip> FindClips()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioFolder }))
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid));
                if (clip != null)
                {
                    yield return clip;
                }
            }
        }

        private static void OnPostprocessAllAssets(
            string[] imported, string[] deleted, string[] movedTo, string[] movedFrom)
        {
            if (_scheduled || !(AnyAudio(imported) || AnyAudio(deleted) || AnyAudio(movedTo) || AnyAudio(movedFrom)))
            {
                return;
            }

            // 가져오기가 끝난 뒤에 한 번만 실행한다(여러 파일을 한꺼번에 넣어도 1회).
            _scheduled = true;
            EditorApplication.delayCall += SyncAll;
        }

        private static void SyncAll()
        {
            _scheduled = false;
            List<AudioClip> clips = new List<AudioClip>(FindClips());
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(SoundLibrary)))
            {
                var library = AssetDatabase.LoadAssetAtPath<SoundLibrary>(AssetDatabase.GUIDToAssetPath(guid));
                if (library == null)
                {
                    continue;
                }

                ClipSyncResult result = SoundLibraryAuthoring.SyncClips(library, clips);
                if (result.Changed)
                {
                    EditorUtility.SetDirty(library);
                    AssetDatabase.SaveAssetIfDirty(library);
                }

                if (result.IgnoredNames.Count > 0)
                {
                    Debug.LogWarning($"[Audio] {library.name} 음원 자동 동기화: {result}", library);
                }
                else if (result.Changed)
                {
                    Debug.Log($"[Audio] {library.name} 음원 자동 동기화: {result}", library);
                }
            }
        }

        private static bool AnyAudio(string[] paths)
        {
            foreach (string path in paths)
            {
                if (path.StartsWith(AudioFolder + "/", StringComparison.Ordinal)
                    && AudioExtensions.Contains(Path.GetExtension(path)))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
