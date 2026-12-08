using System;
using System.Collections.Generic;
using System.Reflection;
using DefenceGame.Core;
using UnityEngine;

namespace DefenceGame.Audio
{
    /// <summary>
    /// SoundLibrary 자동 채우기 규칙(에디터 도구가 쓴다). 런타임 재생에는 쓰이지 않는다.
    /// <list type="bullet">
    /// <item>빠진 cue 줄 추가: SoundCues 상수 중 목록에 없는 것만 기본 채널·반복으로 추가.</item>
    /// <item>음원 연결: 파일 이름이 cue 이름(또는 cue_번호)인 클립을 Clips가 빈 줄에 넣고,
    /// 점(.)이 있는 이름인데 줄이 없으면 새 줄을 만든다.</item>
    /// </list>
    /// </summary>
    internal static class SoundLibraryAuthoring
    {
        private const char Separator = '.';
        private const char VariantSeparator = '_';

        /// <summary>SoundCues에 상수로 정의된 cue 이름 전부.</summary>
        internal static IReadOnlyList<string> KnownCueIds()
        {
            var ids = new List<string>();
            foreach (FieldInfo field in typeof(SoundCues).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (field.IsLiteral && field.FieldType == typeof(string))
                {
                    ids.Add((string)field.GetRawConstantValue());
                }
            }

            return ids;
        }

        /// <summary>이름 앞부분으로 채널을 정한다(설계 §4.1).</summary>
        internal static SoundChannel DefaultChannel(string cueId)
        {
            string area = AreaOf(cueId);
            switch (area)
            {
                case "bgm":
                case "jingle":
                    return SoundChannel.Bgm;
                case "ui":
                    return SoundChannel.Ui;
                case "voice":
                    return SoundChannel.Voice;
                default:
                    return SoundChannel.Sfx;
            }
        }

        /// <summary>배경음악(bgm.)만 반복한다. 징글은 한 번.</summary>
        internal static bool DefaultLoop(string cueId)
        {
            return AreaOf(cueId) == "bgm";
        }

        internal static SoundEntry CreateDefault(string cueId)
        {
            return new SoundEntry(cueId, DefaultChannel(cueId), DefaultLoop(cueId));
        }

        /// <returns>새로 추가한 줄 수.</returns>
        internal static int AddMissing(SoundLibrary library, IEnumerable<string> cueIds)
        {
            int added = 0;
            foreach (string cueId in cueIds)
            {
                if (library.AddEntry(CreateDefault(cueId)))
                {
                    added++;
                }
            }

            return added;
        }

        /// <summary>
        /// 파일 이름 → cue 이름. <c>base.ally.hit</c>, <c>base.ally.hit_02</c> → <c>base.ally.hit</c>.
        /// 점이 없는 이름(<c>march</c>)은 cue가 아니므로 null.
        /// </summary>
        internal static string CueIdFromFileName(string fileName)
        {
            if (string.IsNullOrEmpty(fileName) || fileName.IndexOf(Separator) < 0)
            {
                return null;
            }

            string cueId = fileName;
            int variant = fileName.LastIndexOf(VariantSeparator);
            if (variant > 0 && variant < fileName.Length - 1 && IsDigits(fileName, variant + 1))
            {
                cueId = fileName.Substring(0, variant);
            }

            return IsValidCueId(cueId) ? cueId : null;
        }

        /// <summary>
        /// cue 이름 형식: 소문자·숫자·밑줄, 점으로 구분, 빈 칸 없음.
        /// Unity 복제 이름(<c>ability.use 1</c>)이나 대문자 이름은 cue가 아니다.
        /// </summary>
        internal static bool IsValidCueId(string cueId)
        {
            if (string.IsNullOrEmpty(cueId) || cueId[0] == Separator || cueId[cueId.Length - 1] == Separator)
            {
                return false;
            }

            char previous = '\0';
            foreach (char c in cueId)
            {
                bool allowed = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == VariantSeparator || c == Separator;
                if (!allowed || (c == Separator && previous == Separator))
                {
                    return false;
                }

                previous = c;
            }

            return true;
        }

