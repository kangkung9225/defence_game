using System;
using System.Collections.Generic;
using DefenceGame.Core;
using UnityEngine;

namespace DefenceGame.Data
{
    /// <summary>
    /// 스토리 장면 JSON을 읽어 <see cref="StoryScene"/>으로 변환한다.
    /// 파일은 `Assets/Resources/Story/*.json`에 두고 런타임에는 Resources로 읽는다
    /// (Addressables 없이 빌드에 포함하려면 Resources 경로여야 한다).
    /// 파일 1개 = 장면 1개이며, id는 파일 안의 `id` 필드를 따른다.
    /// </summary>
    public sealed class StoryDatabase
    {
        public const string DefaultResourcePath = "Story";

        private readonly Dictionary<string, StoryScene> _scenes =
            new Dictionary<string, StoryScene>(StringComparer.Ordinal);

        private readonly List<string> _errors = new List<string>();

        /// <summary>로드된 장면. key는 장면 id.</summary>
        public IReadOnlyDictionary<string, StoryScene> Scenes => _scenes;

        /// <summary>무시된 파일과 이유. 콘텐츠 검수용.</summary>
        public IReadOnlyList<string> Errors => _errors;

        public int Count => _scenes.Count;

        public bool TryGet(string sceneId, out StoryScene scene)
        {
            if (string.IsNullOrEmpty(sceneId))
            {
                scene = null;
                return false;
            }

            return _scenes.TryGetValue(sceneId, out scene);
        }

        /// <summary>Resources 폴더에서 모든 장면 JSON을 읽는다. 없는 장면은 Errors에 남는다.</summary>
        public static StoryDatabase LoadAll(string resourcePath = DefaultResourcePath)
        {
            var database = new StoryDatabase();
            TextAsset[] assets = Resources.LoadAll<TextAsset>(resourcePath);
            if (assets == null || assets.Length == 0)
            {
                database._errors.Add("스토리 JSON을 찾지 못했습니다: Resources/" + resourcePath);
                return database;
            }

            for (int i = 0; i < assets.Length; i++)
            {
                TextAsset asset = assets[i];
                if (asset != null)
                {
                    database.AddJson(asset.name, asset.text);
                }
            }

            return database;
        }

        /// <summary>테스트·에디터용. JSON 문자열을 그대로 넣는다.</summary>
        public static StoryDatabase FromJson(params string[] jsonTexts)
        {
            var database = new StoryDatabase();
            if (jsonTexts == null)
            {
                return database;
            }

            for (int i = 0; i < jsonTexts.Length; i++)
            {
                database.AddJson("inline_" + i, jsonTexts[i]);
            }

            return database;
        }

        /// <summary>JSON 하나를 추가한다. 검증에 실패하면 false를 돌려주고 Errors에 남긴다.</summary>
        public bool AddJson(string sourceName, string json)
        {
            string source = string.IsNullOrEmpty(sourceName) ? "unknown" : sourceName;

            if (string.IsNullOrWhiteSpace(json))
            {
                _errors.Add(source + ": 파일이 비어 있습니다.");
                return false;
            }

            StorySceneDto dto;
            try
            {
                dto = JsonUtility.FromJson<StorySceneDto>(json);
            }
            catch (Exception exception)
            {
                _errors.Add(source + ": JSON 해석 실패 (" + exception.Message + ")");
                return false;
            }

            if (dto == null)
            {
                _errors.Add(source + ": JSON 해석 실패");
                return false;
            }

            if (!TryBuildScene(source, dto, out StoryScene scene, out string error))
            {
                _errors.Add(source + ": " + error);
                return false;
            }

            if (_scenes.ContainsKey(scene.Id))
            {
                _errors.Add(source + ": 장면 id가 중복입니다 (" + scene.Id + ")");
                return false;
            }

            _scenes.Add(scene.Id, scene);
            return true;
        }

        /// <summary>이미 만든 장면을 등록한다. 중복 id는 무시한다.</summary>
        public bool Add(StoryScene scene)
        {
            if (scene == null)
            {
                throw new ArgumentNullException(nameof(scene));
            }

            if (_scenes.ContainsKey(scene.Id))
            {
                _errors.Add("장면 id가 중복입니다 (" + scene.Id + ")");
                return false;
            }

            _scenes.Add(scene.Id, scene);
            return true;
        }

        private static bool TryBuildScene(
            string source,
            StorySceneDto dto,
            out StoryScene scene,
            out string error)
        {
            scene = null;
            error = null;

            if (string.IsNullOrWhiteSpace(dto.id))
            {
                error = "id가 없습니다.";
                return false;
            }

            if (dto.slides == null || dto.slides.Count == 0)
            {
                error = "slides가 비어 있습니다.";
                return false;
            }

            var slides = new List<StorySlide>(dto.slides.Count);
            for (int i = 0; i < dto.slides.Count; i++)
            {
                StorySlideDto slide = dto.slides[i];
                if (slide == null || string.IsNullOrWhiteSpace(slide.text))
                {
                    error = (i + 1) + "번째 슬라이드에 text가 없습니다.";
                    return false;
                }

                slides.Add(new StorySlide(
                    slide.speaker, slide.text, slide.portrait, slide.background, slide.sfx, slide.bgm));
            }

            try
            {
                scene = new StoryScene(dto.id, slides);
            }
            catch (ArgumentException exception)
            {
                error = exception.Message;
                return false;
            }

            return true;
        }
    }

    [Serializable]
    internal sealed class StorySceneDto
    {
        public string id;
        public List<StorySlideDto> slides;
    }

    [Serializable]
    internal sealed class StorySlideDto
    {
        public string speaker;
        public string text;
        public string portrait;
        public string background;
        public string sfx;
        public string bgm;
    }
}
