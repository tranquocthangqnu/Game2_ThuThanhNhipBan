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

        // 8 Screen Panels (+ Settings overlay)
        private GameObject _lobbyPanel;
        private GameObject _characterPanel;
        private GameObject _towerWallPanel;
        private GameObject _chapterMapPanel;
        private GameObject _battleHudPanel;
        private GameObject _upgradePanel;
        private GameObject _pausePanel;
        private GameObject _settingsPanel;
        private GameObject _resultPanel;
        private GameObject _bottomNavBar;
        private GameObject _topMetaBar;

        // Top meta bar
        private TMP_Text _metaBlueText, _metaDiamondText, _metaGoldText, _avatarLvText;

        // Lobby
        private TMP_Text _lobbyToastText;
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
        private Image _wallHpFill;
        private TMP_Text _wallHpText, _waveText;
        private TMP_Text _chainText, _milestoneText, _battleGoldText, _ultCostText;
        private Image _chainFill, _rhythmBtnRing;
        private Button _ultBtn, _rhythmBtn;
        private GameObject _bossBarRoot;
        private Image _bossHpFill;
        private TMP_Text _bossHpText;
        private TMP_Text _activeTierText;
        private TMP_Text _perfMiniText;

        // Upgrade screen
        private TMP_Text _upgradeCountdownText, _upgradeGoldText;
        private readonly List<UpgradeCardDef> _currentOffered = new List<UpgradeCardDef>();
        private TMP_Text[] _cardTitle = new TMP_Text[3];
        private TMP_Text[] _cardDesc = new TMP_Text[3];
        private TMP_Text[] _cardBtnTxt = new TMP_Text[3];
        private Button[] _cardBtn = new Button[3];
        private Image[] _cardIcon = new Image[3];
        private TMP_Text _repairBtnTxt, _slot0BtnTxt, _slot1BtnTxt;
        private Button _repairBtn, _slot0Btn, _slot1Btn;

        // Settings
        private Toggle _musicToggle, _sfxToggle, _vibToggle;
        private Button _qualLowBtn, _qualHighBtn;
        private Slider _offsetSlider;
        private TMP_Text _offsetValueText;

        // Result
        private TMP_Text _resultTitle, _resultDetails, _resultRewards;
        private Image[] _resultStars = new Image[3];
        private GameObject _resultStarsRow;
        private GameObject _resultRewardsIconsRow;
        private GameObject _defeatUpgradeBtnGo;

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
                if (_toastTimer <= 0f && _lobbyToastText != null) _lobbyToastText.text = "";
            }

            if (GM != null && GM.CurrentState == GameScreenState.Battle && _rhythmBtnRing != null)
            {
                float bp = GM.Rhythm.GetBeatProgress01(Time.realtimeSinceStartup);
                float sc = Mathf.Lerp(1.25f, 0.72f, bp);
                _rhythmBtnRing.rectTransform.localScale = Vector3.one * sc;
                _rhythmBtnRing.color = (bp > 0.84f || bp < 0.12f)
                    ? new Color(1f, 0.9f, 0.25f, 0.95f)
                    : new Color(0.35f, 0.95f, 1f, 0.65f);
            }
        }

        public void BuildUI()
        {
            if (_built) return;
            _built = true;

            // Ensure Canvas (ScreenSpaceCamera so Camera.Render captures both 2.5D world & UI cleanly)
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
            scaler.matchWidthOrHeight = 0.5f;

            if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();

            // Safe area root
            var safeGo = new GameObject("SafeAreaRoot", typeof(RectTransform), typeof(SafeAreaFitter));
            safeGo.transform.SetParent(transform, false);
            _safeRoot = safeGo.GetComponent<RectTransform>();
            StretchFull(_safeRoot);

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
            BuildResultPanel();
        }

        private void OnStateChanged(GameScreenState state)
        {
            _lobbyPanel.SetActive(state == GameScreenState.Lobby);
            _characterPanel.SetActive(state == GameScreenState.Character);
            _towerWallPanel.SetActive(state == GameScreenState.TowerWall);
            _chapterMapPanel.SetActive(state == GameScreenState.ChapterMap);
            _battleHudPanel.SetActive(state == GameScreenState.Battle || state == GameScreenState.Upgrade || state == GameScreenState.Pause || state == GameScreenState.Settings && GM.StateBeforeSettings == GameScreenState.Battle);
            _upgradePanel.SetActive(state == GameScreenState.Upgrade);
            _pausePanel.SetActive(state == GameScreenState.Pause);
            _settingsPanel.SetActive(state == GameScreenState.Settings);
            _resultPanel.SetActive(state == GameScreenState.Victory || state == GameScreenState.Defeat);

            bool showMeta = state == GameScreenState.Lobby || state == GameScreenState.Character || state == GameScreenState.TowerWall || state == GameScreenState.ChapterMap;
            _topMetaBar.SetActive(showMeta);
            _bottomNavBar.SetActive(showMeta && state != GameScreenState.ChapterMap);

            if (state == GameScreenState.Upgrade) RollUpgradeOffers();
            if (state == GameScreenState.Settings) SyncSettingsUI();
            RefreshCurrentView();
        }

        private void RollUpgradeOffers()
        {
            _currentOffered.Clear();
            var all = GM.Config.upgradeCards;
            for (int i = 0; i < 3 && i < all.Count; i++)
            {
                int idx = (GM.CurrentWaveIndex + i) % all.Count;
                _currentOffered.Add(all[idx]);
            }
        }

        public void RefreshCurrentView()
        {
            if (GM == null || GM.Save == null) return;

            // Meta top bar
            _avatarLvText.text = $"Lv.{GM.Save.heroLevel}";
            _metaGoldText.text = "150";
            _metaBlueText.text = GM.Save.goldBlue.ToString();
            _metaDiamondText.text = GM.Save.diamond.ToString();

            // Character screen
            float heroDmg = GM.Config.heroBaseDamage * (1f + (GM.Save.heroLevel - 1) * 0.10f + (GM.Save.gunLevel - 1) * 0.12f);
            _charStatsText.text = $"CHIẾN BINH XANH\nCấp: {GM.Save.heroLevel}\nSát thương: {Mathf.RoundToInt(heroDmg)}\nChu kỳ nhịp: {GM.Config.rhythmCycleSeconds:0.00}s";
            _gunStatsText.text = $"SÚNG TRƯỜNG HỢP KÍCH\nCấp {GM.Save.gunLevel}\n• Great (≤90ms): 150%\n• Good (91-210ms): 100%\n• Miss (>210ms): 50%\n• Chí mạng: +{5 + GM.Save.gunLevel}%";
            int gCost = GM.GetMetaGunUpgradeCost();
            _gunUpgradeBtnText.text = $"Nâng cấp ({gCost} Xanh)";
            _gunUpgradeBtn.interactable = GM.Save.goldBlue >= gCost;

            // Tower + Wall screen
            var mDef = GM.Config.GetTower(TowerKind.MachineGun);
            var cDef = GM.Config.GetTower(TowerKind.Cannon);
            float mDmg = mDef.baseDamage * (1f + (GM.Save.towerMachineLevel - 1) * 0.12f);
            float cDmg = cDef.baseDamage * (1f + (GM.Save.towerCannonLevel - 1) * 0.12f);
            float wHp = GM.Config.baseWallMaxHp + (GM.Save.wallLevel - 1) * 400f;

            _tMachineStats.text = $"THÁP MÁY Lv.{GM.Save.towerMachineLevel}\nST: {mDmg:0.0} | Tốc: {mDef.fireRate:0.0}/s\nTầm: 55% sân";
            _tCannonStats.text = $"THÁP PHÁO Lv.{GM.Save.towerCannonLevel}\nST: {cDmg:0.0} | Tốc: {cDef.fireRate:0.0}/s\nNổ vùng: 12% ngang";
            _wallStats.text = $"THÀNH PHÁO ĐÀI Lv.{GM.Save.wallLevel}\nMáu thành tối đa: {wHp:0}\nMặt thành kín, chống leo";

            int mc = GM.GetMetaTowerMachineCost();
            int cc = GM.GetMetaTowerCannonCost();
            int wc = GM.GetMetaWallCost();
            _tMachineBtnTxt.text = $"Nâng cấp ({mc})";
            _tCannonBtnTxt.text = $"Nâng cấp ({cc})";
            _wallBtnTxt.text = $"Nâng cấp ({wc})";
            _tMachineBtn.interactable = GM.Save.goldBlue >= mc;
            _tCannonBtn.interactable = GM.Save.goldBlue >= cc;
            _wallBtn.interactable = GM.Save.goldBlue >= wc;

            // Chapter map stars
            _chapterStarsText.text = $"Tổng sao: {GM.Save.stage1Stars} / 30";
            for (int i = 0; i < 3; i++)
                _stage1Stars[i].sprite = Catalog.Get(i < GM.Save.stage1Stars ? "ui_star_on" : "ui_star_off");

            // Battle HUD
            float hpRatio = Mathf.Clamp01(GM.WallHp / Mathf.Max(1f, GM.WallMaxHp));
            _wallHpFill.fillAmount = hpRatio;
            _wallHpFill.color = hpRatio > 0.5f ? new Color(0.25f, 0.9f, 0.35f) : (hpRatio > 0.25f ? new Color(1f, 0.72f, 0.15f) : new Color(0.95f, 0.25f, 0.25f));
            _wallHpText.text = $"THÀNH {Mathf.CeilToInt(GM.WallHp)} / {Mathf.CeilToInt(GM.WallMaxHp)}";
            _waveText.text = $"ĐỢT {GM.CurrentWaveIndex + 1}/{GM.TotalWaves}";

            _chainText.text = $"Chuỗi x{GM.Chain.CurrentChain}";
            _chainFill.fillAmount = GM.Chain.GetMilestoneProgress01();
            _milestoneText.text = $"Mốc: {GM.Chain.GetNextMilestoneTarget()}";
            string tierLbl = ChainSystem.GetTierLabel(GM.Chain.ActiveTier);
            _activeTierText.text = string.IsNullOrEmpty(tierLbl) ? "" : $"{tierLbl} ({GM.Chain.TierRemainingSeconds:0.0}s)";
            _battleGoldText.text = $"Vàng: {GM.BattleGold}";

            if (GM.Chain.CanUseUltimate)
            {
                _ultCostText.text = "SẴN SÀNG!";
                _ultBtn.interactable = true;
                _ultBtn.image.color = Color.white;
            }
            else
            {
                _ultCostText.text = $"Thiếu {GM.Chain.ChainNeededForUltimate}";
                _ultBtn.interactable = false;
                _ultBtn.image.color = new Color(0.6f, 0.6f, 0.65f, 0.75f);
            }

            _bossBarRoot.SetActive(GM.BossActive);
            if (GM.BossActive)
            {
                _bossHpFill.fillAmount = Mathf.Clamp01(GM.BossHp / Mathf.Max(1f, GM.BossMaxHp));
                _bossHpText.text = $"BOSS RỒNG TỐI  {Mathf.CeilToInt(GM.BossHp)}/{Mathf.CeilToInt(GM.BossMaxHp)}";
            }

            if (_perfMiniText != null && GM.Battlefield != null)
            {
                _perfMiniText.text = $"{Mathf.RoundToInt(GM.CurrentFps)} FPS | Q:{GM.Battlefield.ActiveEnemyCount}";
            }

            // Upgrade screen
            if (GM.CurrentState == GameScreenState.Upgrade)
            {
                _upgradeCountdownText.text = $"Tự động bắt đầu sau: {Mathf.Max(0, Mathf.CeilToInt(GM.UpgradeCountdown)):00}s";
                _upgradeGoldText.text = $"Vàng trận: {GM.BattleGold}   •   Máu thành: {Mathf.CeilToInt(GM.WallHp)}/{Mathf.CeilToInt(GM.WallMaxHp)}";
                for (int i = 0; i < 3 && i < _currentOffered.Count; i++)
                {
                    var card = _currentOffered[i];
                    int bought = GM.GetCardPurchaseCount(card.id);
                    bool maxed = bought >= card.maxPurchasesPerMatch;
                    bool canAfford = GM.BattleGold >= card.cost;
                    _cardTitle[i].text = $"{card.title}\n({bought}/{card.maxPurchasesPerMatch})";
                    _cardDesc[i].text = card.description;
                    if (_cardIcon[i] != null) _cardIcon[i].sprite = GetUpgradeIcon(card.id);
                    if (maxed) { _cardBtnTxt[i].text = "ĐÃ TỐI ĐA"; _cardBtn[i].interactable = false; }
                    else if (canAfford) { _cardBtnTxt[i].text = $"Mua {card.cost} Vàng"; _cardBtn[i].interactable = true; }
                    else { _cardBtnTxt[i].text = $"Thiếu {card.cost - GM.BattleGold}"; _cardBtn[i].interactable = false; }
                }

                bool canRepair = GM.RepairsThisWave < GM.Config.maxRepairsPerWave && GM.WallHp < GM.WallMaxHp && GM.BattleGold >= GM.Config.repairCost;
                _repairBtnTxt.text = GM.RepairsThisWave >= GM.Config.maxRepairsPerWave
                    ? "Hết lượt sửa"
                    : $"Sửa +{GM.Config.repairAmount:0} ({GM.Config.repairCost}V)";
                _repairBtn.interactable = canRepair;

                UpdateTowerSlotButton(0, TowerKind.MachineGun, _slot0Btn, _slot0BtnTxt);
                UpdateTowerSlotButton(1, TowerKind.Cannon, _slot1Btn, _slot1BtnTxt);
            }

            // Result screen
            if (GM.CurrentState == GameScreenState.Victory)
            {
                _resultTitle.text = "CHIẾN THẮNG!";
                _resultTitle.color = new Color(1f, 0.85f, 0.2f);
                _resultStarsRow.SetActive(true);
                if (_resultRewardsIconsRow != null) _resultRewardsIconsRow.SetActive(true);
                if (_defeatUpgradeBtnGo != null) _defeatUpgradeBtnGo.SetActive(false);
                for (int i = 0; i < 3; i++)
                    _resultStars[i].sprite = Catalog.Get(i < GM.LastStars ? "ui_star_on" : "ui_star_off");
                _resultDetails.text = $"Hoàn thành 6/6 đợt\nChuỗi cao nhất: x{GM.Chain.BestChain}\nGreat: {GM.Chain.GreatCount} | Good: {GM.Chain.GoodCount} | Miss: {GM.Chain.MissCount}";
                _resultRewards.text = $"+{GM.LastEarnedBlue} Xanh    +{GM.LastEarnedDiamond} Kim cương";
            }
            else if (GM.CurrentState == GameScreenState.Defeat)
            {
                _resultTitle.text = "THẤT BẠI";
                _resultTitle.color = new Color(1f, 0.35f, 0.3f);
                _resultStarsRow.SetActive(false);
                if (_resultRewardsIconsRow != null) _resultRewardsIconsRow.SetActive(false);
                if (_defeatUpgradeBtnGo != null) _defeatUpgradeBtnGo.SetActive(true);
                _resultDetails.text = $"Đợt đạt được: {GM.CurrentWaveIndex + 1}/{GM.TotalWaves}\nChuỗi cao nhất: x{GM.Chain.BestChain}\nLý do: Thành pháo đài đã vỡ (0 HP)";
                _resultRewards.text = "Hãy nâng cấp súng/tháp hoặc bấm chuẩn nhịp hơn!";
            }
        }

        private void UpdateTowerSlotButton(int slotIdx, TowerKind defaultKind, Button btn, TMP_Text txt)
        {
            var slot = GM.Battlefield.Towers[slotIdx];
            if (slot.Level >= 3)
            {
                txt.text = $"Ô {slotIdx + 1}: Đã Tối đa Lv.3";
                btn.interactable = false;
                return;
            }
            var kind = slot.Level == 0 ? defaultKind : slot.Kind;
            var def = GM.Config.GetTower(kind);
            int cost = slot.Level == 0 ? def.buildCost : (slot.Level == 1 ? def.level2Cost : def.level3Cost);
            string action = slot.Level == 0 ? $"Xây {def.displayName}" : $"Nâng {def.displayName} Lv.{slot.Level + 1}";
            txt.text = GM.BattleGold >= cost ? $"{action} ({cost}V)" : $"{action}\nThiếu {cost - GM.BattleGold}V";
            btn.interactable = GM.BattleGold >= cost;
        }

        private void ShowToast(string msg)
        {
            if (_lobbyToastText == null) return;
            _lobbyToastText.text = msg;
            _toastTimer = 1.8f;
        }

        // ===== PANEL BUILDERS =====
        private void BuildTopMetaBar()
        {
            var bar = CreateBox(_safeRoot, "TopMetaBar", new Vector2(0, 0.91f), new Vector2(1, 0.99f), new Color(0.06f, 0.14f, 0.25f, 0.9f));
            _topMetaBar = bar.gameObject;

            var av = CreateSpriteImage(bar, "Avatar", Catalog.Get("ui_nav_character"), new Vector2(0.02f, 0.08f), new Vector2(0.14f, 0.92f), true);
            _avatarLvText = CreateText(av.rectTransform, "Lv", "Lv.1", 26, Color.yellow, TextAlignmentOptions.Bottom, new Vector2(0, -0.15f), new Vector2(1, 0.35f));

            // Currency pills
            var goldPill = CreateCurrencyPill(bar, "GoldPill", Catalog.Get("ui_icon_gold"), new Vector2(0.17f, 0.18f), new Vector2(0.36f, 0.82f), out _metaGoldText);
            CreateCurrencyPill(bar, "BluePill", Catalog.Get("ui_icon_blue"), new Vector2(0.39f, 0.18f), new Vector2(0.58f, 0.82f), out _metaBlueText);
            CreateCurrencyPill(bar, "DiaPill", Catalog.Get("ui_icon_diamond"), new Vector2(0.61f, 0.18f), new Vector2(0.79f, 0.82f), out _metaDiamondText);
            goldPill.name = "GoldPill";

            var setBtn = CreateSpriteButton(bar, "SettingsBtn", Catalog.Get("ui_btn_settings"), new Vector2(0.86f, 0.10f), new Vector2(0.98f, 0.90f), () => GM.OpenSettings());
            setBtn.name = "SettingsBtn";
        }

        private void BuildBottomNavBar()
        {
            var bar = CreateBox(_safeRoot, "BottomNavBar", new Vector2(0, 0.0f), new Vector2(1, 0.095f), new Color(0.06f, 0.14f, 0.26f, 0.95f));
            _bottomNavBar = bar.gameObject;

            (string label, string icon, bool locked, Action onClick)[] items =
            {
                ("Nhân vật", "ui_nav_character", false, () => GM.SetScreen(GameScreenState.Character)),
                ("Súng", "ui_nav_gun", false, () => GM.SetScreen(GameScreenState.Character)),
                ("Tháp", "ui_nav_tower", false, () => GM.SetScreen(GameScreenState.TowerWall)),
                ("Thành", "ui_nav_wall", false, () => GM.SetScreen(GameScreenState.TowerWall)),
                ("Nhiệm vụ", "ui_nav_quest", true, () => ShowToast("Nhiệm vụ sẽ mở sau bản nguyên mẫu")),
                ("Cửa hàng", "ui_nav_shop", true, () => ShowToast("Cửa hàng đang khóa trong nguyên mẫu")),
            };

            float w = 1f / items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                float x0 = i * w + 0.008f;
                float x1 = (i + 1) * w - 0.008f;
                var b = CreateSpriteButton(bar, $"Nav_{i}", Catalog.Get(items[i].icon), new Vector2(x0, 0.24f), new Vector2(x1, 0.96f), items[i].onClick);
                if (items[i].locked) b.image.color = new Color(0.55f, 0.55f, 0.6f, 0.7f);
                CreateText(bar, $"NavLbl_{i}", items[i].locked ? $"{items[i].label}\n(Khóa)" : items[i].label, 20, items[i].locked ? new Color(0.75f, 0.75f, 0.8f) : Color.white, TextAlignmentOptions.Center, new Vector2(x0, 0.02f), new Vector2(x1, 0.28f));
            }
        }

        private void BuildLobbyPanel()
        {
            var p = CreateTransparentRoot(_safeRoot, "LobbyScreen");
            _lobbyPanel = p.gameObject;

            // Left side buttons: Map & Gift with crisp label pills
            CreateSpriteButton(p, "BtnChapter", Catalog.Get("ui_btn_chapter"), new Vector2(0.04f, 0.44f), new Vector2(0.22f, 0.55f), () => GM.SetScreen(GameScreenState.ChapterMap));
            CreatePillLabel(p, "LblChapter", "CHƯƠNG MAP", 21, Color.white, new Vector2(0.02f, 0.40f), new Vector2(0.25f, 0.44f));

            CreateSpriteButton(p, "BtnGift", Catalog.Get("ui_gift"), new Vector2(0.04f, 0.28f), new Vector2(0.22f, 0.38f), () => ShowToast("Quà ngày đã nhận!"));
            CreatePillLabel(p, "LblGift", "QUÀ NGÀY", 21, new Color(1f, 0.94f, 0.55f), new Vector2(0.02f, 0.24f), new Vector2(0.25f, 0.28f));

            // Right side locked buttons: Event & Rank with crisp label pills
            var ev = CreateSpriteButton(p, "BtnEvent", Catalog.Get("ui_chest"), new Vector2(0.78f, 0.44f), new Vector2(0.96f, 0.55f), () => ShowToast("Sự kiện chưa mở trong nguyên mẫu"));
            ev.image.color = new Color(0.55f, 0.55f, 0.65f, 0.78f);
            CreatePillLabel(p, "LblEvent", "SỰ KIỆN (Khóa)", 19, new Color(0.88f, 0.88f, 0.94f), new Vector2(0.74f, 0.40f), new Vector2(0.98f, 0.44f));

            var rk = CreateSpriteButton(p, "BtnRank", Catalog.Get("ui_trophy"), new Vector2(0.78f, 0.28f), new Vector2(0.96f, 0.38f), () => ShowToast("Xếp hạng online chưa mở"));
            rk.image.color = new Color(0.55f, 0.55f, 0.65f, 0.78f);
            CreatePillLabel(p, "LblRank", "XẾP HẠNG (Khóa)", 19, new Color(0.88f, 0.88f, 0.94f), new Vector2(0.74f, 0.24f), new Vector2(0.98f, 0.28f));

            // Big PLAY button (y 14% - 26% from bottom)
            var playBtn = CreateSpriteButton(p, "BtnPlay", Catalog.Get("ui_btn_play"), new Vector2(0.20f, 0.145f), new Vector2(0.80f, 0.265f), () => GM.StartNewBattle());
            CreatePillLabel(p, "PlaySub", "CHƯƠNG 1 • ĐỢT 1–6", 24, new Color(1f, 0.94f, 0.60f), new Vector2(0.24f, 0.105f), new Vector2(0.76f, 0.145f));
            playBtn.name = "BtnPlay";

            _lobbyToastText = CreateText(p, "Toast", "", 28, Color.yellow, TextAlignmentOptions.Center, new Vector2(0.1f, 0.57f), new Vector2(0.9f, 0.63f));
        }

        private void BuildCharacterPanel()
        {
            var p = CreateBox(_safeRoot, "CharacterScreen", new Vector2(0, 0.095f), new Vector2(1, 0.91f), new Color(0.05f, 0.12f, 0.22f, 0.96f));
            _characterPanel = p.gameObject;

            CreateSpriteButton(p, "Back", Catalog.Get("ui_btn_back"), new Vector2(0.03f, 0.90f), new Vector2(0.15f, 0.98f), () => GM.SetScreen(GameScreenState.Lobby));
            CreateText(p, "Title", "NHÂN VẬT & SÚNG", 40, Color.white, TextAlignmentOptions.Center, new Vector2(0.18f, 0.90f), new Vector2(0.85f, 0.98f));

            // Left Hero card
            var leftCard = CreateSpriteImage(p, "HeroCard", Catalog.Get("ui_card_empty"), new Vector2(0.04f, 0.16f), new Vector2(0.47f, 0.85f), false);
            CreateSpriteImage(leftCard.rectTransform, "HeroImg", Catalog.Get("hero_idle"), new Vector2(0.06f, 0.34f), new Vector2(0.94f, 0.92f), true);
            _charStatsText = CreateText(leftCard.rectTransform, "CharStats", "", 28, Color.white, TextAlignmentOptions.Center, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.36f));

            // Right Gun card
            var rightCard = CreateSpriteImage(p, "GunCard", Catalog.Get("ui_card_empty"), new Vector2(0.51f, 0.16f), new Vector2(0.96f, 0.85f), false);
            CreateSpriteImage(rightCard.rectTransform, "GunImg", Catalog.Get("gun_main"), new Vector2(0.08f, 0.56f), new Vector2(0.92f, 0.88f), true);
            _gunStatsText = CreateText(rightCard.rectTransform, "GunStats", "", 25, Color.white, TextAlignmentOptions.Left, new Vector2(0.10f, 0.24f), new Vector2(0.90f, 0.56f));

            _gunUpgradeBtn = CreateColoredButton(rightCard.rectTransform, "BtnUpgGun", new Color(0.95f, 0.55f, 0.12f), new Vector2(0.10f, 0.12f), new Vector2(0.90f, 0.23f), () => GM.TryMetaUpgradeGun(), out _gunUpgradeBtnText, "Nâng cấp");
            var swapBtn = CreateColoredButton(rightCard.rectTransform, "BtnSwapLocked", new Color(0.35f, 0.4f, 0.48f), new Vector2(0.10f, 0.03f), new Vector2(0.90f, 0.105f), () => ShowToast("Chỉ có 1 súng trong nguyên mẫu"), out _, "Đổi súng (Khóa)");
            swapBtn.interactable = false;
        }

        private void BuildTowerWallPanel()
        {
            var p = CreateBox(_safeRoot, "TowerWallScreen", new Vector2(0, 0.095f), new Vector2(1, 0.91f), new Color(0.05f, 0.12f, 0.22f, 0.96f));
            _towerWallPanel = p.gameObject;

            CreateSpriteButton(p, "Back", Catalog.Get("ui_btn_back"), new Vector2(0.03f, 0.90f), new Vector2(0.15f, 0.98f), () => GM.SetScreen(GameScreenState.Lobby));
            CreateText(p, "Title", "THÁP & THÀNH", 40, Color.white, TextAlignmentOptions.Center, new Vector2(0.18f, 0.90f), new Vector2(0.85f, 0.98f));

            // Machine Gun card
            var c1 = CreateSpriteImage(p, "MachineCard", Catalog.Get("ui_card_empty"), new Vector2(0.04f, 0.48f), new Vector2(0.48f, 0.87f), false);
            CreateSpriteImage(c1.rectTransform, "Img", Catalog.Get("tower_machine"), new Vector2(0.15f, 0.50f), new Vector2(0.85f, 0.92f), true);
            _tMachineStats = CreateText(c1.rectTransform, "Stats", "", 24, Color.white, TextAlignmentOptions.Center, new Vector2(0.06f, 0.22f), new Vector2(0.94f, 0.52f));
            _tMachineBtn = CreateColoredButton(c1.rectTransform, "BtnUpgM", new Color(0.95f, 0.55f, 0.12f), new Vector2(0.10f, 0.06f), new Vector2(0.90f, 0.20f), () => GM.TryMetaUpgradeTowerMachine(), out _tMachineBtnTxt, "Nâng cấp");

            // Cannon card
            var c2 = CreateSpriteImage(p, "CannonCard", Catalog.Get("ui_card_empty"), new Vector2(0.52f, 0.48f), new Vector2(0.96f, 0.87f), false);
            CreateSpriteImage(c2.rectTransform, "Img", Catalog.Get("tower_cannon"), new Vector2(0.15f, 0.50f), new Vector2(0.85f, 0.92f), true);
            _tCannonStats = CreateText(c2.rectTransform, "Stats", "", 24, Color.white, TextAlignmentOptions.Center, new Vector2(0.06f, 0.22f), new Vector2(0.94f, 0.52f));
            _tCannonBtn = CreateColoredButton(c2.rectTransform, "BtnUpgC", new Color(0.95f, 0.55f, 0.12f), new Vector2(0.10f, 0.06f), new Vector2(0.90f, 0.20f), () => GM.TryMetaUpgradeTowerCannon(), out _tCannonBtnTxt, "Nâng cấp");

            // Wall card
            var cw = CreateBox(p, "WallCard", new Vector2(0.04f, 0.26f), new Vector2(0.96f, 0.45f), new Color(0.12f, 0.25f, 0.42f, 0.95f));
            CreateSpriteImage(cw, "WallImg", Catalog.Get("wall_full"), new Vector2(0.03f, 0.10f), new Vector2(0.28f, 0.90f), true);
            _wallStats = CreateText(cw, "Stats", "", 26, Color.white, TextAlignmentOptions.Left, new Vector2(0.30f, 0.15f), new Vector2(0.68f, 0.88f));
            _wallBtn = CreateColoredButton(cw, "BtnUpgW", new Color(0.2f, 0.72f, 0.35f), new Vector2(0.70f, 0.22f), new Vector2(0.96f, 0.78f), () => GM.TryMetaUpgradeWall(), out _wallBtnTxt, "Nâng cấp");

            // Locked Ice & Lightning cards
            var l1 = CreateSpriteImage(p, "IceLocked", Catalog.Get("ui_card_locked"), new Vector2(0.04f, 0.03f), new Vector2(0.48f, 0.24f), false);
            CreateText(l1.rectTransform, "Txt", "THÁP BĂNG\nMở ở Lv. 15", 22, new Color(0.85f, 0.92f, 1f), TextAlignmentOptions.Bottom, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.42f));

            var l2 = CreateSpriteImage(p, "LightLocked", Catalog.Get("ui_card_locked"), new Vector2(0.52f, 0.03f), new Vector2(0.96f, 0.24f), false);
            CreateText(l2.rectTransform, "Txt", "THÁP SÉT\nMở ở Lv. 20", 22, new Color(0.85f, 0.92f, 1f), TextAlignmentOptions.Bottom, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.42f));
        }

        private void BuildChapterMapPanel()
        {
            var p = CreateBox(_safeRoot, "ChapterMapScreen", new Vector2(0, 0), new Vector2(1, 0.91f), new Color(0.05f, 0.14f, 0.24f, 0.97f));
            _chapterMapPanel = p.gameObject;

            CreateSpriteImage(p, "MapBg", Catalog.Get("bg_mountains_waterfalls"), new Vector2(0, 0), new Vector2(1, 1), false).color = new Color(0.65f, 0.78f, 0.92f, 0.58f);
            CreateSpriteImage(p, "MapDecoL", Catalog.Get("deco_crystal"), new Vector2(0.01f, 0.12f), new Vector2(0.24f, 0.28f), true);
            CreateSpriteImage(p, "MapDecoR", Catalog.Get("wall_full"), new Vector2(0.32f, 0.80f), new Vector2(0.68f, 0.91f), true).color = new Color(0.9f, 0.95f, 1f, 0.45f);
            CreateSpriteButton(p, "Back", Catalog.Get("ui_btn_back"), new Vector2(0.03f, 0.90f), new Vector2(0.15f, 0.98f), () => GM.SetScreen(GameScreenState.Lobby));
            CreatePillLabel(p, "Title", "CHƯƠNG 1: PHÁO ĐÀI", 36, new Color(1f, 0.92f, 0.45f), new Vector2(0.19f, 0.905f), new Vector2(0.84f, 0.975f));

            // 10 node positions along winding mountain path
            Vector2[] nodes = {
                new Vector2(0.50f, 0.78f), new Vector2(0.70f, 0.70f), new Vector2(0.30f, 0.63f),
                new Vector2(0.68f, 0.56f), new Vector2(0.32f, 0.49f), new Vector2(0.70f, 0.42f),
                new Vector2(0.30f, 0.35f), new Vector2(0.68f, 0.28f), new Vector2(0.32f, 0.21f),
                new Vector2(0.50f, 0.14f)
            };

            // Draw natural curved Bezier stepping-stone path between stage nodes (NO white zigzag!)
            var stepDotSprite = CreateBeveledPillSprite(new Color(0.95f, 0.80f, 0.35f, 1f), new Color(0.32f, 0.20f, 0.08f, 1f));
            var lockedDotSprite = CreateBeveledPillSprite(new Color(0.68f, 0.62f, 0.50f, 0.95f), new Color(0.22f, 0.20f, 0.18f, 0.9f));
            for (int i = 0; i < nodes.Length - 1; i++)
            {
                Vector2 p0 = new Vector2(nodes[i].x, nodes[i].y);
                Vector2 p2 = new Vector2(nodes[i + 1].x, nodes[i + 1].y);
                Vector2 dir = (p2 - p0);
                Vector2 perp = new Vector2(-dir.y, dir.x).normalized;
                float curveSign = (i % 2 == 0) ? 1f : -1f;
                Vector2 p1 = (p0 + p2) * 0.5f + perp * (0.075f * curveSign);

                int dots = 9;
                for (int d = 1; d < dots; d++)
                {
                    float t = d / (float)dots;
                    float it = 1f - t;
                    Vector2 pt = it * it * p0 + 2f * it * t * p1 + t * t * p2;
                    float rxDot = i == 0 ? 0.015f : 0.012f;
                    float ryDot = rxDot * 0.58f;
                    var dotGo = new GameObject($"Step_{i}_{d}", typeof(RectTransform), typeof(Image));
                    dotGo.transform.SetParent(p, false);
                    var dotRt = dotGo.GetComponent<RectTransform>();
                    SetAnchors(dotRt, new Vector2(pt.x - rxDot, pt.y - ryDot), new Vector2(pt.x + rxDot, pt.y + ryDot));
                    var dotImg = dotGo.GetComponent<Image>();
                    dotImg.sprite = i == 0 ? stepDotSprite : lockedDotSprite;
                    dotImg.preserveAspect = true;
                }
            }

            // Stage medallions (clean glossy circular medallions — NO pause || bars behind numbers!)
            var lockedMedSprite = CreateMedallionSprite(new Color(0.26f, 0.34f, 0.48f, 0.96f), new Color(0.76f, 0.72f, 0.58f, 0.95f));
            for (int i = 0; i < 10; i++)
            {
                bool unlocked = i == 0;
                bool isBoss = i == 9;
                Vector2 pos = nodes[i];
                float rx = isBoss ? 0.095f : 0.068f;
                float ry = isBoss ? 0.056f : 0.042f;

                var medSprite = isBoss ? Catalog.Get("ui_btn_ultimate") : (unlocked ? Catalog.Get("ui_btn_rhythm") : lockedMedSprite);
                var img = CreateSpriteImage(p, $"Stage_{i + 1}", medSprite,
                    new Vector2(pos.x - rx, pos.y - ry),
                    new Vector2(pos.x + rx, pos.y + ry), true);
                img.color = unlocked ? new Color(1f, 0.92f, 0.55f) : (isBoss ? new Color(1f, 0.45f, 0.45f) : Color.white);

                var btn = img.gameObject.AddComponent<Button>();
                btn.targetGraphic = img;
                btn.interactable = unlocked;
                if (unlocked) btn.onClick.AddListener(() => GM.StartNewBattle());

                if (isBoss)
                {
                    CreateSpriteImage(img.rectTransform, "BossEmblem", Catalog.Get("boss_dragon"), new Vector2(0.12f, 0.22f), new Vector2(0.88f, 0.92f), true);
                    CreatePillLabel(p, $"SLbl_{i}", "BOSS 10", 20, new Color(1f, 0.82f, 0.4f), new Vector2(pos.x - 0.09f, pos.y - ry - 0.025f), new Vector2(pos.x + 0.09f, pos.y - ry + 0.005f));
                }
                else
                {
                    CreateText(img.rectTransform, "Num", unlocked ? "1" : $"{i + 1}", unlocked ? 36 : 28, unlocked ? Color.white : new Color(0.85f, 0.88f, 0.94f), TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
                    if (unlocked)
                        CreatePillLabel(p, $"SLbl_{i}", "CHƠI NGAY", 18, Color.yellow, new Vector2(pos.x - 0.09f, pos.y - ry - 0.026f), new Vector2(pos.x + 0.09f, pos.y - ry + 0.004f));
                }

                if (i == 0)
                {
                    for (int s = 0; s < 3; s++)
                        _stage1Stars[s] = CreateSpriteImage(p, $"S1Star_{s}", Catalog.Get("ui_star_off"), new Vector2(pos.x - 0.068f + s * 0.048f, pos.y + ry + 0.002f), new Vector2(pos.x - 0.022f + s * 0.048f, pos.y + ry + 0.042f), true);
                }
            }

            // Bottom progress strip
            var foot = CreateBox(p, "ChapterFooter", new Vector2(0.03f, 0.015f), new Vector2(0.97f, 0.088f), new Color(0.05f, 0.12f, 0.22f, 0.92f));
            CreateText(foot, "Diff", "Độ khó: Thường\nTiến trình: 1/10 màn", 22, Color.white, TextAlignmentOptions.Left, new Vector2(0.04f, 0.08f), new Vector2(0.46f, 0.92f));
            _chapterStarsText = CreateText(foot, "TotalStars", "Tổng sao: 0 / 30", 26, Color.yellow, TextAlignmentOptions.Center, new Vector2(0.42f, 0.08f), new Vector2(0.78f, 0.92f));
            CreateSpriteImage(p, "RewardChest", Catalog.Get("ui_chest"), new Vector2(0.77f, 0.025f), new Vector2(0.95f, 0.135f), true);
        }

        private void BuildBattleHudPanel()
        {
            var p = CreateTransparentRoot(_safeRoot, "BattleHudScreen");
            _battleHudPanel = p.gameObject;

            // Top bar using ui_bar_wall sprite frame (no flat green rectangle!)
            var wallFrame = CreateSpriteImage(p, "WallHpFrame", Catalog.Get("ui_bar_wall"), new Vector2(0.02f, 0.915f), new Vector2(0.65f, 0.985f), false);
            var fillBg = CreateBox(wallFrame.rectTransform, "FillTrack", new Vector2(0.14f, 0.28f), new Vector2(0.93f, 0.72f), new Color(0.06f, 0.09f, 0.14f, 0.85f));
            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(fillBg, false);
            _wallHpFill = fillGo.GetComponent<Image>();
            _wallHpFill.color = new Color(0.25f, 0.9f, 0.35f);
            _wallHpFill.type = Image.Type.Filled;
            _wallHpFill.fillMethod = Image.FillMethod.Horizontal;
            StretchFull(_wallHpFill.rectTransform, 2);
            _wallHpText = CreateText(fillBg, "WallHpTxt", "THÀNH 5000 / 5000", 24, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);

            var wavePill = CreateStyledPanel(p, "WavePill", new Vector2(0.66f, 0.922f), new Vector2(0.845f, 0.978f), new Color(0.08f, 0.16f, 0.30f, 0.94f), new Color(0.92f, 0.74f, 0.28f, 0.95f));
            _waveText = CreateText(wavePill, "WaveTxt", "ĐỢT 1/6", 25, new Color(1f, 0.9f, 0.4f), TextAlignmentOptions.Center, Vector2.zero, Vector2.one);

            CreateSpriteButton(p, "PauseBtn", Catalog.Get("ui_btn_pause"), new Vector2(0.86f, 0.915f), new Vector2(0.975f, 0.985f), () => GM.TogglePause());

            // Boss HP bar using crimson-tinted ui_bar_wall sprite frame (hidden unless Boss active)
            var bossFrame = CreateSpriteImage(p, "BossBarFrame", Catalog.Get("ui_bar_wall"), new Vector2(0.11f, 0.845f), new Vector2(0.89f, 0.912f), false);
            bossFrame.color = new Color(1f, 0.62f, 0.58f);
            _bossBarRoot = bossFrame.gameObject;
            var bTrack = CreateBox(bossFrame.rectTransform, "BossTrack", new Vector2(0.13f, 0.28f), new Vector2(0.93f, 0.72f), new Color(0.15f, 0.04f, 0.06f, 0.9f));
            var bfGo = new GameObject("BossFill", typeof(RectTransform), typeof(Image));
            bfGo.transform.SetParent(bTrack, false);
            _bossHpFill = bfGo.GetComponent<Image>();
            _bossHpFill.color = new Color(0.95f, 0.22f, 0.25f);
            _bossHpFill.type = Image.Type.Filled;
            _bossHpFill.fillMethod = Image.FillMethod.Horizontal;
            StretchFull(_bossHpFill.rectTransform, 2);
            _bossHpText = CreateText(bTrack, "BossTxt", "BOSS RỒNG TỐI", 22, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
            _bossBarRoot.SetActive(false);

            // Mini performance HUD (tiny corner)
            _perfMiniText = CreateText(p, "PerfMini", "60 FPS | Q:0", 18, new Color(0.9f, 0.96f, 1f, 0.85f), TextAlignmentOptions.Left, new Vector2(0.04f, 0.885f), new Vector2(0.35f, 0.915f));

            // Bottom-left: Chain xN, ui_bar_chain sprite frame, battle gold (NO meta currency!)
            var leftBox = CreateStyledPanel(p, "ChainGoldBox", new Vector2(0.03f, 0.025f), new Vector2(0.46f, 0.165f), new Color(0.06f, 0.14f, 0.25f, 0.92f), new Color(0.32f, 0.72f, 0.95f, 0.9f));
            _chainText = CreateText(leftBox, "ChainTxt", "Chuỗi x0", 34, new Color(1f, 0.86f, 0.22f), TextAlignmentOptions.Left, new Vector2(0.07f, 0.58f), new Vector2(0.65f, 0.92f));
            _activeTierText = CreateText(leftBox, "TierTxt", "", 20, new Color(0.45f, 0.95f, 1f), TextAlignmentOptions.Right, new Vector2(0.50f, 0.58f), new Vector2(0.94f, 0.92f));

            var cBarFrame = CreateSpriteImage(leftBox, "ChainBarFrame", Catalog.Get("ui_bar_chain"), new Vector2(0.05f, 0.30f), new Vector2(0.95f, 0.58f), false);
            var cTrack = CreateBox(cBarFrame.rectTransform, "ChainTrack", new Vector2(0.11f, 0.26f), new Vector2(0.89f, 0.74f), new Color(0.05f, 0.08f, 0.14f, 0.82f));
            var cfGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            cfGo.transform.SetParent(cTrack, false);
            _chainFill = cfGo.GetComponent<Image>();
            _chainFill.color = new Color(0.25f, 0.88f, 1f);
            _chainFill.type = Image.Type.Filled;
            _chainFill.fillMethod = Image.FillMethod.Horizontal;
            StretchFull(_chainFill.rectTransform, 1);

            _milestoneText = CreateText(leftBox, "MilestoneTxt", "Mốc: 10", 20, new Color(0.88f, 0.92f, 1f), TextAlignmentOptions.Right, new Vector2(0.52f, 0.05f), new Vector2(0.94f, 0.30f));
            CreateSpriteImage(leftBox, "GoldIcon", Catalog.Get("ui_icon_gold"), new Vector2(0.06f, 0.05f), new Vector2(0.20f, 0.30f), true);
            _battleGoldText = CreateText(leftBox, "GoldTxt", "Vàng: 150", 25, new Color(1f, 0.9f, 0.35f), TextAlignmentOptions.Left, new Vector2(0.21f, 0.05f), new Vector2(0.62f, 0.30f));

            // Bottom-right: LARGE Rhythm button (20% width) + single Ultimate button (13% width above/left)
            _rhythmBtn = CreateSpriteButton(p, "RhythmBtn", Catalog.Get("ui_btn_rhythm"), new Vector2(0.76f, 0.03f), new Vector2(0.97f, 0.16f), () => GM.OnRhythmTap());
            _rhythmBtnRing = CreateSpriteImage(_rhythmBtn.GetComponent<RectTransform>(), "BeatRing", Catalog.Get("fx_rhythm_ring"), Vector2.zero, Vector2.one, true);
            _rhythmBtnRing.raycastTarget = false;
            CreatePillLabel(_rhythmBtn.GetComponent<RectTransform>(), "Lbl", "NHỊP", 22, Color.white, new Vector2(0.15f, -0.22f), new Vector2(0.85f, 0.12f));

            _ultBtn = CreateSpriteButton(p, "UltimateBtn", Catalog.Get("ui_btn_ultimate"), new Vector2(0.61f, 0.09f), new Vector2(0.75f, 0.18f), () => GM.TryCastUltimate());
            _ultCostText = CreateText(_ultBtn.GetComponent<RectTransform>(), "UltLbl", "Thiếu 50", 20, new Color(1f, 0.92f, 0.5f), TextAlignmentOptions.Bottom, new Vector2(-0.15f, -0.25f), new Vector2(1.15f, 0.18f));
        }

        private void BuildUpgradePanel()
        {
            var p = CreateBox(_safeRoot, "UpgradeScreen", Vector2.zero, Vector2.one, new Color(0.03f, 0.08f, 0.15f, 0.86f));
            _upgradePanel = p.gameObject;

            CreateText(p, "Title", "NÂNG CẤP GIỮA ĐỢT", 42, new Color(1f, 0.88f, 0.25f), TextAlignmentOptions.Center, new Vector2(0.08f, 0.72f), new Vector2(0.92f, 0.79f));
            _upgradeGoldText = CreateText(p, "Gold", "Vàng trận: 150", 30, Color.yellow, TextAlignmentOptions.Center, new Vector2(0.20f, 0.665f), new Vector2(0.80f, 0.715f));

            // 3 Large Upgrade cards with prominent sprite icons (y 34% - 66%)
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                float x0 = 0.035f + i * 0.318f;
                float x1 = x0 + 0.298f;
                var card = CreateSpriteImage(p, $"Card_{i}", Catalog.Get("ui_card_empty"), new Vector2(x0, 0.34f), new Vector2(x1, 0.66f), false);
                _cardIcon[i] = CreateSpriteImage(card.rectTransform, "Icon", Catalog.Get("fx_bullet"), new Vector2(0.20f, 0.64f), new Vector2(0.80f, 0.91f), true);
                _cardTitle[i] = CreateText(card.rectTransform, "T", "Thẻ", 26, new Color(1f, 0.92f, 0.35f), TextAlignmentOptions.Center, new Vector2(0.06f, 0.44f), new Vector2(0.94f, 0.64f));
                _cardDesc[i] = CreateText(card.rectTransform, "D", "Mô tả", 22, Color.white, TextAlignmentOptions.Center, new Vector2(0.08f, 0.25f), new Vector2(0.92f, 0.44f));
                _cardBtn[i] = CreateColoredButton(card.rectTransform, "B", new Color(0.22f, 0.78f, 0.32f), new Vector2(0.10f, 0.06f), new Vector2(0.90f, 0.23f),
                    () => { if (idx < _currentOffered.Count) GM.TryBuyCard(_currentOffered[idx]); }, out _cardBtnTxt[i], "Mua");
            }

            // Repair + 2 Tower slots (y 20% - 31%)
            _repairBtn = CreateColoredButton(p, "RepairBtn", new Color(0.22f, 0.68f, 0.95f), new Vector2(0.04f, 0.21f), new Vector2(0.34f, 0.31f), () => GM.TryRepairWall(), out _repairBtnTxt, "Sửa thành");
            _slot0Btn = CreateColoredButton(p, "Slot0Btn", new Color(0.92f, 0.56f, 0.14f), new Vector2(0.36f, 0.21f), new Vector2(0.66f, 0.31f), () => GM.TryBuildOrUpgradeTower(0, TowerKind.MachineGun), out _slot0BtnTxt, "Ô 1: Tháp máy");
            _slot1Btn = CreateColoredButton(p, "Slot1Btn", new Color(0.92f, 0.56f, 0.14f), new Vector2(0.68f, 0.21f), new Vector2(0.96f, 0.31f), () => GM.TryBuildOrUpgradeTower(1, TowerKind.Cannon), out _slot1BtnTxt, "Ô 2: Tháp pháo");

            _upgradeCountdownText = CreateText(p, "Countdown", "Tự động bắt đầu sau: 08s", 28, Color.white, TextAlignmentOptions.Center, new Vector2(0.10f, 0.14f), new Vector2(0.90f, 0.19f));
            CreateSpriteButton(p, "StartNextBtn", Catalog.Get("ui_btn_start"), new Vector2(0.22f, 0.04f), new Vector2(0.78f, 0.135f), () => GM.StartNextWaveEarly());
        }

        private void BuildPausePanel()
        {
            var p = CreateBox(_safeRoot, "PauseScreen", Vector2.zero, Vector2.one, new Color(0.01f, 0.04f, 0.10f, 0.90f));
            _pausePanel = p.gameObject;

            var card = CreateStyledPanel(p, "Card", new Vector2(0.12f, 0.24f), new Vector2(0.88f, 0.76f), new Color(0.07f, 0.16f, 0.30f, 0.98f), new Color(0.95f, 0.78f, 0.28f, 1f));
            CreatePillLabel(card, "Title", "TẠM DỪNG", 40, new Color(1f, 0.92f, 0.45f), new Vector2(0.16f, 0.82f), new Vector2(0.84f, 0.95f));

            CreateSpriteButton(card, "Resume", Catalog.Get("ui_btn_continue"), new Vector2(0.15f, 0.60f), new Vector2(0.85f, 0.76f), () => GM.TogglePause());
            CreateColoredButton(card, "Restart", new Color(0.18f, 0.56f, 0.92f), new Vector2(0.15f, 0.42f), new Vector2(0.85f, 0.56f), () => GM.StartNewBattle(), out _, "Chơi lại");
            CreateColoredButton(card, "Settings", new Color(0.32f, 0.44f, 0.58f), new Vector2(0.15f, 0.24f), new Vector2(0.85f, 0.38f), () => GM.OpenSettings(), out _, "Cài đặt");
            CreateSpriteButton(card, "Exit", Catalog.Get("ui_btn_exit"), new Vector2(0.15f, 0.05f), new Vector2(0.85f, 0.20f), () => GM.ShowLobbyDemoStand());
        }

        private void BuildSettingsPanel()
        {
            var p = CreateBox(_safeRoot, "SettingsScreen", Vector2.zero, Vector2.one, new Color(0.02f, 0.06f, 0.14f, 0.88f));
            _settingsPanel = p.gameObject;

            var card = CreateStyledPanel(p, "Card", new Vector2(0.10f, 0.20f), new Vector2(0.90f, 0.80f), new Color(0.07f, 0.16f, 0.30f, 0.98f), new Color(0.95f, 0.78f, 0.28f, 1f));
            CreatePillLabel(card, "Title", "CÀI ĐẶT", 38, new Color(1f, 0.92f, 0.45f), new Vector2(0.18f, 0.84f), new Vector2(0.82f, 0.96f));

            _musicToggle = CreateToggleRow(card, "Nhạc nền", 0.70f, val => { GM.Save.music = val; GM.ApplySettingsToRuntime(); });
            _sfxToggle = CreateToggleRow(card, "Hiệu ứng âm", 0.58f, val => { GM.Save.sfx = val; GM.ApplySettingsToRuntime(); });
            _vibToggle = CreateToggleRow(card, "Rung nhẹ", 0.46f, val => { GM.Save.vibration = val; });

            CreateText(card, "QualLbl", "Chất lượng:", 26, Color.white, TextAlignmentOptions.Left, new Vector2(0.08f, 0.33f), new Vector2(0.45f, 0.42f));
            _qualLowBtn = CreateColoredButton(card, "QualLow", new Color(0.28f, 0.38f, 0.52f), new Vector2(0.45f, 0.33f), new Vector2(0.68f, 0.42f), () => { GM.Save.quality = 0; SyncSettingsUI(); }, out _, "Thấp");
            _qualHighBtn = CreateColoredButton(card, "QualHigh", new Color(0.22f, 0.68f, 0.35f), new Vector2(0.71f, 0.33f), new Vector2(0.92f, 0.42f), () => { GM.Save.quality = 1; SyncSettingsUI(); }, out _, "Cao");

            _offsetValueText = CreateText(card, "OffsetLbl", "Độ trễ nhịp: 0ms", 26, Color.yellow, TextAlignmentOptions.Center, new Vector2(0.08f, 0.22f), new Vector2(0.92f, 0.30f));
            var slGo = new GameObject("OffsetSlider", typeof(RectTransform), typeof(Slider));
            slGo.transform.SetParent(card, false);
            var slRt = slGo.GetComponent<RectTransform>();
            SetAnchors(slRt, new Vector2(0.10f, 0.14f), new Vector2(0.90f, 0.21f));
            var slBg = CreateBox(slRt, "Bg", new Vector2(0, 0.35f), new Vector2(1, 0.65f), new Color(0.2f, 0.25f, 0.35f));
            var handle = CreateBox(slRt, "Handle", new Vector2(0.48f, 0), new Vector2(0.52f, 1), Color.yellow);
            _offsetSlider = slGo.GetComponent<Slider>();
            _offsetSlider.targetGraphic = handle.GetComponent<Image>();
            _offsetSlider.handleRect = handle;
            _offsetSlider.minValue = -100;
            _offsetSlider.maxValue = 100;
            _offsetSlider.wholeNumbers = true;
            _offsetSlider.onValueChanged.AddListener(v => { GM.Save.rhythmOffsetMs = Mathf.RoundToInt(v); _offsetValueText.text = $"Độ trễ nhịp: {GM.Save.rhythmOffsetMs}ms"; });
            slBg.name = "Bg";

            CreateColoredButton(card, "CloseBtn", new Color(0.22f, 0.72f, 0.35f), new Vector2(0.25f, 0.03f), new Vector2(0.75f, 0.11f), () => GM.CloseSettings(), out _, "Lưu & Đóng");
        }

        private void SyncSettingsUI()
        {
            if (GM == null) return;
            _musicToggle.isOn = GM.Save.music;
            _sfxToggle.isOn = GM.Save.sfx;
            _vibToggle.isOn = GM.Save.vibration;
            _offsetSlider.value = GM.Save.rhythmOffsetMs;
            _offsetValueText.text = $"Độ trễ nhịp: {GM.Save.rhythmOffsetMs}ms";
            _qualLowBtn.image.color = GM.Save.quality == 0 ? new Color(0.22f, 0.68f, 0.35f) : new Color(0.28f, 0.38f, 0.52f);
            _qualHighBtn.image.color = GM.Save.quality == 1 ? new Color(0.22f, 0.68f, 0.35f) : new Color(0.28f, 0.38f, 0.52f);
        }

        private void BuildResultPanel()
        {
            var p = CreateBox(_safeRoot, "ResultScreen", Vector2.zero, Vector2.one, new Color(0.02f, 0.05f, 0.12f, 0.88f));
            _resultPanel = p.gameObject;

            var card = CreateStyledPanel(p, "Card", new Vector2(0.08f, 0.20f), new Vector2(0.92f, 0.80f), new Color(0.07f, 0.16f, 0.30f, 0.98f), new Color(0.95f, 0.78f, 0.28f, 0.98f));
            var titlePill = CreateStyledPanel(card, "TitlePill", new Vector2(0.12f, 0.82f), new Vector2(0.88f, 0.95f), new Color(0.04f, 0.10f, 0.20f, 0.90f), new Color(0.95f, 0.78f, 0.28f, 0.90f));
            _resultTitle = CreateText(titlePill, "Title", "CHIẾN THẮNG!", 46, Color.yellow, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);

            var starsRow = CreateTransparentRoot(card, "StarsRow");
            SetAnchors(starsRow, new Vector2(0.20f, 0.65f), new Vector2(0.80f, 0.80f));
            _resultStarsRow = starsRow.gameObject;
            for (int i = 0; i < 3; i++)
                _resultStars[i] = CreateSpriteImage(starsRow, $"Star_{i}", Catalog.Get("ui_star_on"), new Vector2(i * 0.34f, 0.05f), new Vector2(i * 0.34f + 0.32f, 0.95f), true);

            _resultDetails = CreateText(card, "Details", "", 27, Color.white, TextAlignmentOptions.Center, new Vector2(0.06f, 0.40f), new Vector2(0.94f, 0.64f));

            var rwIcons = CreateTransparentRoot(card, "RewardIcons");
            SetAnchors(rwIcons, new Vector2(0.24f, 0.29f), new Vector2(0.76f, 0.39f));
            _resultRewardsIconsRow = rwIcons.gameObject;
            CreateSpriteImage(rwIcons, "BlueIcon", Catalog.Get("ui_icon_blue"), new Vector2(0.02f, 0.05f), new Vector2(0.28f, 0.95f), true);
            CreateSpriteImage(rwIcons, "DiaIcon", Catalog.Get("ui_icon_diamond"), new Vector2(0.37f, 0.05f), new Vector2(0.63f, 0.95f), true);
            CreateSpriteImage(rwIcons, "ChestIcon", Catalog.Get("ui_chest"), new Vector2(0.72f, 0.05f), new Vector2(0.98f, 0.95f), true);

            _resultRewards = CreateText(card, "Rewards", "", 26, new Color(1f, 0.9f, 0.35f), TextAlignmentOptions.Center, new Vector2(0.06f, 0.21f), new Vector2(0.94f, 0.29f));

            var defUpg = CreateColoredButton(card, "DefeatUpgrade", new Color(0.94f, 0.56f, 0.14f), new Vector2(0.22f, 0.14f), new Vector2(0.78f, 0.215f), () => GM.SetScreen(GameScreenState.Character), out _, "Nâng cấp Súng & Tháp");
            _defeatUpgradeBtnGo = defUpg.gameObject;
            _defeatUpgradeBtnGo.SetActive(false);

            CreateColoredButton(card, "Retry", new Color(0.22f, 0.75f, 0.32f), new Vector2(0.08f, 0.04f), new Vector2(0.48f, 0.125f), () => GM.StartNewBattle(), out _, "Chơi lại");
            CreateColoredButton(card, "Lobby", new Color(0.24f, 0.52f, 0.88f), new Vector2(0.52f, 0.04f), new Vector2(0.92f, 0.125f), () => GM.ShowLobbyDemoStand(), out _, "Về sảnh");
        }

        private Sprite GetUpgradeIcon(UpgradeCardId id)
        {
            return id switch
            {
                UpgradeCardId.HeroDamage => Catalog.Get("fx_bullet"),
                UpgradeCardId.TowerDamage => Catalog.Get("tower_machine"),
                UpgradeCardId.WallMaxHp => Catalog.Get("wall_full"),
                UpgradeCardId.DurableChain => Catalog.Get("fx_chain_flame"),
                UpgradeCardId.UltimateDiscount => Catalog.Get("ui_btn_ultimate"),
                _ => Catalog.Get("ui_icon_gold")
            };
        }

        // ===== UI FACTORY HELPERS =====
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
            var box = CreateBox(parent, name, min, max, new Color(0.03f, 0.08f, 0.16f, 0.88f));
            CreateSpriteImage(box, "Icon", icon, new Vector2(0.04f, 0.08f), new Vector2(0.32f, 0.92f), true);
            valText = CreateText(box, "Val", "0", 26, Color.white, TextAlignmentOptions.Right, new Vector2(0.32f, 0.08f), new Vector2(0.92f, 0.92f));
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

        private static Button CreateColoredButton(Transform parent, string name, Color color, Vector2 min, Vector2 max, Action onClick, out TMP_Text label, string text)
        {
            var box = CreateStyledPanel(parent, name, min, max, color, new Color(0.96f, 0.82f, 0.36f, 0.95f));
            var btn = box.gameObject.AddComponent<Button>();
            btn.targetGraphic = box.GetComponent<Image>();
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            label = CreateText(box, "Label", text, 24, Color.white, TextAlignmentOptions.Center, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f));
            return btn;
        }

        private static Sprite CreateMedallionSprite(Color fill, Color border)
        {
            const int s = 64;
            float c = (s - 1) * 0.5f;
            float r = s * 0.48f;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    if (d > r) { tex.SetPixel(x, y, Color.clear); continue; }
                    if (d > r - 2.6f) tex.SetPixel(x, y, new Color(0.06f, 0.08f, 0.12f, 1f));
                    else if (d > r - 6.0f) tex.SetPixel(x, y, border);
                    else
                    {
                        float yn = y / (float)(s - 1);
                        float grad = Mathf.Lerp(0.75f, 1.18f, yn);
                        float gloss = yn > 0.62f ? (yn - 0.62f) * 0.35f : 0f;
                        tex.SetPixel(x, y, new Color(Mathf.Clamp01(fill.r * grad + gloss), Mathf.Clamp01(fill.g * grad + gloss), Mathf.Clamp01(fill.b * grad + gloss), fill.a));
                    }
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
            var pill = CreateStyledPanel(parent, $"{name}_Bg", min, max, new Color(0.04f, 0.10f, 0.20f, 0.86f), new Color(0.75f, 0.62f, 0.28f, 0.78f));
            return CreateText(pill, name, text, fontSize, color, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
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
                    // Thick metallic outer dark rim + bright gold/inner rim bevel
                    if (dist > rad - 2.2f || x < 2 || x >= w - 2 || y < 2 || y >= h - 2)
                    {
                        tex.SetPixel(x, y, new Color(0.08f, 0.09f, 0.12f, border.a));
                    }
                    else if (dist > rad - 4.6f || x < 4 || x >= w - 4 || y < 4 || y >= h - 4)
                    {
                        tex.SetPixel(x, y, border);
                    }
                    else
                    {
                        float yn = y / (float)(h - 1);
                        float grad = Mathf.Lerp(0.72f, 1.15f, yn);
                        // Glossy top specular band
                        float gloss = yn > 0.62f ? (yn - 0.62f) * 0.48f : 0f;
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

        private static TMP_Text CreateText(Transform parent, string name, string text, float fontSize, Color color, TextAlignmentOptions align, Vector2 min, Vector2 max)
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
            return tmp;
        }

        private static Toggle CreateToggleRow(Transform parent, string label, float y, Action<bool> onChanged)
        {
            CreateText(parent, $"Lbl_{label}", label, 28, Color.white, TextAlignmentOptions.Left, new Vector2(0.08f, y), new Vector2(0.65f, y + 0.09f));
            var bg = CreateBox(parent, $"Tgl_{label}", new Vector2(0.72f, y + 0.01f), new Vector2(0.92f, y + 0.08f), new Color(0.2f, 0.25f, 0.35f));
            var check = CreateBox(bg, "Check", new Vector2(0.12f, 0.12f), new Vector2(0.88f, 0.88f), new Color(0.25f, 0.85f, 0.35f));
            var tgl = bg.gameObject.AddComponent<Toggle>();
            tgl.targetGraphic = bg.GetComponent<Image>();
            tgl.graphic = check.GetComponent<Image>();
            tgl.onValueChanged.AddListener(v => onChanged?.Invoke(v));
            return tgl;
        }
    }
}
