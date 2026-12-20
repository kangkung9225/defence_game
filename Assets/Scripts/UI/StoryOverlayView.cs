using System;
using DefenceGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    /// <summary>
    /// 스토리(VN) 슬라이드 재생 오버레이 뷰.
    /// StoryScene을 받아 화자·대사·진행도를 순서대로 표시하고, 완료/건너뛰기 시 Completed 이벤트를 전달한다.
    /// 자체 Canvas를 만들지 않으며 부모 계층의 Canvas 안에 그려진다.
    /// 파일 이동·이름 변경은 반드시 Unity 에디터에서 수행한다(.meta 보호).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StoryOverlayView : MonoBehaviour
    {
        public const string PanelName = "Panel";
        public const string DialogueBoxName = "DialogueBox";
        public const string SpeakerName = "Speaker";
        public const string BodyName = "Body";
        public const string ProgressName = "Progress";
        public const string NextButtonName = "NextButton";
        public const string SkipButtonName = "SkipButton";
        public const string ButtonLabelName = "Label";

        public const string NextLabel = "다음";
        public const string FinishLabel = "마치기";
        public const string SkipLabel = "건너뛰기";

        private const string MissingCanvasWarning =
            "StoryOverlayView: 부모 계층에서 Canvas를 찾지 못했습니다. 화면이 보이지 않을 수 있습니다.";

        private static readonly Color BackdropColor = new Color32(10, 14, 18, 210);
        private static readonly Color BoxColor = new Color32(22, 34, 30, 245);
        private static readonly Color SpeakerColor = new Color32(240, 206, 120, 255);
        private static readonly Color BodyColor = new Color32(242, 246, 244, 255);
        private static readonly Color ProgressColor = new Color32(178, 196, 188, 255);
        private static readonly Color NextButtonColor = new Color32(52, 124, 86, 255);
        private static readonly Color SkipButtonColor = new Color32(64, 60, 52, 255);

        private GameObject _panel;
        private FrontlinePanorama _background;
        private GameObject _portraitFrame;
        private Image _portraitImage;
        private Image _portraitRim;
        private GameObject _speakerPlate;
        private TMP_Text _speakerText;
        private TMP_Text _bodyText;
        private TMP_Text _progressText;
        private Button _nextButton;
        private TMP_Text _nextButtonLabel;
        private Button _skipButton;
        private ISoundOut _sound = NullSoundOut.Instance;
        private string _lastBgmCueId = string.Empty;

        private StoryScene _scene;
        private BackRouter _backRouter;
        private Func<bool> _backHandler;
        private int _index;
        private bool _completed;

        public void SetSoundOut(ISoundOut soundOut)
        {
            _sound = soundOut ?? NullSoundOut.Instance;
        }

        /// <summary>장면 재생이 끝나거나 건너뛰기로 닫혔을 때 장면 id를 전달한다.</summary>
        public event Action<string> Completed;

        public bool IsShown => _panel != null && _panel.activeSelf;
        public string CurrentSceneId => _scene != null ? _scene.Id : string.Empty;
        public int CurrentIndex => _index;
        public string SpeakerDisplay => _speakerText != null ? _speakerText.text : string.Empty;
        public string BodyDisplay => _bodyText != null ? _bodyText.text : string.Empty;
        public string ProgressDisplay => _progressText != null ? _progressText.text : string.Empty;

        /// <summary>
        /// 스토리 장면을 첫 슬라이드부터 표시한다.
        /// 비활성 상태(!isActiveAndEnabled)이면 아무 것도 열지 않고 false를 반환한다.
        /// 이미 열려 있는 상태에서 다시 호출하면 의도적으로 이전 장면을 교체하며, 교체된 장면에는 Completed를 발생시키지 않는다.
        /// </summary>
        public bool Show(StoryScene scene, BackRouter backRouter = null)
        {
            if (scene == null)
            {
                throw new ArgumentNullException(nameof(scene));
            }

            if (!isActiveAndEnabled)
            {
                return false;
            }

            EnsureView();
            UnregisterBack();

            _scene = scene;
            _backRouter = backRouter;
            _index = 0;
            _completed = false;
            _lastBgmCueId = string.Empty;

            RenderCurrentSlide();
            _nextButton.interactable = true;
            _skipButton.interactable = true;
            _panel.SetActive(true);
            transform.SetAsLastSibling();

            _backRouter?.Push(_backHandler);
            return true;
        }

        /// <summary>다음 슬라이드로 넘어간다. 마지막 슬라이드였다면 장면을 마친다.</summary>
        public void Advance()
        {
            if (!IsShown || _scene == null || _completed)
            {
                return;
            }

            if (_index + 1 < _scene.Length)
            {
                _sound.Play(SoundCues.UiClick);
                _index++;
                RenderCurrentSlide();
                return;
            }

            _sound.Play(SoundCues.UiClick);
            CompleteScene();
        }

        /// <summary>남은 슬라이드를 건너뛰고 즉시 장면을 마친다.</summary>
        public void Skip()
        {
            if (!IsShown || _scene == null || _completed)
            {
                return;
            }

            _sound.Play(SoundCues.UiBack);
            CompleteScene();
        }

        /// <summary>Completed 이벤트를 발생시키지 않고 즉시 숨긴다.</summary>
        public void Hide()
        {
            UnregisterBack();
            if (_panel != null)
            {
                _panel.SetActive(false);
            }

            _scene = null;
            _index = 0;
            _completed = false;
        }

        private void Awake()
        {
            EnsureView();
        }

        private void OnDestroy()
        {
            UnregisterBack();
            _nextButton?.onClick.RemoveListener(Advance);
            _skipButton?.onClick.RemoveListener(Skip);
        }

        private bool HandleBack()
        {
            if (!IsShown)
            {
                return false;
            }

            Skip();
            return true;
        }

        private void CompleteScene()
        {
            _completed = true;
            string finishedId = _scene.Id;
            _nextButton.interactable = false;
            _skipButton.interactable = false;
            UnregisterBack();
            _panel.SetActive(false);
            _scene = null;
            Completed?.Invoke(finishedId);
        }

        private void UnregisterBack()
        {
            if (_backRouter != null)
            {
                if (_backHandler != null)
                {
                    _backRouter.Remove(_backHandler);
                }

                _backRouter = null;
            }
        }

        private void RenderCurrentSlide()
        {
            StorySlide slide = _scene.Slides[_index];
            bool hasSpeaker = !slide.IsNarration;
            if (_speakerPlate != null) _speakerPlate.SetActive(hasSpeaker);
            _speakerText.gameObject.SetActive(hasSpeaker);
            _speakerText.text = slide.Speaker;
            _bodyText.text = slide.Text;
            _progressText.text = $"{_index + 1} / {_scene.Length}";
            _nextButtonLabel.text = _index + 1 < _scene.Length ? NextLabel : FinishLabel;

            if (_background != null && !string.IsNullOrEmpty(slide.BackgroundId))
            {
                Texture2D bgTex = Resources.Load<Texture2D>("BattleMenus/Frontline/" + slide.BackgroundId);
                if (bgTex != null)
                {
                    _background.texture = bgTex;
                    _background.enabled = true;
                }
            }

            if (_portraitFrame != null && _portraitImage != null)
            {
                Sprite portrait = !string.IsNullOrEmpty(slide.PortraitId)
                    ? MenuTheme.LoadHeroPortrait(slide.PortraitId)
                    : null;
                bool showPortrait = portrait != null;
                _portraitFrame.SetActive(showPortrait);
                if (showPortrait)
                {
                    _portraitImage.sprite = portrait;
                    bool isOrder = slide.PortraitId == "iris" || slide.PortraitId == "raul";
                    if (_portraitRim != null)
                    {
                        MenuTheme.ApplySliced(_portraitRim,
                            isOrder ? MenuTheme.FrameCyanSprite : MenuTheme.FrameAmberSprite, Color.white, 1.2f);
                    }
                }
            }

            if (!string.IsNullOrEmpty(slide.BgmCueId) && slide.BgmCueId != _lastBgmCueId)
            {
                _lastBgmCueId = slide.BgmCueId;
                _sound.Play(slide.BgmCueId);
            }

            if (!string.IsNullOrEmpty(slide.SfxCueId))
            {
                _sound.Play(slide.SfxCueId);
            }
        }

        private void EnsureView()
        {
            if (_panel != null)
            {
                return;
            }

            // Push/Remove에 같은 인스턴스가 들어가도록 한 번만 만든다.
            _backHandler = HandleBack;

            if (GetComponentInParent<Canvas>(true) == null)
            {
                Debug.LogWarning(MissingCanvasWarning, this);
            }

            if (transform is RectTransform rootRect)
            {
                StretchFull(rootRect);
            }

            var panelObject = new GameObject(PanelName, typeof(RectTransform), typeof(Image));
            panelObject.transform.SetParent(transform, false);
            StretchFull((RectTransform)panelObject.transform);

            var backdrop = panelObject.GetComponent<Image>();
            backdrop.color = new Color32(7, 17, 15, 224);
            backdrop.raycastTarget = true;
            _panel = panelObject;

            // 전장 배경 이미지 + 수직 비네트 (대사 가독성을 유지하며 분위기 강화)
            RectTransform bgRt = MainMenuWidgets.CreateRectBox(
                panelObject.transform, "StageBackdrop", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _background = bgRt.gameObject.AddComponent<FrontlinePanorama>();
            _background.UseVertexLeftFade = false;
            _background.Tint = new Color32(150, 166, 158, 120);
            _background.raycastTarget = false;
            _background.enabled = false;

            MenuTheme.AddRawTexture(panelObject.transform, "StoryVignette", MenuTheme.VerticalVignetteTexture,
                new Color(1f, 1f, 1f, 0.85f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // 화자 영웅 초상화 카드 (대화창 좌상단)
            RectTransform pFrame = MainMenuWidgets.CreateRectBox(
                panelObject.transform, "PortraitFrame",
                new Vector2(0.08f, 0.365f), new Vector2(0.08f, 0.365f),
                new Vector2(0f, 0f), new Vector2(188f, 252f), Color.white);
            MenuTheme.ApplySliced(pFrame.GetComponent<Image>(), MenuTheme.SlotSprite, Color.white, 1.2f);
            pFrame.GetComponent<Image>().raycastTarget = false;
            MenuTheme.AddShadow(pFrame.GetComponent<Image>(), new Color32(4, 10, 8, 170), new Vector2(0f, -6f));

            RectTransform pImgRt = MainMenuWidgets.CreateRectBox(
                pFrame, "PortraitImage", new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.96f),
                Vector2.zero, Vector2.zero, Color.white);
            _portraitImage = pImgRt.GetComponent<Image>();
            _portraitImage.preserveAspect = true;
            _portraitImage.raycastTarget = false;
            _portraitRim = MenuTheme.AddFrame(pFrame, "Rim", MenuTheme.FrameCyanSprite, 1.2f);
            _portraitFrame = pFrame.gameObject;
            _portraitFrame.SetActive(false);

            var boxObject = new GameObject(DialogueBoxName, typeof(RectTransform), typeof(Image));
            boxObject.transform.SetParent(panelObject.transform, false);
            var boxRect = (RectTransform)boxObject.transform;
            boxRect.anchorMin = new Vector2(0.08f, 0.06f);
            boxRect.anchorMax = new Vector2(0.92f, 0.36f);
            boxRect.offsetMin = Vector2.zero;
            boxRect.offsetMax = Vector2.zero;
            var boxImg = boxObject.GetComponent<Image>();
            MenuTheme.ApplySliced(boxImg, MenuTheme.DialogueBoxSprite, Color.white, 1.0f);
            MenuTheme.AddShadow(boxImg, new Color32(4, 12, 10, 175), new Vector2(0f, -8f));

            // 화자 네임플레이트 황동 배지 (장면 지문일 때 함께 숨김)
            RectTransform speakerPlate = MainMenuWidgets.CreateRectBox(
                boxObject.transform, "SpeakerPlate",
                new Vector2(0.032f, 0.72f), new Vector2(0.28f, 0.96f),
                Vector2.zero, Vector2.zero, Color.white);
            MenuTheme.ApplySliced(speakerPlate.GetComponent<Image>(), MenuTheme.BadgeGoldSprite, Color.white, 1.4f);
            speakerPlate.GetComponent<Image>().raycastTarget = false;
            _speakerPlate = speakerPlate.gameObject;

            _speakerText = CreateText(boxObject.transform, SpeakerName, 22f, MenuTheme.BrassBright,
                TextAlignmentOptions.Center, new Vector2(0.04f, 0.72f), new Vector2(0.272f, 0.96f));
            _speakerText.fontStyle = FontStyles.Bold;
            _speakerText.overflowMode = TextOverflowModes.Ellipsis;

            // 진행도 캡슐 배지
            RectTransform progPill = MainMenuWidgets.CreateRectBox(
                boxObject.transform, "ProgressPill",
                new Vector2(0.84f, 0.74f), new Vector2(0.965f, 0.94f),
                Vector2.zero, Vector2.zero, Color.white);
            MenuTheme.ApplySliced(progPill.GetComponent<Image>(), MenuTheme.SlotSprite, Color.white, 1.7f);
            progPill.GetComponent<Image>().raycastTarget = false;

            _progressText = CreateText(boxObject.transform, ProgressName, 16f, MenuTheme.SageMuted,
                TextAlignmentOptions.Center, new Vector2(0.84f, 0.74f), new Vector2(0.965f, 0.94f));
            _progressText.fontStyle = FontStyles.Bold;

            MenuTheme.AddGoldRule(boxObject.transform, "Divider",
                new Vector2(0.035f, 0.695f), new Vector2(0.965f, 0.695f),
                Vector2.zero, new Vector2(0f, 1.5f), solid: true,
                color: new Color(MenuTheme.BrassBorder.r, MenuTheme.BrassBorder.g, MenuTheme.BrassBorder.b, 0.42f));

            _bodyText = CreateText(boxObject.transform, BodyName, 22f, MenuTheme.IvoryText,
                TextAlignmentOptions.TopLeft, new Vector2(0.04f, 0.25f), new Vector2(0.96f, 0.66f));
            _bodyText.textWrappingMode = TextWrappingModes.Normal;
            _bodyText.enableAutoSizing = true;
            _bodyText.fontSizeMin = 16f;
            _bodyText.fontSizeMax = 23f;
            _bodyText.overflowMode = TextOverflowModes.Truncate;

            _skipButton = CreateButton(boxObject.transform, SkipButtonName, SkipLabel, Color.white,
                new Vector2(0.63f, 0.055f), new Vector2(0.785f, 0.235f), out TMP_Text skipLabel);
            MenuTheme.StyleSpriteButton(_skipButton, MenuTheme.DarkButtonSprite, MenuTheme.SageMuted, true, 1.25f);
            skipLabel.fontSize = 18f;

            _nextButton = CreateButton(boxObject.transform, NextButtonName, NextLabel, Color.white,
                new Vector2(0.80f, 0.055f), new Vector2(0.965f, 0.235f), out _nextButtonLabel);
            MenuTheme.StyleSkinButton(_nextButton, "Honey", MenuTheme.HoneyInk, true, 1.1f);
            _nextButtonLabel.fontSize = 19f;

            _nextButton.onClick.AddListener(Advance);
            _skipButton.onClick.AddListener(Skip);
            _panel.SetActive(false);
        }

        private static TMP_Text CreateText(
            Transform parent,
            string name,
            float fontSize,
            Color color,
            TextAlignmentOptions alignment,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            obj.transform.SetParent(parent, false);
            var rect = (RectTransform)obj.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var text = obj.GetComponent<TextMeshProUGUI>();
            text.font = UiFont.Korean;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.text = string.Empty;
            return text;
        }

        private static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            out TMP_Text labelText)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            var rect = (RectTransform)obj.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            obj.GetComponent<Image>().color = color;

            labelText = CreateText(obj.transform, ButtonLabelName, 20f, Color.white,
                TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
            labelText.text = label;
            return obj.GetComponent<Button>();
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
