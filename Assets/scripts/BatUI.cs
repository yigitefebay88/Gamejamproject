using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BatEcho
{
    /// <summary>
    /// Minimalist Turkish sonar UI built with Unity UGUI and InputSystemUIInputModule.
    /// </summary>
    public class BatUI : MonoBehaviour
    {
        private Canvas _canvas;
        private Font _font;
        private Sprite _whiteSprite;

        private GameObject _titlePanel;
        private GameObject _hudPanel;
        private GameObject _pausePanel;
        private GameObject _victoryPanel;

        private Text _zoneText;
        private Text _mothText;
        private Text _distText;
        private Text _timeText;
        private Text _muteText;
        private Text _hintText;
        private Image _progressFill;
        private Image _focusedBarFill;
        private Image _burstBarFill;
        private Image _crosshairDot;
        private Text _victoryStats;
        private CanvasGroup _hintGroup;
        private float _hintAlpha = 1f;

        private static readonly Color IceBlue = new Color(0.55f, 0.94f, 1.0f, 1f);
        private static readonly Color SonarBlue = new Color(0.16f, 0.62f, 1.0f, 0.9f);
        private static readonly Color DimBlue = new Color(0.32f, 0.56f, 0.85f, 0.78f);

        public void Initialize(BatGameManager manager)
        {
            EnsureEventSystem();

            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            _whiteSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));

            var canvasGo = new GameObject("BatHUDCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            BuildTitlePanel(canvasGo.transform, manager);
            BuildHudPanel(canvasGo.transform);
            BuildPausePanel(canvasGo.transform, manager);
            BuildVictoryPanel(canvasGo.transform, manager);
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
                var oldModule = es.GetComponent<StandaloneInputModule>();
                if (oldModule != null) Destroy(oldModule);
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private void BuildTitlePanel(Transform root, BatGameManager manager)
        {
            _titlePanel = CreatePanel(root, "TitlePanel", new Color(0f, 0f, 0f, 0.34f));

            var title = CreateText(_titlePanel.transform, "Title", "YANKI", 96, FontStyle.Bold, IceBlue, TextAnchor.MiddleCenter);
            SetRect(title.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f), new Vector2(700, 130), Vector2.zero);

            var sub = CreateText(_titlePanel.transform, "Subtitle", "EKOLOKASYON YARASA SİMÜLATÖRÜ", 22, FontStyle.Normal, SonarBlue, TextAnchor.MiddleCenter);
            SetRect(sub.rectTransform, new Vector2(0.5f, 0.53f), new Vector2(0.5f, 0.53f), new Vector2(720, 40), Vector2.zero);

            var desc = CreateText(
                _titlePanel.transform,
                "Desc",
                "Sol Tık / Space / F : Odaklı Ses Dalgası   ·   Sağ Tık / Q : 360° Yankı\nWASD : Uçuş   ·   E / C : Yükseklik   ·   Shift : Hız   ·   Fare : Bakış",
                20,
                FontStyle.Normal,
                new Color(0.75f, 0.90f, 1.0f, 0.85f),
                TextAnchor.MiddleCenter
            );
            desc.lineSpacing = 1.4f;
            SetRect(desc.rectTransform, new Vector2(0.5f, 0.42f), new Vector2(0.5f, 0.42f), new Vector2(960, 86), Vector2.zero);

            var startBtn = CreateButton(_titlePanel.transform, "StartButton", "BAŞLA", new Vector2(260, 66));
            SetRect(startBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.27f), new Vector2(0.5f, 0.27f), new Vector2(260, 66), Vector2.zero);
            startBtn.onClick.AddListener(manager.StartGame);

            var tip = CreateText(
                _titlePanel.transform,
                "Tip",
                "Yakın yüzeyler parlak buz mavisi, uzak derinlikler koyu lacivert noktalarla görünür.",
                17,
                FontStyle.Italic,
                new Color(0.45f, 0.72f, 0.96f, 0.72f),
                TextAnchor.MiddleCenter
            );
            SetRect(tip.rectTransform, new Vector2(0.5f, 0.16f), new Vector2(0.5f, 0.16f), new Vector2(880, 36), Vector2.zero);
        }

        private void BuildHudPanel(Transform root)
        {
            _hudPanel = CreatePanel(root, "HudPanel", new Color(0f, 0f, 0f, 0f));
            var hudImg = _hudPanel.GetComponent<Image>();
            if (hudImg != null) hudImg.raycastTarget = false;

            // Top-left: Zone, moths, progress bar
            _zoneText = CreateText(_hudPanel.transform, "ZoneText", "GİRİŞ KUBBESİ", 24, FontStyle.Bold, IceBlue, TextAnchor.UpperLeft);
            SetRect(_zoneText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(420, 38), new Vector2(36, -28));

            _mothText = CreateText(_hudPanel.transform, "MothText", "GÜVE: 0 / 5", 19, FontStyle.Normal, new Color(0.65f, 1.0f, 0.90f, 0.92f), TextAnchor.UpperLeft);
            SetRect(_mothText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(260, 30), new Vector2(36, -64));

            _progressFill = CreateBar(_hudPanel.transform, "ProgressBar", new Vector2(0f, 1f), new Vector2(220, 4), new Vector2(36, -98), SonarBlue);

            // Top-right: Echo distance & time & mute
            _distText = CreateText(_hudPanel.transform, "DistText", "DERİNLİK: --", 24, FontStyle.Bold, IceBlue, TextAnchor.UpperRight);
            SetRect(_distText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(340, 38), new Vector2(-36, -28));

            _timeText = CreateText(_hudPanel.transform, "TimeText", "00:00", 19, FontStyle.Normal, DimBlue, TextAnchor.UpperRight);
            SetRect(_timeText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(220, 30), new Vector2(-36, -64));

            _muteText = CreateText(_hudPanel.transform, "MuteText", "M: SES AÇIK", 15, FontStyle.Normal, new Color(0.35f, 0.62f, 0.90f, 0.6f), TextAnchor.UpperRight);
            SetRect(_muteText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(220, 26), new Vector2(-36, -94));

            // Center minimal crosshair dot + cooldown micro bars
            var dotGo = new GameObject("CrosshairDot");
            dotGo.transform.SetParent(_hudPanel.transform, false);
            _crosshairDot = dotGo.AddComponent<Image>();
            _crosshairDot.color = new Color(0.55f, 0.95f, 1f, 0.55f);
            _crosshairDot.raycastTarget = false;
            SetRect(_crosshairDot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(5, 5), Vector2.zero);

            _focusedBarFill = CreateBar(_hudPanel.transform, "FocusedReady", new Vector2(0.5f, 0.5f), new Vector2(46, 3), new Vector2(-28, -22), IceBlue);
            _burstBarFill = CreateBar(_hudPanel.transform, "BurstReady", new Vector2(0.5f, 0.5f), new Vector2(46, 3), new Vector2(28, -22), SonarBlue);

            // Bottom fading hint
            var hintGo = new GameObject("HintGroup");
            hintGo.transform.SetParent(_hudPanel.transform, false);
            _hintGroup = hintGo.AddComponent<CanvasGroup>();
            var hintRt = hintGo.AddComponent<RectTransform>();
            SetRect(hintRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(980, 44), new Vector2(0, 34));

            _hintText = CreateText(
                hintGo.transform,
                "HintText",
                "Sol Tık / Space: Odaklı Dalga   ·   Sağ Tık / Q: 360° Yankı   ·   WASD: Uç   ·   Esc: Duraklat",
                18,
                FontStyle.Normal,
                new Color(0.58f, 0.88f, 1.0f, 0.78f),
                TextAnchor.MiddleCenter
            );
            SetRect(_hintText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(960, 40), Vector2.zero);
        }

        private void BuildPausePanel(Transform root, BatGameManager manager)
        {
            _pausePanel = CreatePanel(root, "PausePanel", new Color(0f, 0f, 0f, 0.65f));

            var title = CreateText(_pausePanel.transform, "PauseTitle", "DURAKLATILDI", 58, FontStyle.Bold, IceBlue, TextAnchor.MiddleCenter);
            SetRect(title.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f), new Vector2(640, 80), Vector2.zero);

            var resumeBtn = CreateButton(_pausePanel.transform, "ResumeBtn", "DEVAM ET", new Vector2(250, 58));
            SetRect(resumeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.46f), new Vector2(0.5f, 0.46f), new Vector2(250, 58), Vector2.zero);
            resumeBtn.onClick.AddListener(manager.ResumeGame);

            var restartBtn = CreateButton(_pausePanel.transform, "RestartBtn", "YENİDEN BAŞLA", new Vector2(250, 58));
            SetRect(restartBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.35f), new Vector2(0.5f, 0.35f), new Vector2(250, 58), Vector2.zero);
            restartBtn.onClick.AddListener(manager.RestartGame);
        }

        private void BuildVictoryPanel(Transform root, BatGameManager manager)
        {
            _victoryPanel = CreatePanel(root, "VictoryPanel", new Color(0f, 0.02f, 0.06f, 0.72f));

            var title = CreateText(_victoryPanel.transform, "WinTitle", "ÇIKIŞA ULAŞTIN", 64, FontStyle.Bold, IceBlue, TextAnchor.MiddleCenter);
            SetRect(title.rectTransform, new Vector2(0.5f, 0.64f), new Vector2(0.5f, 0.64f), new Vector2(760, 90), Vector2.zero);

            _victoryStats = CreateText(_victoryPanel.transform, "WinStats", "", 24, FontStyle.Normal, new Color(0.74f, 0.94f, 1.0f, 0.92f), TextAnchor.MiddleCenter);
            _victoryStats.lineSpacing = 1.5f;
            SetRect(_victoryStats.rectTransform, new Vector2(0.5f, 0.49f), new Vector2(0.5f, 0.49f), new Vector2(680, 140), Vector2.zero);

            var replayBtn = CreateButton(_victoryPanel.transform, "ReplayBtn", "TEKRAR OYNA", new Vector2(270, 62));
            SetRect(replayBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.31f), new Vector2(0.5f, 0.31f), new Vector2(270, 62), Vector2.zero);
            replayBtn.onClick.AddListener(manager.RestartGame);
        }

        public void SetState(GameState state)
        {
            _titlePanel.SetActive(state == GameState.Title);
            _hudPanel.SetActive(state == GameState.Playing);
            _pausePanel.SetActive(state == GameState.Paused);
            _victoryPanel.SetActive(state == GameState.Victory);

            if (state == GameState.Playing)
            {
                _hintAlpha = 1f;
            }
        }

        public void UpdateHud(
            string zoneName,
            int mothsCollected,
            int mothsTotal,
            float progress01,
            float lastEchoDist,
            float elapsedSeconds,
            bool isMuted,
            float focusedReady01,
            float burstReady01,
            bool shouldFadeHint
        )
        {
            _zoneText.text = zoneName.ToUpperInvariant();
            _mothText.text = $"GÜVE: {mothsCollected} / {mothsTotal}";
            _progressFill.fillAmount = Mathf.Clamp01(progress01);

            if (lastEchoDist >= 0f)
                _distText.text = $"DERİNLİK: {lastEchoDist:F1} m";
            else
                _distText.text = "DERİNLİK: --";

            int mins = Mathf.FloorToInt(elapsedSeconds / 60f);
            int secs = Mathf.FloorToInt(elapsedSeconds % 60f);
            _timeText.text = $"{mins:00}:{secs:00}";
            _muteText.text = isMuted ? "M: SESSİZ" : "M: SES AÇIK";

            _focusedBarFill.fillAmount = focusedReady01;
            _burstBarFill.fillAmount = burstReady01;
            _focusedBarFill.color = focusedReady01 >= 0.99f ? IceBlue : new Color(0.2f, 0.5f, 0.85f, 0.45f);
            _burstBarFill.color = burstReady01 >= 0.99f ? SonarBlue : new Color(0.15f, 0.35f, 0.7f, 0.4f);

            float pulse = 0.42f + 0.18f * Mathf.Sin(Time.time * 3f);
            _crosshairDot.color = new Color(0.55f, 0.95f, 1f, pulse);

            if (shouldFadeHint)
            {
                _hintAlpha = Mathf.MoveTowards(_hintAlpha, 0f, Time.deltaTime * 0.45f);
            }
            _hintGroup.alpha = _hintAlpha;
        }

        public void SetVictoryStats(float elapsedSeconds, int mothsCollected, int mothsTotal, int pulses)
        {
            int mins = Mathf.FloorToInt(elapsedSeconds / 60f);
            int secs = Mathf.FloorToInt(elapsedSeconds % 60f);
            _victoryStats.text =
                $"Süre: {mins:00}:{secs:00}\n" +
                $"Yakalanan Güve: {mothsCollected} / {mothsTotal}\n" +
                $"Yayılan Ses Dalgası: {pulses}";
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

        private Text CreateText(Transform parent, string name, string content, int fontSize, FontStyle style, Color color, TextAnchor align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = _font;
            t.text = content;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }

        private Button CreateButton(Transform parent, string name, string label, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.04f, 0.20f, 0.42f, 0.88f);

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.45f, 0.90f, 1.0f, 0.85f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            var btn = go.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = new Color(0.04f, 0.20f, 0.42f, 0.88f);
            colors.highlightedColor = new Color(0.08f, 0.36f, 0.72f, 0.95f);
            colors.pressedColor = new Color(0.16f, 0.54f, 0.92f, 1.0f);
            colors.selectedColor = colors.highlightedColor;
            btn.colors = colors;

            var txt = CreateText(go.transform, "Label", label, 24, FontStyle.Bold, IceBlue, TextAnchor.MiddleCenter);
            SetRect(txt.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            txt.rectTransform.offsetMin = Vector2.zero;
            txt.rectTransform.offsetMax = Vector2.zero;

            return btn;
        }

        private Image CreateBar(Transform parent, string name, Vector2 anchor, Vector2 size, Vector2 pos, Color fillColor)
        {
            var bgGo = new GameObject(name + "_BG");
            bgGo.transform.SetParent(parent, false);
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.color = new Color(0.15f, 0.35f, 0.65f, 0.25f);
            bgImg.raycastTarget = false;
            var bgRt = bgImg.rectTransform;
            bgRt.anchorMin = anchor;
            bgRt.anchorMax = anchor;
            bgRt.pivot = anchor.x == 0f ? new Vector2(0f, 1f) : new Vector2(0.5f, 0.5f);
            bgRt.sizeDelta = size;
            bgRt.anchoredPosition = pos;

            var fillGo = new GameObject(name + "_Fill");
            fillGo.transform.SetParent(bgGo.transform, false);
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.sprite = _whiteSprite;
            fillImg.color = fillColor;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = 0;
            fillImg.fillAmount = 1f;
            fillImg.raycastTarget = false;

            var fillRt = fillImg.rectTransform;
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            return fillImg;
        }

        private void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Vector2 anchoredPos)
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
