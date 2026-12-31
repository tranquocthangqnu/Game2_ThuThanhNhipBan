using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Game2.Core;

namespace Game2.Gameplay
{
    public class Game2UIController : MonoBehaviour
    {
        public Game2GameManager GM;
        public Game2SpriteCatalog Catalog;

        private Canvas _canvas;
        private RectTransform _safeRoot;

        private Sprite _lockChainSprite;
        private Sprite _whiteUiSprite;

        // Screen Panels
        private GameObject _lobbyPanel;
        private GameObject _characterPanel;
        private GameObject _towerWallPanel;
        private GameObject _chapterMapPanel;
        private GameObject _battleHudPanel;
        private GameObject _upgradePanel;
        private GameObject _pausePanel;
        private GameObject _settingsPanel;
        private GameObject _calibrationPanel;
        private GameObject _resultPanel;
        private GameObject _bottomNavBar;
        private GameObject _topMetaBar;
        private GameObject _autoTestBadge;

        // Tower & Wall loadout/synergy
        private TMP_Text _synergyPreviewText;
        private Image _tCannonSelBorder, _tIceSelBorder, _tLightSelBorder;
        private TMP_Text _tIceStats, _tLightStats, _tIceBtnTxt, _tLightBtnTxt;
        private Button _tIceBtn, _tLightBtn;

        // Chapter selector (10 chapters x 12 stages)
        private int _viewedChapterIndex = 1;
        private TMP_Text _chapterTitleText, _chapterDiffText;
        private TMP_Text[] _stageNodeLabels = new TMP_Text[12];
        private Image[] _stageNodeImages = new Image[12];
        private Sprite _unlockedMedSprite, _lockedMedSprite;

        // Đợt A Battle HUD additions
        private Image _heatBarFill, _ultEnergyFill;
        private GameObject _feverBanner, _sweetSpotBadge, _introBanner, _onboardingPanel;
        private TMP_Text _heatText, _synergyHudText, _introBannerText, _onboardingText, _ultHintText;

        // Calibration modal
        private Slider _calAudioSlider, _calInputSlider;
        private TMP_Text _calAudioText, _calInputText, _calStatusText;
        private Image _calTestRing;

        // Upgrade card tags / downsides / reroll
        private TMP_Text[] _cardTagBadge = new TMP_Text[3];
        private GameObject[] _cardDownsideBg = new GameObject[3];
        private TMP_Text[] _cardDownsideTxt = new TMP_Text[3];
        private Button _rerollBtn;
        private TMP_Text _rerollBtnTxt;

        // Settings additions
        private Button _reduceFxBtn, _langBtn;
        private TMP_Text _reduceFxTxt, _langTxt;

        // Result additions
        private TMP_Text _resultChallengeCodeTxt;

        // Top meta bar
        private TMP_Text _metaBlueText, _metaDiamondText, _metaGoldText, _avatarLvText;

        // Lobby & submenu toasts
        private TMP_Text _globalToastText;
        private GameObject _globalToastBg;
        private float _toastTimer;

        // Character screen
        private TMP_Text _charStatsText, _gunStatsText, _gunUpgradeBtnText;
        private Button _gunUpgradeBtn;

        // Tower + Wall screen
        private TMP_Text _tMachineStats, _tCannonStats, _wallStats;
        private TMP_Text _tMachineBtnTxt, _tCannonBtnTxt, _wallBtnTxt;
        private Button _tMachineBtn, _tCannonBtn, _wallBtn;

        // Chapter map
        private TMP_Text _chapterStarsText;
        private Image[] _stage1Stars = new Image[3];

        // Battle HUD
        private Image _wallHpFill, _wallHpWarnBorder;
        private GameObject _wallDangerBadge;
        private TMP_Text _wallHpText, _waveText;
        private TMP_Text _chainText, _chainDeltaText, _milestoneText, _battleGoldText, _ultCostText;
        private Image _chainFill, _rhythmBtnIcon;
        private Image _rhythmOverheatBarFill;
        private GameObject _rhythmOverheatBarRoot;
        private Image _rhythmBtnBg;
        private TMP_Text _rhythmLblText;
        private Button _ultBtn, _rhythmBtn;
        private GameObject _bossBarRoot;
        private Image _bossHpFill;
        private TMP_Text _bossHpText, _bossSubStatusText;
        private Image _bossSubStatusBg;
        private TMP_Text _activeTierText;
        private TMP_Text _perfMiniText;

        // Between-Wave Upgrade Screen — STRICTLY 3 large cards
        private TMP_Text _upgradeCountdownText, _upgradeGoldText;
        private readonly List<BetweenWaveOffer> _currentOffers = new List<BetweenWaveOffer>(3);
        private Image[] _cardBg = new Image[3];
        private Image[] _cardIcon = new Image[3];
        private TMP_Text[] _cardPillar = new TMP_Text[3];
        private TMP_Text[] _cardTitle = new TMP_Text[3];
        private TMP_Text[] _cardLevel = new TMP_Text[3];
        private TMP_Text[] _cardDesc = new TMP_Text[3];
        private TMP_Text[] _cardPriceBadge = new TMP_Text[3];
        private TMP_Text[] _cardBtnTxt = new TMP_Text[3];
        private Button[] _cardBtn = new Button[3];

        // Settings
        private Button _musicToggleBtn, _sfxToggleBtn, _vibToggleBtn;
        private TMP_Text _musicToggleTxt, _sfxToggleTxt, _vibToggleTxt;
        private Button _qualLowBtn, _qualHighBtn;
        private Slider _offsetSlider;
        private TMP_Text _offsetValueText;

        // Result (enriched ornamental Victory/Defeat modal)
        private Image _resultCardBg, _resultHeaderBand, _resultCrestImg;
        private Sprite _victoryHeaderSprite, _defeatHeaderSprite;
        private TMP_Text _resultTitle, _resultSubBanner;
        private TMP_Text _resultWaveVal, _resultBestChainVal;
        private TMP_Text _resultGreatVal, _resultGoodVal, _resultMissVal;
        private GameObject _resultStarsRow;
        private GameObject _resultDefeatBanner;
        private Image[] _resultStars = new Image[3];
        private GameObject _resultRewardsBox;
        private TMP_Text _resultBlueVal, _resultDiaVal;
        private GameObject _resultDefeatTipBox;
        private GameObject _defeatUpgradeBtnGo;

        // UI dirty-tracking caches (zero GC string churn in Battle)
        private int _prevWallHpInt = -1, _prevWallMaxInt = -1, _prevWaveIdx = -1;
        private int _prevChain = -1, _prevGold = -1, _prevMilestone = -1;
        private int _prevBossHpInt = -1, _prevBossMaxInt = -1, _prevBossWpHits = -1;
        private int _prevFpsInt = -1, _prevEnemyCount = -1;
        private int _prevUltNeeded = -1, _prevChainDelta = int.MinValue;
        private string _prevTierStr = null;
        private int _prevHeatPct = -1;
        private bool _prevHeatSweet;
        private string _prevSynergyStr = null;
        private bool _prevFeverActive, _prevFeverBoss;
        private bool _prevIntroActive;
        private string _prevIntroStr = null;
        private int _prevOnbStep = -1;
        private int _prevTierTenths = -1;
        private int _prevUltReadyState = -1;

        private bool _built;

        private void Start()
        {
            if (GM == null) GM = FindAnyObjectByType<Game2GameManager>();
            if (Catalog == null && GM != null) Catalog = GM.SpriteCatalog;
            if (!_built) BuildUI();
            if (GM != null)
            {
                GM.OnStateChanged += OnStateChanged;
                GM.OnHudUpdated += RefreshCurrentView;
                OnStateChanged(GM.CurrentState);
            }
        }

        private void OnDestroy()
        {
            if (GM != null)
            {
                GM.OnStateChanged -= OnStateChanged;
                GM.OnHudUpdated -= RefreshCurrentView;
            }
        }

        private void Update()
        {
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _globalToastBg != null) _globalToastBg.SetActive(false);
            }

            if (GM != null && GM.CurrentState == GameScreenState.Battle && _rhythmBtnIcon != null)
            {
                // Subtle secondary button pulse synced to BattleRealtime (NO second cyan rhythm ring!)
                double now = GM.BattleRealtime;
                float bp = GM.Rhythm.GetBeatProgress01(now);
                bool overheated = GM.Rhythm.IsOverheated(now);
                bool nearBeat = bp > 0.86f || bp < 0.14f;
                float sc = nearBeat ? 1.06f : 0.96f;
                _rhythmBtnIcon.rectTransform.localScale = Vector3.one * sc;

                if (overheated)
                {
                    float ohP = GM.Rhythm.GetOverheatProgress01(now);
                    float rem = GM.Rhythm.GetOverheatRemaining(now);
                    if (_rhythmBtnBg != null) _rhythmBtnBg.color = new Color(0.66f, 0.14f, 0.12f, 0.96f);
                    _rhythmBtnIcon.color = new Color(1f, 0.56f, 0.24f, 0.92f);
                    if (_rhythmOverheatBarRoot != null)
                    {
                        _rhythmOverheatBarRoot.SetActive(true);
                        _rhythmOverheatBarFill.fillAmount = ohP;
                    }
                    if (_rhythmLblText != null)
                    {
                        _rhythmLblText.text = $"HỒI {rem:0.0}s";
                        _rhythmLblText.color = new Color(1f, 0.94f, 0.30f);
                    }
                }
                else
                {
                    if (_rhythmBtnBg != null) _rhythmBtnBg.color = Color.white;
                    _rhythmBtnIcon.color = nearBeat
                        ? new Color(1f, 0.92f, 0.34f, 1f)
                        : new Color(0.95f, 0.86f, 0.58f, 0.94f);
                    if (_rhythmOverheatBarRoot != null) _rhythmOverheatBarRoot.SetActive(false);
                    if (_rhythmLblText != null)
                    {
                        _rhythmLblText.text = LocalizationService.T("hud.tap_rhythm");
                        _rhythmLblText.color = nearBeat ? new Color(1f, 0.94f, 0.42f) : Color.white;
                    }
                }
            }

