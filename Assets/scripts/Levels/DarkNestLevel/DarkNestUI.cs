using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Yanki.Levels.DarkNestLevel
{
    /// <summary>
    /// Minimalist Turkish UI and interactive Main Menu for YANKI: Prens Baykuşun Şatosu.
    /// Includes animated title screen over live sonar echoes, How To Play & Settings sub-panels,
    /// in-game HUD, pause menu, and end screen with best time tracking.
    /// </summary>
    public class DarkNestUI : MonoBehaviour
    {
        private DarkNestLevelController _controller;
        private Canvas _canvas;
        private Font _font;
        private Font _fontBold;
        private Font _fallbackFont;
        private Sprite _whiteSprite;
        private Sprite _cardFrameSprite;
        private Sprite _hudPlateSprite;
        private Sprite _btnNormalSprite;
        private Sprite _btnPrimarySprite;
        private Sprite _btnHighlightSprite;
        private Sprite _btnPressedSprite;
        private Sprite _barFrameSprite;
        private Sprite _barFillSprite;
        private Sprite _cornerSprite;
        private Sprite _heartFullSprite;
        private Sprite _heartEmptySprite;
        private Sprite _emblemSprite;
        private Sprite _diamondSprite;

        private GameObject _hudStatusCluster;
        private GameObject _hudRightCluster;
        private Image[] _heartIcons = new Image[0];
        private GameObject _heartsRow;
        private int _lastMaxHealth = -1;

        private GameObject _titlePanel;
        private GameObject _mainMenuGroup;
        private GameObject _levelSelectPanel;
        private GameObject _howToPlayPanel;
        private GameObject _settingsPanel;

        private Button[] _chapterButtons = new Button[4];
        private Outline[] _chapterOutlines = new Outline[4];
        private Text[] _chapterStatusTexts = new Text[4];
        private Text[] _chapterTitleTexts = new Text[4];
        private GameObject _hudPanel;
        private GameObject _keypadPanel;
        private GameObject _pausePanel;
        private GameObject _endPanel;

        private Text[] _keypadSlotTexts = new Text[4];
        private Text _keypadErrorText;
        private Text _interactPromptText;
        private GameObject _guideArrowGroup;
        private RectTransform _guideArrowRotator;
        private Text _guideArrowLabel;

        private Text _titleLogoText;
        private Outline _playBtnOutline;
        private Text _menuBestTimeText;
        private Text _menuMuteBtnText;
        private Text _sensValueText;
        private Slider _sensSlider;
        private Text _settingsBestTimeText;
        private Button _resetRecordBtn;

        private Image _damageFlashOverlay;
        private Image _fadeOverlay;
        private Text _objectiveText;
        private Text _treasureText;
        private Text _healthText;
        private Text _distText;
        private Text _threatAlertText;
        private Text _muteText;
        private Text _sprayLabelText;
        private GameObject _sprayBarBg;
        private Text _staminaLabelText;
        private GameObject _staminaBarBg;
        private Image _staminaBarFill;
        private Text _hintText;
        private Text _endTitleText;
        private Text _endStatsText;
        private Text _statusToast;
        private CanvasGroup _hintGroup;

        private Image _crosshairDot;
        private Image _shoutBarFill;
        private Image _burstBarFill;
        private Image _sprayBarFill;

        private GameObject _threatIndicatorGroup;
        private RectTransform _threatIndicatorRotator;
        private Text _threatIndicatorGlyph;
        private Text _threatIndicatorLabel;
        private Image _threatMeterFill;

        private float _hintAlpha = 1f;
        private float _damageFlash;
        private float _toastTimer;

        // Blue-Black Medieval Sonar Palette
        private static readonly Color AbyssBlack = new Color(0.012f, 0.024f, 0.050f, 1f);
        private static readonly Color ObsidianBg = new Color(0.028f, 0.058f, 0.115f, 0.94f);
        private static readonly Color MidnightSlate = new Color(0.045f, 0.105f, 0.200f, 0.95f);
        private static readonly Color RoyalBlue = new Color(0.075f, 0.195f, 0.365f, 0.98f);
        private static readonly Color SteelBlue = new Color(0.155f, 0.345f, 0.565f, 1f);
        private static readonly Color IceBlue = new Color(0.58f, 0.92f, 1.0f, 1f);
        private static readonly Color SonarBlue = new Color(0.18f, 0.60f, 1.0f, 0.96f);
        private static readonly Color SoftBlue = new Color(0.70f, 0.85f, 0.96f, 0.88f);
        private static readonly Color ThreatRed = new Color(0.96f, 0.25f, 0.24f, 1f);
        private static readonly Color GoldColor = new Color(0.96f, 0.80f, 0.32f, 1f);
        private static readonly Color SprayTeal = new Color(0.36f, 0.95f, 0.86f, 1f);
        private static readonly Color StaminaCyan = new Color(0.24f, 0.82f, 0.98f, 1f);
        private static readonly Color CardBg = new Color(0.024f, 0.055f, 0.115f, 0.95f);

        public void Initialize(DarkNestLevelController controller)
        {
            _controller = controller;
            EnsureEventSystem();

            _fallbackFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_fallbackFont == null) _fallbackFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            _font = Resources.Load<Font>("Fonts/MinecraftPixel-Regular") ?? _fallbackFont;
            _fontBold = Resources.Load<Font>("Fonts/MinecraftPixel-Bold") ?? _font;

            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            _whiteSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));
            BuildProceduralUiSprites();

            var canvasGo = new GameObject("DarkNestHUDCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            BuildOverlays(canvasGo.transform);
            BuildTitlePanel(canvasGo.transform, controller);
            BuildHudPanel(canvasGo.transform);
            BuildKeypadPanel(canvasGo.transform, controller);
            BuildPausePanel(canvasGo.transform, controller);
            BuildEndPanel(canvasGo.transform, controller);

            var fadeGo = CreatePanel(canvasGo.transform, "BlackFadeOverlay", new Color(0f, 0f, 0f, 0f));
            _fadeOverlay = fadeGo.GetComponent<Image>();
            _fadeOverlay.raycastTarget = false;

            RefreshMenuData();
        }

        private void EnsureEventSystem()
        {
            var es = FindAnyObjectByType<EventSystem>();
            if (es == null)
            {
                var esGo = new GameObject("EventSystem");
                es = esGo.AddComponent<EventSystem>();
                esGo.AddComponent<InputSystemUIInputModule>();
            }
            else if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                var old = es.GetComponent<StandaloneInputModule>();
                if (old != null) Destroy(old);
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private void BuildOverlays(Transform root)
        {
            var dmgGo = CreatePanel(root, "DamageOverlay", new Color(1f, 0.05f, 0.05f, 0f));
            _damageFlashOverlay = dmgGo.GetComponent<Image>();
            _damageFlashOverlay.raycastTarget = false;
        }

        private void BuildTitlePanel(Transform root, DarkNestLevelController controller)
        {
            _titlePanel = CreatePanel(root, "TitlePanel", new Color(0f, 0.01f, 0.03f, 0.16f));
            _titlePanel.GetComponent<Image>().raycastTarget = false;

            // Invisible full-screen click catcher behind buttons: clicking empty space emits a live sonar pulse
            var bgClickGo = CreatePanel(_titlePanel.transform, "EchoBackdropTrigger", new Color(0f, 0f, 0f, 0f));
            var bgBtn = bgClickGo.AddComponent<Button>();
            bgBtn.transition = Selectable.Transition.None;
            bgBtn.onClick.AddListener(controller.TriggerMenuEchoPulse);

            // Framed corner status badges (medieval blue-black plates)
            var bestBadge = CreateHudPlate(_titlePanel.transform, "BestTimeBadgeBg", new Vector2(0f, 1f), new Vector2(284, 44), new Vector2(34, -28));
            _menuBestTimeText = CreateText(bestBadge.transform, "BestTimeBadge", "EN İYİ SÜRE: --:--", 17, FontStyle.Bold, GoldColor, TextAnchor.MiddleCenter);
            SetRect(_menuBestTimeText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            AddTextShadow(_menuBestTimeText);

            var chapterBadgeBg = CreateHudPlate(_titlePanel.transform, "ChapterBadgeBg", new Vector2(1f, 1f), new Vector2(246, 44), new Vector2(-34, -28));
            var chapterBadge = CreateText(chapterBadgeBg.transform, "ChapterBadge", "4 BÖLÜMLÜ HİKÂYE", 15, FontStyle.Bold, IceBlue, TextAnchor.MiddleCenter);
            SetRect(chapterBadge.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            AddTextShadow(chapterBadge);

            var clickHint = CreateText(_titlePanel.transform, "EchoClickHint", "Boşluğa tıkla veya F'ye bas: Şatoda yankı yay", 16, FontStyle.Italic, new Color(0.62f, 0.88f, 1.0f, 0.72f), TextAnchor.LowerCenter);
            SetRect(clickHint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(640, 30), new Vector2(0, 26));
            AddTextShadow(clickHint);

            var verText = CreateText(_titlePanel.transform, "VersionText", "v1.0  ·  M: Ses", 15, FontStyle.Normal, new Color(0.52f, 0.76f, 0.96f, 0.65f), TextAnchor.LowerRight);
            SetRect(verText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(220, 28), new Vector2(-36, 26));

            // === Main Menu Center Group (hanging riveted medieval board inspired by bundle) ===
            _mainMenuGroup = CreatePanel(_titlePanel.transform, "MainMenuGroup", new Color(0f, 0f, 0f, 0f));
            _mainMenuGroup.GetComponent<Image>().raycastTarget = false;

            _titleLogoText = CreateText(_mainMenuGroup.transform, "TitleLogo", "YANKI", 104, FontStyle.Bold, IceBlue, TextAnchor.MiddleCenter);
            SetRect(_titleLogoText.rectTransform, new Vector2(0.5f, 0.855f), new Vector2(0.5f, 0.855f), new Vector2(760, 118), Vector2.zero);
            AddTextShadow(_titleLogoText, new Vector2(0f, -4f), new Color(0f, 0f, 0f, 0.85f));
            var logoOutline = _titleLogoText.gameObject.AddComponent<Outline>();
            logoOutline.effectColor = new Color(0.02f, 0.08f, 0.18f, 0.95f);
            logoOutline.effectDistance = new Vector2(2.5f, -2.5f);

            var accentLine = CreatePanel(_mainMenuGroup.transform, "AccentLine", new Color(0.36f, 0.86f, 1.0f, 0.78f));
            accentLine.GetComponent<Image>().raycastTarget = false;
            SetRect(accentLine.GetComponent<RectTransform>(), new Vector2(0.5f, 0.785f), new Vector2(0.5f, 0.785f), new Vector2(360, 2), Vector2.zero);

            var diamondGo = new GameObject("AccentDiamond");
            diamondGo.transform.SetParent(_mainMenuGroup.transform, false);
            var diamondImg = diamondGo.AddComponent<Image>();
            diamondImg.sprite = _diamondSprite;
            diamondImg.color = IceBlue;
            diamondImg.raycastTarget = false;
            SetRect(diamondImg.rectTransform, new Vector2(0.5f, 0.785f), new Vector2(0.5f, 0.785f), new Vector2(18, 18), Vector2.zero);

            var sub = CreateText(_mainMenuGroup.transform, "Subtitle", "PRENS BAYKUŞUN ŞATOSU", 23, FontStyle.Bold, GoldColor, TextAnchor.MiddleCenter);
            SetRect(sub.rectTransform, new Vector2(0.5f, 0.746f), new Vector2(0.5f, 0.746f), new Vector2(720, 36), Vector2.zero);
            AddTextShadow(sub, new Vector2(0f, -2f), new Color(0f, 0f, 0f, 0.88f));

            // Hanging blue-black medieval signboard with riveted corners & chain links
            var boardAnchor = new GameObject("MenuBoardRoot");
            boardAnchor.transform.SetParent(_mainMenuGroup.transform, false);
            var boardAnchorRt = boardAnchor.AddComponent<RectTransform>();
            SetRect(boardAnchorRt, new Vector2(0.5f, 0.275f), new Vector2(0.5f, 0.275f), new Vector2(348, 356), Vector2.zero);

            BuildHangingChains(boardAnchor.transform, 178f);

            var menuBoard = new GameObject("MenuBoard");
            menuBoard.transform.SetParent(boardAnchor.transform, false);
            var boardImg = menuBoard.AddComponent<Image>();
            boardImg.sprite = _cardFrameSprite;
            boardImg.type = Image.Type.Sliced;
            boardImg.color = new Color(1f, 1f, 1f, 0.92f);
            boardImg.raycastTarget = false;
            SetRect(boardImg.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Inner decorative rule inside the hanging board
            var boardTopRule = CreatePanel(menuBoard.transform, "TopRule", new Color(0.28f, 0.72f, 0.98f, 0.45f));
            boardTopRule.GetComponent<Image>().raycastTarget = false;
            SetRect(boardTopRule.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(260, 2), new Vector2(0, -24));

            var playBtn = CreateButton(menuBoard.transform, "PlayBtn", "▸ OYNA", new Vector2(276, 56), true);
            SetRect(playBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(276, 56), new Vector2(0, -42));
            _playBtnOutline = playBtn.GetComponent<Outline>();
            playBtn.onClick.AddListener(controller.StartLevel);

            var selectBtn = CreateButton(menuBoard.transform, "LevelSelectBtn", "BÖLÜM SEÇ", new Vector2(276, 48));
            SetRect(selectBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(276, 48), new Vector2(0, -108));
            selectBtn.onClick.AddListener(OpenLevelSelect);

            var howBtn = CreateButton(menuBoard.transform, "HowToPlayBtn", "NASIL OYNANIR", new Vector2(276, 46));
            SetRect(howBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(276, 46), new Vector2(0, -166));
            howBtn.onClick.AddListener(OpenHowToPlay);

            var settingsBtn = CreateButton(menuBoard.transform, "SettingsBtn", "AYARLAR", new Vector2(276, 46));
            SetRect(settingsBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(276, 46), new Vector2(0, -222));
            settingsBtn.onClick.AddListener(OpenSettings);

            var quitBtn = CreateButton(menuBoard.transform, "QuitBtn", "ÇIKIŞ", new Vector2(276, 44));
            SetRect(quitBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(276, 44), new Vector2(0, -278));
            quitBtn.onClick.AddListener(controller.QuitGame);

            // === Sub-panels ===
            BuildLevelSelectPanel(_titlePanel.transform, controller);
            BuildHowToPlayPanel(_titlePanel.transform);
            BuildSettingsPanel(_titlePanel.transform, controller);
        }

        private void BuildHowToPlayPanel(Transform root)
        {
            _howToPlayPanel = CreateCardPanel(root, "HowToPlayPanel", new Vector2(820, 640));
            _howToPlayPanel.SetActive(false);

            var header = CreateText(_howToPlayPanel.transform, "Header", "NASIL OYNANIR", 38, FontStyle.Bold, IceBlue, TextAnchor.MiddleCenter);
            SetRect(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(640, 56), new Vector2(0, -48));

            var divider = CreatePanel(_howToPlayPanel.transform, "Divider", new Color(0.35f, 0.86f, 1.0f, 0.45f));
            divider.GetComponent<Image>().raycastTarget = false;
            SetRect(divider.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(680, 2), new Vector2(0, -112));

            AddGuideRow(_howToPlayPanel.transform, "AMAÇ", "1: Orman · 2: Çan Kulesi · 3: Şato · 4: Okyanus parkurundan denize atla, balinadan kaçıp denizaltıya bin!", -130, GoldColor);
            AddGuideRow(_howToPlayPanel.transform, "HAREKET", "WASD : Yürü   ·   Shift : Koş   ·   Space : Zıpla   ·   Fare : Bakış", -202, IceBlue);
            AddGuideRow(_howToPlayPanel.transform, "YANKI", "F : İleri uzun yankı   ·   Q : 360° geniş yankı   ·   Adımlar küçük halka yayar", -268, IceBlue);
            AddGuideRow(_howToPlayPanel.transform, "TEHDİT", "Baykuş yaklaştıkça yaydığın mavi noktaların yerine kırmızı noktalar çıkar.", -334, ThreatRed);
            AddGuideRow(_howToPlayPanel.transform, "SPREY", "Sol Tık: Baykuş Savar Sprey — isabet edince 12 sn sonra rastgele bir yerde doğar.", -404, SprayTeal);
            AddGuideRow(_howToPlayPanel.transform, "KISAYOL", "M : Ses Aç / Kapa   ·   R : Hızlı Yeniden Başla   ·   Esc : Duraklat / Geri", -470, SoftBlue);

            var backBtn = CreateButton(_howToPlayPanel.transform, "BackBtn", "GERİ", new Vector2(220, 52));
            SetRect(backBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(220, 52), new Vector2(0, 44));
            backBtn.onClick.AddListener(CloseMenuSubpanels);
        }

        private void AddGuideRow(Transform parent, string label, string body, float yOffset, Color labelColor)
        {
            var lbl = CreateText(parent, $"Lbl_{label}", label, 18, FontStyle.Bold, labelColor, TextAnchor.UpperLeft);
            SetRect(lbl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(140, 38), new Vector2(56, yOffset));

            var txt = CreateText(parent, $"Txt_{label}", body, 19, FontStyle.Normal, SoftBlue, TextAnchor.UpperLeft);
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.lineSpacing = 1.25f;
            SetRect(txt.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(560, 56), new Vector2(204, yOffset));
        }

        private void BuildSettingsPanel(Transform root, DarkNestLevelController controller)
        {
            _settingsPanel = CreateCardPanel(root, "SettingsPanel", new Vector2(680, 500));
            _settingsPanel.SetActive(false);

            var header = CreateText(_settingsPanel.transform, "Header", "AYARLAR", 38, FontStyle.Bold, IceBlue, TextAnchor.MiddleCenter);
            SetRect(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(520, 56), new Vector2(0, -48));

            var divider = CreatePanel(_settingsPanel.transform, "Divider", new Color(0.35f, 0.86f, 1.0f, 0.45f));
            divider.GetComponent<Image>().raycastTarget = false;
            SetRect(divider.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(540, 2), new Vector2(0, -112));

            // Sound toggle row
            var audioLbl = CreateText(_settingsPanel.transform, "AudioLbl", "SES", 20, FontStyle.Bold, IceBlue, TextAnchor.MiddleLeft);
            SetRect(audioLbl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(220, 46), new Vector2(68, -150));

            var muteBtn = CreateButton(_settingsPanel.transform, "MuteToggleBtn", "AÇIK", new Vector2(200, 46));
            SetRect(muteBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(200, 46), new Vector2(-68, -150));
            _menuMuteBtnText = muteBtn.GetComponentInChildren<Text>();
            muteBtn.onClick.AddListener(controller.ToggleMute);

            // Mouse sensitivity slider row
            var sensLbl = CreateText(_settingsPanel.transform, "SensLbl", "FARE HASSASİYETİ", 20, FontStyle.Bold, IceBlue, TextAnchor.MiddleLeft);
            SetRect(sensLbl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(260, 36), new Vector2(68, -222));

            _sensValueText = CreateText(_settingsPanel.transform, "SensVal", "0.16", 20, FontStyle.Bold, GoldColor, TextAnchor.MiddleRight);
            SetRect(_sensValueText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(100, 36), new Vector2(-68, -222));

            _sensSlider = CreateSlider(_settingsPanel.transform, "SensSlider", 0.06f, 0.40f, controller.MouseSensitivity, new Vector2(544, 24));
            SetRect(_sensSlider.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(544, 28), new Vector2(0, -264));
            _sensSlider.onValueChanged.AddListener(val =>
            {
                controller.SetMouseSensitivity(val);
                if (_sensValueText != null) _sensValueText.text = val.ToString("F2");
            });

            // Best time record row
            _settingsBestTimeText = CreateText(_settingsPanel.transform, "SettingsBest", "EN İYİ SÜRE: --:--", 19, FontStyle.Normal, GoldColor, TextAnchor.MiddleLeft);
            SetRect(_settingsBestTimeText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(300, 42), new Vector2(68, -330));

            _resetRecordBtn = CreateButton(_settingsPanel.transform, "ResetBestBtn", "REKORU SIFIRLA", new Vector2(200, 42));
            SetRect(_resetRecordBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(200, 42), new Vector2(-68, -330));
            _resetRecordBtn.GetComponentInChildren<Text>().fontSize = 16;
            _resetRecordBtn.onClick.AddListener(controller.ResetBestTime);

            var backBtn = CreateButton(_settingsPanel.transform, "BackBtn", "GERİ", new Vector2(220, 52));
            SetRect(backBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(220, 52), new Vector2(0, 44));
            backBtn.onClick.AddListener(CloseMenuSubpanels);
        }

        private void BuildLevelSelectPanel(Transform root, DarkNestLevelController controller)
        {
            _levelSelectPanel = CreateCardPanel(root, "LevelSelectPanel", new Vector2(820, 580));
            _levelSelectPanel.SetActive(false);

            var header = CreateText(_levelSelectPanel.transform, "Header", "BÖLÜM SEÇ", 38, FontStyle.Bold, IceBlue, TextAnchor.MiddleCenter);
            SetRect(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(640, 56), new Vector2(0, -46));

            var sub = CreateText(_levelSelectPanel.transform, "Sub", "Kilitli bölümler oyunda ulaştıkça otomatik açılır", 17, FontStyle.Normal, SoftBlue, TextAnchor.MiddleCenter);
            SetRect(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(640, 28), new Vector2(0, -86));

            var divider = CreatePanel(_levelSelectPanel.transform, "Divider", new Color(0.35f, 0.86f, 1.0f, 0.45f));
            divider.GetComponent<Image>().raycastTarget = false;
            SetRect(divider.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(700, 2), new Vector2(0, -110));

            string[] names =
            {
                "BÖLÜM 1\nORMAN & KUYU",
                "BÖLÜM 2\nÇAN KULESİ",
                "BÖLÜM 3\nPRENS'İN ŞATOSU",
                "BÖLÜM 4\nOKYANUS & DENİZALTI"
            };

            for (int i = 0; i < 4; i++)
            {
                int ch = i + 1;
                int col = i % 2;
                int row = i / 2;
                float x = col == 0 ? -185f : 185f;
                float y = row == 0 ? -196f : -332f;

                var btn = CreateButton(_levelSelectPanel.transform, $"ChapterBtn_{ch}", "", new Vector2(330, 114), false);
                SetRect(btn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(330, 114), new Vector2(x, y));
                btn.onClick.AddListener(() => controller.StartUnlockedChapter(ch));

                _chapterButtons[i] = btn;
                _chapterOutlines[i] = btn.GetComponent<Outline>();

                var titleTxt = CreateText(btn.transform, "ChTitle", names[i], 20, FontStyle.Bold, IceBlue, TextAnchor.MiddleCenter);
                titleTxt.lineSpacing = 1.25f;
                SetRect(titleTxt.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f), new Vector2(300, 60), Vector2.zero);
                _chapterTitleTexts[i] = titleTxt;

                var statusTxt = CreateText(btn.transform, "ChStatus", "AÇIK", 15, FontStyle.Bold, SprayTeal, TextAnchor.MiddleCenter);
                SetRect(statusTxt.rectTransform, new Vector2(0.5f, 0.20f), new Vector2(0.5f, 0.20f), new Vector2(280, 26), Vector2.zero);
                _chapterStatusTexts[i] = statusTxt;
            }

            var backBtn = CreateButton(_levelSelectPanel.transform, "BackBtn", "GERİ", new Vector2(220, 52));
            SetRect(backBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(220, 52), new Vector2(0, 38));
            backBtn.onClick.AddListener(CloseMenuSubpanels);
        }

        private void OpenLevelSelect()
        {
            RefreshMenuData();
            _mainMenuGroup.SetActive(false);
            _howToPlayPanel.SetActive(false);
            _settingsPanel.SetActive(false);
            _levelSelectPanel.SetActive(true);
        }

        private void OpenHowToPlay()
        {
            _mainMenuGroup.SetActive(false);
            _levelSelectPanel.SetActive(false);
            _settingsPanel.SetActive(false);
            _howToPlayPanel.SetActive(true);
        }

        private void OpenSettings()
        {
            RefreshMenuData();
            _mainMenuGroup.SetActive(false);
            _levelSelectPanel.SetActive(false);
            _howToPlayPanel.SetActive(false);
            _settingsPanel.SetActive(true);
        }

        public void CloseMenuSubpanels()
        {
            if (_levelSelectPanel != null) _levelSelectPanel.SetActive(false);
            if (_howToPlayPanel != null) _howToPlayPanel.SetActive(false);
            if (_settingsPanel != null) _settingsPanel.SetActive(false);
            if (_mainMenuGroup != null) _mainMenuGroup.SetActive(true);
        }

        public void RefreshMenuData()
        {
            if (_controller == null) return;

            string bestStr = FormatTime(_controller.BestTime);
            if (_menuBestTimeText != null) _menuBestTimeText.text = $"EN İYİ SÜRE: {bestStr}";
            if (_settingsBestTimeText != null) _settingsBestTimeText.text = $"EN İYİ SÜRE: {bestStr}";
            if (_resetRecordBtn != null) _resetRecordBtn.interactable = _controller.BestTime >= 0f;

            if (_menuMuteBtnText != null)
            {
                _menuMuteBtnText.text = _controller.IsMuted ? "SESSİZ" : "AÇIK";
                _menuMuteBtnText.color = _controller.IsMuted ? ThreatRed : SprayTeal;
            }

            if (_sensSlider != null)
            {
                float s = _controller.MouseSensitivity;
                _sensSlider.SetValueWithoutNotify(s);
                if (_sensValueText != null) _sensValueText.text = s.ToString("F2");
            }

            // Refresh chapter lock/unlock states
            int unlocked = _controller.UnlockedChapter;
            for (int i = 0; i < 4; i++)
            {
                if (_chapterButtons[i] == null) continue;
                bool isOpen = (i + 1) <= unlocked;
                _chapterButtons[i].interactable = isOpen;

                var img = _chapterButtons[i].GetComponent<Image>();
                if (img != null)
                {
                    img.sprite = isOpen ? _btnPrimarySprite : _btnNormalSprite;
                    img.color = isOpen ? Color.white : new Color(0.55f, 0.60f, 0.68f, 0.68f);
                }

                if (_chapterOutlines[i] != null)
                    _chapterOutlines[i].effectColor = isOpen ? new Color(0.45f, 0.92f, 1.0f, 0.85f) : new Color(0.22f, 0.28f, 0.36f, 0.38f);

                if (_chapterTitleTexts[i] != null)
                    _chapterTitleTexts[i].color = isOpen ? IceBlue : new Color(0.42f, 0.45f, 0.50f, 0.75f);

                if (_chapterStatusTexts[i] != null)
                {
                    _chapterStatusTexts[i].text = isOpen ? "AÇIK  ·  OYNA" : "KİLİTLİ";
                    _chapterStatusTexts[i].color = isOpen ? SprayTeal : new Color(0.65f, 0.34f, 0.34f, 0.82f);
                }
            }
        }

        public void UpdateTitleAnimation()
        {
            float pulse = 0.88f + 0.12f * Mathf.Sin(Time.time * 1.9f);
            if (_titleLogoText != null)
            {
                _titleLogoText.color = new Color(IceBlue.r, IceBlue.g, IceBlue.b, pulse);
            }
            if (_playBtnOutline != null)
            {
                float op = 0.65f + 0.35f * Mathf.Sin(Time.time * 2.6f);
                _playBtnOutline.effectColor = new Color(0.48f, 0.96f, 1.0f, op);
            }
        }

        private void BuildHudPanel(Transform root)
        {
            _hudPanel = CreatePanel(root, "HudPanel", new Color(0f, 0f, 0f, 0f));
            _hudPanel.GetComponent<Image>().raycastTarget = false;

            // === Top-Left Medieval Status Cluster (compact emblem box + stacked objective, hearts, stamina, treasure) ===
            _hudStatusCluster = CreateHudPlate(_hudPanel.transform, "HudStatusCluster", new Vector2(0f, 1f), new Vector2(440, 130), new Vector2(24, -18));

            // Left framed crest box (mirrors bundle portrait box)
            var crestBox = new GameObject("EmblemFrame");
            crestBox.transform.SetParent(_hudStatusCluster.transform, false);
            var crestBoxImg = crestBox.AddComponent<Image>();
            crestBoxImg.sprite = _cardFrameSprite;
            crestBoxImg.type = Image.Type.Sliced;
            crestBoxImg.color = Color.white;
            crestBoxImg.raycastTarget = false;
            SetRect(crestBoxImg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(64, 64), new Vector2(14, 0));

            var emblemGo = new GameObject("EmblemIcon");
            emblemGo.transform.SetParent(crestBox.transform, false);
            var emblemImg = emblemGo.AddComponent<Image>();
            emblemImg.sprite = _emblemSprite;
            emblemImg.color = IceBlue;
            emblemImg.raycastTarget = false;
            SetRect(emblemImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(44, 44), Vector2.zero);

            // Right stacked status elements
            _objectiveText = CreateText(_hudStatusCluster.transform, "ObjText", "KISIM 1/3: F ile rakamları bul", 14, FontStyle.Bold, IceBlue, TextAnchor.UpperLeft);
            _objectiveText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _objectiveText.lineSpacing = 1.05f;
            SetRect(_objectiveText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(336, 34), new Vector2(90, -10));
            AddTextShadow(_objectiveText);

            _heartsRow = new GameObject("HeartsRow");
            _heartsRow.transform.SetParent(_hudStatusCluster.transform, false);
            var heartsRt = _heartsRow.AddComponent<RectTransform>();
            SetRect(heartsRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(180, 22), new Vector2(90, -48));

            // Keep _healthText alive as fallback hidden readout for compatibility
            _healthText = CreateText(_hudStatusCluster.transform, "HealthText", "", 1, FontStyle.Normal, Color.clear, TextAnchor.MiddleLeft);
            _healthText.gameObject.SetActive(false);

            _treasureText = CreateText(_hudStatusCluster.transform, "TreasureText", "HAZİNE: 0 / 5", 14, FontStyle.Bold, GoldColor, TextAnchor.MiddleLeft);
            _treasureText.horizontalOverflow = HorizontalWrapMode.Wrap;
            SetRect(_treasureText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(336, 20), new Vector2(90, -74));
            AddTextShadow(_treasureText);

            _staminaLabelText = CreateText(_hudStatusCluster.transform, "StaminaLabel", "STAMİNA", 11, FontStyle.Bold, StaminaCyan, TextAnchor.MiddleLeft);
            SetRect(_staminaLabelText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(170, 14), new Vector2(90, -96));
            _staminaBarFill = CreateBar(_hudStatusCluster.transform, "StaminaBar", new Vector2(0f, 1f), new Vector2(210, 10), new Vector2(195, -116), StaminaCyan);
            _staminaBarBg = _staminaBarFill.transform.parent.gameObject;
            _staminaLabelText.gameObject.SetActive(false);
            _staminaBarBg.SetActive(false);

            // === Top-Right Telemetry & Threat Plate ===
            _hudRightCluster = CreateHudPlate(_hudPanel.transform, "HudRightCluster", new Vector2(1f, 1f), new Vector2(290, 82), new Vector2(-28, -22));

            _distText = CreateText(_hudRightCluster.transform, "DistText", "DERİNLİK: --", 21, FontStyle.Bold, IceBlue, TextAnchor.MiddleRight);
            SetRect(_distText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(256, 30), new Vector2(-18, -14));
            AddTextShadow(_distText);

            _muteText = CreateText(_hudRightCluster.transform, "MuteText", "M: SES AÇIK", 14, FontStyle.Bold, new Color(0.54f, 0.78f, 0.96f, 0.80f), TextAnchor.MiddleRight);
            SetRect(_muteText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(220, 22), new Vector2(-18, -48));

            var threatPlate = new GameObject("ThreatAlertPlate");
            threatPlate.transform.SetParent(_hudPanel.transform, false);
            var threatPlateImg = threatPlate.AddComponent<Image>();
            threatPlateImg.sprite = _hudPlateSprite;
            threatPlateImg.type = Image.Type.Sliced;
            threatPlateImg.color = new Color(0.32f, 0.04f, 0.05f, 0.92f);
            threatPlateImg.raycastTarget = false;
            SetRect(threatPlateImg.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(290, 38), new Vector2(-28, -112));
            var threatOl = threatPlate.AddComponent<Outline>();
            threatOl.effectColor = new Color(0.96f, 0.25f, 0.24f, 0.85f);
            threatOl.effectDistance = new Vector2(1.5f, -1.5f);

            _threatAlertText = CreateText(threatPlate.transform, "ThreatAlert", "BAYKUŞ YAKLAŞIYOR!", 17, FontStyle.Bold, ThreatRed, TextAnchor.MiddleCenter);
            SetRect(_threatAlertText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            AddTextShadow(_threatAlertText);
            threatPlate.SetActive(false);

            // Center crosshair & shout bars
            var dotGo = new GameObject("CrosshairDot");
            dotGo.transform.SetParent(_hudPanel.transform, false);
            _crosshairDot = dotGo.AddComponent<Image>();
            _crosshairDot.color = IceBlue;
            _crosshairDot.raycastTarget = false;
            SetRect(_crosshairDot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(6, 6), Vector2.zero);

            _shoutBarFill = CreateBar(_hudPanel.transform, "ShoutReady", new Vector2(0.5f, 0.5f), new Vector2(52, 4), new Vector2(-30, -24), IceBlue);
            _burstBarFill = CreateBar(_hudPanel.transform, "BurstReady", new Vector2(0.5f, 0.5f), new Vector2(52, 4), new Vector2(30, -24), SonarBlue);

            // Bottom-right Spray charge bar (bevelled medieval frame)
            _sprayLabelText = CreateText(_hudPanel.transform, "SprayLbl", "SPREY (SOL TIK)", 14, FontStyle.Bold, SprayTeal, TextAnchor.LowerRight);
            SetRect(_sprayLabelText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(220, 22), new Vector2(-34, 56));
            AddTextShadow(_sprayLabelText);
            _sprayBarFill = CreateBar(_hudPanel.transform, "SprayBar", new Vector2(1f, 0f), new Vector2(196, 14), new Vector2(-34, 34), SprayTeal, new Vector2(1f, 0f));
            _sprayBarBg = _sprayBarFill.transform.parent.gameObject;

            // Center toast notification
            _statusToast = CreateText(_hudPanel.transform, "Toast", "", 26, FontStyle.Bold, SprayTeal, TextAnchor.MiddleCenter);
            SetRect(_statusToast.rectTransform, new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), new Vector2(720, 44), Vector2.zero);

            // Interact prompt near locked code gate
            _interactPromptText = CreateText(_hudPanel.transform, "InteractPrompt", "[E] ŞİFRE KONSOLUNU AÇ", 21, FontStyle.Bold, GoldColor, TextAnchor.MiddleCenter);
            SetRect(_interactPromptText.rectTransform, new Vector2(0.5f, 0.36f), new Vector2(0.5f, 0.36f), new Vector2(460, 40), Vector2.zero);
            _interactPromptText.gameObject.SetActive(false);

            // Directional guide arrow (top-center) when iron portcullis / exit opens
            _guideArrowGroup = CreatePanel(_hudPanel.transform, "GuideArrowGroup", new Color(0f, 0f, 0f, 0f));
            _guideArrowGroup.GetComponent<Image>().raycastTarget = false;
            SetRect(_guideArrowGroup.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(260, 124), new Vector2(0, -24));

            // Dark riveted plate behind the arrow so it stays readable over bright water and dark rock alike.
            var arrowPlate = CreateHudPlate(_guideArrowGroup.transform, "ArrowPlate", new Vector2(0.5f, 0.5f), new Vector2(256, 120), Vector2.zero);
            arrowPlate.GetComponent<Image>().raycastTarget = false;

            var arrowRotateGo = new GameObject("ArrowRotator");
            arrowRotateGo.transform.SetParent(_guideArrowGroup.transform, false);
            _guideArrowRotator = arrowRotateGo.AddComponent<RectTransform>();
            SetRect(_guideArrowRotator, new Vector2(0.5f, 0.66f), new Vector2(0.5f, 0.66f), new Vector2(64, 64), Vector2.zero);

            var arrowGlyph = CreateText(arrowRotateGo.transform, "ArrowGlyph", "▲", 54, FontStyle.Bold, new Color(0.55f, 1.0f, 0.95f, 1f), TextAnchor.MiddleCenter);
            arrowGlyph.font = _fallbackFont;
            SetRect(arrowGlyph.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(64, 64), Vector2.zero);

            _guideArrowLabel = CreateText(_guideArrowGroup.transform, "ArrowLabel", "KAPI · 10 m", 19, FontStyle.Bold, new Color(0.74f, 1.0f, 0.96f, 1f), TextAnchor.MiddleCenter);
            SetRect(_guideArrowLabel.rectTransform, new Vector2(0.5f, 0.13f), new Vector2(0.5f, 0.13f), new Vector2(252, 30), Vector2.zero);
            _guideArrowGroup.SetActive(false);

            // Directional threat indicator: a chevron orbiting the crosshair that points at the
            // owl/whale, plus a thin proximity meter. Replaces the old full-screen red wash.
            _threatIndicatorGroup = CreatePanel(_hudPanel.transform, "ThreatIndicator", new Color(0f, 0f, 0f, 0f));
            _threatIndicatorGroup.GetComponent<Image>().raycastTarget = false;
            SetRect(_threatIndicatorGroup.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(220, 220), Vector2.zero);

            var threatRotateGo = new GameObject("ThreatRotator");
            threatRotateGo.transform.SetParent(_threatIndicatorGroup.transform, false);
            _threatIndicatorRotator = threatRotateGo.AddComponent<RectTransform>();
            SetRect(_threatIndicatorRotator, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(220, 220), Vector2.zero);

            _threatIndicatorGlyph = CreateText(threatRotateGo.transform, "ThreatGlyph", "▲", 30, FontStyle.Bold, ThreatRed, TextAnchor.MiddleCenter);
            _threatIndicatorGlyph.font = _fallbackFont;
            SetRect(_threatIndicatorGlyph.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(40, 40), new Vector2(0, -14));

            _threatMeterFill = CreateBar(_threatIndicatorGroup.transform, "ThreatMeter", new Vector2(0.5f, 0.5f), new Vector2(120, 5), new Vector2(0, -46), ThreatRed);

            _threatIndicatorLabel = CreateText(_threatIndicatorGroup.transform, "ThreatLabel", "", 15, FontStyle.Bold, ThreatRed, TextAnchor.MiddleCenter);
            SetRect(_threatIndicatorLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(260, 24), new Vector2(0, -68));
            _threatIndicatorGroup.SetActive(false);

            // Bottom fading controls hint inside sleek blue-black bar
            var hintGo = new GameObject("HintGroup");
            hintGo.transform.SetParent(_hudPanel.transform, false);
            _hintGroup = hintGo.AddComponent<CanvasGroup>();
            var hintRt = hintGo.AddComponent<RectTransform>();
            SetRect(hintRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(960, 40), new Vector2(0, 24));

            var hintPlate = hintGo.AddComponent<Image>();
            hintPlate.sprite = _hudPlateSprite;
            hintPlate.type = Image.Type.Sliced;
            hintPlate.color = new Color(1f, 1f, 1f, 0.80f);
            hintPlate.raycastTarget = false;

            _hintText = CreateText(
                hintGo.transform,
                "HintText",
                "F: Bağır & Aydınlat   ·   Sol Tık: Baykuş Savar Sprey   ·   WASD: Yürü   ·   Esc: Duraklat",
                17,
                FontStyle.Bold,
                new Color(0.72f, 0.90f, 1.0f, 0.90f),
                TextAnchor.MiddleCenter
            );
            SetRect(_hintText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            AddTextShadow(_hintText);
        }

        private void BuildPausePanel(Transform root, DarkNestLevelController controller)
        {
            _pausePanel = CreatePanel(root, "PausePanel", new Color(0.01f, 0.02f, 0.05f, 0.72f));
            var card = CreateCardPanel(_pausePanel.transform, "PauseCard", new Vector2(440, 380));

            var title = CreateText(card.transform, "PauseTitle", "DURAKLATILDI", 42, FontStyle.Bold, IceBlue, TextAnchor.MiddleCenter);
            SetRect(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(380, 60), new Vector2(0, -44));
            AddTextShadow(title);

            var divider = CreatePanel(card.transform, "Divider", new Color(0.32f, 0.80f, 1.0f, 0.45f));
            divider.GetComponent<Image>().raycastTarget = false;
            SetRect(divider.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(320, 2), new Vector2(0, -108));

            var resume = CreateButton(card.transform, "ResumeBtn", "▸ DEVAM ET", new Vector2(280, 56), true);
            SetRect(resume.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(280, 56), new Vector2(0, -138));
            resume.onClick.AddListener(controller.ResumeLevel);

            var restart = CreateButton(card.transform, "RestartBtn", "YENİDEN BAŞLA", new Vector2(280, 52));
            SetRect(restart.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(280, 52), new Vector2(0, -206));
            restart.onClick.AddListener(controller.RestartLevel);

            var menu = CreateButton(card.transform, "MainMenuBtn", "ANA MENÜ", new Vector2(280, 50));
            SetRect(menu.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(280, 50), new Vector2(0, -270));
            menu.onClick.AddListener(controller.ReturnToMainMenu);
        }

        private void BuildEndPanel(Transform root, DarkNestLevelController controller)
        {
            _endPanel = CreatePanel(root, "EndPanel", new Color(0.01f, 0.02f, 0.05f, 0.82f));
            var card = CreateCardPanel(_endPanel.transform, "EndCard", new Vector2(820, 560));

            _endTitleText = CreateText(card.transform, "EndTitle", "", 42, FontStyle.Bold, IceBlue, TextAnchor.MiddleCenter);
            _endTitleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _endTitleText.lineSpacing = 1.15f;
            SetRect(_endTitleText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(720, 126), new Vector2(0, -34));
            AddTextShadow(_endTitleText);

            var divider = CreatePanel(card.transform, "Divider", new Color(0.32f, 0.80f, 1.0f, 0.45f));
            divider.GetComponent<Image>().raycastTarget = false;
            SetRect(divider.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(620, 2), new Vector2(0, -172));

            _endStatsText = CreateText(card.transform, "EndStats", "", 20, FontStyle.Normal, SoftBlue, TextAnchor.MiddleCenter);
            _endStatsText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _endStatsText.lineSpacing = 1.38f;
            SetRect(_endStatsText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(720, 240), new Vector2(0, -196));

            var replay = CreateButton(card.transform, "ReplayBtn", "▸ TEKRAR OYNA", new Vector2(276, 56), true);
            SetRect(replay.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(276, 56), new Vector2(-150, 42));
            replay.onClick.AddListener(controller.RestartLevel);

            var menu = CreateButton(card.transform, "EndMenuBtn", "ANA MENÜ", new Vector2(256, 56));
            SetRect(menu.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(256, 56), new Vector2(150, 42));
            menu.onClick.AddListener(controller.ReturnToMainMenu);
        }

        private void BuildKeypadPanel(Transform root, DarkNestLevelController controller)
        {
            _keypadPanel = CreatePanel(root, "KeypadPanel", new Color(0f, 0.01f, 0.04f, 0.74f));
            var card = CreateCardPanel(_keypadPanel.transform, "KeypadCard", new Vector2(460, 560));

            var title = CreateText(card.transform, "KeypadTitle", "DEMİR KAPI ŞİFRESİ", 30, FontStyle.Bold, IceBlue, TextAnchor.MiddleCenter);
            SetRect(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(420, 44), new Vector2(0, -34));

            var sub = CreateText(card.transform, "KeypadSub", "Duvarlardaki renk sırasına göre rakamları gir", 15, FontStyle.Normal, SoftBlue, TextAnchor.MiddleCenter);
            SetRect(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(420, 28), new Vector2(0, -68));

            Color[] slotColors =
            {
                new Color(0.25f, 1.00f, 0.42f, 1f), // Yeşil
                new Color(1.00f, 0.86f, 0.22f, 1f), // Sarı
                new Color(0.86f, 0.36f, 1.00f, 1f), // Mor
                new Color(0.25f, 0.95f, 1.00f, 1f), // Turkuaz
            };
            string[] colorNames = { "YEŞİL", "SARI", "MOR", "TURKUAZ" };

            for (int i = 0; i < 4; i++)
            {
                float sx = -132f + i * 88f;
                var slotBox = CreatePanel(card.transform, $"Slot_{i}", new Color(0.02f, 0.08f, 0.16f, 0.95f));
                SetRect(slotBox.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(72, 74), new Vector2(sx, -134));
                var ol = slotBox.AddComponent<Outline>();
                ol.effectColor = slotColors[i];
                ol.effectDistance = new Vector2(2f, -2f);

                _keypadSlotTexts[i] = CreateText(slotBox.transform, "Digit", "-", 36, FontStyle.Bold, slotColors[i], TextAnchor.MiddleCenter);
                SetRect(_keypadSlotTexts[i].rectTransform, new Vector2(0.5f, 0.56f), new Vector2(0.5f, 0.56f), new Vector2(68, 50), Vector2.zero);

                var cLbl = CreateText(slotBox.transform, "ColorLbl", colorNames[i], 11, FontStyle.Bold, slotColors[i], TextAnchor.MiddleCenter);
                SetRect(cLbl.rectTransform, new Vector2(0.5f, 0.15f), new Vector2(0.5f, 0.15f), new Vector2(70, 18), Vector2.zero);
            }

            _keypadErrorText = CreateText(card.transform, "KeypadErr", "", 16, FontStyle.Bold, ThreatRed, TextAnchor.MiddleCenter);
            SetRect(_keypadErrorText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(400, 26), new Vector2(0, -190));

            // 1..9 grid
            for (int n = 1; n <= 9; n++)
            {
                int digit = n;
                int row = (n - 1) / 3;
                int col = (n - 1) % 3;
                float bx = -104f + col * 104f;
                float by = -240f - row * 66f;
                var b = CreateButton(card.transform, $"Key_{n}", n.ToString(), new Vector2(92, 54));
                SetRect(b.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(92, 54), new Vector2(bx, by));
                b.onClick.AddListener(() => controller.AppendCodeDigit(digit));
            }

            // Bottom row: SİL, 0, KAPAT
            var delBtn = CreateButton(card.transform, "Key_Del", "SİL", new Vector2(92, 54));
            SetRect(delBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(92, 54), new Vector2(-104f, -438f));
            delBtn.GetComponentInChildren<Text>().fontSize = 18;
            delBtn.onClick.AddListener(controller.BackspaceCodeDigit);

            var zeroBtn = CreateButton(card.transform, "Key_0", "0", new Vector2(92, 54));
            SetRect(zeroBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(92, 54), new Vector2(0f, -438f));
            zeroBtn.onClick.AddListener(() => controller.AppendCodeDigit(0));

            var closeBtn = CreateButton(card.transform, "Key_Close", "KAPAT", new Vector2(92, 54));
            SetRect(closeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(92, 54), new Vector2(104f, -438f));
            closeBtn.GetComponentInChildren<Text>().fontSize = 16;
            closeBtn.onClick.AddListener(controller.CloseCodeKeypad);

            _keypadPanel.SetActive(false);
        }

        public void SetKeypadDigits(string entered, string errorMsg = "")
        {
            for (int i = 0; i < 4; i++)
            {
                if (_keypadSlotTexts[i] != null)
                    _keypadSlotTexts[i].text = i < entered.Length ? entered[i].ToString() : "-";
            }
            if (_keypadErrorText != null)
                _keypadErrorText.text = errorMsg;
        }

        public void SetInteractPromptText(string prompt)
        {
            if (_interactPromptText != null)
                _interactPromptText.text = prompt;
        }

        public void SetTowerHudMode(int brokenSeals, int totalSeals)
        {
            if (_treasureText != null)
                _treasureText.text = $"ZİNCİR MÜHÜRÜ: {brokenSeals} / {totalSeals}";
        }

        public void SetOceanHudMode(int litBeacons, int totalBeacons)
        {
            if (_treasureText != null)
                _treasureText.text = $"İŞARET FENERİ: {litBeacons} / {totalBeacons}";
        }

        public void SetOceanParkourHudMode()
        {
            if (_treasureText != null)
                _treasureText.text = "HEDEF: PARKURDAN DENİZE ATLA";
            if (_threatAlertText != null)
                _threatAlertText.text = "BALİNA YAKLAŞIYOR!";
            if (_hintText != null)
                _hintText.text = "WASD: Yürü   ·   Shift: Koş   ·   Space: Zıpla   ·   Arkana bak: Şato";
            SetSwimStamina(false, 1f, false);
        }

        public void SetUnderwaterHudMode(float whaleDist, float subDist)
        {
            if (_treasureText != null)
                _treasureText.text = $"BALİNA: {whaleDist:F0} m   ·   DENİZALTI: {subDist:F0} m";
            if (_threatAlertText != null)
                _threatAlertText.text = "BALİNA YAKLAŞIYOR!";
            if (_hintText != null)
                _hintText.text = "WASD: Yüz   ·   Shift: Hızlı Yüz   ·   Space/E: Yukarı   ·   C/Ctrl: Aşağı";
        }

        public void SetSwimStamina(bool visible, float stamina01, bool exhausted)
        {
            if (_staminaLabelText != null) _staminaLabelText.gameObject.SetActive(visible);
            if (_staminaBarBg != null) _staminaBarBg.SetActive(visible);
            if (!visible || _staminaBarFill == null) return;

            float clamped = Mathf.Clamp01(stamina01);
            var rt = _staminaBarFill.rectTransform;
            rt.anchorMax = new Vector2(clamped, 1f);
            _staminaBarFill.color = exhausted
                ? ThreatRed
                : (clamped < 0.30f ? GoldColor : new Color(0.28f, 0.90f, 1.0f, 0.95f));
            if (_staminaLabelText != null)
                _staminaLabelText.text = exhausted ? "STAMİNA (TÜKENDİ)" : "STAMİNA";
        }

        public void SetBlackFade(float alpha)
        {
            if (_fadeOverlay != null)
                _fadeOverlay.color = new Color(0f, 0f, 0f, Mathf.Clamp01(alpha));
        }

        /// <summary>
        /// Directional threat readout: a chevron orbiting the crosshair that points at the
        /// owl/whale, a thin proximity meter and a distance label. Replaces the old
        /// full-screen red wash so the scene keeps its blue sonar look.
        /// </summary>
        public void SetThreatIndicator(bool visible, float angleDeg, float distance, float strength01, string label)
        {
            if (_threatIndicatorGroup == null) return;

            if (!visible)
            {
                if (_threatIndicatorGroup.activeSelf) _threatIndicatorGroup.SetActive(false);
                return;
            }

            if (!_threatIndicatorGroup.activeSelf) _threatIndicatorGroup.SetActive(true);

            float s = Mathf.Clamp01(strength01);
            Color threatCol = Color.Lerp(new Color(1.0f, 0.72f, 0.28f, 1f), ThreatRed, s);

            if (_threatIndicatorRotator != null)
                _threatIndicatorRotator.localRotation = Quaternion.Euler(0f, 0f, angleDeg);

            if (_threatIndicatorGlyph != null)
            {
                float pulse = 0.62f + 0.38f * Mathf.Sin(Time.time * Mathf.Lerp(3.5f, 9f, s));
                _threatIndicatorGlyph.color = new Color(threatCol.r, threatCol.g, threatCol.b, pulse);
                _threatIndicatorGlyph.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.85f, 1.25f, s);
            }

            if (_threatMeterFill != null)
            {
                _threatMeterFill.fillAmount = s;
                _threatMeterFill.color = threatCol;
            }

            if (_threatIndicatorLabel != null)
            {
                _threatIndicatorLabel.text = $"{label} · {distance:F0} m";
                _threatIndicatorLabel.color = new Color(threatCol.r, threatCol.g, threatCol.b, 0.55f + 0.45f * s);
            }
        }

        public void SetSprayHudVisible(bool visible)
        {
            if (_sprayLabelText != null) _sprayLabelText.gameObject.SetActive(visible);
            if (_sprayBarBg != null) _sprayBarBg.SetActive(visible);
            if (_hintText != null && visible)
            {
                _hintText.text = "F: Bağır & Aydınlat   ·   Q: 360° Yankı   ·   Sol Tık: Sprey   ·   WASD: Yürü   ·   Esc: Duraklat";
            }
        }

        public void SetChapterHudMode(bool isForest)
        {
            bool showCastle = !isForest;
            if (_hudStatusCluster != null) _hudStatusCluster.SetActive(showCastle);
            if (_hudRightCluster != null) _hudRightCluster.SetActive(showCastle);
            if (_objectiveText != null) _objectiveText.gameObject.SetActive(showCastle);
            if (_treasureText != null) _treasureText.gameObject.SetActive(showCastle);
            if (_heartsRow != null) _heartsRow.SetActive(showCastle);
            if (_distText != null) _distText.gameObject.SetActive(showCastle);
            if (_crosshairDot != null) _crosshairDot.gameObject.SetActive(showCastle);
            if (_shoutBarFill != null) _shoutBarFill.transform.parent.gameObject.SetActive(showCastle);
            if (_burstBarFill != null) _burstBarFill.transform.parent.gameObject.SetActive(showCastle);
            if (_sprayLabelText != null) _sprayLabelText.gameObject.SetActive(showCastle);
            if (_sprayBarBg != null) _sprayBarBg.SetActive(showCastle);
            if (_threatIndicatorGroup != null && !showCastle) _threatIndicatorGroup.SetActive(false);
            if (_threatAlertText != null)
            {
                _threatAlertText.text = "BAYKUŞ YAKLAŞIYOR!";
                if (!showCastle && _threatAlertText.transform.parent != null)
                    _threatAlertText.transform.parent.gameObject.SetActive(false);
            }
            SetSwimStamina(false, 1f, false);
            if (_hintText != null)
            {
                _hintText.text = isForest
                    ? "WASD: Yürü   ·   Shift: Koş   ·   Space: Zıpla   ·   Esc: Duraklat"
                    : "F: Bağır & Aydınlat   ·   Sol Tık: Baykuş Savar Sprey   ·   WASD: Yürü   ·   Esc: Duraklat";
            }
            if (isForest)
            {
                _hintAlpha = 1f;
                if (_interactPromptText != null) _interactPromptText.gameObject.SetActive(false);
                if (_guideArrowGroup != null) _guideArrowGroup.SetActive(false);
            }
        }

        public void SetState(LevelState state)
        {
            _titlePanel.SetActive(state == LevelState.Title);
            _hudPanel.SetActive(state == LevelState.Playing || state == LevelState.CodeEntry);
            _keypadPanel.SetActive(state == LevelState.CodeEntry);
            _pausePanel.SetActive(state == LevelState.Paused);
            _endPanel.SetActive(state == LevelState.Victory || state == LevelState.Defeat);
            if (state == LevelState.Title)
            {
                CloseMenuSubpanels();
                RefreshMenuData();
            }
            if (state == LevelState.Playing) _hintAlpha = 1f;
            if (state != LevelState.Playing)
            {
                _damageFlashOverlay.color = new Color(1f, 0.05f, 0.05f, 0f);
                if (_threatIndicatorGroup != null) _threatIndicatorGroup.SetActive(false);
            }
        }

        public void FlashDamage()
        {
            _damageFlash = 0.55f;
        }

        public void ShowToast(string msg, Color color, float duration = 2.0f)
        {
            _statusToast.text = msg;
            _statusToast.color = color;
            _toastTimer = duration;
        }

        public void SetEndScreen(bool victory, float elapsed, int stolen, int total, int shouts, float bestTime, bool isNewRecord, bool fromWhale = false)
        {
            _endTitleText.text = victory
                ? "OYUN BİTTİ!\nDENİZALTIYLA KAÇTIN!"
                : (fromWhale ? "DEV BALİNAYA YAKALANDIN!" : "PRENS BAYKUŞA YAKALANDIN!");
            _endTitleText.color = victory ? GoldColor : ThreatRed;

            string recordLine = victory
                ? (isNewRecord ? $"\nEn İyi Süre: {FormatTime(bestTime)}  (YENİ REKOR!)" : $"\nEn İyi Süre: {FormatTime(bestTime)}")
                : "";

            // The ocean chapter has no treasures, so the line is omitted there instead of
            // showing a stale castle count against a zero total.
            string treasureLine = total > 0 ? $"Çalınan Hazine: {stolen} / {total}\n" : "";

            _endStatsText.text =
                (victory ? "Orman → Çan Kulesi → Şato → Okyanus · Tüm bölümler tamamlandı!\n\n" : "") +
                $"Toplam Süre: {FormatTime(elapsed)}\n" +
                treasureLine +
                $"Bağırma / Yankı Sayısı: {shouts}" +
                recordLine;
        }

        private static string FormatTime(float seconds)
        {
            if (seconds < 0f) return "--:--";
            int mins = Mathf.FloorToInt(seconds / 60f);
            int secs = Mathf.FloorToInt(seconds % 60f);
            return $"{mins:00}:{secs:00}";
        }

        public void UpdateHud(
            string missionText,
            int stolen,
            int required,
            int total,
            bool exitUnlocked,
            bool showInteractPrompt,
            bool showGuideArrow,
            float arrowAngleDeg,
            string arrowLabel,
            int health,
            int maxHealth,
            float lastEchoDist,
            float threatBlend01,
            float shoutReady01,
            float burstReady01,
            float sprayCharge01,
            bool isMuted,
            bool shouldFadeHint
        )
        {
            _objectiveText.text = missionText;
            _objectiveText.color = exitUnlocked ? SprayTeal : (threatBlend01 > 0.35f ? ThreatRed : IceBlue);
            _treasureText.text = $"HAZİNE: {stolen} / {required}  (Toplam {total})";

            if (_interactPromptText != null)
                _interactPromptText.gameObject.SetActive(showInteractPrompt);

            if (_guideArrowGroup != null)
            {
                _guideArrowGroup.SetActive(showGuideArrow);
                if (showGuideArrow)
                {
                    _guideArrowRotator.localRotation = Quaternion.Euler(0f, 0f, arrowAngleDeg);
                    _guideArrowLabel.text = arrowLabel;
                }
            }

            UpdateHeartIcons(health, maxHealth);

            _distText.text = lastEchoDist >= 0f ? $"DERİNLİK: {lastEchoDist:F1} m" : "DERİNLİK: --";
            _distText.color = Color.Lerp(IceBlue, ThreatRed, threatBlend01);

            bool showThreat = threatBlend01 > 0.28f;
            if (_threatAlertText.transform.parent != null)
                _threatAlertText.transform.parent.gameObject.SetActive(showThreat);
            if (showThreat)
            {
                float blink = 0.65f + 0.35f * Mathf.Sin(Time.time * Mathf.Lerp(5f, 12f, threatBlend01));
                _threatAlertText.color = new Color(ThreatRed.r, ThreatRed.g, ThreatRed.b, blink * Mathf.Clamp01(threatBlend01 * 1.15f));
            }

            _muteText.text = isMuted ? "M: SESSİZ" : "M: SES AÇIK";
            _shoutBarFill.fillAmount = shoutReady01;
            _burstBarFill.fillAmount = burstReady01;
            _sprayBarFill.fillAmount = sprayCharge01;

            Color activeAccent = Color.Lerp(IceBlue, ThreatRed, threatBlend01);
            _crosshairDot.color = new Color(activeAccent.r, activeAccent.g, activeAccent.b, 0.72f);
            _shoutBarFill.color = shoutReady01 >= 0.99f ? activeAccent : new Color(0.25f, 0.45f, 0.75f, 0.45f);
            _burstBarFill.color = burstReady01 >= 0.99f ? Color.Lerp(SonarBlue, ThreatRed, threatBlend01) : new Color(0.2f, 0.35f, 0.65f, 0.4f);

            if (_damageFlash > 0f)
            {
                _damageFlash = Mathf.Max(0f, _damageFlash - Time.deltaTime * 1.4f);
                _damageFlashOverlay.color = new Color(1f, 0.05f, 0.05f, _damageFlash);
            }
            else
            {
                _damageFlashOverlay.color = new Color(1f, 0.05f, 0.05f, 0f);
            }

            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.deltaTime;
                float a = Mathf.Clamp01(_toastTimer / 0.6f);
                _statusToast.color = new Color(_statusToast.color.r, _statusToast.color.g, _statusToast.color.b, a);
            }
            else
            {
                _statusToast.text = "";
            }

            if (shouldFadeHint)
            {
                _hintAlpha = Mathf.MoveTowards(_hintAlpha, 0f, Time.deltaTime * 0.45f);
            }
            _hintGroup.alpha = _hintAlpha;
        }

        private GameObject CreatePanel(Transform parent, string name, Color bgColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = bgColor;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        private GameObject CreateCardPanel(Transform parent, string name, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = _cardFrameSprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            SetRect(go.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), size, Vector2.zero);
            AddCornerBrackets(go.transform, 18f, 6f, new Color(0.45f, 0.88f, 1f, 0.72f));
            return go;
        }

        private GameObject CreateHudPlate(Transform parent, string name, Vector2 anchor, Vector2 size, Vector2 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = _hudPlateSprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            img.raycastTarget = false;
            SetRect(go.GetComponent<RectTransform>(), anchor, anchor, size, pos);
            return go;
        }

        private void AddTextShadow(Text t, Vector2? dist = null, Color? color = null)
        {
            if (t == null) return;
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = color ?? new Color(0f, 0f, 0f, 0.82f);
            s.effectDistance = dist ?? new Vector2(0f, -1.5f);
        }

        private void AddCornerBrackets(Transform parent, float size, float inset, Color color)
        {
            float[] sx = { 0f, 1f, 0f, 1f };
            float[] sy = { 1f, 1f, 0f, 0f };
            float[] rx = { 1f, -1f, 1f, -1f };
            float[] ry = { 1f, 1f, -1f, -1f };
            for (int i = 0; i < 4; i++)
            {
                var c = new GameObject($"Corner_{i}");
                c.transform.SetParent(parent, false);
                var img = c.AddComponent<Image>();
                img.sprite = _cornerSprite;
                img.color = color;
                img.raycastTarget = false;
                var rt = img.rectTransform;
                rt.anchorMin = new Vector2(sx[i], sy[i]);
                rt.anchorMax = new Vector2(sx[i], sy[i]);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(size, size);
                rt.anchoredPosition = new Vector2(sx[i] == 0f ? inset : -inset, sy[i] == 1f ? -inset : inset);
                rt.localScale = new Vector3(rx[i], ry[i], 1f);
            }
        }

        private void BuildHangingChains(Transform parent, float boardHalfHeight)
        {
            float[] xOffsets = { -118f, 118f };
            foreach (float x in xOffsets)
            {
                for (int i = 0; i < 3; i++)
                {
                    var link = new GameObject("ChainLink");
                    link.transform.SetParent(parent, false);
                    var img = link.AddComponent<Image>();
                    img.sprite = _whiteSprite;
                    img.color = (i % 2 == 0) ? SteelBlue : new Color(0.08f, 0.16f, 0.28f, 0.95f);
                    img.raycastTarget = false;
                    var ol = link.AddComponent<Outline>();
                    ol.effectColor = AbyssBlack;
                    ol.effectDistance = new Vector2(1.5f, -1.5f);
                    SetRect(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(10f, 18f), new Vector2(x, boardHalfHeight + 8f + i * 16f));
                }
            }
        }

        private void UpdateHeartIcons(int health, int maxHealth)
        {
            if (_heartsRow == null || maxHealth <= 0) return;
            if (_lastMaxHealth != maxHealth)
            {
                for (int i = _heartsRow.transform.childCount - 1; i >= 0; i--)
                    Destroy(_heartsRow.transform.GetChild(i).gameObject);

                _heartIcons = new Image[maxHealth];
                for (int i = 0; i < maxHealth; i++)
                {
                    var hGo = new GameObject($"Heart_{i}");
                    hGo.transform.SetParent(_heartsRow.transform, false);
                    var hImg = hGo.AddComponent<Image>();
                    hImg.sprite = _heartFullSprite;
                    hImg.raycastTarget = false;
                    SetRect(hImg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26, 24), new Vector2(i * 32f, 0f));
                    _heartIcons[i] = hImg;
                }
                _lastMaxHealth = maxHealth;
            }

            for (int i = 0; i < _heartIcons.Length; i++)
            {
                bool full = i < health;
                _heartIcons[i].sprite = full ? _heartFullSprite : _heartEmptySprite;
                _heartIcons[i].color = full ? Color.white : new Color(0.55f, 0.65f, 0.78f, 0.55f);
            }
        }

        private Text CreateText(Transform parent, string name, string content, int fontSize, FontStyle style, Color color, TextAnchor align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            bool useBold = style == FontStyle.Bold || style == FontStyle.BoldAndItalic;
            t.font = useBold ? _fontBold : _font;
            t.text = content;
            t.fontSize = fontSize;
            // Use the dedicated Bold pixel font weight instead of faux-bold smearing.
            t.fontStyle = (t.font != _fallbackFont && useBold)
                ? (style == FontStyle.BoldAndItalic ? FontStyle.Italic : FontStyle.Normal)
                : style;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        private Button CreateButton(Transform parent, string name, string label, Vector2 size, bool primary = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = primary ? _btnPrimarySprite : _btnNormalSprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = primary ? new Color(0.46f, 0.92f, 1.0f, 0.85f) : new Color(0.18f, 0.42f, 0.68f, 0.45f);
            outline.effectDistance = new Vector2(1f, -1f);

            var btn = go.AddComponent<Button>();
            btn.transition = Selectable.Transition.SpriteSwap;
            btn.targetGraphic = img;
            btn.spriteState = new SpriteState
            {
                highlightedSprite = _btnHighlightSprite,
                pressedSprite = _btnPressedSprite,
                selectedSprite = primary ? _btnPrimarySprite : _btnHighlightSprite,
                disabledSprite = _btnNormalSprite
            };
            btn.onClick.AddListener(() => _controller?.PlayUiClick());

            var txt = CreateText(go.transform, "Label", label, primary ? 23 : 19, FontStyle.Bold, IceBlue, TextAnchor.MiddleCenter);
            SetRect(txt.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            txt.rectTransform.offsetMin = Vector2.zero;
            txt.rectTransform.offsetMax = Vector2.zero;
            AddTextShadow(txt, new Vector2(0f, -1.5f), new Color(0f, 0f, 0f, 0.85f));
            return btn;
        }

        private Slider CreateSlider(Transform parent, string name, float min, float max, float initial, Vector2 size)
        {
            var rootGo = new GameObject(name);
            rootGo.transform.SetParent(parent, false);
            var rootRt = rootGo.AddComponent<RectTransform>();
            rootRt.sizeDelta = size;

            var bgGo = new GameObject("Background");
            bgGo.transform.SetParent(rootGo.transform, false);
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = _whiteSprite;
            bgImg.color = new Color(0.12f, 0.28f, 0.50f, 0.65f);
            var bgRt = bgImg.rectTransform;
            bgRt.anchorMin = new Vector2(0f, 0.35f);
            bgRt.anchorMax = new Vector2(1f, 0.65f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            var fillAreaGo = new GameObject("FillArea");
            fillAreaGo.transform.SetParent(rootGo.transform, false);
            var fillAreaRt = fillAreaGo.AddComponent<RectTransform>();
            fillAreaRt.anchorMin = new Vector2(0f, 0.35f);
            fillAreaRt.anchorMax = new Vector2(1f, 0.65f);
            fillAreaRt.offsetMin = new Vector2(9f, 0f);
            fillAreaRt.offsetMax = new Vector2(-9f, 0f);

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(fillAreaGo.transform, false);
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.sprite = _whiteSprite;
            fillImg.color = SprayTeal;
            var fillRt = fillImg.rectTransform;
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;

            var handleAreaGo = new GameObject("HandleSlideArea");
            handleAreaGo.transform.SetParent(rootGo.transform, false);
            var handleAreaRt = handleAreaGo.AddComponent<RectTransform>();
            handleAreaRt.anchorMin = Vector2.zero;
            handleAreaRt.anchorMax = Vector2.one;
            handleAreaRt.offsetMin = new Vector2(9f, 0f);
            handleAreaRt.offsetMax = new Vector2(-9f, 0f);

            var handleGo = new GameObject("Handle");
            handleGo.transform.SetParent(handleAreaGo.transform, false);
            var handleImg = handleGo.AddComponent<Image>();
            handleImg.sprite = _whiteSprite;
            handleImg.color = IceBlue;
            var handleRt = handleImg.rectTransform;
            handleRt.anchorMin = new Vector2(0.5f, 0.5f);
            handleRt.anchorMax = new Vector2(0.5f, 0.5f);
            handleRt.sizeDelta = new Vector2(18f, 26f);

            var slider = rootGo.AddComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = initial;
            slider.fillRect = fillRt;
            slider.handleRect = handleRt;
            slider.targetGraphic = handleImg;
            slider.direction = Slider.Direction.LeftToRight;
            return slider;
        }

        private Image CreateBar(Transform parent, string name, Vector2 anchor, Vector2 size, Vector2 pos, Color fillColor, Vector2? customPivot = null)
        {
            var bgGo = new GameObject(name + "_BG");
            bgGo.transform.SetParent(parent, false);
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = _barFrameSprite;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = Color.white;
            bgImg.raycastTarget = false;
            var bgRt = bgImg.rectTransform;
            bgRt.anchorMin = anchor;
            bgRt.anchorMax = anchor;
            bgRt.pivot = customPivot ?? new Vector2(0.5f, 0.5f);
            bgRt.sizeDelta = size;
            bgRt.anchoredPosition = pos;

            var fillGo = new GameObject(name + "_Fill");
            fillGo.transform.SetParent(bgGo.transform, false);
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.sprite = _barFillSprite;
            fillImg.color = fillColor;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = 0;
            fillImg.fillAmount = 1f;
            fillImg.raycastTarget = false;
            var fillRt = fillImg.rectTransform;
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(2f, 2f);
            fillRt.offsetMax = new Vector2(-2f, -2f);
            return fillImg;
        }

        private void BuildProceduralUiSprites()
        {
            _cardFrameSprite = MakeRivetedFrameSprite(48, 48, 12, AbyssBlack, ObsidianBg, MidnightSlate, SteelBlue, new Color(0.42f, 0.85f, 1f, 0.90f));
            _hudPlateSprite = MakeBevelPanelSprite(24, 24, 6, AbyssBlack, new Color(0.025f, 0.055f, 0.11f, 0.88f), SteelBlue, new Color(0.32f, 0.68f, 0.92f, 0.72f));
            _btnNormalSprite = MakeBevelPanelSprite(24, 24, 6, AbyssBlack, MidnightSlate, SteelBlue, new Color(0.28f, 0.56f, 0.82f, 0.85f));
            _btnPrimarySprite = MakeBevelPanelSprite(24, 24, 6, AbyssBlack, RoyalBlue, new Color(0.26f, 0.62f, 0.94f, 1f), IceBlue);
            _btnHighlightSprite = MakeBevelPanelSprite(24, 24, 6, AbyssBlack, new Color(0.11f, 0.30f, 0.54f, 0.98f), new Color(0.38f, 0.80f, 1f, 1f), IceBlue);
            _btnPressedSprite = MakeBevelPanelSprite(24, 24, 6, AbyssBlack, new Color(0.02f, 0.06f, 0.14f, 0.98f), new Color(0.10f, 0.24f, 0.44f, 1f), SteelBlue);
            _barFrameSprite = MakeBevelPanelSprite(16, 12, 3, AbyssBlack, new Color(0.015f, 0.032f, 0.072f, 0.95f), new Color(0.14f, 0.30f, 0.48f, 0.95f), new Color(0.24f, 0.48f, 0.70f, 0.75f));
            _barFillSprite = MakeBarFillSprite();
            _cornerSprite = MakeCornerBracketSprite();
            _heartFullSprite = MakeHeartSprite(true);
            _heartEmptySprite = MakeHeartSprite(false);
            _emblemSprite = MakeSonarEmblemSprite();
            _diamondSprite = MakeDiamondSprite();
        }

        private static Sprite MakeRivetedFrameSprite(int w, int h, int border, Color outer, Color bg, Color rim, Color bevel, Color rivetLight)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int dx = Mathf.Min(x, w - 1 - x);
                    int dy = Mathf.Min(y, h - 1 - y);
                    // Cut tiny chamfered corners
                    if (dx == 0 && dy == 0) { tex.SetPixel(x, y, Color.clear); continue; }

                    Color c = bg;
                    if (dx <= 1 || dy <= 1) c = outer;
                    else if (dx == 2 || dy == 2) c = (y > h / 2 || x < w / 2) ? bevel : rim;
                    else if (dx == 3 || dy == 3) c = rim;
                    else if (dx == 5 || dy == 5) c = new Color(bevel.r * 0.55f, bevel.g * 0.55f, bevel.b * 0.55f, 0.85f);

                    // Riveted corner metal caps
                    bool inCornerCap = (dx < 9 && dy < 9);
                    if (inCornerCap && dx >= 2 && dy >= 2)
                    {
                        if (dx == 8 || dy == 8) c = outer;
                        else c = (dx <= 4 && dy <= 4) ? bevel : rim;

                        // Pixel rivet stud at corner center
                        if (dx >= 4 && dx <= 6 && dy >= 4 && dy <= 6)
                        {
                            c = (dx == 4 && dy == 4) ? rivetLight : outer;
                            if (dx == 5 && dy == 5) c = rivetLight;
                        }
                    }

                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        private static Sprite MakeBevelPanelSprite(int w, int h, int border, Color outer, Color fill, Color rim, Color topHighlight)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int dx = Mathf.Min(x, w - 1 - x);
                    int dy = Mathf.Min(y, h - 1 - y);
                    if (dx == 0 && dy == 0) { tex.SetPixel(x, y, Color.clear); continue; }

                    Color c = fill;
                    if (dx == 0 || dy == 0 || dx == 1 || dy == 1) c = outer;
                    else if (y == h - 3) c = topHighlight;
                    else if (y == 2) c = new Color(outer.r + 0.03f, outer.g + 0.06f, outer.b + 0.12f, 1f);
                    else if (dx == 2) c = rim;
                    else if (y > h / 2)
                    {
                        c = Color.Lerp(fill, rim, 0.12f);
                    }
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        private static Sprite MakeBarFillSprite()
        {
            var tex = new Texture2D(4, 8, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            for (int y = 0; y < 8; y++)
            {
                float shade = y >= 6 ? 1.0f : (y <= 1 ? 0.72f : 0.90f);
                for (int x = 0; x < 4; x++)
                    tex.SetPixel(x, y, new Color(shade, shade, shade, 1f));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 4, 8), new Vector2(0.5f, 0.5f));
        }

        private static Sprite MakeCornerBracketSprite()
        {
            string[] pattern =
            {
                "11111110",
                "11111110",
                "11000000",
                "11011000",
                "11010000",
                "11000000",
                "11000000",
                "00000000"
            };
            return SpriteFromPattern(pattern, Color.white);
        }

        private static Sprite MakeHeartSprite(bool filled)
        {
            string[] pattern =
            {
                "00011011000",
                "00122122100",
                "01232222210",
                "01222222210",
                "01222222210",
                "00122222100",
                "00012221000",
                "00001210000",
                "00000100000"
            };
            int w = pattern[0].Length;
            int h = pattern.Length;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            for (int y = 0; y < h; y++)
            {
                string row = pattern[h - 1 - y];
                for (int x = 0; x < w; x++)
                {
                    char ch = row[x];
                    Color c = Color.clear;
                    if (ch == '1') c = filled ? new Color(0.18f, 0.03f, 0.05f, 1f) : new Color(0.16f, 0.28f, 0.44f, 0.9f);
                    else if (ch == '2') c = filled ? ThreatRed : new Color(0.06f, 0.12f, 0.22f, 0.65f);
                    else if (ch == '3') c = filled ? new Color(1f, 0.72f, 0.70f, 1f) : new Color(0.14f, 0.24f, 0.38f, 0.5f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }

        private static Sprite MakeSonarEmblemSprite()
        {
            const int s = 17;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Vector2 center = new Vector2(8f, 8f);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center);
                    Color c = Color.clear;
                    if (d <= 1.6f) c = new Color(1f, 1f, 1f, 1f);
                    else if (Mathf.Abs(d - 4.0f) < 0.75f) c = new Color(0.75f, 0.95f, 1f, 0.95f);
                    else if (Mathf.Abs(d - 7.0f) < 0.75f) c = new Color(0.40f, 0.78f, 1f, 0.78f);
                    else if ((x == 8 && (y == 0 || y == 16)) || (y == 8 && (x == 0 || x == 16))) c = new Color(0.58f, 0.92f, 1f, 0.9f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
        }

        private static Sprite MakeDiamondSprite()
        {
            string[] pattern =
            {
                "0001000",
                "0011100",
                "0111110",
                "1111111",
                "0111110",
                "0011100",
                "0001000"
            };
            return SpriteFromPattern(pattern, Color.white);
        }

        private static Sprite SpriteFromPattern(string[] pattern, Color color)
        {
            int w = pattern[0].Length;
            int h = pattern.Length;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            for (int y = 0; y < h; y++)
            {
                string row = pattern[h - 1 - y];
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, row[x] == '1' ? color : Color.clear);
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Vector2 anchoredPos)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(
                anchorMin.x == 0f && anchorMax.x == 0f ? 0f : (anchorMin.x == 1f && anchorMax.x == 1f ? 1f : 0.5f),
                anchorMin.y == 1f && anchorMax.y == 1f ? 1f : (anchorMin.y == 0f && anchorMax.y == 0f ? 0f : 0.5f)
            );
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPos;
        }
    }
}