        /// <summary>점이 있어 cue처럼 보이지만 형식이 틀린 파일 이름인지(사용자에게 알릴 대상).</summary>
        internal static bool LooksLikeBrokenCueName(string fileName)
        {
            return !string.IsNullOrEmpty(fileName)
                && fileName.IndexOf(Separator) >= 0
                && CueIdFromFileName(fileName) == null;
        }

        /// <summary>
        /// 지금 있는 음원 파일 기준으로 목록을 맞춘다.
        /// <list type="number">
        /// <item>모든 줄에서 삭제된 클립을 뺀다.</item>
        /// <item>비어 있는 줄, 또는 모든 클립이 이름 규칙으로 붙은 줄은 지금 파일 목록으로 다시 맞춘다(새 번호 추가).</item>
        /// <item>직접 붙인 클립(이름 규칙과 다른 클립)이 있는 줄은 덮어쓰지 않는다.</item>
        /// <item>목록에 없는 cue 이름의 파일은 줄을 새로 만든다.</item>
        /// </list>
        /// 음원이 하나도 남지 않은 줄은 지우지 않는다(소리만 나지 않음).
        /// </summary>
        internal static ClipSyncResult SyncClips(SoundLibrary library, IEnumerable<AudioClip> clips)
        {
            var clipList = new List<AudioClip>(clips);
            SortedDictionary<string, List<AudioClip>> byCue = GroupByCue(clipList);
            var result = new ClipSyncResult();
            foreach (AudioClip clip in clipList)
            {
                if (clip != null && LooksLikeBrokenCueName(clip.name))
                {
                    result.IgnoredNames.Add(clip.name);
                }
            }

            foreach (SoundEntry entry in library.Entries)
            {
                if (entry == null || string.IsNullOrEmpty(entry.CueId))
                {
                    continue;
                }

                result.RemovedMissing += entry.RemoveMissingClips();
                if (!entry.HasClips || FollowsNamingRule(entry))
                {
                    AudioClip[] current = byCue.TryGetValue(entry.CueId, out List<AudioClip> group)
                        ? group.ToArray()
                        : Array.Empty<AudioClip>();
                    if (!SameClips(entry.Clips, current))
                    {
                        entry.SetClips(current);
                        result.Updated++;
                    }
                }
            }

            foreach (KeyValuePair<string, List<AudioClip>> pair in byCue)
            {
                SoundEntry created = CreateDefault(pair.Key);
                if (library.AddEntry(created))
                {
                    created.SetClips(pair.Value.ToArray());
                    result.Created++;
                }
            }

            foreach (SoundEntry entry in library.Entries)
            {
                if (entry != null && !entry.HasClips)
                {
                    result.Silent++;
                }
            }

            return result;
        }

        private static bool FollowsNamingRule(SoundEntry entry)
        {
            foreach (AudioClip clip in entry.Clips)
            {
                if (clip != null && CueIdFromFileName(clip.name) != entry.CueId)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool SameClips(IReadOnlyList<AudioClip> a, AudioClip[] b)
        {
            if (a.Count != b.Length)
            {
                return false;
            }

            for (int i = 0; i < b.Length; i++)
            {
                if (a[i] != b[i])
                {
                    return false;
                }
            }

            return true;
        }

        private static SortedDictionary<string, List<AudioClip>> GroupByCue(IEnumerable<AudioClip> clips)
        {
            var byCue = new SortedDictionary<string, List<AudioClip>>(StringComparer.Ordinal);
            foreach (AudioClip clip in clips)
            {
                string cueId = clip != null ? CueIdFromFileName(clip.name) : null;
                if (cueId == null)
                {
                    continue;
                }

                if (!byCue.TryGetValue(cueId, out List<AudioClip> group))
                {
                    group = new List<AudioClip>();
                    byCue.Add(cueId, group);
                }

                group.Add(clip);
            }

            foreach (List<AudioClip> group in byCue.Values)
            {
                group.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            }

            return byCue;
        }

        private static string AreaOf(string cueId)
        {
            if (string.IsNullOrEmpty(cueId))
            {
                return string.Empty;
            }

            int dot = cueId.IndexOf(Separator);
            return dot < 0 ? cueId : cueId.Substring(0, dot);
        }

        private static bool IsDigits(string text, int start)
        {
            for (int i = start; i < text.Length; i++)
            {
                if (!char.IsDigit(text[i]))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
