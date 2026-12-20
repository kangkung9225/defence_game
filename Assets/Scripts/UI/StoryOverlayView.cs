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
            StopStorySfx();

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

            StopStorySfx();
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

            StopStorySfx();
            _sound.Play(SoundCues.UiBack);
            CompleteScene();
        }

        /// <summary>Completed 이벤트를 발생시키지 않고 즉시 숨긴다.</summary>
        public void Hide()
        {
            StopStorySfx();
            UnregisterBack();
            if (_panel != null)
            {
                _panel.SetActive(false);
            }

            _scene = null;
            _index = 0;
            _completed = false;
            _lastBgmCueId = string.Empty;
        }

        private void StopStorySfx()
        {
            (_sound as IStoryAudioControl)?.StopCuePrefix("story.");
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
            StopStorySfx();
            _nextButton.interactable = false;
            _skipButton.interactable = false;
            UnregisterBack();
            _panel.SetActive(false);
            _scene = null;
            _lastBgmCueId = string.Empty;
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
                    ? MenuTheme.LoadStoryPortrait(slide.PortraitId)
                    : null;
                bool showPortrait = portrait != null;
                _portraitFrame.SetActive(showPortrait);
                if (showPortrait)
                {
                    _portraitImage.sprite = portrait;
                    Sprite rim = MenuTheme.FrameBrassSprite;
                    if (slide.PortraitId == "iris" || slide.PortraitId == "raul")
                        rim = MenuTheme.FrameCyanSprite;
                    else if (slide.PortraitId == "vera" || slide.PortraitId == "bruno" || slide.PortraitId == "apprentice")
                        rim = MenuTheme.FrameAmberSprite;
                    else if (slide.PortraitId == "high_priest")
                        rim = MenuTheme.BadgeCrimsonSprite;
                    if (_portraitRim != null)
                    {
                        MenuTheme.ApplySliced(_portraitRim,
                            slide.PortraitId == "high_priest" ? MenuTheme.FrameBrightBrassSprite : rim,
                            slide.PortraitId == "high_priest" ? new Color32(228, 100, 96, 255) : Color.white, 1.2f);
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

            // 전장 배경 이미지 + 수직 비네트 (배경 전환이 잘 보이도록 밝기 균형 조정)
            RectTransform bgRt = MainMenuWidgets.CreateRectBox(
                panelObject.transform, "StageBackdrop", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _background = bgRt.gameObject.AddComponent<FrontlinePanorama>();
            _background.UseVertexLeftFade = false;
            _background.Tint = new Color32(204, 212, 206, 175);
            _background.raycastTarget = false;
            _background.enabled = false;

            MenuTheme.AddRawTexture(panelObject.transform, "StoryVignette", MenuTheme.VerticalVignetteTexture,
                new Color(1f, 1f, 1f, 0.72f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // 화자 초상화 카드 (대화창 좌상단, 더 또렷하고 큰 220×294)
            RectTransform pFrame = MainMenuWidgets.CreateRectBox(
                panelObject.transform, "PortraitFrame",
                new Vector2(0.08f, 0.37f), new Vector2(0.08f, 0.37f),
                new Vector2(0f, 0f), new Vector2(220f, 294f), Color.white);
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

    /// <summary>
    /// 전투 중 흐름을 끊지 않고 상단 중앙에 짧게 표시하는 무전·전선 대사 토스트.
    /// 입력을 막지 않으며(blocksRaycasts = false), BossBanner(y=-122) 아래(y=-194)에 배치한다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BattleStoryToast : MonoBehaviour
    {
        private const float FadeInSeconds = 0.22f;
        private const float HoldSeconds = 4.2f;
        private const float FadeOutSeconds = 0.35f;

        private GameObject _root;
        private CanvasGroup _group;
        private GameObject _portraitBox;
        private Image _portrait;
        private Image _rim;
        private TMP_Text _speaker;
        private TMP_Text _body;
        private ISoundOut _sound = NullSoundOut.Instance;
        private float _timer;
        private bool _active;

        public void SetSoundOut(ISoundOut soundOut)
        {
            _sound = soundOut ?? NullSoundOut.Instance;
        }

        public void ShowSlide(StorySlide slide)
        {
            EnsureView();
            bool hasPortrait = false;
            if (!string.IsNullOrEmpty(slide.PortraitId))
            {
                Sprite sp = MenuTheme.LoadStoryPortrait(slide.PortraitId);
                if (sp != null)
                {
                    _portrait.sprite = sp;
                    hasPortrait = true;
                    Sprite rim = slide.PortraitId == "iris" || slide.PortraitId == "raul"
                        ? MenuTheme.FrameCyanSprite
                        : (slide.PortraitId == "vera" || slide.PortraitId == "bruno" || slide.PortraitId == "apprentice"
                            ? MenuTheme.FrameAmberSprite
                            : MenuTheme.FrameBrassSprite);
                    MenuTheme.ApplySliced(_rim, rim, Color.white, 1.4f);
                }
            }

            _portraitBox.SetActive(hasPortrait);
            _speaker.text = slide.IsNarration ? "전선 보고" : slide.Speaker;
            _body.text = slide.Text;
            float leftPad = hasPortrait ? 86f : 18f;
            _speaker.rectTransform.offsetMin = new Vector2(leftPad, 0f);
            _body.rectTransform.offsetMin = new Vector2(leftPad, 8f);

            _timer = 0f;
            _active = true;
            _group.alpha = 0f;
            _root.SetActive(true);
            transform.SetAsLastSibling();

            if (!string.IsNullOrEmpty(slide.SfxCueId))
            {
                _sound.Play(slide.SfxCueId);
            }
        }

        public void Clear()
        {
            _active = false;
            _timer = 0f;
            if (_root != null) _root.SetActive(false);
        }

        private void Update()
        {
            if (!_active) return;
            _timer += Time.unscaledDeltaTime;
            float total = FadeInSeconds + HoldSeconds + FadeOutSeconds;
            if (_timer >= total)
            {
                Clear();
                return;
            }

            if (_timer < FadeInSeconds)
                _group.alpha = Mathf.Clamp01(_timer / FadeInSeconds);
            else if (_timer > FadeInSeconds + HoldSeconds)
                _group.alpha = Mathf.Clamp01(1f - (_timer - FadeInSeconds - HoldSeconds) / FadeOutSeconds);
            else
                _group.alpha = 1f;
        }

        private void EnsureView()
        {
            if (_root != null) return;
            if (transform is RectTransform rt)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }

            RectTransform card = MainMenuWidgets.CreateRectBox(
                transform, "ToastCard", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-290f, -276f), new Vector2(290f, -194f), Color.white);
            MenuTheme.ApplySliced(card.GetComponent<Image>(), MenuTheme.DialogueBoxSprite, new Color(1f, 1f, 1f, 0.94f), 1.25f);
            card.GetComponent<Image>().raycastTarget = false;
            MenuTheme.AddShadow(card.GetComponent<Image>(), new Color32(4, 12, 10, 150), new Vector2(0f, -4f));

            _group = card.gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;

            RectTransform pBox = MainMenuWidgets.CreateRectBox(
                card, "PortraitBox", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(12f, -31f), new Vector2(74f, 31f), Color.white);
            MenuTheme.ApplySliced(pBox.GetComponent<Image>(), MenuTheme.SlotSprite, Color.white, 1.8f);
            pBox.GetComponent<Image>().raycastTarget = false;
            RectTransform pRt = MainMenuWidgets.CreateRectBox(
                pBox, "Img", new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f),
                Vector2.zero, Vector2.zero, Color.white);
            _portrait = pRt.GetComponent<Image>();
            _portrait.preserveAspect = true;
            _portrait.raycastTarget = false;
            _rim = MenuTheme.AddFrame(pBox, "Rim", MenuTheme.FrameBrassSprite, 1.8f);
            _portraitBox = pBox.gameObject;

            _speaker = MainMenuWidgets.CreateAnchoredText(
                card, "Speaker", 14f, new Vector2(0f, 0.66f), new Vector2(1f, 0.96f),
                new Vector2(86f, 0f), new Vector2(-16f, 0f), TextAlignmentOptions.MidlineLeft, MenuTheme.BrassBright, false);
            _speaker.fontStyle = FontStyles.Bold;

            _body = MainMenuWidgets.CreateAnchoredText(
                card, "Body", 14f, new Vector2(0f, 0.05f), new Vector2(1f, 0.68f),
                new Vector2(86f, 8f), new Vector2(-16f, 0f), TextAlignmentOptions.TopLeft, MenuTheme.IvoryText, true);

            _root = card.gameObject;
            _root.SetActive(false);
        }
    }

    /// <summary>
    /// 엔딩 직후 또는 전선 기록 · 연대기에서 재생하는 스크롤형 엔딩 크레딧 뷰.
    /// 자체 Canvas를 만들지 않으며 부모 계층 Canvas 안에 그려진다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CreditsOverlayView : MonoBehaviour
    {
        private const float BaseScrollSpeed = 62f;
        private const float FastScrollMultiplier = 2.5f;
        private const float EndHoldSeconds = 3.2f;
        private const int MoteCount = 22;

        private GameObject _root;
        private RectTransform _viewport;
        private RectTransform _roll;
        private RectTransform _progressFill;
        private Button _pauseBtn;
        private TMP_Text _pauseBtnLabel;
        private Button _restartBtn;
        private Button _fastBtn;
        private TMP_Text _fastBtnLabel;
        private Button _closeBtn;
        private ISoundOut _sound = NullSoundOut.Instance;
        private BackRouter _backRouter;
        private Func<bool> _backHandler;

        private RectTransform[] _motes;
        private Vector2[] _moteSpeeds;
        private float[] _motePhases;
        private Image[] _moteImages;

        private float _contentHeight;
        private float _scrollY;
        private float _endTimer;
        private bool _fastForward;
        private bool _paused;
        private bool _playing;

        private Texture2D _sideVignetteTex;
        private Texture2D _edgeFadeTopTex;
        private Texture2D _edgeFadeBottomTex;

        public event Action Completed;
        public bool IsShown => _root != null && _root.activeSelf;
        public bool IsPaused => _paused;

        public void SetSoundOut(ISoundOut soundOut)
        {
            _sound = soundOut ?? NullSoundOut.Instance;
        }

        public bool Show(BackRouter backRouter = null)
        {
            if (!isActiveAndEnabled) return false;
            EnsureView();
            UnregisterBack();

            _backRouter = backRouter;
            _backRouter?.Push(_backHandler);

            ResetRoll();
            _root.SetActive(true);
            transform.SetAsLastSibling();
            _sound.Play(SoundCues.BgmEndingWarm);
            return true;
        }

        public void Close()
        {
            if (!IsShown) return;
            _playing = false;
            _paused = false;
            _sound.Play(SoundCues.UiBack);
            UnregisterBack();
            _root.SetActive(false);
            Completed?.Invoke();
        }

        public void Hide()
        {
            _playing = false;
            _paused = false;
            UnregisterBack();
            if (_root != null) _root.SetActive(false);
        }

        private void ResetRoll()
        {
            float viewH = _viewport != null && _viewport.rect.height > 10f ? _viewport.rect.height : 840f;
            _scrollY = -viewH * 0.78f;
            _endTimer = 0f;
            _fastForward = false;
            _paused = false;
            _playing = true;
            UpdatePauseButtonUI();
            UpdateFastButtonLabel();
            UpdateProgressBar(viewH);
            if (_roll != null)
            {
                _roll.anchoredPosition = new Vector2(0f, _scrollY);
            }
        }

        private void OnDestroy()
        {
            UnregisterBack();
            _pauseBtn?.onClick.RemoveListener(TogglePause);
            _restartBtn?.onClick.RemoveListener(RestartRoll);
            _fastBtn?.onClick.RemoveListener(ToggleFast);
            _closeBtn?.onClick.RemoveListener(Close);
            if (_sideVignetteTex != null) Destroy(_sideVignetteTex);
            if (_edgeFadeTopTex != null) Destroy(_edgeFadeTopTex);
            if (_edgeFadeBottomTex != null) Destroy(_edgeFadeBottomTex);
        }

        private bool HandleBack()
        {
            if (!IsShown) return false;
            Close();
            return true;
        }

        private void UnregisterBack()
        {
            if (_backRouter != null)
            {
                if (_backHandler != null) _backRouter.Remove(_backHandler);
                _backRouter = null;
            }
        }

        private void TogglePause()
        {
            _sound.Play(SoundCues.UiClick);
            _paused = !_paused;
            UpdatePauseButtonUI();
        }

        private void RestartRoll()
        {
            _sound.Play(SoundCues.UiClick);
            ResetRoll();
        }

        private void ToggleFast()
        {
            _sound.Play(SoundCues.UiClick);
            _fastForward = !_fastForward;
            if (_paused)
            {
                _paused = false;
                UpdatePauseButtonUI();
            }
            UpdateFastButtonLabel();
        }

        private void UpdatePauseButtonUI()
        {
            if (_pauseBtnLabel != null)
            {
                _pauseBtnLabel.text = _paused ? "계속 재생" : "일시정지";
            }
            if (_pauseBtn != null)
            {
                MenuTheme.StyleSpriteButton(
                    _pauseBtn,
                    _paused ? MenuTheme.TabActiveSprite : MenuTheme.TabInactiveSprite,
                    _paused ? MenuTheme.BrassGlow : MenuTheme.BrassBright,
                    true, 1.15f);
            }
        }

        private void UpdateFastButtonLabel()
        {
            if (_fastBtnLabel != null)
            {
                _fastBtnLabel.text = _fastForward ? "1x 보통" : "2.5x 빠르게";
            }
        }

        private void UpdateProgressBar(float viewH)
        {
            if (_progressFill == null) return;
            float startY = -viewH * 0.78f;
            float endY = Mathf.Max(startY + 1f, _contentHeight - viewH * 0.54f);
            float t = Mathf.Clamp01((_scrollY - startY) / (endY - startY));
            _progressFill.anchorMax = new Vector2(t, 1f);
        }

        private void Update()
        {
            if (!IsShown) return;

            if (UnityEngine.InputSystem.Keyboard.current != null
                && UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                TogglePause();
            }

            TickAmbientMotes(Time.unscaledDeltaTime);

            if (!_playing || _paused || _roll == null) return;

            float viewH = _viewport != null && _viewport.rect.height > 10f ? _viewport.rect.height : 840f;
            float endY = Mathf.Max(0f, _contentHeight - viewH * 0.54f);
            if (_scrollY < endY)
            {
                float mult = _fastForward ? FastScrollMultiplier : 1f;
                _scrollY = Mathf.Min(endY, _scrollY + BaseScrollSpeed * mult * Time.unscaledDeltaTime);
                _roll.anchoredPosition = new Vector2(0f, _scrollY);
                UpdateProgressBar(viewH);
            }
            else
            {
                _endTimer += Time.unscaledDeltaTime;
                if (_endTimer >= EndHoldSeconds)
                {
                    _playing = false;
                    UnregisterBack();
                    _root.SetActive(false);
                    Completed?.Invoke();
                }
            }
        }

        private void TickAmbientMotes(float dt)
        {
            if (_motes == null) return;
            float time = Time.unscaledTime;
            float speedScale = _paused ? 0.25f : 1f;
            for (int i = 0; i < _motes.Length; i++)
            {
                RectTransform m = _motes[i];
                if (m == null) continue;
                Vector2 p = m.anchoredPosition;
                p.y += _moteSpeeds[i].y * speedScale * dt;
                p.x += Mathf.Sin(time * 0.7f + _motePhases[i]) * _moteSpeeds[i].x * dt;
                if (p.y > 560f)
                {
                    p.y = -560f;
                }
                m.anchoredPosition = p;
                float twinkle = 0.22f + 0.42f * (0.5f + 0.5f * Mathf.Sin(time * 1.4f + _motePhases[i] * 1.7f));
                Color c = _moteImages[i].color;
                c.a = twinkle;
                _moteImages[i].color = c;
            }
        }

        private void EnsureView()
        {
            if (_root != null) return;
            _backHandler = HandleBack;

            if (transform is RectTransform rt)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }

            var panelObj = new GameObject("CreditsPanel", typeof(RectTransform), typeof(Image));
            panelObj.transform.SetParent(transform, false);
            var panelRt = (RectTransform)panelObj.transform;
            panelRt.anchorMin = Vector2.zero;
            panelRt.anchorMax = Vector2.one;
            panelRt.offsetMin = Vector2.zero;
            panelRt.offsetMax = Vector2.zero;
            var backdrop = panelObj.GetComponent<Image>();
            backdrop.color = new Color32(4, 10, 9, 255);
            backdrop.raycastTarget = true;

            // 은은한 황동 철교 배경 (주변을 깊게 눌러 극장형 몰입감 확보)
            Texture2D bgTex = Resources.Load<Texture2D>("BattleMenus/Frontline/Stage05");
            if (bgTex != null)
            {
                RectTransform bgRt = MainMenuWidgets.CreateRectBox(
                    panelObj.transform, "BackdropArt", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var raw = bgRt.gameObject.AddComponent<RawImage>();
                raw.texture = bgTex;
                raw.color = new Color(0.76f, 0.84f, 0.80f, 0.14f);
                raw.raycastTarget = false;
            }

            // 좌·우 깊은 암부 비네트 + 중앙 은은한 앰비언트 글로우
            _sideVignetteTex = MakeHorizontalVignette("credits_side_vig");
            MenuTheme.AddRawTexture(panelObj.transform, "SideVignette", _sideVignetteTex,
                Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            MenuTheme.AddRawTexture(panelObj.transform, "AmbientGlow", MenuTheme.RadialGlowTexture,
                new Color(1f, 0.86f, 0.56f, 0.08f), new Vector2(0.18f, 0.16f), new Vector2(0.82f, 0.86f),
                Vector2.zero, Vector2.zero);

            // 부유하는 금빛 먼지 입자
            CreateAmbientMotes(panelObj.transform);

            // 극장형 상단·하단 레터박스 바
            RectTransform topBar = MainMenuWidgets.CreateRectBox(
                panelObj.transform, "TopLetterbox", new Vector2(0f, 0.925f), new Vector2(1f, 1f),
                Vector2.zero, Vector2.zero, new Color32(3, 8, 7, 232));
            topBar.GetComponent<Image>().raycastTarget = false;

            RectTransform botBar = MainMenuWidgets.CreateRectBox(
                panelObj.transform, "BottomLetterbox", new Vector2(0f, 0f), new Vector2(1f, 0.10f),
                Vector2.zero, Vector2.zero, new Color32(3, 8, 7, 240));
            botBar.GetComponent<Image>().raycastTarget = false;

            MenuTheme.AddGoldRule(panelObj.transform, "TopRule", new Vector2(0.05f, 0.925f), new Vector2(0.95f, 0.925f),
                Vector2.zero, new Vector2(0f, 1.5f), solid: true, color: new Color(MenuTheme.BrassBorder.r, MenuTheme.BrassBorder.g, MenuTheme.BrassBorder.b, 0.55f));

            // 하단 얇은 진행률 바
            RectTransform progBg = MainMenuWidgets.CreateRectBox(
                panelObj.transform, "ProgressBg", new Vector2(0.05f, 0.10f), new Vector2(0.95f, 0.10f),
                Vector2.zero, new Vector2(0f, 2f), new Color(MenuTheme.BrassBorder.r, MenuTheme.BrassBorder.g, MenuTheme.BrassBorder.b, 0.28f));
            progBg.GetComponent<Image>().raycastTarget = false;
            _progressFill = MainMenuWidgets.CreateRectBox(
                progBg, "Fill", Vector2.zero, new Vector2(0f, 1f),
                Vector2.zero, Vector2.zero, MenuTheme.BrassBright);
            _progressFill.GetComponent<Image>().raycastTarget = false;

            TMP_Text headerLabel = MainMenuWidgets.CreateAnchoredText(
                panelObj.transform, "HeaderLabel", 14f, new Vector2(0.05f, 0.93f), new Vector2(0.55f, 0.99f),
                Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft, MenuTheme.BrassBright, false);
            headerLabel.fontStyle = FontStyles.Bold;
            headerLabel.text = "ENDING CREDITS  ·  오늘도 평화로운 전쟁";

            TMP_Text headerRight = MainMenuWidgets.CreateAnchoredText(
                panelObj.transform, "HeaderSub", 12f, new Vector2(0.55f, 0.93f), new Vector2(0.95f, 0.99f),
                Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineRight, MenuTheme.SageMuted, false);
            headerRight.text = "크레타스 (KERTASMU)  ·  앱 개발 원정대";

            _viewport = MainMenuWidgets.CreateRectBox(
                panelObj.transform, "Viewport", new Vector2(0.05f, 0.102f), new Vector2(0.95f, 0.923f),
                Vector2.zero, Vector2.zero);
            _viewport.gameObject.AddComponent<RectMask2D>();

            _roll = MainMenuWidgets.CreateRectBox(
                _viewport, "Roll", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, Vector2.zero);
            _roll.pivot = new Vector2(0.5f, 1f);
            _roll.sizeDelta = new Vector2(1240f, 2200f);

            float y = 0f;
            AddCreditsTitleBlock(ref y);
            AddCreditsTeamSection(ref y);
            AddCreditsBrandSection(ref y);
            AddCreditsCastStrip(ref y);
            AddCreditsSection(ref y, "배경음악  ·  BGM (CC BY 4.0)",
                "Music by Kevin MacLeod (incompetech.com)\n\n" +
                "Village Consort  ·  Industrial Cinematic  ·  Iron Horse\n" +
                "Industrial Revolution  ·  Heartwarming\n\n" +
                "<size=14><color=#9FB2A7>Licensed under Creative Commons: By Attribution 4.0 License\n" +
                "http://creativecommons.org/licenses/by/4.0/</color></size>");
            AddCreditsSection(ref y, "효과음  ·  SFX",
                "Mixkit Sound Effects (mixkit.co)\n\n" +
                "전투 · 유닛 효과음 v2 (95종)  ·  스토리 효과음 (16종)\n" +
                "<size=14><color=#9FB2A7>Mixkit Sound Effects Free License</color></size>");
            AddCreditsSection(ref y, "글꼴  ·  TYPOGRAPHY",
                "나눔고딕 (NanumGothic)\n\n" +
                "<size=14><color=#9FB2A7>Copyright (c) 2010, NHN Corporation\n" +
                "SIL Open Font License, Version 1.1</color></size>");
            AddCreditsSection(ref y, "사용한 엔진",
                "Unity 6  ·  TextMeshPro  ·  Input System");
            AddCreditsClosingBlock(ref y);

            _contentHeight = y + 140f;
            _roll.sizeDelta = new Vector2(1240f, _contentHeight);

            // 스크롤 상·하단 부드러운 암부 페이드 (글자가 어둠 속에서 자연스럽게 등장/퇴장)
            _edgeFadeTopTex = MakeVerticalEdgeFade("credits_fade_top", topDark: true);
            MenuTheme.AddRawTexture(_viewport, "TopFade", _edgeFadeTopTex,
                Color.white, new Vector2(0f, 0.85f), Vector2.one, Vector2.zero, Vector2.zero);

            _edgeFadeBottomTex = MakeVerticalEdgeFade("credits_fade_bot", topDark: false);
            MenuTheme.AddRawTexture(_viewport, "BottomFade", _edgeFadeBottomTex,
                Color.white, Vector2.zero, new Vector2(1f, 0.15f), Vector2.zero, Vector2.zero);

            // 하단 컨트롤 바
            TMP_Text hint = MainMenuWidgets.CreateAnchoredText(
                panelObj.transform, "Hint", 13f, new Vector2(0.05f, 0.018f), new Vector2(0.46f, 0.084f),
                Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft, MenuTheme.SageMuted, false);
            hint.text = "SPACE 일시정지 / 재생  ·  ESC 닫기";

            _pauseBtn = MainMenuWidgets.CreateAnchoredButton(
                panelObj.transform, "PauseCreditsButton", "일시정지",
                new Vector2(1f, 0.022f), new Vector2(1f, 0.080f),
                new Vector2(-534f, 0f), new Vector2(-416f, 0f), 14f, Color.white, "Label");
            _pauseBtnLabel = _pauseBtn.GetComponentInChildren<TMP_Text>(true);
            _pauseBtn.onClick.AddListener(TogglePause);
            UpdatePauseButtonUI();

            _restartBtn = MainMenuWidgets.CreateAnchoredButton(
                panelObj.transform, "RestartCreditsButton", "처음부터",
                new Vector2(1f, 0.022f), new Vector2(1f, 0.080f),
                new Vector2(-404f, 0f), new Vector2(-296f, 0f), 14f, Color.white, "Label");
            MenuTheme.StyleSpriteButton(_restartBtn, MenuTheme.TabInactiveSprite, MenuTheme.IvoryText, true, 1.15f);
            _restartBtn.onClick.AddListener(RestartRoll);

            _fastBtn = MainMenuWidgets.CreateAnchoredButton(
                panelObj.transform, "FastForwardButton", "2.5x 빠르게",
                new Vector2(1f, 0.022f), new Vector2(1f, 0.080f),
                new Vector2(-284f, 0f), new Vector2(-162f, 0f), 14f, Color.white, "Label");
            MenuTheme.StyleSpriteButton(_fastBtn, MenuTheme.TabInactiveSprite, MenuTheme.BrassBright, true, 1.15f);
            _fastBtnLabel = _fastBtn.GetComponentInChildren<TMP_Text>(true);
            _fastBtn.onClick.AddListener(ToggleFast);

            _closeBtn = MainMenuWidgets.CreateAnchoredButton(
                panelObj.transform, "CloseCreditsButton", "닫기",
                new Vector2(1f, 0.022f), new Vector2(1f, 0.080f),
                new Vector2(-150f, 0f), new Vector2(-52f, 0f), 15f, Color.white, "Label");
            MenuTheme.StyleSkinButton(_closeBtn, "Honey", MenuTheme.HoneyInk, true, 1.15f);
            _closeBtn.onClick.AddListener(Close);

            _root = panelObj;
            _root.SetActive(false);
        }

        private void CreateAmbientMotes(Transform parent)
        {
            RectTransform layer = MainMenuWidgets.CreateRectBox(
                parent, "AmbientMotes", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _motes = new RectTransform[MoteCount];
            _moteSpeeds = new Vector2[MoteCount];
            _motePhases = new float[MoteCount];
            _moteImages = new Image[MoteCount];

            for (int i = 0; i < MoteCount; i++)
            {
                float seed = (i + 1) * 1.37f;
                float size = 2.5f + (i % 4) * 1.2f;
                float x = Mathf.Sin(seed * 3.1f) * 840f;
                float y = Mathf.Cos(seed * 2.3f) * 480f;
                RectTransform m = MainMenuWidgets.CreateRectBox(
                    layer, "Mote_" + i, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(x - size * 0.5f, y - size * 0.5f), new Vector2(x + size * 0.5f, y + size * 0.5f),
                    new Color(0.96f, 0.84f, 0.52f, 0.35f));
                m.localRotation = Quaternion.Euler(0f, 0f, 45f);
                Image img = m.GetComponent<Image>();
                img.raycastTarget = false;

                _motes[i] = m;
                _moteImages[i] = img;
                _moteSpeeds[i] = new Vector2(6f + (i % 5) * 2.5f, 10f + (i % 6) * 4.5f);
                _motePhases[i] = seed * 2.1f;
            }
        }

        private void AddCreditsTitleBlock(ref float y)
        {
            y += 54f;
            TMP_Text sub = CreateRollText(ref y, 28f, 14f, MenuTheme.BrassBright, FontStyles.Bold);
            sub.text = "OPTICAL SANCTUM  ·  THE ROAD TO BRASS BRIDGE";

            y += 10f;
            TMP_Text title = CreateRollText(ref y, 76f, 54f, Color.white, FontStyles.Bold);
            MenuTheme.SetGoldGradient(title);
            title.text = "오늘도 평화로운 전쟁";

            y += 8f;
            TMP_Text tagline = CreateRollText(ref y, 36f, 20f, MenuTheme.IvoryText, FontStyles.Normal);
            tagline.text = "황동 철교로 가는 길";

            y += 28f;
            AddOrnamentRule(ref y, 380f);
            y += 72f;
        }

        private void AddOrnamentRule(ref float y, float width)
        {
            RectTransform rule = MainMenuWidgets.CreateRectBox(
                _roll, "OrnRule_" + Mathf.RoundToInt(y), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-width * 0.5f, -y - 1.5f), new Vector2(width * 0.5f, -y),
                new Color(MenuTheme.BrassBright.r, MenuTheme.BrassBright.g, MenuTheme.BrassBright.b, 0.55f));
            rule.GetComponent<Image>().raycastTarget = false;

            RectTransform gem = MainMenuWidgets.CreateRectBox(
                _roll, "OrnGem_" + Mathf.RoundToInt(y), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-4.5f, -y - 5f), new Vector2(4.5f, -y + 4f), MenuTheme.BrassBright);
            gem.localRotation = Quaternion.Euler(0f, 0f, 45f);
            gem.GetComponent<Image>().raycastTarget = false;
            y += 10f;
        }

        private void AddCreditsBrandSection(ref float y)
        {
            AddOrnamentRule(ref y, 280f);
            y += 38f;

            TMP_Text label = CreateRollText(ref y, 28f, 14f, MenuTheme.BrassBright, FontStyles.Bold);
            label.text = "CREATED WITH";
            y += 14f;

            // 투명 다크 배경용 크레타스(KERTASMU) 공식 로고 + 은은한 후광
            RectTransform glow = MainMenuWidgets.CreateRectBox(
                _roll, "BrandGlow", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-340f, -y - 140f), new Vector2(340f, -y + 20f));
            var glowRaw = glow.gameObject.AddComponent<RawImage>();
            glowRaw.texture = MenuTheme.RadialGlowTexture;
            glowRaw.color = new Color(1f, 0.88f, 0.58f, 0.14f);
            glowRaw.raycastTarget = false;

            AddCretasLogo(ref y, 500f, 100f, "CretasLogoTop");
            y += 12f;

            TMP_Text studioLabel = CreateRollText(ref y, 30f, 16f, MenuTheme.IvoryText, FontStyles.Normal);
            studioLabel.text = "크레타스 (KERTASMU)  ·  앱 개발 원정대";
            y += 88f;
        }

        private void AddCretasLogo(ref float y, float width, float height, string objName)
        {
            Sprite logoSprite = Resources.Load<Sprite>("UI/cretas_logo_light");
            Texture2D logoTex = logoSprite == null ? Resources.Load<Texture2D>("UI/cretas_logo_light") : null;
            if (logoSprite == null && logoTex == null)
            {
                return;
            }

            RectTransform rt = MainMenuWidgets.CreateRectBox(
                _roll, objName, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-width * 0.5f, -y - height), new Vector2(width * 0.5f, -y));
            if (logoSprite != null)
            {
                Image img = rt.gameObject.AddComponent<Image>();
                img.sprite = logoSprite;
                img.preserveAspect = true;
                img.raycastTarget = false;
            }
            else
            {
                RawImage raw = rt.gameObject.AddComponent<RawImage>();
                raw.texture = logoTex;
                raw.raycastTarget = false;
                var fitter = rt.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fitter.aspectRatio = logoTex.width / (float)Mathf.Max(1, logoTex.height);
            }
            y += height;
        }

        private void AddCreditsTeamSection(ref float y)
        {
            // PROJECT LEAD · 총괄 (호걸이)
            TMP_Text leadHdr = CreateRollText(ref y, 30f, 15f, MenuTheme.BrassBright, FontStyles.Bold);
            leadHdr.text = "PROJECT LEAD  ·  총괄";
            y += 14f;

            const float leadW = 476f;
            const float leadH = 98f;
            RectTransform leadCard = MainMenuWidgets.CreateRectBox(
                _roll, "Member_kangkung9225", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-leadW * 0.5f, -y - leadH), new Vector2(leadW * 0.5f, -y), Color.white);
            MenuTheme.ApplySliced(leadCard.GetComponent<Image>(), MenuTheme.CardActiveSprite, new Color(1f, 1f, 1f, 0.96f), 1.15f);
            leadCard.GetComponent<Image>().raycastTarget = false;
            MenuTheme.AddShadow(leadCard.GetComponent<Image>(), new Color32(0, 0, 0, 150), new Vector2(0f, -6f));

            TMP_Text leadName = MainMenuWidgets.CreateAnchoredText(
                leadCard, "Name", 28f, new Vector2(0f, 0.42f), new Vector2(1f, 0.92f),
                Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, MenuTheme.IvoryText, false);
            leadName.fontStyle = FontStyles.Bold;
            leadName.text = "호걸이";

            TMP_Text leadHandle = MainMenuWidgets.CreateAnchoredText(
                leadCard, "Handle", 15f, new Vector2(0f, 0.12f), new Vector2(1f, 0.44f),
                Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, MenuTheme.BrassBright, false);
            leadHandle.text = "@kangkung9225";

            MenuTheme.AddFrame(leadCard, "Rim", MenuTheme.FrameBrightBrassSprite, 1.1f);
            y += leadH + 74f;

            // CO-DEVELOPERS · 게임 개발 공통 & 기여 (역할 구분 없이 3 + 2 중앙 정렬)
            TMP_Text devHdr = CreateRollText(ref y, 30f, 15f, MenuTheme.BrassBright, FontStyles.Bold);
            devHdr.text = "CO-DEVELOPERS  ·  게임 개발 공통 & 기여";
            y += 6f;

            TMP_Text devSub = CreateRollText(ref y, 28f, 15f, new Color32(204, 218, 210, 235), FontStyles.Normal);
            devSub.text = "함께 머리를 맞대고 기획·스토리·개발·피드백을 나누며 작품을 완성했습니다.";
            y += 22f;

            (string displayName, string handle)[] row1 =
            {
                ("자취2회차", "@mumyung3"),
                ("일도", "@beom205"),
                ("나만고양이없어", "@lazycat0813")
            };
            AddMemberRow(ref y, row1);

            y += 18f;
            (string displayName, string handle)[] row2 =
            {
                ("취업하고 싶은 청년", "@jjw4376"),
                ("으네", "@somacho1")
            };
            AddMemberRow(ref y, row2);

            y += 78f;
        }

        private void AddMemberRow(ref float y, (string displayName, string handle)[] entries)
        {
            const float cardW = 286f;
            const float cardH = 84f;
            const float gapX = 22f;
            float totalW = entries.Length * cardW + (entries.Length - 1) * gapX;
            float startX = -totalW * 0.5f;

            for (int i = 0; i < entries.Length; i++)
            {
                var m = entries[i];
                float left = startX + i * (cardW + gapX);
                RectTransform card = MainMenuWidgets.CreateRectBox(
                    _roll, "Member_" + m.handle.TrimStart('@'), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(left, -y - cardH), new Vector2(left + cardW, -y), Color.white);
                MenuTheme.ApplySliced(card.GetComponent<Image>(), MenuTheme.CardSprite, new Color(0.95f, 1f, 0.97f, 0.93f), 1.3f);
                card.GetComponent<Image>().raycastTarget = false;
                MenuTheme.AddShadow(card.GetComponent<Image>(), new Color32(0, 0, 0, 120), new Vector2(0f, -4f));

                TMP_Text nameTxt = MainMenuWidgets.CreateAnchoredText(
                    card, "Name", 20f, new Vector2(0f, 0.44f), new Vector2(1f, 0.90f),
                    new Vector2(12f, 0f), new Vector2(-12f, 0f), TextAlignmentOptions.Center, MenuTheme.IvoryText, false);
                nameTxt.fontStyle = FontStyles.Bold;
                nameTxt.text = m.displayName;

                TMP_Text handleTxt = MainMenuWidgets.CreateAnchoredText(
                    card, "Handle", 13f, new Vector2(0f, 0.12f), new Vector2(1f, 0.44f),
                    new Vector2(12f, 0f), new Vector2(-12f, 0f), TextAlignmentOptions.Center, MenuTheme.SageMuted, false);
                handleTxt.text = m.handle;

                MenuTheme.AddFrame(card, "Rim", MenuTheme.FrameHairlineSprite, 1.25f);
            }

            y += cardH;
        }

        private void AddCreditsSection(ref float y, string heading, string body)
        {
            TMP_Text h = CreateRollText(ref y, 34f, 18f, MenuTheme.BrassBright, FontStyles.Bold);
            h.text = heading;
            y += 10f;

            string[] lines = body.Split('\n');
            float hPx = Mathf.Max(46f, lines.Length * 29f + 14f);
            TMP_Text b = CreateRollText(ref y, hPx, 19f, MenuTheme.IvoryText, FontStyles.Normal);
            b.text = body;
            y += 68f;
        }

        private void AddCreditsCastStrip(ref float y)
        {
            AddOrnamentRule(ref y, 280f);
            y += 34f;

            TMP_Text h = CreateRollText(ref y, 34f, 19f, MenuTheme.BrassBright, FontStyles.Bold);
            h.text = "주요 등장인물";
            y += 20f;

            (string id, string name, string role)[] row1 =
            {
                ("iris", "이리스", "광휘 교단 · 조율관"),
                ("raul", "라울", "야전 성소 수호관"),
                ("vera", "베라", "증기 제국 포병 지휘관"),
                ("bruno", "브루노 9호", "철교 검문소 파수기")
            };
            AddPortraitRow(ref y, row1);

            y += 20f;
            (string id, string name, string role)[] row2 =
            {
                ("darae", "다래", "국경 마을의 아이"),
                ("darae_mom", "다래 엄마", "철교 관제실 정비공"),
                ("high_priest", "수석 사제", "광휘 교단 원로"),
                ("apprentice", "공방 견습공", "잿빛 공방 통신 담당"),
                ("villager", "협곡 주민", "포자 협곡 길안내인")
            };
            AddPortraitRow(ref y, row2);
            y += 78f;
        }

        private void AddPortraitRow(ref float y, (string id, string name, string role)[] entries)
        {
            const float cardW = 148f;
            const float cardH = 142f;
            const float gap = 22f;
            float totalW = entries.Length * cardW + (entries.Length - 1) * gap;
            float startX = -totalW * 0.5f;

            for (int i = 0; i < entries.Length; i++)
            {
                var e = entries[i];
                float cx = startX + i * (cardW + gap) + cardW * 0.5f;
                RectTransform frame = MainMenuWidgets.CreateRectBox(
                    _roll, "Cast_" + e.id, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(cx - 46f, -y - 92f), new Vector2(cx + 46f, -y), Color.white);
                MenuTheme.ApplySliced(frame.GetComponent<Image>(), MenuTheme.SlotSprite, Color.white, 1.8f);
                frame.GetComponent<Image>().raycastTarget = false;
                MenuTheme.AddShadow(frame.GetComponent<Image>(), new Color32(0, 0, 0, 120), new Vector2(0f, -4f));

                Sprite sp = MenuTheme.LoadStoryPortrait(e.id);
                if (sp != null)
                {
                    RectTransform pRt = MainMenuWidgets.CreateRectBox(
                        frame, "Img", new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f),
                        Vector2.zero, Vector2.zero, Color.white);
                    Image img = pRt.GetComponent<Image>();
                    img.sprite = sp;
                    img.preserveAspect = true;
                    img.raycastTarget = false;
                }
                Sprite rim = e.id == "iris" || e.id == "raul"
                    ? MenuTheme.FrameCyanSprite
                    : (e.id == "vera" || e.id == "bruno" || e.id == "apprentice"
                        ? MenuTheme.FrameAmberSprite
                        : MenuTheme.FrameBrassSprite);
                MenuTheme.AddFrame(frame, "Rim", rim, 1.7f);

                RectTransform nameRt = MainMenuWidgets.CreateRectBox(
                    _roll, "Name_" + e.id, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(cx - cardW * 0.5f, -y - cardH), new Vector2(cx + cardW * 0.5f, -y - 98f));
                TMP_Text nt = nameRt.gameObject.AddComponent<TextMeshProUGUI>();
                nt.font = UiFont.Korean;
                nt.fontSize = 13f;
                nt.alignment = TextAlignmentOptions.Top;
                nt.color = MenuTheme.IvoryText;
                nt.raycastTarget = false;
                nt.text = $"<b>{e.name}</b>\n<size=11><color=#9FB2A7>{e.role}</color></size>";
            }

            y += cardH;
        }

        private void AddCreditsClosingBlock(ref float y)
        {
            y += 18f;
            AddOrnamentRule(ref y, 320f);
            y += 38f;

            TMP_Text msg = CreateRollText(ref y, 48f, 22f, MenuTheme.IvoryText, FontStyles.Normal);
            msg.text = "황동 철교 너머, 평화로운 아침을 함께 열어 주셔서 감사합니다.";
            y += 22f;

            TMP_Text end = CreateRollText(ref y, 56f, 36f, Color.white, FontStyles.Bold);
            MenuTheme.SetGoldGradient(end);
            end.text = "— 감사합니다 —";
            y += 32f;

            AddCretasLogo(ref y, 310f, 62f, "CretasLogoBottom");
            y += 12f;

            TMP_Text copy = CreateRollText(ref y, 28f, 13f, MenuTheme.SageMuted, FontStyles.Normal);
            copy.text = "© 2026 크레타스 (KERTASMU)  ·  앱 개발 원정대";
            y += 54f;
        }

        private TMP_Text CreateRollText(ref float y, float height, float fontSize, Color color, FontStyles style)
        {
            RectTransform rt = MainMenuWidgets.CreateRectBox(
                _roll, "RollLine_" + Mathf.RoundToInt(y), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-580f, -y - height), new Vector2(580f, -y));
            TMP_Text text = rt.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = UiFont.Korean;
            text.fontSize = fontSize;
            text.color = color;
            text.fontStyle = style;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            y += height;
            return text;
        }

        private static Texture2D MakeHorizontalVignette(string name)
        {
            const int w = 128;
            const int h = 4;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var px = new Color32[w * h];
            for (int x = 0; x < w; x++)
            {
                float nx = (x / (float)(w - 1)) * 2f - 1f;
                float edge = Mathf.Clamp01((Mathf.Abs(nx) - 0.15f) / 0.85f);
                byte alpha = (byte)Mathf.RoundToInt(Mathf.SmoothStep(0f, 1f, edge) * 215f);
                var c = new Color32(3, 8, 7, alpha);
                for (int y = 0; y < h; y++) px[y * w + x] = c;
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }

        private static Texture2D MakeVerticalEdgeFade(string name, bool topDark)
        {
            const int w = 4;
            const int h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float t = y / (float)(h - 1);
                float strength = topDark ? t : (1f - t);
                byte alpha = (byte)Mathf.RoundToInt(strength * strength * 245f);
                var c = new Color32(4, 10, 9, alpha);
                for (int x = 0; x < w; x++) px[y * w + x] = c;
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }
    }
}
