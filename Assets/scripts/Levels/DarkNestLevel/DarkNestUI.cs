using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Yanki.Levels.DarkNestLevel
{
    /// <summary>
    /// Minimalist Turkish UI for the single dark owl-nest level.
    /// Shows blue/red threat shift, spray charge, stolen treasures, hearts, and escape objective.
    /// </summary>
    public class DarkNestUI : MonoBehaviour
    {
        private Canvas _canvas;
        private Font _font;
        private Sprite _whiteSprite;

        private GameObject _titlePanel;
        private GameObject _hudPanel;
        private GameObject _pausePanel;
        private GameObject _endPanel;

        private Image _threatFlashOverlay;
        private Image _damageFlashOverlay;
        private Text _objectiveText;
        private Text _treasureText;
        private Text _healthText;
        private Text _distText;
        private Text _threatAlertText;
        private Text _muteText;
        private Text _endTitleText;
        private Text _endStatsText;
        private Text _statusToast;
        private CanvasGroup _hintGroup;

        private Image _crosshairDot;
        private Image _shoutBarFill;
        private Image _burstBarFill;
        private Image _sprayBarFill;

        private float _hintAlpha = 1f;
        private float _damageFlash;
        private float _toastTimer;

        private static readonly Color IceBlue = new Color(0.55f, 0.94f, 1.0f, 1f);
        private static readonly Color SonarBlue = new Color(0.16f, 0.62f, 1.0f, 0.92f);
        private static readonly Color ThreatRed = new Color(1.0f, 0.22f, 0.20f, 1f);
        private static readonly Color GoldColor = new Color(1.0f, 0.85f, 0.30f, 1f);
        private static readonly Color SprayTeal = new Color(0.45f, 1.0f, 0.88f, 1f);

        public void Initialize(DarkNestLevelController controller)
        {
            EnsureEventSystem();

            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            _whiteSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));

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
            BuildPausePanel(canvasGo.transform, controller);
            BuildEndPanel(canvasGo.transform, controller);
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
            var threatGo = CreatePanel(root, "ThreatOverlay", new Color(0.85f, 0.05f, 0.05f, 0f));
            _threatFlashOverlay = threatGo.GetComponent<Image>();
            _threatFlashOverlay.raycastTarget = false;

            var dmgGo = CreatePanel(root, "DamageOverlay", new Color(1f, 0.05f, 0.05f, 0f));
            _damageFlashOverlay = dmgGo.GetComponent<Image>();
            _damageFlashOverlay.raycastTarget = false;
        }

        private void BuildTitlePanel(Transform root, DarkNestLevelController controller)
        {
            _titlePanel = CreatePanel(root, "TitlePanel", new Color(0f, 0f, 0f, 0.36f));

            var title = CreateText(_titlePanel.transform, "Title", "YANKI", 94, FontStyle.Bold, IceBlue, TextAnchor.MiddleCenter);
            SetRect(title.rectTransform, new Vector2(0.5f, 0.64f), new Vector2(0.5f, 0.64f), new Vector2(720, 120), Vector2.zero);

            var sub = CreateText(_titlePanel.transform, "Sub", "PRENS BAYKUŞUN ŞATOSU  ·  BÖLÜM 1", 22, FontStyle.Normal, GoldColor, TextAnchor.MiddleCenter);
            SetRect(sub.rectTransform, new Vector2(0.5f, 0.54f), new Vector2(0.5f, 0.54f), new Vector2(720, 38), Vector2.zero);

            var desc = CreateText(
                _titlePanel.transform,
                "Desc",
                "Prens Baykuş'un büyük şatosuna dağılmış hazineleri çal ve çıkış kapısına kaç!\n\n" +
                "WASD : Yürü  ·  Shift : Koş  ·  Space : Zıpla  ·  Fare : Bakış\n" +
                "F : Bağır & Aydınlat  ·  Q : 360° Yankı  ·  Sol Tık : Baykuş Savar Sprey",
                20,
                FontStyle.Normal,
                new Color(0.78f, 0.92f, 1.0f, 0.88f),
                TextAnchor.MiddleCenter
            );
            desc.lineSpacing = 1.45f;
            SetRect(desc.rectTransform, new Vector2(0.5f, 0.41f), new Vector2(0.5f, 0.41f), new Vector2(1020, 130), Vector2.zero);

            var btn = CreateButton(_titlePanel.transform, "StartBtn", "BAŞLA", new Vector2(260, 66));
            SetRect(btn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.24f), new Vector2(0.5f, 0.24f), new Vector2(260, 66), Vector2.zero);
            btn.onClick.AddListener(controller.StartLevel);

            var tip = CreateText(
                _titlePanel.transform,
                "Tip",
                "Baykuş yaklaştıkça mavi noktaların yerine kırmızı noktalar çıkar. Sprey ile onu uzaklaştır (5 sn sonra şatonun rastgele bir yerinde doğar)!",
                17,
                FontStyle.Italic,
                new Color(0.95f, 0.46f, 0.42f, 0.86f),
                TextAnchor.MiddleCenter
            );
            SetRect(tip.rectTransform, new Vector2(0.5f, 0.14f), new Vector2(0.5f, 0.14f), new Vector2(1060, 36), Vector2.zero);
        }

        private void BuildHudPanel(Transform root)
        {
            _hudPanel = CreatePanel(root, "HudPanel", new Color(0f, 0f, 0f, 0f));
            _hudPanel.GetComponent<Image>().raycastTarget = false;

            _objectiveText = CreateText(_hudPanel.transform, "ObjText", "ŞATODAKİ HAZİNELERİ BUL & ÇAL", 23, FontStyle.Bold, IceBlue, TextAnchor.UpperLeft);
            SetRect(_objectiveText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(560, 36), new Vector2(36, -28));

            _treasureText = CreateText(_hudPanel.transform, "TreasureText", "HAZİNE: 0 / 5 (Toplam 7)", 20, FontStyle.Normal, GoldColor, TextAnchor.UpperLeft);
            SetRect(_treasureText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(420, 30), new Vector2(36, -64));

            _healthText = CreateText(_hudPanel.transform, "HealthText", "CAN: ♥♥♥", 22, FontStyle.Bold, new Color(1.0f, 0.42f, 0.42f, 0.95f), TextAnchor.UpperLeft);
            SetRect(_healthText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(300, 32), new Vector2(36, -98));

            _distText = CreateText(_hudPanel.transform, "DistText", "DERİNLİK: --", 23, FontStyle.Bold, IceBlue, TextAnchor.UpperRight);
            SetRect(_distText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(360, 36), new Vector2(-36, -28));

            _threatAlertText = CreateText(_hudPanel.transform, "ThreatAlert", "BAYKUŞ YAKLAŞIYOR!", 22, FontStyle.Bold, ThreatRed, TextAnchor.UpperRight);
            SetRect(_threatAlertText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(360, 32), new Vector2(-36, -64));
            _threatAlertText.gameObject.SetActive(false);

            _muteText = CreateText(_hudPanel.transform, "MuteText", "M: SES AÇIK", 15, FontStyle.Normal, new Color(0.42f, 0.68f, 0.95f, 0.65f), TextAnchor.UpperRight);
            SetRect(_muteText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(220, 26), new Vector2(-36, -98));

            // Center crosshair & shout bars
            var dotGo = new GameObject("CrosshairDot");
            dotGo.transform.SetParent(_hudPanel.transform, false);
            _crosshairDot = dotGo.AddComponent<Image>();
            _crosshairDot.color = IceBlue;
            _crosshairDot.raycastTarget = false;
            SetRect(_crosshairDot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(6, 6), Vector2.zero);

            _shoutBarFill = CreateBar(_hudPanel.transform, "ShoutReady", new Vector2(0.5f, 0.5f), new Vector2(52, 4), new Vector2(-30, -24), IceBlue);
            _burstBarFill = CreateBar(_hudPanel.transform, "BurstReady", new Vector2(0.5f, 0.5f), new Vector2(52, 4), new Vector2(30, -24), SonarBlue);

            // Bottom-right Spray charge bar
            var sprayLbl = CreateText(_hudPanel.transform, "SprayLbl", "SPREY (SOL TIK)", 15, FontStyle.Bold, SprayTeal, TextAnchor.LowerRight);
            SetRect(sprayLbl.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(220, 24), new Vector2(-36, 52));
            _sprayBarFill = CreateBar(_hudPanel.transform, "SprayBar", new Vector2(1f, 0f), new Vector2(180, 10), new Vector2(-36, 36), SprayTeal, new Vector2(1f, 0f));

            // Center toast notification
            _statusToast = CreateText(_hudPanel.transform, "Toast", "", 26, FontStyle.Bold, SprayTeal, TextAnchor.MiddleCenter);
            SetRect(_statusToast.rectTransform, new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), new Vector2(720, 44), Vector2.zero);

            // Bottom fading controls hint
            var hintGo = new GameObject("HintGroup");
            hintGo.transform.SetParent(_hudPanel.transform, false);
            _hintGroup = hintGo.AddComponent<CanvasGroup>();
            var hintRt = hintGo.AddComponent<RectTransform>();
            SetRect(hintRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(1020, 42), new Vector2(0, 26));
            var hintText = CreateText(
                hintGo.transform,
                "HintText",
                "F: Bağır & Aydınlat   ·   Sol Tık: Baykuş Savar Sprey   ·   WASD: Yürü   ·   Esc: Duraklat",
                18,
                FontStyle.Normal,
                new Color(0.60f, 0.88f, 1.0f, 0.80f),
                TextAnchor.MiddleCenter
            );
            SetRect(hintText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1000, 38), Vector2.zero);
        }

        private void BuildPausePanel(Transform root, DarkNestLevelController controller)
        {
            _pausePanel = CreatePanel(root, "PausePanel", new Color(0f, 0f, 0f, 0.65f));
            var title = CreateText(_pausePanel.transform, "PauseTitle", "DURAKLATILDI", 58, FontStyle.Bold, IceBlue, TextAnchor.MiddleCenter);
            SetRect(title.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f), new Vector2(640, 80), Vector2.zero);

            var resume = CreateButton(_pausePanel.transform, "ResumeBtn", "DEVAM ET", new Vector2(250, 58));
            SetRect(resume.GetComponent<RectTransform>(), new Vector2(0.5f, 0.46f), new Vector2(0.5f, 0.46f), new Vector2(250, 58), Vector2.zero);
            resume.onClick.AddListener(controller.ResumeLevel);

            var restart = CreateButton(_pausePanel.transform, "RestartBtn", "YENİDEN BAŞLA", new Vector2(250, 58));
            SetRect(restart.GetComponent<RectTransform>(), new Vector2(0.5f, 0.35f), new Vector2(0.5f, 0.35f), new Vector2(250, 58), Vector2.zero);
            restart.onClick.AddListener(controller.RestartLevel);
        }

        private void BuildEndPanel(Transform root, DarkNestLevelController controller)
        {
            _endPanel = CreatePanel(root, "EndPanel", new Color(0f, 0.02f, 0.05f, 0.78f));

            _endTitleText = CreateText(_endPanel.transform, "EndTitle", "", 60, FontStyle.Bold, IceBlue, TextAnchor.MiddleCenter);
            SetRect(_endTitleText.rectTransform, new Vector2(0.5f, 0.64f), new Vector2(0.5f, 0.64f), new Vector2(820, 88), Vector2.zero);

            _endStatsText = CreateText(_endPanel.transform, "EndStats", "", 24, FontStyle.Normal, new Color(0.76f, 0.94f, 1f, 0.94f), TextAnchor.MiddleCenter);
            _endStatsText.lineSpacing = 1.5f;
            SetRect(_endStatsText.rectTransform, new Vector2(0.5f, 0.48f), new Vector2(0.5f, 0.48f), new Vector2(720, 150), Vector2.zero);

            var replay = CreateButton(_endPanel.transform, "ReplayBtn", "TEKRAR OYNA", new Vector2(270, 62));
            SetRect(replay.GetComponent<RectTransform>(), new Vector2(0.5f, 0.30f), new Vector2(0.5f, 0.30f), new Vector2(270, 62), Vector2.zero);
            replay.onClick.AddListener(controller.RestartLevel);
        }

        public void SetState(LevelState state)
        {
            _titlePanel.SetActive(state == LevelState.Title);
            _hudPanel.SetActive(state == LevelState.Playing);
            _pausePanel.SetActive(state == LevelState.Paused);
            _endPanel.SetActive(state == LevelState.Victory || state == LevelState.Defeat);
            if (state == LevelState.Playing) _hintAlpha = 1f;
            if (state != LevelState.Playing)
            {
                _threatFlashOverlay.color = new Color(0.85f, 0.05f, 0.05f, 0f);
                _damageFlashOverlay.color = new Color(1f, 0.05f, 0.05f, 0f);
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

        public void SetEndScreen(bool victory, float elapsed, int stolen, int total, int shouts)
        {
            int mins = Mathf.FloorToInt(elapsed / 60f);
            int secs = Mathf.FloorToInt(elapsed % 60f);
            _endTitleText.text = victory ? "ŞATODAN KAÇTIN!" : "PRENS BAYKUŞA YAKALANDIN!";
            _endTitleText.color = victory ? GoldColor : ThreatRed;
            _endStatsText.text =
                $"Süre: {mins:00}:{secs:00}\n" +
                $"Çalınan Hazine: {stolen} / {total}\n" +
                $"Bağırma / Yankı Sayısı: {shouts}";
        }

        public void UpdateHud(
            int stolen,
            int required,
            int total,
            bool exitUnlocked,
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
            _objectiveText.text = exitUnlocked ? "ŞATO ÇIKIŞINA KAÇ!" : "ŞATODAKİ HAZİNELERİ BUL & ÇAL";
            _objectiveText.color = exitUnlocked ? SprayTeal : (threatBlend01 > 0.35f ? ThreatRed : IceBlue);
            _treasureText.text = $"HAZİNE: {stolen} / {required}  (Toplam {total})";

            string hearts = "";
            for (int i = 0; i < maxHealth; i++) hearts += i < health ? "♥" : "♡";
            _healthText.text = $"CAN: {hearts}";

            _distText.text = lastEchoDist >= 0f ? $"DERİNLİK: {lastEchoDist:F1} m" : "DERİNLİK: --";
            _distText.color = Color.Lerp(IceBlue, ThreatRed, threatBlend01);

            bool showThreat = threatBlend01 > 0.28f;
            _threatAlertText.gameObject.SetActive(showThreat);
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

            // Subtle edge glow only when owl is genuinely close
            float overlayAlpha = Mathf.Clamp01((threatBlend01 - 0.35f) / 0.65f) * 0.12f;
            _threatFlashOverlay.color = new Color(0.85f, 0.04f, 0.04f, overlayAlpha);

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
            img.color = new Color(0.04f, 0.20f, 0.42f, 0.90f);
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.45f, 0.90f, 1.0f, 0.9f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            var btn = go.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = new Color(0.04f, 0.20f, 0.42f, 0.90f);
            colors.highlightedColor = new Color(0.08f, 0.36f, 0.72f, 0.95f);
            colors.pressedColor = new Color(0.16f, 0.56f, 0.92f, 1f);
            btn.colors = colors;

            var txt = CreateText(go.transform, "Label", label, 24, FontStyle.Bold, IceBlue, TextAnchor.MiddleCenter);
            SetRect(txt.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            txt.rectTransform.offsetMin = Vector2.zero;
            txt.rectTransform.offsetMax = Vector2.zero;
            return btn;
        }

        private Image CreateBar(Transform parent, string name, Vector2 anchor, Vector2 size, Vector2 pos, Color fillColor, Vector2? customPivot = null)
        {
            var bgGo = new GameObject(name + "_BG");
            bgGo.transform.SetParent(parent, false);
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.color = new Color(0.15f, 0.32f, 0.58f, 0.28f);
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