            if (GM != null && GM.CurrentState == GameScreenState.Calibration && _calTestRing != null)
            {
                float cProg = (float)((GM.CalibrationClock % GM.Config.rhythmCycleSeconds) / GM.Config.rhythmCycleSeconds);
                float scale = Mathf.Lerp(1.35f, 0.48f, cProg);
                _calTestRing.rectTransform.localScale = Vector3.one * scale;
                bool near = cProg > 0.86f || cProg < 0.14f;
                _calTestRing.color = near ? new Color(1f, 0.92f, 0.24f, 1f) : new Color(0.32f, 0.94f, 1f, 0.92f);
                if (_calStatusText != null)
                    _calStatusText.text = GM.IsAutoCalibrating
                        ? LocalizationService.T("cal.auto_prog", GM.CalibrationSamplesMs.Count)
                        : $"Tổng độ trễ: {GM.Save.audioOffsetMs + GM.Save.inputOffsetMs}ms";
            }
        }

        public void BuildUI()
        {
            if (_built) return;
            _built = true;

            _lockChainSprite = CreateLockChainBadgeSprite();
            _whiteUiSprite = CreateSolidUiSprite();

            _canvas = GetComponent<Canvas>();
            if (_canvas == null) _canvas = gameObject.AddComponent<Canvas>();
            var cam = (GM != null && GM.MainCamera != null) ? GM.MainCamera : Camera.main;
            if (cam != null)
            {
                _canvas.renderMode = RenderMode.ScreenSpaceCamera;
                _canvas.worldCamera = cam;
                _canvas.planeDistance = 5f;
            }
            else
            {
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }
            _canvas.sortingOrder = 100;

            var scaler = GetComponent<CanvasScaler>();
            if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            // Match Width (0.0) so portrait safe margins, buttons, and font sizes stay identical across 9:16, 9:19.5, 9:20
            scaler.matchWidthOrHeight = 0.0f;

            if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();

            var safeGo = new GameObject("SafeAreaRoot", typeof(RectTransform), typeof(SafeAreaFitter));
            safeGo.transform.SetParent(transform, false);
            _safeRoot = safeGo.GetComponent<RectTransform>();
            safeGo.GetComponent<SafeAreaFitter>().Apply();

            BuildTopMetaBar();
            BuildBottomNavBar();
            BuildLobbyPanel();
            BuildCharacterPanel();
            BuildTowerWallPanel();
            BuildChapterMapPanel();
            BuildBattleHudPanel();
            BuildUpgradePanel();
            BuildPausePanel();
            BuildSettingsPanel();
            BuildCalibrationPanel();
            BuildResultPanel();
            BuildGlobalToast();
            BuildAutoTestBadge();
        }

        private void BuildAutoTestBadge()
        {
            var rt = CreateStyledPanel(_safeRoot, "AutoTestBadge", new Vector2(0.435f, 0.892f), new Vector2(0.640f, 0.920f), new Color(0.08f, 0.14f, 0.24f, 0.90f), new Color(1f, 0.78f, 0.22f, 0.95f));
            var img = rt.GetComponent<Image>();
            if (img != null) img.raycastTarget = false;
            var txt = CreateText(rt, "Txt", "AUTO TEST", 18, new Color(1f, 0.90f, 0.34f), TextAlignmentOptions.Center, Vector2.zero, Vector2.one, outline: true);
            if (txt != null) txt.raycastTarget = false;
            _autoTestBadge = rt.gameObject;
            _autoTestBadge.SetActive(GM != null && GM.IsAutoplayEnabled);
        }

        private void BuildGlobalToast()
        {
            var rt = CreateStyledPanel(_safeRoot, "GlobalToast", new Vector2(0.10f, 0.56f), new Vector2(0.90f, 0.625f), new Color(0.05f, 0.12f, 0.24f, 0.96f), new Color(0.96f, 0.80f, 0.30f, 1f));
            _globalToastBg = rt.gameObject;
            _globalToastText = CreateText(rt, "Txt", "", 28, new Color(1f, 0.93f, 0.38f), TextAlignmentOptions.Center, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f), outline: true);
            _globalToastBg.SetActive(false);
        }

        public void ShowLockedToastForCapture(string msg)
        {
            ShowToast(msg);
        }

        public void HideToast()
        {
            _toastTimer = 0f;
            if (_globalToastBg != null) _globalToastBg.SetActive(false);
        }

        private void ShowToast(string msg)
        {
            if (_globalToastBg == null || _globalToastText == null) return;
            _globalToastText.text = msg;
            _globalToastBg.SetActive(true);
            _globalToastBg.transform.SetAsLastSibling();
            _toastTimer = 2.0f;
        }

        private void OnStateChanged(GameScreenState state)
        {
            HideToast();
            _lobbyPanel.SetActive(state == GameScreenState.Lobby);
            _characterPanel.SetActive(state == GameScreenState.Character);
            _towerWallPanel.SetActive(state == GameScreenState.TowerWall);
            _chapterMapPanel.SetActive(state == GameScreenState.ChapterMap);
            bool showBattleHud = state == GameScreenState.Battle
                || state == GameScreenState.Upgrade
                || state == GameScreenState.Pause
                || (state == GameScreenState.Settings && (GM.StateBeforeSettings == GameScreenState.Battle || GM.StateBeforeSettings == GameScreenState.Pause))
                || (state == GameScreenState.Calibration && (GM.StateBeforeCalibration == GameScreenState.Battle || GM.StateBeforeCalibration == GameScreenState.Pause));
            _battleHudPanel.SetActive(showBattleHud);
            _upgradePanel.SetActive(state == GameScreenState.Upgrade);
            _pausePanel.SetActive(state == GameScreenState.Pause);
            _settingsPanel.SetActive(state == GameScreenState.Settings);
            if (_calibrationPanel != null) _calibrationPanel.SetActive(state == GameScreenState.Calibration);
            _resultPanel.SetActive(state == GameScreenState.Victory || state == GameScreenState.Defeat);

            bool showMeta = state == GameScreenState.Lobby || state == GameScreenState.Character || state == GameScreenState.TowerWall || state == GameScreenState.ChapterMap;
            _topMetaBar.SetActive(showMeta);
            _bottomNavBar.SetActive(showMeta && state != GameScreenState.ChapterMap);

            if (state == GameScreenState.Upgrade) RollUpgradeOffers();
            if (state == GameScreenState.Settings) SyncSettingsUI();
            if (state == GameScreenState.Calibration) SyncCalibrationUI();
            if (_autoTestBadge != null)
            {
                _autoTestBadge.SetActive(GM != null && GM.IsAutoplayEnabled);
                if (_autoTestBadge.activeSelf) _autoTestBadge.transform.SetAsLastSibling();
            }
            // Force immediate Battle HUD refresh so HP/warning banner never carry over across replays.
            _prevWallHpInt = -1;
            _prevWallMaxInt = -1;
            RefreshCurrentView();
        }

        private void RollUpgradeOffers()
        {
            _currentOffers.Clear();
            var built = GM.GetBetweenWaveOffers();
            for (int i = 0; i < 3 && i < built.Count; i++)
                _currentOffers.Add(built[i]);
        }

        public void RefreshCurrentView()
        {
            if (GM == null || GM.Save == null) return;

            var state = GM.CurrentState;
            bool inMeta = state == GameScreenState.Lobby || state == GameScreenState.Character || state == GameScreenState.TowerWall || state == GameScreenState.ChapterMap;

            if (inMeta)
            {
                // Meta top bar
                _avatarLvText.text = $"Lv.{GM.Save.heroLevel}";
                _metaGoldText.text = "150";
                _metaBlueText.text = GM.Save.goldBlue.ToString();
                _metaDiamondText.text = GM.Save.diamond.ToString();
            }

            if (state == GameScreenState.Character)
            {
                float heroDmg = GM.Config.heroBaseDamage * (1f + (GM.Save.heroLevel - 1) * 0.10f + (GM.Save.gunLevel - 1) * 0.12f);
                _charStatsText.text = $"CHIẾN BINH XANH\nCấp: {GM.Save.heroLevel}\nSát thương: {Mathf.RoundToInt(heroDmg)}\nChu kỳ nhịp: {GM.Config.rhythmCycleSeconds:0.00}s";
                _gunStatsText.text = $"SÚNG TRƯỜNG HỢP KÍCH\nCấp {GM.Save.gunLevel}\n• Great (≤90ms): 150%\n• Good (91–210ms): 100%\n• Miss (>210ms): 50%\n• Chí mạng: +{5 + GM.Save.gunLevel}%";
                int gCost = GM.GetMetaGunUpgradeCost();
                _gunUpgradeBtnText.text = $"Nâng cấp ({gCost} Xanh)";
                _gunUpgradeBtn.interactable = GM.Save.goldBlue >= gCost;
            }
            else if (state == GameScreenState.TowerWall)
            {
                var cDef = GM.Config.GetTower(TowerKind.Cannon);
                var iDef = GM.Config.GetTower(TowerKind.Ice);
                var lDef = GM.Config.GetTower(TowerKind.Lightning);
                float cDmg = cDef.baseDamage * (1f + (GM.Save.towerCannonLevel - 1) * 0.12f);
                float iDmg = iDef.baseDamage * (1f + (GM.Save.towerIceLevel - 1) * 0.12f);
                float lDmg = lDef.baseDamage * (1f + (GM.Save.towerLightningLevel - 1) * 0.12f);
                float wHp = GM.Config.baseWallMaxHp + (GM.Save.wallLevel - 1) * 400f;

                _tCannonStats.text = $"PHÁO NỔ Lv.{GM.Save.towerCannonLevel}\nST: {cDmg:0} • Nổ vùng";
                if (_tIceStats != null) _tIceStats.text = $"THÁP BĂNG Lv.{GM.Save.towerIceLevel}\nST: {iDmg:0} • Đóng băng";
                if (_tLightStats != null) _tLightStats.text = $"THÁP SÉT Lv.{GM.Save.towerLightningLevel}\nST: {lDmg:0} • Nhảy 3-5";
                _wallStats.text = $"THÀNH PHÁO ĐÀI Lv.{GM.Save.wallLevel}\nMáu tối đa: {wHp:0}\nMặt thành kín, chống leo";

                int cc = GM.GetMetaTowerCannonCost();
                int ic = GM.GetMetaTowerIceCost();
                int lc = GM.GetMetaTowerLightningCost();
                int wc = GM.GetMetaWallCost();
                _tCannonBtnTxt.text = $"Nâng ({cc})";
                if (_tIceBtnTxt != null) _tIceBtnTxt.text = $"Nâng ({ic})";
                if (_tLightBtnTxt != null) _tLightBtnTxt.text = $"Nâng ({lc})";
                _wallBtnTxt.text = $"Nâng cấp\n({wc} Xanh)";
                _tCannonBtn.interactable = GM.Save.goldBlue >= cc;
                if (_tIceBtn != null) _tIceBtn.interactable = GM.Save.goldBlue >= ic;
                if (_tLightBtn != null) _tLightBtn.interactable = GM.Save.goldBlue >= lc;
                _wallBtn.interactable = GM.Save.goldBlue >= wc;

                bool selC = GM.Save.selectedTowerLeft == TowerKind.Cannon || GM.Save.selectedTowerRight == TowerKind.Cannon;
                bool selI = GM.Save.selectedTowerLeft == TowerKind.Ice || GM.Save.selectedTowerRight == TowerKind.Ice;
                bool selL = GM.Save.selectedTowerLeft == TowerKind.Lightning || GM.Save.selectedTowerRight == TowerKind.Lightning;
                if (_tCannonSelBorder != null) _tCannonSelBorder.color = selC ? new Color(1f, 0.62f, 0.16f, 1f) : new Color(0.32f, 0.42f, 0.56f, 0.55f);
                if (_tIceSelBorder != null) _tIceSelBorder.color = selI ? new Color(0.24f, 0.94f, 1f, 1f) : new Color(0.32f, 0.42f, 0.56f, 0.55f);
                if (_tLightSelBorder != null) _tLightSelBorder.color = selL ? new Color(0.76f, 0.36f, 1f, 1f) : new Color(0.32f, 0.42f, 0.56f, 0.55f);

                if (_synergyPreviewText != null)
                {
                    var syn = TowerSynergyRules.Resolve(GM.Save.selectedTowerLeft, GM.Save.selectedTowerRight);
                    _synergyPreviewText.text = $"CỘNG HƯỞNG: {syn.Title}  •  {syn.ShortDesc}";
                }
            }
            else if (state == GameScreenState.ChapterMap)
            {
                RefreshChapterMapView();
            }

            bool inBattleView = state == GameScreenState.Battle || state == GameScreenState.Upgrade || state == GameScreenState.Pause;
            if (inBattleView)
            {
                // Battle HUD — Wall HP + Low HP alert (strictly threshold-based, never sticks ON after replay)
                float hpRatio = Mathf.Clamp01(GM.WallHp / Mathf.Max(1f, GM.WallMaxHp));
                bool wallAlert = CombatRules.IsWallDangerActive(GM.WallHp, GM.WallMaxHp);
                _wallHpFill.fillAmount = hpRatio;
                _wallHpFill.color = hpRatio > 0.5f
                    ? new Color(0.24f, 0.90f, 0.36f)
                    : (hpRatio > 0.35f ? new Color(1f, 0.72f, 0.14f) : new Color(0.96f, 0.22f, 0.18f));
                int wHpInt = Mathf.CeilToInt(GM.WallHp);
                int wMaxInt = Mathf.CeilToInt(GM.WallMaxHp);
                if (wHpInt != _prevWallHpInt || wMaxInt != _prevWallMaxInt)
                {
                    _prevWallHpInt = wHpInt;
                    _prevWallMaxInt = wMaxInt;
                    _wallHpText.text = $"THÀNH {wHpInt} / {wMaxInt}";
                }
                if (_wallHpWarnBorder != null)
                {
                    float pulse = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 8f));
                    _wallHpWarnBorder.color = wallAlert ? new Color(1f, 0.22f, 0.16f, pulse) : new Color(1f, 0.22f, 0.16f, 0f);
                }
                if (_wallDangerBadge != null) _wallDangerBadge.SetActive(wallAlert);

                if (GM.CurrentWaveIndex != _prevWaveIdx)
                {
                    _prevWaveIdx = GM.CurrentWaveIndex;
                    _waveText.text = $"ĐỢT {GM.CurrentWaveIndex + 1}/{GM.TotalWaves}";
                }

                if (GM.Chain.CurrentChain != _prevChain)
                {
                    _prevChain = GM.Chain.CurrentChain;
                    _chainText.text = $"Chuỗi x{_prevChain}";
                }
                if (_chainDeltaText != null)
                {
                    if (GM.LastChainDeltaTimer > 0f && GM.LastChainDelta != 0)
                    {
                        _chainDeltaText.gameObject.SetActive(true);
                        if (GM.LastChainDelta != _prevChainDelta)
                        {
                            _prevChainDelta = GM.LastChainDelta;
                            _chainDeltaText.text = GM.LastChainDelta > 0 ? $"+{GM.LastChainDelta}" : $"{GM.LastChainDelta}";
                            _chainDeltaText.color = GM.LastChainDelta > 0 ? new Color(0.32f, 1f, 0.55f) : new Color(1f, 0.30f, 0.24f);
                        }
                    }
                    else
                    {
                        _chainDeltaText.gameObject.SetActive(false);
                    }
                }
                _chainFill.fillAmount = GM.Chain.GetMilestoneProgress01();
                int ms = GM.Chain.GetNextMilestoneTarget();
                if (ms != _prevMilestone)
                {
                    _prevMilestone = ms;
                    _milestoneText.text = $"Mốc: {ms}";
                }
                string tierLbl = ChainSystem.GetTierLabel(GM.Chain.ActiveTier);
                int tierTenths = string.IsNullOrEmpty(tierLbl) ? 0 : Mathf.CeilToInt(GM.Chain.TierRemainingSeconds * 10f);
                if (tierLbl != _prevTierStr || tierTenths != _prevTierTenths)
                {
                    _prevTierStr = tierLbl;
                    _prevTierTenths = tierTenths;
                    _activeTierText.text = string.IsNullOrEmpty(tierLbl) ? "" : $"{tierLbl} ({tierTenths * 0.1f:0.0}s)";
                }
                if (GM.BattleGold != _prevGold)
                {
                    _prevGold = GM.BattleGold;
                    _battleGoldText.text = $"Vàng: {_prevGold}";
                }

                if (_ultEnergyFill != null && GM.UltEnergy != null)
                    _ultEnergyFill.fillAmount = GM.UltEnergy.Fill01;

                bool ultReady = GM.UltEnergy != null && GM.UltEnergy.IsReady;
                if (ultReady)
                {
                    if (_prevUltNeeded != 0)
                    {
                        _prevUltNeeded = 0;
                        _ultCostText.text = LocalizationService.T("hud.ult_ready");
                    }
                    int readyState = GM.CanTriggerTrueUltimate ? 2 : 1;
                    if (readyState != _prevUltReadyState)
                    {
                        _prevUltReadyState = readyState;
                        _ultBtn.interactable = true;
                        _ultBtn.image.color = readyState == 2 ? new Color(1f, 0.78f, 0.35f, 1f) : Color.white;
                        if (_ultHintText != null) _ultHintText.text = readyState == 2 ? LocalizationService.T("hud.ult_true_hint") : "CHẠM: KHÔNG TRỪ CHUỖI";
                    }
                }
                else
                {
                    int pct = GM.UltEnergy != null ? Mathf.RoundToInt(GM.UltEnergy.Fill01 * 100f) : 0;
                    if (pct != _prevUltNeeded)
                    {
                        _prevUltNeeded = pct;
                        _ultCostText.text = $"{pct}%";
                    }
                    if (_prevUltReadyState != 0)
                    {
                        _prevUltReadyState = 0;
                        _ultBtn.interactable = false;
                        _ultBtn.image.color = new Color(0.55f, 0.56f, 0.64f, 0.96f);
                        if (_ultHintText != null) _ultHintText.text = "";
                    }
                }

                // Fever / Heat / Synergy / Intro / Onboarding banners (dirty-checked for zero GC!)
                if (_heatBarFill != null && GM.WeaponHeat != null)
                {
                    _heatBarFill.fillAmount = GM.WeaponHeat.Heat01;
                    int hPct = Mathf.RoundToInt(GM.WeaponHeat.Heat01 * 100f);
                    bool hSweet = GM.WeaponHeat.IsSweetSpot;
                    if (hPct != _prevHeatPct || hSweet != _prevHeatSweet)
                    {
                        _prevHeatPct = hPct;
                        _prevHeatSweet = hSweet;
                        _heatBarFill.color = hSweet
                            ? new Color(1f, 0.52f, 0.12f)
                            : (GM.WeaponHeat.Heat01 > 0.95f ? new Color(1f, 0.20f, 0.14f) : new Color(0.32f, 0.78f, 1f));
                        if (_heatText != null)
                            _heatText.text = hSweet ? "NHIỆT NGỌT +35%" : $"NHIỆT {hPct}%";
                    }
                }
                if (_feverBanner != null && GM.Fever != null)
                {
                    bool fAct = GM.Fever.IsActive;
                    bool fBoss = GM.BossActive;
                    if (fAct != _prevFeverActive || fBoss != _prevFeverBoss)
                    {
                        _prevFeverActive = fAct;
                        _prevFeverBoss = fBoss;
                        _feverBanner.SetActive(fAct);
                        if (fAct)
                        {
                            var fRt = _feverBanner.GetComponent<RectTransform>();
                            if (fBoss)
                                SetAnchors(fRt, new Vector2(0.30f, 0.742f), new Vector2(0.70f, 0.778f));
                            else
                                SetAnchors(fRt, new Vector2(0.30f, 0.852f), new Vector2(0.70f, 0.888f));
                        }
                    }
                }
                if (_sweetSpotBadge != null && _sweetSpotBadge.activeSelf)
                    _sweetSpotBadge.SetActive(false); // already displayed clearly inside HeatBox!
                if (_synergyHudText != null)
                {
                    string synStr = GM.ActiveSynergy.Kind != TowerSynergyKind.None ? $"★ {GM.ActiveSynergy.Title}" : "";
                    if (synStr != _prevSynergyStr)
                    {
                        _prevSynergyStr = synStr;
                        _synergyHudText.text = synStr;
                    }
                }
                if (_introBanner != null)
                {
                    bool iAct = GM.IntroBannerTimer > 0f;
                    if (iAct != _prevIntroActive || (iAct && GM.IntroBannerText != _prevIntroStr))
                    {
                        _prevIntroActive = iAct;
                        _prevIntroStr = GM.IntroBannerText;
                        _introBanner.SetActive(iAct);
                        if (iAct && _introBannerText != null)
                            _introBannerText.text = GM.IntroBannerText;
                    }
                }
                if (_onboardingPanel != null)
                {
                    int onbStep = state == GameScreenState.Battle && (GM.OnboardingStep == 1 || GM.OnboardingStep == 2) ? GM.OnboardingStep : 0;
                    if (onbStep != _prevOnbStep)
                    {
                        _prevOnbStep = onbStep;
                        _onboardingPanel.SetActive(onbStep != 0);
                        if (onbStep != 0 && _onboardingText != null)
                            _onboardingText.text = onbStep == 1 ? LocalizationService.T("onb.bubble1") : LocalizationService.T("onb.bubble2");
                    }
                }

                // Distinct Boss HP bar + sub-status strip
                _bossBarRoot.SetActive(GM.BossActive);
                if (GM.BossActive)
                {
                    _bossHpFill.fillAmount = Mathf.Clamp01(GM.BossHp / Mathf.Max(1f, GM.BossMaxHp));
                    int bHp = Mathf.CeilToInt(GM.BossHp);
                    int bMax = Mathf.CeilToInt(GM.BossMaxHp);
                    if (bHp != _prevBossHpInt || bMax != _prevBossMaxInt)
                    {
                        _prevBossHpInt = bHp;
                        _prevBossMaxInt = bMax;
                        _bossHpText.text = $"BOSS RỒNG TỐI  {bHp} / {bMax}";
                    }

                    if (GM.BossStunRemaining > 0f)
                    {
                        _bossSubStatusBg.color = new Color(0.65f, 0.45f, 0.04f, 0.96f);
                        _bossSubStatusText.text = $"⚡ BOSS ĐANG CHOÁNG ({GM.BossStunRemaining:0.0}s)!";
                        _bossSubStatusText.color = new Color(1f, 0.96f, 0.45f);
                        _prevBossWpHits = -2;
                    }
                    else if (GM.BossTelegraphActive)
                    {
                        _bossSubStatusBg.color = new Color(0.72f, 0.08f, 0.08f, 0.96f);
                        _bossSubStatusText.text = $"⚠ SẮP ĐẬP THÀNH! Bắn Great vào điểm yếu ({GM.BossWeakpointHits}/3)";
                        _bossSubStatusText.color = new Color(1f, 0.92f, 0.35f);
                        _prevBossWpHits = -3;
                    }
                    else if (GM.BossWeakpointHits != _prevBossWpHits)
                    {
                        _prevBossWpHits = GM.BossWeakpointHits;
                        string dots = GM.BossWeakpointHits switch { 1 => "● ○ ○", 2 => "● ● ○", _ => "○ ○ ○" };
                        _bossSubStatusBg.color = new Color(0.16f, 0.06f, 0.14f, 0.92f);
                        _bossSubStatusText.text = $"ĐIỂM YẾU: {dots}  ({GM.BossWeakpointHits}/3 Great → Choáng)";
                        _bossSubStatusText.color = new Color(1f, 0.80f, 0.78f);
                    }
                }

                if (_perfMiniText != null && GM.Battlefield != null)
                {
                    int fps = Mathf.RoundToInt(GM.CurrentFps);
                    int ec = GM.Battlefield.ActiveEnemyCount;
                    if (fps != _prevFpsInt || ec != _prevEnemyCount)
                    {
                        _prevFpsInt = fps;
                        _prevEnemyCount = ec;
                        _perfMiniText.text = $"{fps} FPS | Q:{ec}";
                    }
                }
            }

            // Between-Wave Upgrade Screen — ALWAYS re-roll offers from live state so purchases update immediately!
            if (state == GameScreenState.Upgrade)
            {
                RollUpgradeOffers();
                _upgradeCountdownText.text = $"Tự động bắt đầu sau: {Mathf.Max(0, Mathf.CeilToInt(GM.UpgradeCountdown)):00}s";
                _upgradeGoldText.text = $"Vàng trận: {GM.BattleGold}   •   Máu thành: {Mathf.CeilToInt(GM.WallHp)}/{Mathf.CeilToInt(GM.WallMaxHp)}";

                for (int i = 0; i < 3 && i < _currentOffers.Count; i++)
                {
                    var offer = _currentOffers[i];
                    bool maxed = offer.RemainingPurchases <= 0;
                    bool canAfford = !maxed && GM.BattleGold >= offer.Cost;

                    _cardPillar[i].text = offer.PillarLabel;
                    _cardTitle[i].text = offer.Title;
                    _cardLevel[i].text = offer.LevelText;
                    _cardDesc[i].text = offer.EffectText;
                    _cardPriceBadge[i].text = maxed ? "ĐÃ ĐẠT TỐI ĐA" : (offer.Cost == 0 ? "MIỄN PHÍ (GIAO KÈO)" : $"Giá: {offer.Cost} Vàng");
                    if (_cardIcon[i] != null) _cardIcon[i].sprite = Catalog.Get(offer.IconKey);
                    if (_cardTagBadge[i] != null)
                    {
                        string tName = UpgradeOfferRules.GetTagDisplayName(offer.Tag);
                        int tCount = offer.Tag != CardTag.None ? GM.GetTagCount(offer.Tag) : 0;
                        _cardTagBadge[i].text = string.IsNullOrEmpty(tName) ? "" : $"{tName} {tCount}/3";
                    }
                    if (_cardDownsideBg[i] != null)
                    {
                        bool hasDown = offer.IsPact && !string.IsNullOrEmpty(offer.DownsideText);
                        _cardDownsideBg[i].SetActive(hasDown);
                        if (hasDown && _cardDownsideTxt[i] != null) _cardDownsideTxt[i].text = offer.DownsideText;
                    }

                    // Affordability dimming: keep price & effect readable while clearly marking dimmed/unavailable!
                    if (maxed)
                    {
                        _cardBg[i].color = new Color(0.62f, 0.64f, 0.70f, 0.92f);
                        _cardIcon[i].color = new Color(0.72f, 0.72f, 0.76f, 0.90f);
                        _cardBtn[i].image.color = new Color(0.32f, 0.36f, 0.44f, 1f);
                        _cardBtnTxt[i].text = "ĐÃ TỐI ĐA";
                        _cardBtn[i].interactable = false;
                        _cardPriceBadge[i].color = new Color(0.85f, 0.88f, 0.94f);
                    }
                    else if (canAfford)
                    {
                        _cardBg[i].color = Color.white;
                        _cardIcon[i].color = Color.white;
                        _cardBtn[i].image.color = new Color(0.20f, 0.78f, 0.32f, 1f);
                        _cardBtnTxt[i].text = $"Mua {offer.Cost} Vàng";
                        _cardBtn[i].interactable = true;
                        _cardPriceBadge[i].color = new Color(1f, 0.92f, 0.32f);
                    }
                    else
                    {
                        _cardBg[i].color = new Color(0.56f, 0.58f, 0.66f, 0.90f);
                        _cardIcon[i].color = new Color(0.68f, 0.68f, 0.74f, 0.88f);
                        _cardBtn[i].image.color = new Color(0.42f, 0.24f, 0.26f, 1f);
                        _cardBtnTxt[i].text = $"Thiếu {offer.Cost - GM.BattleGold} Vàng";
                        _cardBtn[i].interactable = false;
                        _cardPriceBadge[i].color = new Color(1f, 0.62f, 0.56f);
                    }
                }
                if (_rerollBtn != null && _rerollBtnTxt != null)
                {
                    int rCost = GM.GetRerollCost();
                    _rerollBtnTxt.text = LocalizationService.T("upg.reroll", rCost);
                    _rerollBtn.interactable = GM.BattleGold >= rCost;
                }
            }

            // Result Modal (Victory & Defeat) — cached header sprites, zero per-refresh texture allocation
            if (state == GameScreenState.Victory)
            {
                if (_resultChallengeCodeTxt != null)
                    _resultChallengeCodeTxt.text = string.IsNullOrEmpty(GM.LastChallengeCode) ? "" : LocalizationService.T("res.challenge_code", GM.LastChallengeCode);
                _resultTitle.text = "CHIẾN THẮNG!";
                _resultTitle.color = new Color(1f, 0.90f, 0.30f);
                if (_resultHeaderBand != null && _victoryHeaderSprite != null)
                    _resultHeaderBand.sprite = _victoryHeaderSprite;
                if (_resultCrestImg != null)
                {
                    _resultCrestImg.sprite = Catalog.Get("ui_trophy");
                    _resultCrestImg.color = Color.white;
                }
                _resultSubBanner.text = $"CHƯƠNG 1 • HOÀN THÀNH {GM.TotalWaves}/{GM.TotalWaves} ĐỢT";
                _resultSubBanner.color = new Color(1f, 0.94f, 0.56f);
                _resultStarsRow.SetActive(true);
                if (_resultDefeatBanner != null) _resultDefeatBanner.SetActive(false);
                for (int i = 0; i < 3; i++)
                    _resultStars[i].sprite = Catalog.Get(i < GM.LastStars ? "ui_star_on" : "ui_star_off");
                _resultWaveVal.text = $"{GM.TotalWaves}/{GM.TotalWaves}";
                _resultBestChainVal.text = $"x{GM.Chain.BestChain}";
                _resultGreatVal.text = GM.Chain.GreatCount.ToString();
                _resultGoodVal.text = GM.Chain.GoodCount.ToString();
                _resultMissVal.text = GM.Chain.MissCount.ToString();
                _resultRewardsBox.SetActive(true);
                _resultBlueVal.text = $"+{GM.LastEarnedBlue}\nTiền xanh";
                _resultDiaVal.text = $"+{GM.LastEarnedDiamond}\nKim cương";
                _resultDefeatTipBox.SetActive(false);
                _defeatUpgradeBtnGo.SetActive(false);
            }
            else if (state == GameScreenState.Defeat)
            {
                _resultTitle.text = "THẤT BẠI";
                _resultTitle.color = new Color(1f, 0.40f, 0.34f);
                if (_resultHeaderBand != null && _defeatHeaderSprite != null)
                    _resultHeaderBand.sprite = _defeatHeaderSprite;
                if (_resultCrestImg != null)
                {
                    _resultCrestImg.sprite = Catalog.Get("wall_full");
                    _resultCrestImg.color = new Color(1f, 0.68f, 0.64f, 1f);
                }
                _resultSubBanner.text = "Lý do: Thành pháo đài đã vỡ (0 HP)";
                _resultSubBanner.color = new Color(1f, 0.78f, 0.74f);
                _resultStarsRow.SetActive(false);
                if (_resultDefeatBanner != null) _resultDefeatBanner.SetActive(true);
                _resultWaveVal.text = $"{GM.CurrentWaveIndex + 1}/{GM.TotalWaves}";
                _resultBestChainVal.text = $"x{GM.Chain.BestChain}";
                _resultGreatVal.text = GM.Chain.GreatCount.ToString();
                _resultGoodVal.text = GM.Chain.GoodCount.ToString();
                _resultMissVal.text = GM.Chain.MissCount.ToString();
                _resultRewardsBox.SetActive(false);
                _resultDefeatTipBox.SetActive(true);
                _defeatUpgradeBtnGo.SetActive(true);
            }
        }

        // ===== PANEL BUILDERS =====
        private void BuildTopMetaBar()
        {
            var bar = CreateStyledPanel(_safeRoot, "TopMetaBar", new Vector2(0.015f, 0.918f), new Vector2(0.985f, 0.995f), new Color(0.05f, 0.12f, 0.24f, 0.94f), new Color(0.92f, 0.76f, 0.30f, 0.75f));
            _topMetaBar = bar.gameObject;

            var av = CreateSpriteImage(bar, "Avatar", Catalog.Get("ui_nav_character"), new Vector2(0.025f, 0.08f), new Vector2(0.145f, 0.92f), true);
            var lvBg = CreatePillLabel(av.rectTransform, "Lv", "Lv.1", 23, new Color(1f, 0.92f, 0.35f), new Vector2(0.06f, -0.14f), new Vector2(0.94f, 0.30f));
            _avatarLvText = lvBg;

            CreateCurrencyPill(bar, "GoldPill", Catalog.Get("ui_icon_gold"), new Vector2(0.165f, 0.17f), new Vector2(0.365f, 0.83f), out _metaGoldText);
            CreateCurrencyPill(bar, "BluePill", Catalog.Get("ui_icon_blue"), new Vector2(0.385f, 0.17f), new Vector2(0.585f, 0.83f), out _metaBlueText);
            CreateCurrencyPill(bar, "DiaPill", Catalog.Get("ui_icon_diamond"), new Vector2(0.605f, 0.17f), new Vector2(0.805f, 0.83f), out _metaDiamondText);

            CreateSpriteButton(bar, "SettingsBtn", Catalog.Get("ui_btn_settings"), new Vector2(0.855f, 0.10f), new Vector2(0.975f, 0.90f), () => GM.OpenSettings());
        }

        private void BuildBottomNavBar()
        {
            var bar = CreateStyledPanel(_safeRoot, "BottomNavBar", new Vector2(0.015f, 0.005f), new Vector2(0.985f, 0.100f), new Color(0.05f, 0.12f, 0.24f, 0.96f), new Color(0.92f, 0.76f, 0.30f, 0.75f));
            _bottomNavBar = bar.gameObject;

            (string label, string icon, bool locked, Action onClick)[] items =
            {
                ("Nhân vật", "ui_nav_character", false, () => GM.SetScreen(GameScreenState.Character)),
                ("Súng", "ui_nav_gun", false, () => GM.SetScreen(GameScreenState.Character)),
                ("Tháp", "ui_nav_tower", false, () => GM.SetScreen(GameScreenState.TowerWall)),
                ("Thành", "ui_nav_wall", false, () => GM.SetScreen(GameScreenState.TowerWall)),
                ("Nhiệm vụ", "ui_nav_quest", true, () => ShowToast("Nhiệm vụ: Mở khi hoàn thành Chương 1")),
                ("Cửa hàng", "ui_nav_shop", true, () => ShowToast("Cửa hàng: Mở ở bản phát hành chính thức")),
            };

            float w = 1f / items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                float x0 = i * w + 0.008f;
                float x1 = (i + 1) * w - 0.008f;
                var b = CreateSpriteButton(bar, $"Nav_{i}", Catalog.Get(items[i].icon), new Vector2(x0, 0.26f), new Vector2(x1, 0.96f), items[i].onClick);
                if (items[i].locked)
                {
                    b.image.color = new Color(0.50f, 0.52f, 0.60f, 0.78f);
                    AddLockChainOverlay(b.GetComponent<RectTransform>(), 0.85f);
                }
                CreateText(
                    bar, $"NavLbl_{i}",
                    items[i].locked ? $"{items[i].label}\n(Khóa)" : items[i].label,
                    items[i].locked ? 19 : 21,
                    items[i].locked ? new Color(0.78f, 0.82f, 0.90f) : Color.white,
                    TextAlignmentOptions.Center,
                    new Vector2(x0, 0.01f), new Vector2(x1, 0.30f), outline: true);
            }
        }

        private void BuildLobbyPanel()
        {
            var p = CreateTransparentRoot(_safeRoot, "LobbyScreen");
            _lobbyPanel = p.gameObject;

            // Left side buttons: Unified Chapter Map hitbox (icon + label) & Gift
            var chapterHitGo = new GameObject("BtnChapter", typeof(RectTransform), typeof(Image), typeof(Button));
            chapterHitGo.transform.SetParent(p, false);
            var chapterHitRt = chapterHitGo.GetComponent<RectTransform>();
            SetAnchors(chapterHitRt, new Vector2(0.018f, 0.390f), new Vector2(0.268f, 0.548f));
            var chapterHitImg = chapterHitGo.GetComponent<Image>();
            chapterHitImg.color = new Color(0f, 0f, 0f, 0f);
            chapterHitImg.raycastTarget = true;
            var chapterHitBtn = chapterHitGo.GetComponent<Button>();
            chapterHitBtn.targetGraphic = chapterHitImg;
            chapterHitBtn.transition = Selectable.Transition.None;
            chapterHitBtn.onClick.AddListener(() => GM.SetScreen(GameScreenState.ChapterMap));

            var chapterIcon = CreateSpriteImage(chapterHitRt, "ChapterIcon", Catalog.Get("ui_btn_chapter"), new Vector2(0.068f, 0.316f), new Vector2(0.828f, 1.0f), true);
            chapterIcon.raycastTarget = false;
            var chapterLbl = CreatePillLabel(chapterHitRt, "LblChapter", "CHƯƠNG MAP", 23, Color.white, new Vector2(0.0f, 0.0f), new Vector2(1.0f, 0.304f));
            chapterLbl.raycastTarget = false;
            var chapterLblBg = chapterLbl.transform.parent.GetComponent<Image>();
            if (chapterLblBg != null) chapterLblBg.raycastTarget = false;

            CreateSpriteButton(p, "BtnGift", Catalog.Get("ui_gift"), new Vector2(0.035f, 0.278f), new Vector2(0.225f, 0.378f), () => ShowToast("Quà ngày: Đã sẵn sàng trong bản chính thức!"));
            CreatePillLabel(p, "LblGift", "QUÀ NGÀY", 23, new Color(1f, 0.94f, 0.55f), new Vector2(0.018f, 0.228f), new Vector2(0.268f, 0.276f));

            // Right side locked buttons: dimmed + horizontal chain & golden padlock (NO giant X!) + unlock toast!
            var ev = CreateSpriteButton(p, "BtnEvent", Catalog.Get("ui_chest"), new Vector2(0.775f, 0.440f), new Vector2(0.965f, 0.548f), () => ShowToast("Sự kiện: Mở khi đạt Lv.10"));
            ev.image.color = new Color(0.50f, 0.52f, 0.62f, 0.78f);
            AddLockChainOverlay(ev.GetComponent<RectTransform>(), 0.88f);
            CreatePillLabel(p, "LblEvent", "SỰ KIỆN (Khóa)", 21, new Color(0.92f, 0.94f, 1f), new Vector2(0.732f, 0.390f), new Vector2(0.982f, 0.438f));

            var rk = CreateSpriteButton(p, "BtnRank", Catalog.Get("ui_trophy"), new Vector2(0.775f, 0.278f), new Vector2(0.965f, 0.378f), () => ShowToast("Xếp hạng: Mở khi có chế độ trực tuyến"));
            rk.image.color = new Color(0.50f, 0.52f, 0.62f, 0.78f);
            AddLockChainOverlay(rk.GetComponent<RectTransform>(), 0.88f);
            CreatePillLabel(p, "LblRank", "XẾP HẠNG (Khóa)", 21, new Color(0.92f, 0.94f, 1f), new Vector2(0.732f, 0.228f), new Vector2(0.982f, 0.276f));

            // Primary PLAY button
            CreateSpriteButton(p, "BtnPlay", Catalog.Get("ui_btn_play"), new Vector2(0.20f, 0.145f), new Vector2(0.80f, 0.265f), () => GM.StartNewBattle());
            CreatePillLabel(p, "PlaySub", "CHƯƠNG 1 • ĐỢT 1–6", 25, new Color(1f, 0.94f, 0.60f), new Vector2(0.23f, 0.105f), new Vector2(0.77f, 0.147f));
        }

        private void BuildCharacterPanel()
        {
            var p = CreateBox(_safeRoot, "CharacterScreen", new Vector2(0, 0.098f), new Vector2(1, 0.915f), new Color(0.05f, 0.12f, 0.22f, 0.97f));
            _characterPanel = p.gameObject;

            CreateSpriteButton(p, "Back", Catalog.Get("ui_btn_back"), new Vector2(0.03f, 0.90f), new Vector2(0.15f, 0.98f), () => GM.SetScreen(GameScreenState.Lobby));
            CreatePillLabel(p, "Title", "NHÂN VẬT & SÚNG", 36, new Color(1f, 0.92f, 0.42f), new Vector2(0.19f, 0.902f), new Vector2(0.86f, 0.978f));

            // Left Hero card
            var leftCard = CreateSpriteImage(p, "HeroCard", Catalog.Get("ui_card_empty"), new Vector2(0.035f, 0.14f), new Vector2(0.48f, 0.85f), false);
            CreateSpriteImage(leftCard.rectTransform, "HeroImg", Catalog.Get("hero_idle"), new Vector2(0.08f, 0.36f), new Vector2(0.92f, 0.92f), true);
            _charStatsText = CreateText(leftCard.rectTransform, "CharStats", "", 26, Color.white, TextAlignmentOptions.Center, new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.36f), outline: true);

            // Right Gun card (generous padding so no text hits border)
            var rightCard = CreateSpriteImage(p, "GunCard", Catalog.Get("ui_card_empty"), new Vector2(0.52f, 0.14f), new Vector2(0.965f, 0.85f), false);
            CreateSpriteImage(rightCard.rectTransform, "GunImg", Catalog.Get("gun_main"), new Vector2(0.10f, 0.58f), new Vector2(0.90f, 0.89f), true);
            _gunStatsText = CreateText(rightCard.rectTransform, "GunStats", "", 23, Color.white, TextAlignmentOptions.Left, new Vector2(0.12f, 0.25f), new Vector2(0.88f, 0.56f), outline: true);

            _gunUpgradeBtn = CreateGlossyButton(rightCard.rectTransform, "BtnUpgGun", new Color(0.94f, 0.55f, 0.10f), new Vector2(0.10f, 0.13f), new Vector2(0.90f, 0.235f), () => GM.TryMetaUpgradeGun(), out _gunUpgradeBtnText, "Nâng cấp", 24);
            var swapBtn = CreateGlossyButton(rightCard.rectTransform, "BtnSwapLocked", new Color(0.32f, 0.36f, 0.44f), new Vector2(0.10f, 0.03f), new Vector2(0.90f, 0.112f), () => ShowToast("Đổi súng: Mở khi hoàn thành Chương 1"), out var swapLbl, "Đổi súng (Khóa)", 22);
            SetAnchors(swapLbl.rectTransform, new Vector2(0.06f, 0.06f), new Vector2(0.78f, 0.94f));
            AddLockChainBadgeRight(swapBtn.GetComponent<RectTransform>());
        }

        private void BuildTowerWallPanel()
        {
            var p = CreateBox(_safeRoot, "TowerWallScreen", new Vector2(0, 0.098f), new Vector2(1, 0.915f), new Color(0.05f, 0.12f, 0.22f, 0.97f));
            _towerWallPanel = p.gameObject;

            CreateSpriteButton(p, "Back", Catalog.Get("ui_btn_back"), new Vector2(0.03f, 0.90f), new Vector2(0.15f, 0.98f), () => GM.SetScreen(GameScreenState.Lobby));
            CreatePillLabel(p, "Title", "THÁP & CỘNG HƯỞNG", 34, new Color(1f, 0.92f, 0.42f), new Vector2(0.19f, 0.902f), new Vector2(0.86f, 0.978f));

            // Synergy Banner (shows active 2-of-3 tower combo!)
            var synBar = CreateStyledPanel(p, "SynergyPreview", new Vector2(0.035f, 0.80f), new Vector2(0.965f, 0.885f), new Color(0.08f, 0.22f, 0.40f, 0.96f), new Color(1f, 0.84f, 0.24f, 0.98f));
            _synergyPreviewText = CreateText(synBar, "Txt", "CỘNG HƯỞNG: MẢNH VỠ", 22, new Color(1f, 0.92f, 0.36f), TextAlignmentOptions.Center, new Vector2(0.03f, 0.08f), new Vector2(0.97f, 0.92f), outline: true);

            // 3 Selectable Towers: Pháo (cam), Băng (cyan/tuyết), Sét (tím-vàng/tia) — pick any 2!
            var cC = CreateStyledPanel(p, "CannonCard", new Vector2(0.025f, 0.34f), new Vector2(0.335f, 0.78f), new Color(0.14f, 0.12f, 0.14f, 0.96f), new Color(1f, 0.62f, 0.18f, 0.95f));
            _tCannonSelBorder = cC.GetComponent<Image>();
            var cBtn = cC.gameObject.AddComponent<Button>(); cBtn.targetGraphic = _tCannonSelBorder; cBtn.onClick.AddListener(() => GM.ToggleTowerInLoadout(TowerKind.Cannon));
            CreatePillLabel(cC, "ElemBadgeC", "● PHÁO NỔ", 16, new Color(1f, 0.86f, 0.36f), new Vector2(0.10f, 0.90f), new Vector2(0.90f, 0.975f));
            CreateSpriteImage(cC, "Img", Catalog.Get("tower_cannon"), new Vector2(0.12f, 0.47f), new Vector2(0.88f, 0.89f), true).raycastTarget = false;
            _tCannonStats = CreateText(cC, "Stats", "", 18, Color.white, TextAlignmentOptions.Center, new Vector2(0.05f, 0.23f), new Vector2(0.95f, 0.47f), outline: true);
            _tCannonBtn = CreateGlossyButton(cC, "BtnUpgC", new Color(0.94f, 0.55f, 0.10f), new Vector2(0.08f, 0.05f), new Vector2(0.92f, 0.20f), () => GM.TryMetaUpgradeTowerCannon(), out _tCannonBtnTxt, "Nâng", 19);

            var cI = CreateStyledPanel(p, "IceCard", new Vector2(0.345f, 0.34f), new Vector2(0.655f, 0.78f), new Color(0.04f, 0.18f, 0.30f, 0.96f), new Color(0.24f, 0.94f, 1f, 0.98f));
            _tIceSelBorder = cI.GetComponent<Image>();
            var iBtn = cI.gameObject.AddComponent<Button>(); iBtn.targetGraphic = _tIceSelBorder; iBtn.onClick.AddListener(() => GM.ToggleTowerInLoadout(TowerKind.Ice));
            CreatePillLabel(cI, "ElemBadgeI", "❄ BĂNG", 16, new Color(0.55f, 0.98f, 1f), new Vector2(0.10f, 0.90f), new Vector2(0.90f, 0.975f));
            CreateSpriteImage(cI, "Img", Catalog.Get("tower_ice") ?? Catalog.Get("tower_ice_locked"), new Vector2(0.12f, 0.47f), new Vector2(0.88f, 0.89f), true).raycastTarget = false;
            _tIceStats = CreateText(cI, "Stats", "", 18, Color.white, TextAlignmentOptions.Center, new Vector2(0.05f, 0.23f), new Vector2(0.95f, 0.47f), outline: true);
            _tIceBtn = CreateGlossyButton(cI, "BtnUpgI", new Color(0.10f, 0.72f, 0.94f), new Vector2(0.08f, 0.05f), new Vector2(0.92f, 0.20f), () => GM.TryMetaUpgradeTowerIce(), out _tIceBtnTxt, "Nâng", 19);

            var cL = CreateStyledPanel(p, "LightningCard", new Vector2(0.665f, 0.34f), new Vector2(0.975f, 0.78f), new Color(0.16f, 0.08f, 0.28f, 0.96f), new Color(0.76f, 0.38f, 1f, 0.98f));
            _tLightSelBorder = cL.GetComponent<Image>();
            var lBtn = cL.gameObject.AddComponent<Button>(); lBtn.targetGraphic = _tLightSelBorder; lBtn.onClick.AddListener(() => GM.ToggleTowerInLoadout(TowerKind.Lightning));
            CreatePillLabel(cL, "ElemBadgeL", "⚡ SÉT", 16, new Color(1f, 0.88f, 0.28f), new Vector2(0.10f, 0.90f), new Vector2(0.90f, 0.975f));
            CreateSpriteImage(cL, "Img", Catalog.Get("tower_lightning") ?? Catalog.Get("tower_lightning_locked"), new Vector2(0.12f, 0.47f), new Vector2(0.88f, 0.89f), true).raycastTarget = false;
            _tLightStats = CreateText(cL, "Stats", "", 18, Color.white, TextAlignmentOptions.Center, new Vector2(0.05f, 0.23f), new Vector2(0.95f, 0.47f), outline: true);
            _tLightBtn = CreateGlossyButton(cL, "BtnUpgL", new Color(0.58f, 0.26f, 0.92f), new Vector2(0.08f, 0.05f), new Vector2(0.92f, 0.20f), () => GM.TryMetaUpgradeTowerLightning(), out _tLightBtnTxt, "Nâng", 19);

            CreateText(p, "TipPair", "Chạm vào thẻ tháp để lắp 2 trong 3 tháp (không trùng loại)", 20, new Color(0.82f, 0.94f, 1f), TextAlignmentOptions.Center, new Vector2(0.04f, 0.27f), new Vector2(0.96f, 0.33f), outline: true);

            // Wall card (matched gold beveled frame)
            var cw = CreateStyledPanel(p, "WallCard", new Vector2(0.035f, 0.05f), new Vector2(0.965f, 0.255f), new Color(0.08f, 0.20f, 0.36f, 0.96f), new Color(0.94f, 0.78f, 0.30f, 0.96f));
            CreateSpriteImage(cw, "WallImg", Catalog.Get("wall_full"), new Vector2(0.03f, 0.10f), new Vector2(0.28f, 0.90f), true);
            _wallStats = CreateText(cw, "Stats", "", 24, Color.white, TextAlignmentOptions.Left, new Vector2(0.30f, 0.12f), new Vector2(0.69f, 0.88f), outline: true);
            _wallBtn = CreateGlossyButton(cw, "BtnUpgW", new Color(0.20f, 0.74f, 0.34f), new Vector2(0.70f, 0.18f), new Vector2(0.96f, 0.82f), () => GM.TryMetaUpgradeWall(), out _wallBtnTxt, "Nâng cấp", 23);
        }

        private void BuildChapterMapPanel()
        {
            var p = CreateBox(_safeRoot, "ChapterMapScreen", new Vector2(0, 0), new Vector2(1, 0.915f), new Color(0.05f, 0.14f, 0.24f, 0.98f));
            _chapterMapPanel = p.gameObject;

            CreateSpriteImage(p, "MapBg", Catalog.Get("bg_mountains_waterfalls"), new Vector2(0, 0), new Vector2(1, 1), false).color = new Color(0.62f, 0.74f, 0.90f, 0.62f);
            CreateSpriteButton(p, "Back", Catalog.Get("ui_btn_back"), new Vector2(0.03f, 0.905f), new Vector2(0.14f, 0.980f), () => GM.SetScreen(GameScreenState.Lobby));
            CreateGlossyButton(p, "PrevCh", new Color(0.16f, 0.38f, 0.62f), new Vector2(0.15f, 0.912f), new Vector2(0.24f, 0.974f), () => { _viewedChapterIndex = Mathf.Max(1, _viewedChapterIndex - 1); RefreshChapterMapView(); }, out _, "<", 28);
            _chapterTitleText = CreatePillLabel(p, "Title", "CHƯƠNG 1/10: PHÁO ĐÀI", 27, new Color(1f, 0.92f, 0.45f), new Vector2(0.25f, 0.908f), new Vector2(0.84f, 0.978f));
            CreateGlossyButton(p, "NextCh", new Color(0.16f, 0.38f, 0.62f), new Vector2(0.85f, 0.912f), new Vector2(0.95f, 0.974f), () => { _viewedChapterIndex = Mathf.Min(10, _viewedChapterIndex + 1); RefreshChapterMapView(); }, out _, ">", 28);

            _unlockedMedSprite = CreateMedallionSprite(new Color(0.10f, 0.66f, 0.42f, 1f), new Color(1f, 0.84f, 0.24f, 1f));
            _lockedMedSprite = CreateMedallionSprite(new Color(0.18f, 0.26f, 0.38f, 0.96f), new Color(0.74f, 0.70f, 0.56f, 0.96f));

            // 12-stage layout: 10 main + 11 special + 12 boss (matches 10 chapters × 12 stages architecture!)
            Vector2[] nodes = {
                new Vector2(0.24f, 0.80f), new Vector2(0.50f, 0.76f), new Vector2(0.76f, 0.72f),
                new Vector2(0.24f, 0.62f), new Vector2(0.50f, 0.58f), new Vector2(0.76f, 0.54f),
                new Vector2(0.24f, 0.44f), new Vector2(0.50f, 0.40f), new Vector2(0.76f, 0.36f),
                new Vector2(0.26f, 0.26f), new Vector2(0.50f, 0.22f), new Vector2(0.74f, 0.20f)
            };

            for (int i = 0; i < 12; i++)
            {
                bool isSpecial = i == 10;
                bool isBoss = i == 11;
                Vector2 pos = nodes[i];
                float rx = isBoss ? 0.088f : 0.068f;
                float ry = isBoss ? 0.052f : 0.042f;
                var img = CreateSpriteImage(p, $"Stage_{i + 1}", isBoss ? Catalog.Get("ui_btn_ultimate") : _lockedMedSprite,
                    new Vector2(pos.x - rx, pos.y - ry), new Vector2(pos.x + rx, pos.y + ry), true);
                _stageNodeImages[i] = img;

                var btn = img.gameObject.AddComponent<Button>();
                btn.targetGraphic = img;
                int stageNum = i + 1;
                btn.onClick.AddListener(() =>
                {
                    if (_viewedChapterIndex == 1 && stageNum == 1) GM.StartNewBattle();
                    else ShowToast($"Chương {_viewedChapterIndex} Màn {stageNum}: Sẽ mở ở đợt cập nhật tiếp!");
                });

                _stageNodeLabels[i] = CreateText(img.rectTransform, "Num", isBoss ? "" : (isSpecial ? "ĐẶC\n11" : $"{stageNum}"), isSpecial ? 19 : 30, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, outline: true);
                if (isBoss)
                {
                    CreateSpriteImage(img.rectTransform, "BossEmblem", Catalog.Get("boss_dragon"), new Vector2(0.12f, 0.18f), new Vector2(0.88f, 0.90f), true).raycastTarget = false;
                    CreatePillLabel(p, "Boss12Lbl", "BOSS 12", 18, new Color(1f, 0.88f, 0.34f), new Vector2(pos.x - 0.095f, pos.y - ry - 0.032f), new Vector2(pos.x + 0.095f, pos.y - ry - 0.001f));
                }
                if (i == 0)
                {
                    for (int s = 0; s < 3; s++)
                        _stage1Stars[s] = CreateSpriteImage(p, $"S1Star_{s}", Catalog.Get("ui_star_off"), new Vector2(pos.x - 0.070f + s * 0.048f, pos.y + ry + 0.002f), new Vector2(pos.x - 0.022f + s * 0.048f, pos.y + ry + 0.040f), true);
                }
            }

            var foot = CreateStyledPanel(p, "ChapterFooter", new Vector2(0.03f, 0.015f), new Vector2(0.97f, 0.105f), new Color(0.05f, 0.12f, 0.24f, 0.96f), new Color(0.94f, 0.78f, 0.28f, 0.96f));
            _chapterDiffText = CreateText(foot, "Diff", "Độ khó: Thường\n12 màn (10 chính + 1 đặc biệt + 1 boss)", 20, Color.white, TextAlignmentOptions.Left, new Vector2(0.04f, 0.08f), new Vector2(0.56f, 0.92f), outline: true);
            _chapterStarsText = CreateText(foot, "TotalStars", "Tổng sao: 0 / 36", 25, new Color(1f, 0.90f, 0.28f), TextAlignmentOptions.Center, new Vector2(0.54f, 0.08f), new Vector2(0.82f, 0.92f), outline: true);
            CreateSpriteImage(foot, "RewardChest", Catalog.Get("ui_chest"), new Vector2(0.82f, 0.08f), new Vector2(0.96f, 0.92f), true);
        }

        private void RefreshChapterMapView()
        {
            if (GM == null || GM.Config == null || GM.Config.chapters == null || GM.Config.chapters.Count == 0) return;
            int idx = Mathf.Clamp(_viewedChapterIndex - 1, 0, GM.Config.chapters.Count - 1);
            var ch = GM.Config.chapters[idx];
            if (_chapterTitleText != null) _chapterTitleText.text = $"CHƯƠNG {ch.chapterIndex}/10: {ch.title}";
            if (_chapterDiffText != null) _chapterDiffText.text = ch.playableInBuild ? $"Cơ chế: {ch.mechanicSummary}\nTiến trình: 1/12 màn" : $"(Khóa — Đợt B/C)\n{ch.mechanicSummary}";
            if (_chapterStarsText != null) _chapterStarsText.text = ch.chapterIndex == 1 ? $"Sao: {GM.Save.stage1Stars} / 36" : "0 / 36";
            for (int i = 0; i < 12; i++)
            {
                if (_stageNodeImages[i] != null && i < 11)
                    _stageNodeImages[i].sprite = (ch.chapterIndex == 1 && i == 0) ? _unlockedMedSprite : _lockedMedSprite;
            }
            for (int i = 0; i < 3; i++)
            {
                if (_stage1Stars[i] != null)
                {
                    _stage1Stars[i].gameObject.SetActive(ch.chapterIndex == 1);
                    _stage1Stars[i].sprite = Catalog.Get(i < GM.Save.stage1Stars ? "ui_star_on" : "ui_star_off");
                }
            }
        }

        private void BuildBattleHudPanel()
        {
            var p = CreateTransparentRoot(_safeRoot, "BattleHudScreen");
            _battleHudPanel = p.gameObject;

            // Expanded lower-half rhythm touch zone (placed FIRST behind buttons so Ultimate/Pause stay clickable!)
            var touchZoneGo = new GameObject("LowerHalfRhythmZone", typeof(RectTransform), typeof(Image));
            touchZoneGo.transform.SetParent(p, false);
            var tzRt = touchZoneGo.GetComponent<RectTransform>();
            SetAnchors(tzRt, new Vector2(0f, 0f), new Vector2(1f, 0.50f));
            var tzImg = touchZoneGo.GetComponent<Image>();
            tzImg.color = new Color(0f, 0f, 0f, 0f);
            tzImg.raycastTarget = true;
            AttachPointerHandlers(touchZoneGo, () => GM.OnRhythmPointerDown(), () => GM.OnRhythmPointerUp());

            // Top bar: Wall HP bar (safe >= 3% side margins)
            var wallFrame = CreateSpriteImage(p, "WallHpFrame", Catalog.Get("ui_bar_wall"), new Vector2(0.03f, 0.922f), new Vector2(0.635f, 0.982f), false);
            var warnGo = new GameObject("WarnBorder", typeof(RectTransform), typeof(Image));
            warnGo.transform.SetParent(wallFrame.rectTransform, false);
            _wallHpWarnBorder = warnGo.GetComponent<Image>();
            _wallHpWarnBorder.sprite = CreateBeveledPillSprite(new Color(0, 0, 0, 0), new Color(1f, 0.22f, 0.16f, 1f));
            _wallHpWarnBorder.type = Image.Type.Sliced;
            _wallHpWarnBorder.color = new Color(1f, 0.22f, 0.16f, 0f);
            _wallHpWarnBorder.raycastTarget = false;
            StretchFull(_wallHpWarnBorder.rectTransform, -4);

            var fillBg = CreateBox(wallFrame.rectTransform, "FillTrack", new Vector2(0.14f, 0.27f), new Vector2(0.93f, 0.73f), new Color(0.06f, 0.09f, 0.14f, 0.88f));
            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(fillBg, false);
            _wallHpFill = fillGo.GetComponent<Image>();
            _wallHpFill.sprite = _whiteUiSprite;
            _wallHpFill.color = new Color(0.24f, 0.90f, 0.36f);
            _wallHpFill.type = Image.Type.Filled;
            _wallHpFill.fillMethod = Image.FillMethod.Horizontal;
            StretchFull(_wallHpFill.rectTransform, 2);
            _wallHpText = CreateText(fillBg, "WallHpTxt", "THÀNH 5000 / 5000", 24, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, outline: true);

            // Localized Low-HP / Hit Alert badge right below Wall HP bar (no full-screen flashing!)
            var dangerBg = CreateStyledPanel(p, "WallDangerBadge", new Vector2(0.08f, 0.892f), new Vector2(0.42f, 0.922f), new Color(0.84f, 0.10f, 0.08f, 0.96f), new Color(1f, 0.88f, 0.22f, 1f));
            _wallDangerBadge = dangerBg.gameObject;
            CreateText(dangerBg, "Txt", "⚠ THÀNH NGUY HIỂM!", 20, new Color(1f, 0.95f, 0.35f), TextAlignmentOptions.Center, Vector2.zero, Vector2.one, outline: true);
            _wallDangerBadge.SetActive(false);

            var wavePill = CreateStyledPanel(p, "WavePill", new Vector2(0.65f, 0.926f), new Vector2(0.845f, 0.978f), new Color(0.07f, 0.16f, 0.30f, 0.95f), new Color(0.95f, 0.78f, 0.28f, 0.98f));
            _waveText = CreateText(wavePill, "WaveTxt", "ĐỢT 1/6", 25, new Color(1f, 0.92f, 0.42f), TextAlignmentOptions.Center, Vector2.zero, Vector2.one, outline: true);

            CreateSpriteButton(p, "PauseBtn", Catalog.Get("ui_btn_pause"), new Vector2(0.86f, 0.920f), new Vector2(0.97f, 0.984f), () => GM.TogglePause());

            // Distinct Boss HP bar (clearly separated below Wall HP bar with dragon icon & sub-status!)
            var bossCard = CreateStyledPanel(p, "BossBarFrame", new Vector2(0.05f, 0.832f), new Vector2(0.95f, 0.888f), new Color(0.24f, 0.04f, 0.06f, 0.96f), new Color(1f, 0.42f, 0.20f, 0.98f));
            _bossBarRoot = bossCard.gameObject;
            CreateSpriteImage(bossCard, "BossIcon", Catalog.Get("boss_dragon"), new Vector2(0.015f, 0.08f), new Vector2(0.115f, 0.92f), true);
            var bTrack = CreateBox(bossCard, "BossTrack", new Vector2(0.125f, 0.22f), new Vector2(0.975f, 0.78f), new Color(0.10f, 0.02f, 0.03f, 0.95f));
            var bfGo = new GameObject("BossFill", typeof(RectTransform), typeof(Image));
            bfGo.transform.SetParent(bTrack, false);
            _bossHpFill = bfGo.GetComponent<Image>();
            _bossHpFill.sprite = _whiteUiSprite;
            _bossHpFill.color = new Color(0.96f, 0.20f, 0.22f);
            _bossHpFill.type = Image.Type.Filled;
            _bossHpFill.fillMethod = Image.FillMethod.Horizontal;
            StretchFull(_bossHpFill.rectTransform, 2);
            _bossHpText = CreateText(bTrack, "BossTxt", "BOSS RỒNG TỐI  4500 / 4500", 24, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, outline: true);

            // Boss telegraph / weakpoint / stun sub-strip attached to bossBarRoot
            var subRt = CreateStyledPanel(bossCard, "BossSubStatus", new Vector2(0.06f, -0.58f), new Vector2(0.94f, -0.04f), new Color(0.16f, 0.06f, 0.14f, 0.94f), new Color(1f, 0.74f, 0.26f, 0.92f));
            _bossSubStatusBg = subRt.GetComponent<Image>();
            _bossSubStatusText = CreateText(subRt, "SubTxt", "ĐIỂM YẾU: ○ ○ ○  (0/3 Great)", 21, new Color(1f, 0.90f, 0.45f), TextAlignmentOptions.Center, new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.96f), outline: true);
            _bossBarRoot.SetActive(false);

            // Mini performance HUD (top-right corner under ĐỢT pill so it never overlaps THÀNH NGUY HIỂM! badge)
            _perfMiniText = CreateText(p, "PerfMini", "60 FPS | Q:0", 17, new Color(0.90f, 0.96f, 1f, 0.85f), TextAlignmentOptions.Right, new Vector2(0.65f, 0.892f), new Vector2(0.965f, 0.920f), outline: true);

            // Bottom-left: Chain xN + inline delta badge + chain bar + battle gold
            var leftBox = CreateStyledPanel(p, "ChainGoldBox", new Vector2(0.03f, 0.025f), new Vector2(0.465f, 0.165f), new Color(0.06f, 0.14f, 0.26f, 0.94f), new Color(0.34f, 0.76f, 0.98f, 0.95f));
            _chainText = CreateText(leftBox, "ChainTxt", "Chuỗi x0", 33, new Color(1f, 0.88f, 0.24f), TextAlignmentOptions.Left, new Vector2(0.06f, 0.58f), new Vector2(0.56f, 0.94f), outline: true);
            _chainDeltaText = CreateText(leftBox, "ChainDelta", "+2", 28, new Color(0.32f, 1f, 0.55f), TextAlignmentOptions.Left, new Vector2(0.49f, 0.60f), new Vector2(0.68f, 0.94f), outline: true);
            _chainDeltaText.gameObject.SetActive(false);
            _activeTierText = CreateText(leftBox, "TierTxt", "", 19, new Color(0.45f, 0.95f, 1f), TextAlignmentOptions.Right, new Vector2(0.54f, 0.58f), new Vector2(0.95f, 0.94f), outline: true);

            var cBarFrame = CreateSpriteImage(leftBox, "ChainBarFrame", Catalog.Get("ui_bar_chain"), new Vector2(0.05f, 0.30f), new Vector2(0.95f, 0.58f), false);
            var cTrack = CreateBox(cBarFrame.rectTransform, "ChainTrack", new Vector2(0.11f, 0.25f), new Vector2(0.89f, 0.75f), new Color(0.05f, 0.08f, 0.14f, 0.85f));
            var cfGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            cfGo.transform.SetParent(cTrack, false);
            _chainFill = cfGo.GetComponent<Image>();
            _chainFill.sprite = _whiteUiSprite;
            _chainFill.color = new Color(0.25f, 0.88f, 1f);
            _chainFill.type = Image.Type.Filled;
            _chainFill.fillMethod = Image.FillMethod.Horizontal;
            StretchFull(_chainFill.rectTransform, 1);

            _milestoneText = CreateText(leftBox, "MilestoneTxt", "Mốc: 10", 20, new Color(0.90f, 0.94f, 1f), TextAlignmentOptions.Right, new Vector2(0.52f, 0.05f), new Vector2(0.94f, 0.30f), outline: true);
            CreateSpriteImage(leftBox, "GoldIcon", Catalog.Get("ui_icon_gold"), new Vector2(0.06f, 0.05f), new Vector2(0.19f, 0.30f), true);
            _battleGoldText = CreateText(leftBox, "GoldTxt", "Vàng: 150", 25, new Color(1f, 0.90f, 0.35f), TextAlignmentOptions.Left, new Vector2(0.20f, 0.05f), new Vector2(0.64f, 0.30f), outline: true);

            // Bottom-right: Compact secondary NHỊP tactical tap pad (13.5% width, NO concentric cyan ring!) + Ultimate button
            var rBtnGo = CreateStyledPanel(p, "RhythmBtn", new Vector2(0.825f, 0.042f), new Vector2(0.960f, 0.128f), new Color(0.08f, 0.18f, 0.34f, 0.96f), new Color(0.96f, 0.80f, 0.30f, 1f));
            _rhythmBtnBg = rBtnGo.GetComponent<Image>();
            _rhythmBtn = rBtnGo.gameObject.AddComponent<Button>();
            _rhythmBtn.targetGraphic = _rhythmBtnBg;
            _rhythmBtn.transition = Selectable.Transition.None;
            _rhythmBtn.onClick.AddListener(() => GM.OnRhythmTap());

            _rhythmBtnIcon = CreateSpriteImage(rBtnGo, "PulseIcon", CreateRhythmPulseIconSprite(), new Vector2(0.18f, 0.36f), new Vector2(0.82f, 0.90f), true);
            _rhythmBtnIcon.raycastTarget = false;
            _rhythmLblText = CreateText(rBtnGo, "Lbl", "NHỊP", 20, Color.white, TextAlignmentOptions.Center, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.38f), outline: true);

            // Compact overheat recovery bar directly above NHỊP button
            var ohBarBg = CreateBox(rBtnGo, "OverheatBar", new Vector2(0.0f, 1.04f), new Vector2(1.0f, 1.20f), new Color(0.18f, 0.03f, 0.03f, 0.95f));
            var ohFillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            ohFillGo.transform.SetParent(ohBarBg, false);
            _rhythmOverheatBarFill = ohFillGo.GetComponent<Image>();
            _rhythmOverheatBarFill.sprite = _whiteUiSprite;
            _rhythmOverheatBarFill.color = new Color(1f, 0.30f, 0.14f, 1f);
            _rhythmOverheatBarFill.type = Image.Type.Filled;
            _rhythmOverheatBarFill.fillMethod = Image.FillMethod.Horizontal;
            StretchFull(_rhythmOverheatBarFill.rectTransform, 2);
            _rhythmOverheatBarRoot = ohBarBg.gameObject;
            _rhythmOverheatBarRoot.SetActive(false);

            _ultBtn = CreateSpriteButton(p, "UltimateBtn", Catalog.Get("ui_btn_ultimate"), new Vector2(0.655f, 0.046f), new Vector2(0.800f, 0.138f), null);
            _ultBtn.transition = Selectable.Transition.None;
            AttachPointerHandlers(_ultBtn.gameObject, () => GM.OnUltimatePointerDown(), () => GM.OnUltimatePointerUp());
            var ultEnBg = CreateBox(_ultBtn.GetComponent<RectTransform>(), "EnergyBg", new Vector2(0.05f, 1.03f), new Vector2(0.95f, 1.15f), new Color(0.08f, 0.12f, 0.22f, 0.94f));
            var uEnGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            uEnGo.transform.SetParent(ultEnBg, false);
            _ultEnergyFill = uEnGo.GetComponent<Image>();
            _ultEnergyFill.sprite = _whiteUiSprite;
            _ultEnergyFill.color = new Color(1f, 0.80f, 0.20f);
            _ultEnergyFill.type = Image.Type.Filled;
            _ultEnergyFill.fillMethod = Image.FillMethod.Horizontal;
            StretchFull(_ultEnergyFill.rectTransform, 1);
            var ultLblPill = CreatePillLabel(_ultBtn.GetComponent<RectTransform>(), "UltLbl", "0%", 18, new Color(1f, 0.94f, 0.45f), new Vector2(-0.14f, -0.26f), new Vector2(1.14f, 0.06f));
            _ultCostText = ultLblPill;
            _ultHintText = CreateText(_ultBtn.GetComponent<RectTransform>(), "UltHint", "", 13, new Color(1f, 0.86f, 0.24f), TextAlignmentOptions.Center, new Vector2(-0.30f, 1.16f), new Vector2(1.30f, 1.38f), outline: true);

            // Weapon Heat bar + Synergy HUD chip + Fever / Sweet-Spot / Intro / Onboarding banners
            var heatBg = CreateStyledPanel(p, "HeatBox", new Vector2(0.478f, 0.025f), new Vector2(0.642f, 0.095f), new Color(0.08f, 0.12f, 0.20f, 0.92f), new Color(1f, 0.56f, 0.18f, 0.85f));
            var hTrack = CreateBox(heatBg, "Track", new Vector2(0.08f, 0.18f), new Vector2(0.92f, 0.52f), new Color(0.05f, 0.06f, 0.10f, 0.90f));
            var hfGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            hfGo.transform.SetParent(hTrack, false);
            _heatBarFill = hfGo.GetComponent<Image>();
            _heatBarFill.sprite = _whiteUiSprite;
            _heatBarFill.type = Image.Type.Filled;
            _heatBarFill.fillMethod = Image.FillMethod.Horizontal;
            StretchFull(_heatBarFill.rectTransform, 1);
            _heatText = CreateText(heatBg, "HeatTxt", "NHIỆT 0%", 14, Color.white, TextAlignmentOptions.Center, new Vector2(0.04f, 0.52f), new Vector2(0.96f, 0.94f), outline: true);

            _synergyHudText = CreateText(p, "SynergyHud", "", 16, new Color(0.55f, 0.95f, 1f), TextAlignmentOptions.Center, new Vector2(0.46f, 0.100f), new Vector2(0.66f, 0.130f), outline: true);

            var fevRt = CreateStyledPanel(p, "FeverBanner", new Vector2(0.30f, 0.852f), new Vector2(0.70f, 0.888f), new Color(0.86f, 0.42f, 0.04f, 0.94f), new Color(1f, 0.92f, 0.24f, 1f));
            _feverBanner = fevRt.gameObject;
            CreateText(fevRt, "Txt", "★ FEVER! +15% VÀNG ★", 19, new Color(1f, 0.96f, 0.42f), TextAlignmentOptions.Center, Vector2.zero, Vector2.one, outline: true);
            _feverBanner.SetActive(false);

            var swRt = CreateStyledPanel(p, "SweetSpotBadge", new Vector2(0.43f, 0.134f), new Vector2(0.65f, 0.162f), new Color(0.78f, 0.26f, 0.04f, 0.92f), new Color(1f, 0.80f, 0.20f, 1f));
            _sweetSpotBadge = swRt.gameObject;
            CreateText(swRt, "Txt", "NHIỆT NGỌT +35%", 13, new Color(1f, 0.94f, 0.35f), TextAlignmentOptions.Center, Vector2.zero, Vector2.one, outline: true);
            _sweetSpotBadge.SetActive(false);

            var introRt = CreateStyledPanel(p, "IntroBanner", new Vector2(0.08f, 0.775f), new Vector2(0.92f, 0.822f), new Color(0.06f, 0.16f, 0.34f, 0.94f), new Color(0.38f, 0.92f, 1f, 0.98f));
            _introBanner = introRt.gameObject;
            _introBannerText = CreateText(introRt, "Txt", "", 20, new Color(1f, 0.94f, 0.42f), TextAlignmentOptions.Center, new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.94f), outline: true);
            _introBanner.SetActive(false);

            var onbRt = CreateStyledPanel(p, "OnboardingBubble", new Vector2(0.07f, 0.205f), new Vector2(0.93f, 0.285f), new Color(0.06f, 0.16f, 0.36f, 0.96f), new Color(1f, 0.86f, 0.26f, 1f));
            _onboardingPanel = onbRt.gameObject;
            _onboardingText = CreateText(onbRt, "Txt", "", 20, Color.white, TextAlignmentOptions.Center, new Vector2(0.04f, 0.10f), new Vector2(0.84f, 0.90f), outline: true);
            CreateGlossyButton(onbRt, "OnbOk", new Color(0.20f, 0.74f, 0.32f), new Vector2(0.85f, 0.18f), new Vector2(0.97f, 0.82f), () => GM.DismissOnboardingBubble(), out _, "OK", 19);
            _onboardingPanel.SetActive(false);
        }

        private void BuildUpgradePanel()
        {
            var p = CreateBox(_safeRoot, "UpgradeScreen", Vector2.zero, Vector2.one, new Color(0.02f, 0.06f, 0.14f, 0.95f));
            _upgradePanel = p.gameObject;

            CreatePillLabel(p, "Title", "NÂNG CẤP GIỮA ĐỢT", 40, new Color(1f, 0.92f, 0.36f), new Vector2(0.10f, 0.80f), new Vector2(0.90f, 0.875f));
            var resPill = CreateStyledPanel(p, "GoldWallPill", new Vector2(0.08f, 0.728f), new Vector2(0.92f, 0.785f), new Color(0.06f, 0.14f, 0.28f, 0.96f), new Color(0.95f, 0.78f, 0.28f, 0.95f));
            _upgradeGoldText = CreateText(resPill, "Gold", "Vàng trận: 150   •   Máu thành: 5000/5000", 28, new Color(1f, 0.94f, 0.45f), TextAlignmentOptions.Center, Vector2.zero, Vector2.one, outline: true);

            // STRICTLY 3 LARGE CARDS (NO 6 small buttons anywhere!)
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                float x0 = 0.03f + i * 0.32f;
                float x1 = x0 + 0.30f;

                var card = CreateSpriteImage(p, $"Card_{i}", Catalog.Get("ui_card_empty"), new Vector2(x0, 0.255f), new Vector2(x1, 0.700f), false);
                _cardBg[i] = card;

                var pillarPill = CreateStyledPanel(card.rectTransform, "Pillar", new Vector2(0.07f, 0.90f), new Vector2(0.93f, 0.975f), new Color(0.06f, 0.12f, 0.24f, 0.94f), new Color(0.42f, 0.82f, 1f, 0.90f));
                _cardPillar[i] = CreateText(pillarPill, "PTxt", "NHÂN VẬT", 16, new Color(0.55f, 0.95f, 1f), TextAlignmentOptions.Center, Vector2.zero, Vector2.one, outline: true);

                _cardTagBadge[i] = CreateText(card.rectTransform, "TagBadge", "", 15, new Color(1f, 0.88f, 0.28f), TextAlignmentOptions.Center, new Vector2(0.08f, 0.84f), new Vector2(0.92f, 0.895f), outline: true);

                _cardIcon[i] = CreateSpriteImage(card.rectTransform, "Icon", Catalog.Get("gun_main"), new Vector2(0.18f, 0.62f), new Vector2(0.82f, 0.84f), true);
                _cardTitle[i] = CreateText(card.rectTransform, "Title", "Thẻ", 23, new Color(1f, 0.92f, 0.36f), TextAlignmentOptions.Center, new Vector2(0.06f, 0.495f), new Vector2(0.94f, 0.62f), outline: true);
                _cardLevel[i] = CreateText(card.rectTransform, "Level", "Còn 2/2", 19, new Color(0.62f, 0.94f, 1f), TextAlignmentOptions.Center, new Vector2(0.06f, 0.435f), new Vector2(0.94f, 0.495f), outline: true);
                _cardDesc[i] = CreateText(card.rectTransform, "Desc", "Mô tả tác dụng", 21, Color.white, TextAlignmentOptions.Center, new Vector2(0.07f, 0.295f), new Vector2(0.93f, 0.435f), outline: true);
                _cardDesc[i].enableAutoSizing = true;
                _cardDesc[i].fontSizeMin = 15;
                _cardDesc[i].fontSizeMax = 21;

                var dsBg = CreateBox(card.rectTransform, "DownsideBg", new Vector2(0.06f, 0.235f), new Vector2(0.94f, 0.295f), new Color(0.55f, 0.06f, 0.06f, 0.95f));
                _cardDownsideBg[i] = dsBg.gameObject;
                _cardDownsideTxt[i] = CreateText(dsBg, "DownsideTxt", "", 14, new Color(1f, 0.88f, 0.88f), TextAlignmentOptions.Center, Vector2.zero, Vector2.one, outline: true);
                _cardDownsideBg[i].SetActive(false);

                _cardPriceBadge[i] = CreateText(card.rectTransform, "Price", "Giá: 300 Vàng", 21, new Color(1f, 0.92f, 0.32f), TextAlignmentOptions.Center, new Vector2(0.06f, 0.175f), new Vector2(0.94f, 0.232f), outline: true);

                _cardBtn[i] = CreateGlossyButton(
                    card.rectTransform, "BuyBtn", new Color(0.20f, 0.78f, 0.32f),
                    new Vector2(0.08f, 0.045f), new Vector2(0.92f, 0.170f),
                    () => { if (idx < _currentOffers.Count) { if (GM.TryBuyBetweenWaveOffer(_currentOffers[idx])) RefreshCurrentView(); } },
                    out _cardBtnTxt[i], "Mua", 22);
            }

            // Countdown + Reroll + clear Start Next Wave button
            var cdPill = CreateStyledPanel(p, "CountdownPill", new Vector2(0.06f, 0.165f), new Vector2(0.56f, 0.222f), new Color(0.06f, 0.13f, 0.25f, 0.94f), new Color(0.75f, 0.85f, 0.98f, 0.75f));
            _upgradeCountdownText = CreateText(cdPill, "Countdown", "Tự động bắt đầu sau: 08s", 22, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, outline: true);

            _rerollBtn = CreateGlossyButton(p, "RerollBtn", new Color(0.86f, 0.52f, 0.10f), new Vector2(0.59f, 0.162f), new Vector2(0.94f, 0.225f), () => { if (GM.TryRerollOffers()) RefreshCurrentView(); }, out _rerollBtnTxt, "Đổi thẻ (50 Vàng)", 21);

            CreateGlossyButton(p, "StartNextBtn", new Color(0.16f, 0.74f, 0.28f), new Vector2(0.16f, 0.055f), new Vector2(0.84f, 0.145f), () => GM.StartNextWaveEarly(), out _, $"▶  Bắt đầu đợt tiếp (+{GM.Config.earlyStartBonusGold} Vàng)", 28);
        }

        private void BuildPausePanel()
        {
            var p = CreateBox(_safeRoot, "PauseScreen", Vector2.zero, Vector2.one, new Color(0.01f, 0.04f, 0.10f, 0.90f));
            _pausePanel = p.gameObject;

            var card = CreateStyledPanel(p, "Card", new Vector2(0.10f, 0.24f), new Vector2(0.90f, 0.76f), new Color(0.07f, 0.16f, 0.30f, 0.98f), new Color(0.95f, 0.78f, 0.28f, 1f));
            CreatePillLabel(card, "Title", "TẠM DỪNG", 44, new Color(1f, 0.92f, 0.42f), new Vector2(0.14f, 0.82f), new Vector2(0.86f, 0.945f));

            CreateGlossyButton(card, "Resume", new Color(0.16f, 0.74f, 0.30f), new Vector2(0.13f, 0.64f), new Vector2(0.87f, 0.77f), () => GM.TogglePause(), out _, "▶  Tiếp tục", 32);
            CreateGlossyButton(card, "Restart", new Color(0.16f, 0.54f, 0.92f), new Vector2(0.13f, 0.49f), new Vector2(0.87f, 0.61f), () => GM.StartNewBattle(), out _, "Chơi lại", 30);
            CreateGlossyButton(card, "Calibrate", new Color(0.18f, 0.68f, 0.78f), new Vector2(0.13f, 0.34f), new Vector2(0.87f, 0.46f), () => GM.OpenCalibration(), out _, "Hiệu chỉnh nhịp", 28);
            CreateGlossyButton(card, "Settings", new Color(0.88f, 0.56f, 0.12f), new Vector2(0.13f, 0.19f), new Vector2(0.87f, 0.31f), () => GM.OpenSettings(), out _, "Cài đặt", 30);
            CreateGlossyButton(card, "Exit", new Color(0.86f, 0.20f, 0.18f), new Vector2(0.13f, 0.04f), new Vector2(0.87f, 0.16f), () => GM.ShowLobbyDemoStand(), out _, "Thoát về sảnh", 30);
        }

        private void BuildSettingsPanel()
        {
            var p = CreateBox(_safeRoot, "SettingsScreen", Vector2.zero, Vector2.one, new Color(0.01f, 0.04f, 0.10f, 0.90f));
            _settingsPanel = p.gameObject;

            var card = CreateStyledPanel(p, "Card", new Vector2(0.08f, 0.19f), new Vector2(0.92f, 0.81f), new Color(0.07f, 0.16f, 0.30f, 0.98f), new Color(0.95f, 0.78f, 0.28f, 1f));
            CreatePillLabel(card, "Title", "CÀI ĐẶT", 42, new Color(1f, 0.92f, 0.42f), new Vector2(0.18f, 0.855f), new Vector2(0.80f, 0.958f));
            CreateSpriteButton(card, "CloseX", Catalog.Get("ui_btn_close"), new Vector2(0.84f, 0.858f), new Vector2(0.96f, 0.955f), () => GM.CloseSettings());

            CreateText(card, "LblMusic", "Nhạc nền", 30, Color.white, TextAlignmentOptions.Left, new Vector2(0.08f, 0.715f), new Vector2(0.60f, 0.80f), outline: true);
            _musicToggleBtn = CreateGlossyButton(card, "BtnMusic", new Color(0.20f, 0.74f, 0.32f), new Vector2(0.66f, 0.715f), new Vector2(0.92f, 0.80f), () => { GM.Save.music = !GM.Save.music; GM.ApplySettingsToRuntime(); SyncSettingsUI(); }, out _musicToggleTxt, "BẬT", 26);

            CreateText(card, "LblSfx", "Hiệu ứng âm", 30, Color.white, TextAlignmentOptions.Left, new Vector2(0.08f, 0.595f), new Vector2(0.60f, 0.68f), outline: true);
            _sfxToggleBtn = CreateGlossyButton(card, "BtnSfx", new Color(0.20f, 0.74f, 0.32f), new Vector2(0.66f, 0.595f), new Vector2(0.92f, 0.68f), () => { GM.Save.sfx = !GM.Save.sfx; GM.ApplySettingsToRuntime(); SyncSettingsUI(); }, out _sfxToggleTxt, "BẬT", 26);

            CreateText(card, "LblVib", "Rung nhẹ", 30, Color.white, TextAlignmentOptions.Left, new Vector2(0.08f, 0.475f), new Vector2(0.60f, 0.56f), outline: true);
            _vibToggleBtn = CreateGlossyButton(card, "BtnVib", new Color(0.20f, 0.74f, 0.32f), new Vector2(0.66f, 0.475f), new Vector2(0.92f, 0.56f), () => { GM.Save.vibration = !GM.Save.vibration; SyncSettingsUI(); }, out _vibToggleTxt, "BẬT", 26);

            CreateText(card, "QualLbl", "Chất lượng:", 29, Color.white, TextAlignmentOptions.Left, new Vector2(0.08f, 0.355f), new Vector2(0.45f, 0.44f), outline: true);
            _qualLowBtn = CreateGlossyButton(card, "QualLow", new Color(0.28f, 0.38f, 0.52f), new Vector2(0.45f, 0.355f), new Vector2(0.67f, 0.44f), () => { GM.Save.quality = 0; SyncSettingsUI(); }, out _, "Thấp", 26);
            _qualHighBtn = CreateGlossyButton(card, "QualHigh", new Color(0.20f, 0.74f, 0.32f), new Vector2(0.70f, 0.355f), new Vector2(0.92f, 0.44f), () => { GM.Save.quality = 1; SyncSettingsUI(); }, out _, "Cao", 26);

            _offsetValueText = CreateText(card, "OffsetLbl", "Độ trễ nhịp: 0ms", 29, new Color(1f, 0.92f, 0.36f), TextAlignmentOptions.Center, new Vector2(0.08f, 0.255f), new Vector2(0.92f, 0.325f), outline: true);

            CreateGlossyButton(card, "OffMinus", new Color(0.26f, 0.42f, 0.64f), new Vector2(0.07f, 0.165f), new Vector2(0.20f, 0.245f), () => { _offsetSlider.value = Mathf.Clamp(_offsetSlider.value - 10, -100, 100); }, out _, "-10", 24);
            var slGo = new GameObject("OffsetSlider", typeof(RectTransform), typeof(Slider));
            slGo.transform.SetParent(card, false);
            var slRt = slGo.GetComponent<RectTransform>();
            SetAnchors(slRt, new Vector2(0.22f, 0.175f), new Vector2(0.78f, 0.235f));
            var slBg = CreateStyledPanel(slRt, "Bg", new Vector2(0, 0.28f), new Vector2(1, 0.72f), new Color(0.14f, 0.22f, 0.36f), new Color(0.65f, 0.78f, 0.95f, 0.85f));
            var handle = CreateStyledPanel(slRt, "Handle", new Vector2(0.5f, 0.0f), new Vector2(0.5f, 1.0f), new Color(1f, 0.84f, 0.22f), new Color(0.32f, 0.20f, 0.04f, 1f));
            handle.sizeDelta = new Vector2(44f, 0f);
            _offsetSlider = slGo.GetComponent<Slider>();
            _offsetSlider.targetGraphic = handle.GetComponent<Image>();
            _offsetSlider.handleRect = handle;
            _offsetSlider.minValue = -200;
            _offsetSlider.maxValue = 200;
            _offsetSlider.wholeNumbers = true;
            _offsetSlider.onValueChanged.AddListener(v => { GM.Save.inputOffsetMs = RhythmCalibrationMath.ClampStep5(Mathf.RoundToInt(v)); GM.Save.rhythmOffsetMs = GM.Save.inputOffsetMs; _offsetValueText.text = $"Độ trễ chạm: {GM.Save.inputOffsetMs}ms"; });
            slBg.name = "Bg";
            CreateGlossyButton(card, "OffPlus", new Color(0.26f, 0.42f, 0.64f), new Vector2(0.80f, 0.165f), new Vector2(0.93f, 0.245f), () => { _offsetSlider.value = Mathf.Clamp(_offsetSlider.value + 5, -200, 200); }, out _, "+5", 22);

            _reduceFxBtn = CreateGlossyButton(card, "BtnReduceFx", new Color(0.28f, 0.38f, 0.52f), new Vector2(0.08f, 0.255f), new Vector2(0.46f, 0.330f), () => { GM.Save.reduceMotionParticles = !GM.Save.reduceMotionParticles; GM.ApplySettingsToRuntime(); SyncSettingsUI(); }, out _reduceFxTxt, "Giảm rung: TẮT", 20);
            _langBtn = CreateGlossyButton(card, "BtnLang", new Color(0.20f, 0.52f, 0.84f), new Vector2(0.54f, 0.255f), new Vector2(0.92f, 0.330f), () => { GM.Save.languageCode = GM.Save.languageCode == "vi" ? "en" : "vi"; GM.ApplySettingsToRuntime(); SyncSettingsUI(); }, out _langTxt, "Ngôn ngữ: VI", 20);

            CreateGlossyButton(card, "OpenCalBtn", new Color(0.18f, 0.68f, 0.78f), new Vector2(0.08f, 0.045f), new Vector2(0.48f, 0.135f), () => GM.OpenCalibration(), out _, "Hiệu chỉnh nhịp", 24);
            CreateGlossyButton(card, "CloseBtn", new Color(0.18f, 0.74f, 0.32f), new Vector2(0.52f, 0.045f), new Vector2(0.92f, 0.135f), () => GM.CloseSettings(), out _, "Lưu & Đóng", 26);
        }

        private void BuildCalibrationPanel()
        {
            var p = CreateBox(_safeRoot, "CalibrationScreen", Vector2.zero, Vector2.one, new Color(0.01f, 0.04f, 0.10f, 0.92f));
            _calibrationPanel = p.gameObject;

            var card = CreateStyledPanel(p, "Card", new Vector2(0.06f, 0.16f), new Vector2(0.94f, 0.84f), new Color(0.06f, 0.15f, 0.30f, 0.98f), new Color(0.38f, 0.90f, 1f, 1f));
            CreatePillLabel(card, "Title", "HIỆU CHỈNH ĐỘ TRỄ", 34, new Color(1f, 0.92f, 0.42f), new Vector2(0.10f, 0.87f), new Vector2(0.84f, 0.96f));
            CreateSpriteButton(card, "CloseX", Catalog.Get("ui_btn_close"), new Vector2(0.86f, 0.87f), new Vector2(0.97f, 0.96f), () => GM.CloseCalibration());

            // Live beat ring test pad
            var ringArea = CreateStyledPanel(card, "RingArea", new Vector2(0.18f, 0.56f), new Vector2(0.82f, 0.83f), new Color(0.03f, 0.09f, 0.18f, 0.96f), new Color(1f, 0.86f, 0.24f, 0.90f));
            var ringBtn = ringArea.gameObject.AddComponent<Button>(); ringBtn.targetGraphic = ringArea.GetComponent<Image>();
            ringBtn.onClick.AddListener(() => GM.RegisterCalibrationTap());
            _calTestRing = CreateSpriteImage(ringArea, "TestRing", Catalog.Get("fx_rhythm_ring"), new Vector2(0.28f, 0.10f), new Vector2(0.72f, 0.90f), true);
            _calTestRing.raycastTarget = false;
            _calStatusText = CreateText(card, "CalStatus", "Tổng độ trễ: 0ms", 23, new Color(0.55f, 0.96f, 1f), TextAlignmentOptions.Center, new Vector2(0.08f, 0.495f), new Vector2(0.92f, 0.55f), outline: true);

            CreateGlossyButton(card, "AutoCalBtn", new Color(0.92f, 0.56f, 0.10f), new Vector2(0.18f, 0.41f), new Vector2(0.82f, 0.485f), () => GM.StartAutoCalibration(), out _, "Tự đo 8 phách (Lấy trung vị)", 23);

            // Audio Offset (-200..+200 step 5)
            _calAudioText = CreateText(card, "AudioOffLbl", "Độ trễ âm thanh: 0ms", 22, new Color(1f, 0.92f, 0.36f), TextAlignmentOptions.Center, new Vector2(0.08f, 0.34f), new Vector2(0.92f, 0.395f), outline: true);
            CreateGlossyButton(card, "AudM5", new Color(0.24f, 0.42f, 0.64f), new Vector2(0.06f, 0.275f), new Vector2(0.19f, 0.335f), () => { GM.Save.audioOffsetMs = RhythmCalibrationMath.ClampStep5(GM.Save.audioOffsetMs - 5); SyncCalibrationUI(); }, out _, "-5", 22);
            _calAudioSlider = CreateOffsetSlider(card, "AudioSlider", new Vector2(0.21f, 0.28f), new Vector2(0.79f, 0.33f), v => { GM.Save.audioOffsetMs = RhythmCalibrationMath.ClampStep5(Mathf.RoundToInt(v)); _calAudioText.text = $"Độ trễ âm thanh: {GM.Save.audioOffsetMs}ms"; });
            CreateGlossyButton(card, "AudP5", new Color(0.24f, 0.42f, 0.64f), new Vector2(0.81f, 0.275f), new Vector2(0.94f, 0.335f), () => { GM.Save.audioOffsetMs = RhythmCalibrationMath.ClampStep5(GM.Save.audioOffsetMs + 5); SyncCalibrationUI(); }, out _, "+5", 22);

            // Input Offset (-200..+200 step 5)
            _calInputText = CreateText(card, "InputOffLbl", "Độ trễ chạm: 0ms", 22, new Color(0.45f, 0.96f, 1f), TextAlignmentOptions.Center, new Vector2(0.08f, 0.205f), new Vector2(0.92f, 0.26f), outline: true);
            CreateGlossyButton(card, "InpM5", new Color(0.24f, 0.42f, 0.64f), new Vector2(0.06f, 0.14f), new Vector2(0.19f, 0.20f), () => { GM.Save.inputOffsetMs = RhythmCalibrationMath.ClampStep5(GM.Save.inputOffsetMs - 5); SyncCalibrationUI(); }, out _, "-5", 22);
            _calInputSlider = CreateOffsetSlider(card, "InputSlider", new Vector2(0.21f, 0.145f), new Vector2(0.79f, 0.195f), v => { GM.Save.inputOffsetMs = RhythmCalibrationMath.ClampStep5(Mathf.RoundToInt(v)); _calInputText.text = $"Độ trễ chạm: {GM.Save.inputOffsetMs}ms"; });
            CreateGlossyButton(card, "InpP5", new Color(0.24f, 0.42f, 0.64f), new Vector2(0.81f, 0.14f), new Vector2(0.94f, 0.20f), () => { GM.Save.inputOffsetMs = RhythmCalibrationMath.ClampStep5(GM.Save.inputOffsetMs + 5); SyncCalibrationUI(); }, out _, "+5", 22);

            CreateGlossyButton(card, "CalSaveBtn", new Color(0.18f, 0.74f, 0.32f), new Vector2(0.22f, 0.038f), new Vector2(0.78f, 0.115f), () => GM.CloseCalibration(), out _, "Lưu & Đóng", 28);
        }

        private static Slider CreateOffsetSlider(Transform parent, string name, Vector2 min, Vector2 max, Action<float> onChanged)
        {
            var slGo = new GameObject(name, typeof(RectTransform), typeof(Slider));
            slGo.transform.SetParent(parent, false);
            var slRt = slGo.GetComponent<RectTransform>();
            SetAnchors(slRt, min, max);
            CreateStyledPanel(slRt, "Bg", new Vector2(0, 0.28f), new Vector2(1, 0.72f), new Color(0.14f, 0.22f, 0.36f), new Color(0.65f, 0.78f, 0.95f, 0.85f));
            var handle = CreateStyledPanel(slRt, "Handle", new Vector2(0.5f, 0.0f), new Vector2(0.5f, 1.0f), new Color(1f, 0.84f, 0.22f), new Color(0.32f, 0.20f, 0.04f, 1f));
            handle.sizeDelta = new Vector2(40f, 0f);
            var sl = slGo.GetComponent<Slider>();
            sl.targetGraphic = handle.GetComponent<Image>();
            sl.handleRect = handle;
            sl.minValue = -200;
            sl.maxValue = 200;
            sl.wholeNumbers = true;
            sl.onValueChanged.AddListener(v => onChanged?.Invoke(v));
            return sl;
        }

        private void SyncCalibrationUI()
        {
            if (GM == null) return;
            if (_calAudioSlider != null) _calAudioSlider.value = GM.Save.audioOffsetMs;
            if (_calInputSlider != null) _calInputSlider.value = GM.Save.inputOffsetMs;
            if (_calAudioText != null) _calAudioText.text = $"Độ trễ âm thanh: {GM.Save.audioOffsetMs}ms";
            if (_calInputText != null) _calInputText.text = $"Độ trễ chạm: {GM.Save.inputOffsetMs}ms";
        }

        private static void AttachPointerHandlers(GameObject go, Action onDown, Action onUp)
        {
            var trig = go.GetComponent<UnityEngine.EventSystems.EventTrigger>();
            if (trig == null) trig = go.AddComponent<UnityEngine.EventSystems.EventTrigger>();

            var down = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerDown };
            down.callback.AddListener(_ => onDown?.Invoke());
            trig.triggers.Add(down);

            var up = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerUp };
            up.callback.AddListener(_ => onUp?.Invoke());
            trig.triggers.Add(up);
        }

        private void SyncSettingsUI()
        {
            if (GM == null) return;
            SetTogglePill(_musicToggleBtn, _musicToggleTxt, GM.Save.music);
            SetTogglePill(_sfxToggleBtn, _sfxToggleTxt, GM.Save.sfx);
            SetTogglePill(_vibToggleBtn, _vibToggleTxt, GM.Save.vibration);
            _offsetSlider.value = GM.Save.inputOffsetMs;
            _offsetValueText.text = $"Độ trễ chạm: {GM.Save.inputOffsetMs}ms";
            if (_reduceFxTxt != null) _reduceFxTxt.text = GM.Save.reduceMotionParticles ? "Giảm rung: BẬT" : "Giảm rung: TẮT";
            if (_langTxt != null) _langTxt.text = $"Ngôn ngữ: {GM.Save.languageCode.ToUpperInvariant()}";
            _qualLowBtn.image.color = GM.Save.quality == 0 ? new Color(0.20f, 0.74f, 0.32f) : new Color(0.28f, 0.38f, 0.52f);
            _qualHighBtn.image.color = GM.Save.quality == 1 ? new Color(0.20f, 0.74f, 0.32f) : new Color(0.28f, 0.38f, 0.52f);
        }

        private static void SetTogglePill(Button btn, TMP_Text txt, bool isOn)
        {
            if (btn != null) btn.image.color = isOn ? new Color(0.20f, 0.74f, 0.32f) : new Color(0.46f, 0.24f, 0.26f);
            if (txt != null) txt.text = isOn ? "BẬT" : "TẮT";
        }

        private void BuildResultPanel()
        {
            var p = CreateBox(_safeRoot, "ResultScreen", Vector2.zero, Vector2.one, new Color(0.01f, 0.04f, 0.10f, 0.90f));
            _resultPanel = p.gameObject;

            var card = CreateStyledPanel(p, "Card", new Vector2(0.06f, 0.175f), new Vector2(0.94f, 0.825f), new Color(0.06f, 0.14f, 0.28f, 0.98f), new Color(0.96f, 0.80f, 0.28f, 1f));
            _resultCardBg = card.GetComponent<Image>();

            // Ornamental inner bevel frame
            CreateStyledPanel(card, "InnerFrame", new Vector2(0.025f, 0.02f), new Vector2(0.975f, 0.98f), new Color(0.04f, 0.10f, 0.22f, 0.55f), new Color(0.45f, 0.66f, 0.92f, 0.38f));

            // Header accent band + overlapping top crest emblem (cached sprites for zero-GC refresh)
            _victoryHeaderSprite = CreateBeveledPillSprite(new Color(0.08f, 0.22f, 0.42f, 0.98f), new Color(0.98f, 0.82f, 0.28f, 1f));
            _defeatHeaderSprite = CreateBeveledPillSprite(new Color(0.32f, 0.08f, 0.10f, 0.98f), new Color(0.94f, 0.42f, 0.30f, 1f));
            var header = CreateStyledPanel(card, "HeaderBand", new Vector2(0.08f, 0.815f), new Vector2(0.92f, 0.945f), new Color(0.08f, 0.22f, 0.42f, 0.98f), new Color(0.98f, 0.82f, 0.28f, 1f));
            _resultHeaderBand = header.GetComponent<Image>();
            _resultHeaderBand.sprite = _victoryHeaderSprite;
            _resultTitle = CreateText(header, "Title", "CHIẾN THẮNG!", 46, new Color(1f, 0.90f, 0.30f), TextAlignmentOptions.Center, Vector2.zero, Vector2.one, outline: true);

            _resultCrestImg = CreateSpriteImage(card, "CrestEmblem", Catalog.Get("ui_trophy"), new Vector2(0.41f, 0.915f), new Vector2(0.59f, 1.075f), true);
            _resultCrestImg.raycastTarget = false;

            // Victory stars showcase row
            var starsRow = CreateTransparentRoot(card, "StarsRow");
            SetAnchors(starsRow, new Vector2(0.18f, 0.675f), new Vector2(0.82f, 0.805f));
            _resultStarsRow = starsRow.gameObject;
            for (int i = 0; i < 3; i++)
                _resultStars[i] = CreateSpriteImage(starsRow, $"Star_{i}", Catalog.Get("ui_star_on"), new Vector2(i * 0.34f, 0.02f), new Vector2(i * 0.34f + 0.32f, 0.98f), true);

            // Defeat showcase banner filling the same header-below slot so Defeat has zero dead space
            var defBanner = CreateStyledPanel(card, "DefeatShowcase", new Vector2(0.12f, 0.680f), new Vector2(0.88f, 0.798f), new Color(0.24f, 0.06f, 0.08f, 0.96f), new Color(0.94f, 0.34f, 0.26f, 0.95f));
            _resultDefeatBanner = defBanner.gameObject;
            CreateSpriteImage(defBanner, "AlertIcon", Catalog.Get("fx_explosion"), new Vector2(0.04f, 0.12f), new Vector2(0.20f, 0.88f), true);
            CreateText(defBanner, "AlertTitle", "THÀNH PHÁO ĐÀI\nĐÃ SỤP ĐỔ!", 25, new Color(1f, 0.84f, 0.42f), TextAlignmentOptions.Center, new Vector2(0.20f, 0.08f), new Vector2(0.80f, 0.92f), outline: true);
            CreateSpriteImage(defBanner, "AlertIconR", Catalog.Get("fx_explosion"), new Vector2(0.80f, 0.12f), new Vector2(0.96f, 0.88f), true);
            _resultDefeatBanner.SetActive(false);

            // Subtitle / defeat reason banner
            var subPill = CreateStyledPanel(card, "SubBanner", new Vector2(0.07f, 0.605f), new Vector2(0.93f, 0.668f), new Color(0.05f, 0.12f, 0.24f, 0.94f), new Color(0.92f, 0.76f, 0.30f, 0.75f));
            _resultSubBanner = CreateText(subPill, "Txt", "CHƯƠNG 1 • HOÀN THÀNH 6/6 ĐỢT", 23, new Color(1f, 0.94f, 0.56f), TextAlignmentOptions.Center, new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f), outline: true);

            // Gold decorative divider
            CreateBox(card, "Divider", new Vector2(0.10f, 0.585f), new Vector2(0.90f, 0.591f), new Color(0.96f, 0.80f, 0.28f, 0.75f));

            // Structured stat grid: 2 top chips (Wave + BestChain)
            CreateStatChip(card, "WaveChip", "ĐỢT ĐẠT ĐƯỢC", "6/6", new Vector2(0.06f, 0.468f), new Vector2(0.485f, 0.568f), new Color(0.95f, 0.80f, 0.30f), out _resultWaveVal);
            CreateStatChip(card, "ChainChip", "CHUỖI CAO NHẤT", "x54", new Vector2(0.515f, 0.468f), new Vector2(0.94f, 0.568f), new Color(1f, 0.68f, 0.20f), out _resultBestChainVal);

            // 3 color-coded rhythm chips (GREAT / GOOD / MISS)
            CreateStatChip(card, "GreatChip", "GREAT", "0", new Vector2(0.06f, 0.352f), new Vector2(0.34f, 0.452f), new Color(1f, 0.88f, 0.26f), out _resultGreatVal);
            CreateStatChip(card, "GoodChip", "GOOD", "0", new Vector2(0.36f, 0.352f), new Vector2(0.64f, 0.452f), new Color(0.30f, 0.96f, 0.68f), out _resultGoodVal);
            CreateStatChip(card, "MissChip", "MISS", "0", new Vector2(0.66f, 0.352f), new Vector2(0.94f, 0.452f), new Color(1f, 0.40f, 0.34f), out _resultMissVal);

            // Victory Rewards sub-panel
            var rwBox = CreateStyledPanel(card, "RewardsBox", new Vector2(0.06f, 0.165f), new Vector2(0.94f, 0.328f), new Color(0.05f, 0.13f, 0.26f, 0.96f), new Color(0.96f, 0.80f, 0.28f, 0.92f));
            _resultRewardsBox = rwBox.gameObject;
            CreatePillLabel(rwBox, "RwTitle", "PHẦN THƯỞNG", 21, new Color(1f, 0.92f, 0.40f), new Vector2(0.28f, 0.80f), new Vector2(0.72f, 1.06f));

            var tileBlue = CreateStyledPanel(rwBox, "TileBlue", new Vector2(0.06f, 0.10f), new Vector2(0.47f, 0.74f), new Color(0.08f, 0.20f, 0.36f, 0.96f), new Color(0.32f, 0.80f, 1f, 0.88f));
            CreateSpriteImage(tileBlue, "BlueIcon", Catalog.Get("ui_icon_blue"), new Vector2(0.06f, 0.12f), new Vector2(0.42f, 0.88f), true);
            _resultBlueVal = CreateText(tileBlue, "Val", "+300\nTiền xanh", 24, new Color(0.70f, 0.96f, 1f), TextAlignmentOptions.Center, new Vector2(0.42f, 0.08f), new Vector2(0.96f, 0.92f), outline: true);

            var tileDia = CreateStyledPanel(rwBox, "TileDia", new Vector2(0.53f, 0.10f), new Vector2(0.94f, 0.74f), new Color(0.10f, 0.18f, 0.36f, 0.96f), new Color(0.68f, 0.62f, 1f, 0.88f));
            CreateSpriteImage(tileDia, "DiaIcon", Catalog.Get("ui_icon_diamond"), new Vector2(0.06f, 0.12f), new Vector2(0.42f, 0.88f), true);
            _resultDiaVal = CreateText(tileDia, "Val", "+30\nKim cương", 24, new Color(0.90f, 0.84f, 1f), TextAlignmentOptions.Center, new Vector2(0.42f, 0.08f), new Vector2(0.96f, 0.92f), outline: true);

            // Defeat tip strip + upgrade CTA
            var tipBox = CreateStyledPanel(card, "DefeatTipBox", new Vector2(0.06f, 0.255f), new Vector2(0.94f, 0.328f), new Color(0.16f, 0.10f, 0.16f, 0.94f), new Color(0.94f, 0.62f, 0.24f, 0.86f));
            _resultDefeatTipBox = tipBox.gameObject;
            CreateText(tipBox, "TipTxt", "Mẹo: Nâng cấp Súng/Tháp hoặc canh chuẩn nhịp Great!", 21, new Color(1f, 0.90f, 0.60f), TextAlignmentOptions.Center, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f), outline: true);
            _resultDefeatTipBox.SetActive(false);

            var defUpg = CreateGlossyButton(card, "DefeatUpgrade", new Color(0.94f, 0.56f, 0.12f), new Vector2(0.12f, 0.172f), new Vector2(0.88f, 0.244f), () => GM.SetScreen(GameScreenState.Character), out _, "Nâng cấp Súng & Tháp", 26);
            _defeatUpgradeBtnGo = defUpg.gameObject;
            _defeatUpgradeBtnGo.SetActive(false);

            // Balanced bottom action buttons + Challenge code & 9:16 Record Card export
            _resultChallengeCodeTxt = CreateText(card, "ChallengeCodeTxt", "", 15, new Color(0.55f, 0.96f, 1f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.128f), new Vector2(0.64f, 0.164f), outline: true);
            CreateGlossyButton(card, "ExportCardBtn", new Color(0.52f, 0.34f, 0.88f), new Vector2(0.66f, 0.128f), new Vector2(0.95f, 0.165f), () => { string outP = System.IO.Path.Combine(Application.persistentDataPath, "record_card_9x16.png"); GM.ExportRecordCardPng(outP); ShowToast("Đã xuất thẻ kỷ lục 9:16!"); }, out _, "Xuất thẻ 9:16", 17);

            CreateGlossyButton(card, "Retry", new Color(0.18f, 0.74f, 0.30f), new Vector2(0.06f, 0.036f), new Vector2(0.48f, 0.114f), () => GM.StartNewBattle(), out _, "Chơi lại", 29);
            CreateGlossyButton(card, "Lobby", new Color(0.20f, 0.52f, 0.90f), new Vector2(0.52f, 0.036f), new Vector2(0.94f, 0.114f), () => GM.ShowLobbyDemoStand(), out _, "Về sảnh", 29);
        }

        private static void CreateStatChip(Transform parent, string name, string label, string val, Vector2 min, Vector2 max, Color accent, out TMP_Text valText)
        {
            var chip = CreateStyledPanel(parent, name, min, max, new Color(0.06f, 0.14f, 0.28f, 0.96f), new Color(accent.r, accent.g, accent.b, 0.85f));
            CreateText(chip, "Lbl", label, 21, new Color(0.86f, 0.90f, 0.98f), TextAlignmentOptions.Center, new Vector2(0.04f, 0.56f), new Vector2(0.96f, 0.94f), outline: true);
            valText = CreateText(chip, "Val", val, 35, accent, TextAlignmentOptions.Center, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.58f), outline: true);
        }

        private static Sprite CreateRhythmPulseIconSprite()
        {
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    tex.SetPixel(x, y, Color.clear);

            // Equalizer / beat waveform bars (clearly distinct from concentric target rhythm ring!)
            (int cx, int halfW, int h)[] bars =
            {
                (12, 4, 14),
                (23, 4, 28),
                (34, 4, 46),
                (45, 4, 24),
                (55, 4, 12)
            };
            int midY = s / 2;
            foreach (var b in bars)
            {
                int y0 = midY - b.h / 2;
                int y1 = midY + b.h / 2;
                for (int x = b.cx - b.halfW; x <= b.cx + b.halfW; x++)
                {
                    if (x < 0 || x >= s) continue;
                    for (int y = y0; y <= y1; y++)
                    {
                        if (y < 0 || y >= s) continue;
                        bool edge = x == b.cx - b.halfW || x == b.cx + b.halfW || y == y0 || y == y1;
                        tex.SetPixel(x, y, edge ? new Color(0.18f, 0.12f, 0.04f, 0.90f) : Color.white);
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
        }

        // ===== UI FACTORY HELPERS =====
        private void AddLockChainBadgeRight(RectTransform parent)
        {
            if (_lockChainSprite == null) return;
            var go = new GameObject("LockChainRight", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            SetAnchors(rt, new Vector2(0.79f, 0.12f), new Vector2(0.95f, 0.88f));
            var img = go.GetComponent<Image>();
            img.sprite = _lockChainSprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        private static Sprite CreateSolidUiSprite()
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
        }

        private void AddLockChainOverlay(RectTransform parent, float scale)
        {
            if (_lockChainSprite == null) return;
            var go = new GameObject("LockChainOverlay", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            float pad = (1f - scale) * 0.5f;
            SetAnchors(rt, new Vector2(pad, pad), new Vector2(1f - pad, 1f - pad));
            var img = go.GetComponent<Image>();
            img.sprite = _lockChainSprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        private static void SetAnchors(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void StretchFull(RectTransform rt, float pad = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);
        }

        private static RectTransform CreateTransparentRoot(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            StretchFull(rt);
            return rt;
        }

        private static RectTransform CreateBox(Transform parent, string name, Vector2 min, Vector2 max, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            SetAnchors(rt, min, max);
            go.GetComponent<Image>().color = color;
            return rt;
        }

        private Image CreateCurrencyPill(Transform parent, string name, Sprite icon, Vector2 min, Vector2 max, out TMP_Text valText)
        {
            var box = CreateStyledPanel(parent, name, min, max, new Color(0.04f, 0.10f, 0.22f, 0.94f), new Color(0.92f, 0.76f, 0.28f, 0.92f));
            CreateSpriteImage(box, "Icon", icon, new Vector2(0.05f, 0.10f), new Vector2(0.32f, 0.90f), true);
            valText = CreateText(box, "Val", "0", 27, Color.white, TextAlignmentOptions.Right, new Vector2(0.32f, 0.08f), new Vector2(0.90f, 0.92f), outline: true);
            return box.GetComponent<Image>();
        }

        private static Image CreateSpriteImage(Transform parent, string name, Sprite sprite, Vector2 min, Vector2 max, bool preserveAspect)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            SetAnchors(rt, min, max);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = preserveAspect;
            return img;
        }

        private static Button CreateSpriteButton(Transform parent, string name, Sprite sprite, Vector2 min, Vector2 max, Action onClick)
        {
            var img = CreateSpriteImage(parent, name, sprite, min, max, true);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            return btn;
        }

        private static Button CreateGlossyButton(Transform parent, string name, Color tintColor, Vector2 min, Vector2 max, Action onClick, out TMP_Text label, string text, float fontSize = 26)
        {
            // White-filled glossy beveled sprite tinted via Image.color so runtime state recoloring works cleanly!
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            SetAnchors(rt, min, max);
            var img = go.GetComponent<Image>();
            img.sprite = CreateBeveledPillSprite(Color.white, new Color(1f, 0.90f, 0.48f, 1f));
            img.type = Image.Type.Sliced;
            img.color = tintColor;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            label = CreateText(rt, "Label", text, fontSize, Color.white, TextAlignmentOptions.Center, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f), outline: true);
            return btn;
        }

        private static Sprite CreateMedallionSprite(Color fill, Color border)
        {
            const int s = 72;
            float c = (s - 1) * 0.5f;
            float r = s * 0.48f;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    if (d > r) { tex.SetPixel(x, y, Color.clear); continue; }
                    if (d > r - 2.8f) tex.SetPixel(x, y, new Color(0.05f, 0.07f, 0.11f, 1f));
                    else if (d > r - 6.8f) tex.SetPixel(x, y, border);
                    else
                    {
                        float yn = y / (float)(s - 1);
                        float grad = Mathf.Lerp(0.70f, 1.22f, yn);
                        float gloss = yn > 0.60f ? (yn - 0.60f) * 0.42f : 0f;
                        tex.SetPixel(x, y, new Color(Mathf.Clamp01(fill.r * grad + gloss), Mathf.Clamp01(fill.g * grad + gloss), Mathf.Clamp01(fill.b * grad + gloss), fill.a));
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateLockChainBadgeSprite()
        {
            const int s = 96;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Color clear = Color.clear;
            Color chainDark = new Color(0.14f, 0.17f, 0.23f, 0.98f);
            Color chainMid = new Color(0.50f, 0.56f, 0.66f, 0.98f);
            Color chainLight = new Color(0.82f, 0.86f, 0.92f, 1f);
            Color backDisc = new Color(0.04f, 0.08f, 0.16f, 0.78f);
            Color gold = new Color(0.96f, 0.78f, 0.24f, 1f);
            Color goldHi = new Color(1f, 0.91f, 0.44f, 1f);
            Color goldDark = new Color(0.24f, 0.15f, 0.04f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Color col = clear;

                    // Soft dark backing disc behind padlock (clear contrast, NO giant diagonal X!)
                    float bx = x - 48f;
                    float by = y - 44f;
                    if (bx * bx + by * by <= 30f * 30f)
                        col = backDisc;

                    // Horizontal metallic chain band (distinct oval links across y = 32..44)
                    if (y >= 31 && y <= 45 && x >= 6 && x <= 89)
                    {
                        int cellX = (x - 6) % 14;
                        float lx = (cellX - 6.5f) / 6.5f;
                        float ly = (y - 38f) / 6.2f;
                        float ld = lx * lx + ly * ly;
                        if (ld <= 1.0f && ld >= 0.30f)
                        {
                            col = (ld > 0.78f || ld < 0.44f) ? chainDark : (y >= 38 ? chainLight : chainMid);
                        }
                        else if (ld < 0.30f && (cellX == 0 || cellX == 13))
                        {
                            col = chainMid;
                        }
                    }

                    // Crisp silver U-shackle (y = 50..74)
                    float sx = x - 48f;
                    float sy = y - 56f;
                    if (y >= 50 && y <= 56 && Mathf.Abs(sx) >= 10f && Mathf.Abs(sx) <= 17f)
                    {
                        col = (Mathf.Abs(sx) <= 12f || Mathf.Abs(sx) >= 15.5f) ? chainDark : chainLight;
                    }
                    else if (y > 56)
                    {
                        float sd = Mathf.Sqrt(sx * sx + sy * sy);
                        if (sd >= 10f && sd <= 17f)
                            col = (sd <= 12f || sd >= 15.5f) ? chainDark : (sx < 0 ? chainLight : chainMid);
                    }

                    // Bold golden padlock body (x = 28..68, y = 18..54)
                    if (x >= 28 && x <= 68 && y >= 18 && y <= 54)
                    {
                        bool corner = (x < 32 || x > 64) && (y < 22 || y > 50);
                        if (!corner)
                        {
                            bool border = x <= 31 || x >= 65 || y <= 21 || y >= 51;
                            col = border ? goldDark : (y >= 41 ? goldHi : gold);
                        }
                    }

                    // Crisp keyhole
                    float kx = x - 48f;
                    float ky = y - 38f;
                    if (kx * kx + ky * ky <= 19f || (Mathf.Abs(kx) <= 3.0f && y >= 27 && y <= 38))
                        col = goldDark;

                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        }

        private static RectTransform CreateStyledPanel(Transform parent, string name, Vector2 min, Vector2 max, Color fill, Color border)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            SetAnchors(rt, min, max);
            var img = go.GetComponent<Image>();
            img.sprite = CreateBeveledPillSprite(fill, border);
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            return rt;
        }

        private static TMP_Text CreatePillLabel(Transform parent, string name, string text, float fontSize, Color color, Vector2 min, Vector2 max)
        {
            var pill = CreateStyledPanel(parent, $"{name}_Bg", min, max, new Color(0.07f, 0.17f, 0.34f, 0.95f), new Color(0.95f, 0.78f, 0.30f, 0.95f));
            return CreateText(pill, name, text, fontSize, color, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, outline: true);
        }

        private static Sprite CreateBeveledPillSprite(Color fill, Color border)
        {
            const int w = 72, h = 44;
            const int rad = 13;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Max(rad - x, x - (w - 1 - rad)));
                    float dy = Mathf.Max(0, Mathf.Max(rad - y, y - (h - 1 - rad)));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > rad) { tex.SetPixel(x, y, Color.clear); continue; }
                    if (dist > rad - 2.3f || x < 2 || x >= w - 2 || y < 2 || y >= h - 2)
                    {
                        tex.SetPixel(x, y, new Color(0.06f, 0.08f, 0.12f, border.a));
                    }
                    else if (dist > rad - 5.0f || x < 5 || x >= w - 5 || y < 5 || y >= h - 5)
                    {
                        tex.SetPixel(x, y, border);
                    }
                    else
                    {
                        float yn = y / (float)(h - 1);
                        float grad = Mathf.Lerp(0.70f, 1.15f, yn);
                        float gloss = yn > 0.60f ? (yn - 0.60f) * 0.48f : 0f;
                        tex.SetPixel(x, y, new Color(
                            Mathf.Clamp01(fill.r * grad + gloss),
                            Mathf.Clamp01(fill.g * grad + gloss),
                            Mathf.Clamp01(fill.b * grad + gloss),
                            fill.a));
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(14, 14, 14, 14));
        }

        private static TMP_Text CreateText(Transform parent, string name, string text, float fontSize, Color color, TextAlignmentOptions align, Vector2 min, Vector2 max, bool outline = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            SetAnchors(rt, min, max);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            VietnameseFontHelper.ApplyTo(tmp);
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = align;
            tmp.fontStyle = FontStyles.Bold;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            if (outline)
            {
                tmp.outlineWidth = 0.20f;
                tmp.outlineColor = new Color32(0, 0, 0, 220);
            }
            return tmp;
        }
    }
}
