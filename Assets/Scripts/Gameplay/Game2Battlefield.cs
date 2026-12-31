using System;
using System.Collections.Generic;
using UnityEngine;
using Game2.Core;

namespace Game2.Gameplay
{
    public class Game2Battlefield : MonoBehaviour
    {
        public Game2SpriteCatalog Catalog;
        public GameConfigData Config;

        // World coordinates for orthographicSize >= 8.25 (visible X always [-4.65, +4.65])
        public const float WallTopY = 3.20f;
        public const float WallFootY = 0.85f;
        public const float EngageMinY = -3.75f;
        public const float SpawnY = -6.8f;
        public const float LaneHalfWidth = 3.25f;
        public const float WorldWidth = 9.0f;
        public const int MaxParticlePoolSize = 110; // strictly <= 150 active particles

        public float GetEffectiveEngageMinY()
        {
            if (_cam == null) return EngageMinY;
            float camH = _cam.orthographicSize * 2f;
            float camBottom = _cam.transform.position.y - _cam.orthographicSize;
            float hudTopWorldY = camBottom + 0.195f * camH;
            return Mathf.Max(EngageMinY, hudTopWorldY + 1.15f);
        }

        private Transform _root;
        private SpriteRenderer _skySr, _mountainSr, _courtyardSr, _courtyardExtSr, _wallSr, _wallDangerSr, _wallCrackSr, _heroSr;
        private SpriteRenderer _ultDarkenSr;
        private SpriteRenderer _sweetGlowSr;
        private SpriteRenderer _priorityReticleSr;
        private float _priorityReticleTimer;
        private Vector3 _priorityReticlePos;
        private Sprite[] _wallCrackSprites = new Sprite[3];
        private SpriteRenderer _judgmentPopupSr;
        private TMPro.TextMeshPro _judgmentShapeTmp;
        private TMPro.TextMeshPro _chainDeltaTmp;
        private TMPro.TextMeshPro _specialBeatTmp;
        private BeatNoteKind _currentBeatNote = BeatNoteKind.Normal;
        private bool _isFeverVisual;
        private bool _isSweetSpotVisual;
        private bool _reduceMotionParticles;
        private float _chainDeltaTimer;
        private float _wallDangerTimer;
        private Vector3 _lastRingPos = new Vector3(0f, -2.6f, 0f);
        private float _judgmentPopupTimer;
        private float _heroAnimTimer;
        private float _heroShootPoseTimer;
        private float _heroUltPoseTimer;
        private float _shakeTimer;
        private Vector3 _rootShakeOffset;
        private Vector3 _camBasePos;
        private Camera _cam;

        public bool ReduceMotionParticles
        {
            get => _reduceMotionParticles;
            set => _reduceMotionParticles = value;
        }

        // Multi-layer world Rhythm Ring (always visible during active Battle!)
        private Transform _rhythmRingRoot;
        private SpriteRenderer _ringBackDisc;
        private SpriteRenderer _ringGoodZone;
        private SpriteRenderer _ringGreatZone;
        private SpriteRenderer _ringCenterDot;
        private SpriteRenderer _ringContracting;
        private SpriteRenderer _ringContractingHalo;
        private GameObject _overheatWorldRoot;
        private SpriteRenderer _overheatBarFill;
        private TMPro.TextMeshPro _overheatLabel;

        // Multi-phase Ultimate VFX sequence state (zero GC!)
        private bool _ultSeqActive;
        private float _ultSeqAge;
        private int _ultSeqPhase;
        private Vector3 _ultCenter = new Vector3(0f, -1.6f, 0f);
        private readonly List<Vector3> _ultTargetPositions = new List<Vector3>(16);

        private Sprite[] _heroIdleFrames;
        private Sprite[] _heroShootFrames;
        private Sprite _heroUltSprite;
        private Sprite _wallFullSprite;
        private Sprite _wallDamagedSprite;
        private Sprite _towerMachineSprite;
        private Sprite _towerCannonSprite;
        private Sprite _towerIceSprite;
        private Sprite _towerLightningSprite;

        private readonly List<EnemyUnit> _enemyPool = new List<EnemyUnit>();
        private readonly List<EnemyUnit> _activeEnemiesCache = new List<EnemyUnit>(32);
        private readonly List<EnemyLabelCandidate> _labelCandidates = new List<EnemyLabelCandidate>(32);
        private readonly List<int> _selectedLabelIndices = new List<int>(4);
        private readonly List<ProjectileUnit> _bulletPool = new List<ProjectileUnit>();
        private readonly List<FxUnit> _fxPool = new List<FxUnit>();
        private readonly List<ParticleUnit> _particlePool = new List<ParticleUnit>();
        private readonly List<DamagePopup> _popupPool = new List<DamagePopup>();
        public readonly TowerSlotView[] Towers = new TowerSlotView[2];
        public IReadOnlyList<EnemyUnit> EnemyPool => _enemyPool;
        public int ActiveEnemyLabelCount { get; private set; }
        private int _lastBossStunTenths = -1;

        private Sprite _whitePixelSprite;
        private Sprite _circleSprite;
        private Sprite _solidDiscSprite;
        private Sprite _ringThickSprite;
        private Sprite _ringThinSprite;
        private Sprite _beamSprite;
        private Sprite _starSprite;
        private Sprite _softMistSprite;
        private Sprite _wallShadowGradSprite;
        private Transform _poolRoot;
        private float _weakpointHitPunchTimer;

        public int ActiveEnemyCount { get; private set; }
        public int ActiveBulletCount { get; private set; }
        public int ActiveFxCount { get; private set; }
        public int ActiveParticleCount { get; private set; }
        public int MaxEnemyCountSeen { get; private set; }
        public int MaxBulletCountSeen { get; private set; }
        public int MaxFxCountSeen { get; private set; }
        public int MaxParticleCountSeen { get; private set; }

        public bool IsLowQuality { get; set; }
        public event Action<string, int> OnDamagePopupHint;

        public void Initialize(Camera cam, Game2SpriteCatalog catalog, GameConfigData config)
        {
            _cam = cam;
            _camBasePos = cam != null ? cam.transform.position : new Vector3(0, 0, -10f);
            Catalog = catalog;
            Config = config;

            if (_root != null) Destroy(_root.gameObject);
            _root = new GameObject("Battlefield25D").transform;
            _root.SetParent(transform, false);

            _whitePixelSprite = CreateSolidSprite(Color.white);
            _circleSprite = CreateCircleSprite(64);
            _solidDiscSprite = CreateSolidDiscSprite(64);
            _ringThickSprite = CreateRingSprite(128, 0.78f, 0.96f);
            _ringThinSprite = CreateRingSprite(128, 0.86f, 0.96f);
            _beamSprite = CreateBeamSprite(64, 16);
            _starSprite = CreateStarSprite(32);
            _softMistSprite = CreateVerticalMistSprite(32, 64);
            _wallShadowGradSprite = CreateTopShadowGradSprite(32, 64);

            _heroIdleFrames = catalog.GetSequence("hero_idle", 4);
            _heroShootFrames = catalog.GetSequence("hero_shoot", 4);
            _heroUltSprite = catalog.Get("hero_ultimate");
            _wallFullSprite = catalog.Get("bg_wall_front");
            _wallDamagedSprite = catalog.Get("wall_damaged");
            _towerMachineSprite = catalog.Get("tower_machine");
            _towerCannonSprite = catalog.Get("tower_cannon");
            _towerIceSprite = catalog.Get("tower_ice") ?? catalog.Get("tower_ice_locked");
            _towerLightningSprite = catalog.Get("tower_lightning") ?? catalog.Get("tower_lightning_locked");
            for (int i = 0; i < 3; i++)
                _wallCrackSprites[i] = CreateWallCrackSprite(256, 128, i + 1);

            BuildEnvironment();
            BuildHeroAndTowers();
            BuildRhythmRingRig();
            BuildPools();
        }

        public static void FitCameraToAspect(Camera cam, float aspect)
        {
            if (cam == null) return;
            // Keep visible X strictly [-4.65, +4.65] at all portrait ratios (9:16, 9:19.5, 9:20)
            cam.orthographicSize = Mathf.Max(8.25f, 4.65f / Mathf.Max(0.35f, aspect));
        }

        public void TriggerWallDangerFlash(float duration = 0.28f)
        {
            // Keep wall clear of full-width red rectangles obscuring climbing enemies.
            _wallDangerTimer = 0f;
            if (_wallDangerSr != null) _wallDangerSr.color = new Color(1f, 0.16f, 0.12f, 0f);
        }

        private void BuildEnvironment()
        {
            // Sky & islands covering full height up past 9:20 (+10.33)
            _skySr = CreateLayer("BG_Sky", Catalog.Get("bg_sky_islands"), new Vector3(0f, 8.25f, 0f), new Vector3(14.2f, 7.2f, 1f), -50);
            _mountainSr = CreateLayer("BG_Mountains", Catalog.Get("bg_mountains_waterfalls"), new Vector3(0f, 5.15f, 0f), new Vector3(12.6f, 4.7f, 1f), -40);

            // Soft sky-blue mist blending mountains top edge into sky (eliminates hard rectangular seam!)
            var mist = CreateLayer("SkyMountainBlend", _softMistSprite, new Vector3(0f, 7.45f, 0f), new Vector3(14.2f, 1.85f, 1f), -35);
            mist.color = new Color(0.58f, 0.78f, 0.96f, 0.92f);

            // Sealed stone courtyard below wall + vertically flipped seamless extension for 9:19.5 / 9:20
            _courtyardSr = CreateLayer("BG_Courtyard", Catalog.Get("bg_stone_courtyard"), new Vector3(0f, -3.55f, 0f), new Vector3(11.0f, 9.2f, 1f), -30);
            _courtyardExtSr = CreateLayer("BG_Courtyard_Ext", Catalog.Get("bg_stone_courtyard"), new Vector3(0f, -12.65f, 0f), new Vector3(11.0f, 9.2f, 1f), -30);
            _courtyardExtSr.flipY = true;

            // Complete solid fortress wall fitted safely inside [-4.65, +4.65] (completely sealed bottom)
            _wallSr = CreateLayer("BG_WallFront", _wallFullSprite, new Vector3(0f, 2.52f, 0f), new Vector3(9.35f, 4.18f, 1f), -10);

            // Hidden danger overlay placeholder (kept transparent so climbing enemies stay readable)
            _wallDangerSr = CreateLayer("WallDangerFlash", _whitePixelSprite, new Vector3(0f, 3.15f, 0f), new Vector3(9.35f, 0.70f, 1f), 11);
            _wallDangerSr.color = new Color(1f, 0.18f, 0.12f, 0f);

            // 3-stage procedural wall crack overlay (HP <75%, <45%, <20%) — wall stays completely sealed!
            _wallCrackSr = CreateLayer("WallCrackOverlay", _wallCrackSprites[0], new Vector3(0f, 2.52f, 0f), new Vector3(8.9f, 3.8f, 1f), -9);
            _wallCrackSr.enabled = false;

            // Local darken vignette for Ultimate & True Ultimate impact (below rhythm ring & UI!)
            _ultDarkenSr = CreateLayer("UltLocalDarken", _whitePixelSprite, new Vector3(0f, -0.5f, 0f), new Vector3(14f, 24f, 1f), 30);
            _ultDarkenSr.color = new Color(0.02f, 0.04f, 0.10f, 0f);
            _ultDarkenSr.enabled = false;

            // Soft shadow gradient grounding wall onto courtyard stone
            var seam = CreateLayer("WallShadowGrad", _wallShadowGradSprite, new Vector3(0f, 0.50f, 0f), new Vector3(10.6f, 0.85f, 1f), -12);
            seam.color = new Color(0.06f, 0.10f, 0.16f, 0.72f);

            // Side crystal decorations framing courtyard without blocking enemy lanes
            var crys = Catalog.Get("deco_crystal");
            if (crys != null)
            {
                CreateLayer("Deco_Crystal_L1", crys, new Vector3(-4.15f, -1.6f, 0f), new Vector3(0.68f, 0.68f, 1f), -8);
                var r1 = CreateLayer("Deco_Crystal_R1", crys, new Vector3(4.15f, -1.6f, 0f), new Vector3(0.68f, 0.68f, 1f), -8);
                r1.flipX = true;
                CreateLayer("Deco_Crystal_L2", crys, new Vector3(-4.22f, -5.0f, 0f), new Vector3(0.78f, 0.78f, 1f), -7);
                var r2 = CreateLayer("Deco_Crystal_R2", crys, new Vector3(4.22f, -5.0f, 0f), new Vector3(0.78f, 0.78f, 1f), -7);
                r2.flipX = true;
            }
        }

        private void BuildHeroAndTowers()
        {
            var heroGo = new GameObject("Hero");
            heroGo.transform.SetParent(_root, false);
            heroGo.transform.position = new Vector3(0f, 3.48f, 0f);
            _heroSr = heroGo.AddComponent<SpriteRenderer>();
            _heroSr.sprite = _heroIdleFrames[0] != null ? _heroIdleFrames[0] : Catalog.Get("hero_idle");
            _heroSr.sortingOrder = 15;
            heroGo.transform.localScale = Vector3.one * 0.80f;

            var heroShadow = CreateLayer("HeroShadow", _circleSprite, new Vector3(0f, 3.52f, 0f), new Vector3(1.38f, 0.38f, 1f), 14);
            heroShadow.color = new Color(0f, 0f, 0f, 0.48f);

            // Sweet-spot barrel glow behind hero weapon (visible at Heat 70-95%)
            _sweetGlowSr = CreateLayer("HeroSweetSpotGlow", _circleSprite, new Vector3(0.32f, 3.82f, 0f), new Vector3(1.25f, 1.25f, 1f), 16);
            _sweetGlowSr.color = new Color(1f, 0.48f, 0.10f, 0f);
            _sweetGlowSr.enabled = false;

            // Brief golden reticle when Great locks priority target
            _priorityReticleSr = CreateLayer("PriorityLockReticle", _ringThickSprite, Vector3.zero, Vector3.one * 1.15f, 49);
            _priorityReticleSr.color = new Color(1f, 0.90f, 0.20f, 0f);
            _priorityReticleSr.enabled = false;

            // Judgment sprite popup PINNED at one position above rhythm ring (max 0.25s lifetime!)
            var judgeGo = new GameObject("JudgmentPopup");
            judgeGo.transform.SetParent(_root, false);
            judgeGo.transform.position = new Vector3(0f, 0f, 0f);
            _judgmentPopupSr = judgeGo.AddComponent<SpriteRenderer>();
            _judgmentPopupSr.sortingOrder = 60;
            _judgmentPopupSr.enabled = false;

            // Accessibility shape marker next to judgment text (Star / Circle / X)
            var shapeGo = new GameObject("JudgmentShapeBadge");
            shapeGo.transform.SetParent(_root, false);
            _judgmentShapeTmp = shapeGo.AddComponent<TMPro.TextMeshPro>();
            VietnameseFontHelper.ApplyTo(_judgmentShapeTmp);
            _judgmentShapeTmp.fontSize = 4.6f;
            _judgmentShapeTmp.fontStyle = TMPro.FontStyles.Bold;
            _judgmentShapeTmp.alignment = TMPro.TextAlignmentOptions.Center;
            _judgmentShapeTmp.outlineWidth = 0.28f;
            _judgmentShapeTmp.outlineColor = Color.black;
            _judgmentShapeTmp.sortingOrder = 62;
            _judgmentShapeTmp.rectTransform.sizeDelta = new Vector2(1.4f, 1.0f);
            shapeGo.SetActive(false);

            // Special beat label (CẤM / GIỮ-THẢ / PHẢN ĐÒN / PHÁCH VÀNG)
            var sbGo = new GameObject("SpecialBeatLabel");
            sbGo.transform.SetParent(_root, false);
            _specialBeatTmp = sbGo.AddComponent<TMPro.TextMeshPro>();
            VietnameseFontHelper.ApplyTo(_specialBeatTmp);
            _specialBeatTmp.fontSize = 3.2f;
            _specialBeatTmp.fontStyle = TMPro.FontStyles.Bold;
            _specialBeatTmp.alignment = TMPro.TextAlignmentOptions.Center;
            _specialBeatTmp.outlineWidth = 0.28f;
            _specialBeatTmp.outlineColor = Color.black;
            _specialBeatTmp.sortingOrder = 63;
            _specialBeatTmp.rectTransform.sizeDelta = new Vector2(4.2f, 0.8f);
            sbGo.SetActive(false);

            // Chain delta world callout (+2 / +1 / -3 CHUỖI) offset neatly below-right of judgment popup
            var cdGo = new GameObject("ChainDeltaCallout");
            cdGo.transform.SetParent(_root, false);
            _chainDeltaTmp = cdGo.AddComponent<TMPro.TextMeshPro>();
            VietnameseFontHelper.ApplyTo(_chainDeltaTmp);
            _chainDeltaTmp.fontSize = 4.6f;
            _chainDeltaTmp.fontStyle = TMPro.FontStyles.Bold;
            _chainDeltaTmp.alignment = TMPro.TextAlignmentOptions.Center;
            _chainDeltaTmp.outlineWidth = 0.28f;
            _chainDeltaTmp.outlineColor = Color.black;
            _chainDeltaTmp.sortingOrder = 61;
            _chainDeltaTmp.rectTransform.sizeDelta = new Vector2(4.2f, 1.0f);
            cdGo.SetActive(false);

            // Two fixed tower slots well inside safe area across 9:16, 9:19.5, 9:20
            Vector3[] slotPositions = { new Vector3(-2.45f, 3.42f, 0f), new Vector3(2.45f, 3.42f, 0f) };
            for (int i = 0; i < 2; i++)
            {
                // Subtle stone pedestal pad showing fixed tower mount location even when empty
                var pedGo = new GameObject($"TowerPedestal_{i}");
                pedGo.transform.SetParent(_root, false);
                pedGo.transform.position = slotPositions[i] + new Vector3(0f, -0.05f, 0f);
                pedGo.transform.localScale = new Vector3(1.18f, 0.36f, 1f);
                var pedSr = pedGo.AddComponent<SpriteRenderer>();
                pedSr.sprite = _solidDiscSprite;
                pedSr.color = new Color(0.18f, 0.24f, 0.32f, 0.72f);
                pedSr.sortingOrder = 11;

                var rimGo = new GameObject($"TowerPedestalRim_{i}");
                rimGo.transform.SetParent(_root, false);
                rimGo.transform.position = slotPositions[i] + new Vector3(0f, -0.04f, 0f);
                rimGo.transform.localScale = new Vector3(1.36f, 0.44f, 1f);
                var rimSr = rimGo.AddComponent<SpriteRenderer>();
                rimSr.sprite = _ringThickSprite;
                rimSr.color = new Color(0.35f, 0.90f, 1f, 0f);
                rimSr.sortingOrder = 12;

                var go = new GameObject($"TowerSlot_{i}");
                go.transform.SetParent(_root, false);
                go.transform.position = slotPositions[i];
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 13;

                var badgeGo = new GameObject("ElementBadge");
                badgeGo.transform.SetParent(go.transform, false);
                badgeGo.transform.localPosition = new Vector3(0f, 3.85f, 0f);
                var badgeTmp = badgeGo.AddComponent<TMPro.TextMeshPro>();
                VietnameseFontHelper.ApplyTo(badgeTmp);
                badgeTmp.fontSize = 3.8f;
                badgeTmp.fontStyle = TMPro.FontStyles.Bold;
                badgeTmp.alignment = TMPro.TextAlignmentOptions.Center;
                badgeTmp.outlineWidth = 0.28f;
                badgeTmp.outlineColor = Color.black;
                badgeTmp.sortingOrder = 24;
                badgeTmp.rectTransform.sizeDelta = new Vector2(1.8f, 0.8f);
                badgeGo.SetActive(false);

                var muzzleGo = new GameObject("Muzzle");
                muzzleGo.transform.SetParent(go.transform, false);
                muzzleGo.transform.localPosition = new Vector3(0f, -0.35f, 0f);
                var mSr = muzzleGo.AddComponent<SpriteRenderer>();
                mSr.sprite = Catalog.Get("fx_muzzle");
                mSr.sortingOrder = 22;
                mSr.enabled = false;

                var webGo = new GameObject("WebOverlay");
                webGo.transform.SetParent(go.transform, false);
                webGo.transform.localPosition = new Vector3(0f, 0.35f, 0f);
                webGo.transform.localScale = Vector3.one * 0.95f;
                var webSr = webGo.AddComponent<SpriteRenderer>();
                webSr.sprite = _ringThickSprite;
                webSr.color = new Color(0.92f, 0.94f, 0.98f, 0.92f);
                webSr.sortingOrder = 23;
                webSr.enabled = false;

                Towers[i] = new TowerSlotView
                {
                    SlotIndex = i,
                    Kind = TowerKind.None,
                    Level = 0,
                    BasePos = slotPositions[i],
                    Go = go,
                    Sr = sr,
                    Muzzle = mSr,
                    Pedestal = pedSr,
                    PedestalRim = rimSr,
                    ElementBadgeTmp = badgeTmp,
                    WebOverlay = webSr
                };
            }
        }

        private void BuildRhythmRingRig()
        {
            _rhythmRingRoot = new GameObject("TargetRhythmRingRig").transform;
            _rhythmRingRoot.SetParent(_root, false);

            // Compact non-obscuring procedural ring (~10-15.5% of 9:16 screen width; NO opaque grey sprite disc!)
            _ringBackDisc = AddRingChild("BackDisc", _solidDiscSprite, 0.94f, new Color(0.03f, 0.06f, 0.12f, 0.26f), 44);
            _ringGoodZone = AddRingChild("GoodZone", _ringThickSprite, 0.90f, new Color(0.18f, 0.96f, 0.68f, 0.88f), 45);
            _ringGreatZone = AddRingChild("GreatZone", _ringThickSprite, 0.52f, new Color(1f, 0.88f, 0.24f, 0.96f), 46);
            _ringCenterDot = AddRingChild("CenterDot", _solidDiscSprite, 0.13f, new Color(1f, 0.96f, 0.60f, 1f), 47);
            // Keep placeholder reference disabled so opaque fx_rhythm_ring never hides enemies or boss
            _ringContracting = AddRingChild("BeatSprite", _ringThinSprite, 0.50f, Color.clear, 47);
            _ringContracting.enabled = false;
            _ringContractingHalo = AddRingChild("BeatHalo", _ringThinSprite, 1.44f, new Color(0.32f, 0.96f, 1f, 0.96f), 48);

            // Compact overheat world-space recovery bar below ring
            _overheatWorldRoot = new GameObject("OverheatWorldBar");
            _overheatWorldRoot.transform.SetParent(_rhythmRingRoot, false);
            _overheatWorldRoot.transform.localPosition = new Vector3(0f, -0.76f, 0f);

            var bg = new GameObject("Bg").AddComponent<SpriteRenderer>();
            bg.transform.SetParent(_overheatWorldRoot.transform, false);
            bg.sprite = _whitePixelSprite;
            bg.color = new Color(0.12f, 0.03f, 0.03f, 0.94f);
            bg.transform.localScale = new Vector3(1.45f, 0.20f, 1f);
            bg.sortingOrder = 48;

            _overheatBarFill = new GameObject("Fill").AddComponent<SpriteRenderer>();
            _overheatBarFill.transform.SetParent(_overheatWorldRoot.transform, false);
            _overheatBarFill.sprite = _whitePixelSprite;
            _overheatBarFill.color = new Color(1f, 0.24f, 0.14f, 1f);
            _overheatBarFill.transform.localScale = new Vector3(1.36f, 0.13f, 1f);
            _overheatBarFill.sortingOrder = 49;

            var lblGo = new GameObject("Label");
            lblGo.transform.SetParent(_overheatWorldRoot.transform, false);
            lblGo.transform.localPosition = new Vector3(0f, -0.26f, 0f);
            _overheatLabel = lblGo.AddComponent<TMPro.TextMeshPro>();
            VietnameseFontHelper.ApplyTo(_overheatLabel);
            _overheatLabel.text = "QUÁ NHIỆT!";
            _overheatLabel.fontSize = 3.0f;
            _overheatLabel.fontStyle = TMPro.FontStyles.Bold;
            _overheatLabel.color = new Color(1f, 0.88f, 0.25f, 1f);
            _overheatLabel.outlineWidth = 0.28f;
            _overheatLabel.outlineColor = new Color(0.35f, 0.02f, 0.02f, 1f);
            _overheatLabel.alignment = TMPro.TextAlignmentOptions.Center;
            _overheatLabel.sortingOrder = 50;
            _overheatLabel.rectTransform.sizeDelta = new Vector2(3.0f, 0.6f);

            _overheatWorldRoot.SetActive(false);
            _rhythmRingRoot.gameObject.SetActive(false);
        }

        private SpriteRenderer AddRingChild(string name, Sprite sp, float scale, Color col, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_rhythmRingRoot, false);
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.color = col;
            sr.sortingOrder = order;
            return sr;
        }

        private void BuildPools()
        {
            var poolRoot = new GameObject("Pools").transform;
            poolRoot.SetParent(_root, false);
            _poolRoot = poolRoot;

            // Enemy pool (max 30 alive)
            for (int i = 0; i < Config.maxAliveEnemies; i++)
            {
                var go = new GameObject($"Enemy_{i}");
                go.transform.SetParent(poolRoot, false);
                go.SetActive(false);

                var shadow = new GameObject("Shadow").AddComponent<SpriteRenderer>();
                shadow.transform.SetParent(go.transform, false);
                shadow.transform.localPosition = new Vector3(0f, 0.06f, 0f);
                shadow.transform.localScale = new Vector3(1.28f, 0.38f, 1f);
                shadow.sprite = _circleSprite;
                shadow.color = new Color(0f, 0f, 0f, 0.58f);
                shadow.sortingOrder = 1;

                // Subtle rim halo used to separate climbing enemies from grey stone wall
                var climbHalo = new GameObject("ClimbHalo").AddComponent<SpriteRenderer>();
                climbHalo.transform.SetParent(go.transform, false);
                climbHalo.transform.localPosition = new Vector3(0f, 0.68f, 0f);
                climbHalo.transform.localScale = Vector3.one * 1.92f;
                climbHalo.sprite = _ringThinSprite;
                climbHalo.color = new Color(1f, 0.72f, 0.22f, 0f);
                climbHalo.sortingOrder = 2;
                climbHalo.enabled = false;

                // Dark silhouette outline backdrop (separates grey Armor golems & Boss from stone background)
                var outline = new GameObject("OutlineBackdrop").AddComponent<SpriteRenderer>();
                outline.transform.SetParent(go.transform, false);
                outline.transform.localPosition = new Vector3(0f, -0.04f, 0f);
                outline.transform.localScale = Vector3.one * 1.09f;
                outline.color = new Color(0.05f, 0.06f, 0.11f, 0.92f);
                outline.sortingOrder = 4;
                outline.enabled = false;

                var body = go.AddComponent<SpriteRenderer>();
                body.sortingOrder = 5;

                // Glowing amber-gold core/rune centered cleanly on Armor golem's chest plate
                var coreGlow = new GameObject("CoreGlow").AddComponent<SpriteRenderer>();
                coreGlow.transform.SetParent(go.transform, false);
                coreGlow.transform.localPosition = new Vector3(0.0f, 0.70f, 0f);
                coreGlow.transform.localScale = Vector3.one * 0.34f;
                coreGlow.sprite = _circleSprite;
                coreGlow.color = new Color(1f, 0.56f, 0.12f, 0.88f);
                coreGlow.sortingOrder = 6;
                coreGlow.enabled = false;

                var corePin = new GameObject("CorePinpoint").AddComponent<SpriteRenderer>();
                corePin.transform.SetParent(go.transform, false);
                corePin.transform.localPosition = new Vector3(0.0f, 0.70f, 0f);
                corePin.transform.localScale = Vector3.one * 0.11f;
                corePin.sprite = _solidDiscSprite;
                corePin.color = new Color(1f, 0.95f, 0.55f, 1f);
                corePin.sortingOrder = 7;
                corePin.enabled = false;

                var shield = new GameObject("Shield").AddComponent<SpriteRenderer>();
                shield.transform.SetParent(go.transform, false);
                shield.transform.localPosition = new Vector3(0f, 0.58f, 0f);
                shield.transform.localScale = Vector3.one * 0.36f;
                shield.sprite = Catalog.Get("fx_ice");
                shield.color = new Color(0.35f, 0.85f, 1f, 0.62f);
                shield.sortingOrder = 7;
                shield.enabled = false;

                var freezeOv = new GameObject("FreezeOverlay").AddComponent<SpriteRenderer>();
                freezeOv.transform.SetParent(go.transform, false);
                freezeOv.transform.localPosition = new Vector3(0f, 0.58f, 0f);
                freezeOv.transform.localScale = Vector3.one * 0.42f;
                freezeOv.sprite = Catalog.Get("fx_ice");
                freezeOv.color = new Color(0.55f, 0.94f, 1f, 0.88f);
                freezeOv.sortingOrder = 8;
                freezeOv.enabled = false;

                var eliteRim = new GameObject("EliteRim").AddComponent<SpriteRenderer>();
                eliteRim.transform.SetParent(go.transform, false);
                eliteRim.transform.localPosition = new Vector3(0f, 0.14f, 0f);
                eliteRim.transform.localScale = new Vector3(1.65f, 0.55f, 1f);
                eliteRim.sprite = _ringThickSprite;
                eliteRim.color = new Color(1f, 0.84f, 0.16f, 0.92f);
                eliteRim.sortingOrder = 2;
                eliteRim.enabled = false;

                var crownGo = new GameObject("CrownBadge");
                crownGo.transform.SetParent(go.transform, false);
                crownGo.transform.localPosition = new Vector3(0f, 2.02f, 0f);
                var crownSr = crownGo.AddComponent<SpriteRenderer>();
                crownSr.sprite = _starSprite;
                crownSr.color = new Color(1f, 0.86f, 0.14f, 1f);
                crownGo.transform.localScale = Vector3.one * 0.48f;
                crownSr.sortingOrder = 28;
                crownSr.enabled = false;

                var specGo = new GameObject("SpecialBadge");
                specGo.transform.SetParent(go.transform, false);
                specGo.transform.localPosition = new Vector3(0f, 1.98f, 0f);
                var specTmp = specGo.AddComponent<TMPro.TextMeshPro>();
                VietnameseFontHelper.ApplyTo(specTmp);
                specTmp.text = "";
                specTmp.fontSize = 4.0f;
                specTmp.fontStyle = TMPro.FontStyles.Bold;
                specTmp.color = new Color(1f, 0.92f, 0.28f, 1f);
                specTmp.outlineWidth = 0.28f;
                specTmp.outlineColor = Color.black;
                specTmp.alignment = TMPro.TextAlignmentOptions.Center;
                specTmp.sortingOrder = 29;
                specTmp.rectTransform.sizeDelta = new Vector2(2.6f, 0.7f);
                specGo.SetActive(false);

                var telegraph = new GameObject("TelegraphHalo").AddComponent<SpriteRenderer>();
                telegraph.transform.SetParent(go.transform, false);
                telegraph.transform.localPosition = new Vector3(0f, 0.08f, 0f);
                telegraph.transform.localScale = new Vector3(1.55f, 0.44f, 1f);
                telegraph.sprite = _ringThickSprite;
                telegraph.color = new Color(1f, 0.16f, 0.16f, 0f);
                telegraph.sortingOrder = 3;
                telegraph.enabled = false;

                // Compact chest weakpoint reticle normalized on boss_dragon chest star (y = 0.77)
                var weak = new GameObject("Weakpoint").AddComponent<SpriteRenderer>();
                weak.transform.SetParent(go.transform, false);
                weak.transform.localPosition = new Vector3(0f, 0.77f, 0f);
                weak.sprite = Catalog.Get("fx_weakpoint");
                float wpNorm = weak.sprite != null ? 0.72f / Mathf.Max(0.1f, weak.sprite.bounds.size.x) : 0.24f;
                weak.transform.localScale = Vector3.one * wpNorm;
                weak.sortingOrder = 42;
                weak.enabled = false;

                var warnBgGo = new GameObject("ClimbWarningBg");
                warnBgGo.transform.SetParent(go.transform, false);
                warnBgGo.transform.localPosition = new Vector3(0f, 1.72f, 0f);
                warnBgGo.transform.localScale = Vector3.one * 0.48f;
                var warnBg = warnBgGo.AddComponent<SpriteRenderer>();
                warnBg.sprite = _solidDiscSprite;
                warnBg.color = new Color(0.95f, 0.14f, 0.12f, 0.98f);
                warnBg.sortingOrder = 26;
                warnBgGo.SetActive(false);

                var warnGo = new GameObject("ClimbWarning");
                warnGo.transform.SetParent(warnBgGo.transform, false);
                warnGo.transform.localPosition = Vector3.zero;
                var warnTmp = warnGo.AddComponent<TMPro.TextMeshPro>();
                VietnameseFontHelper.ApplyTo(warnTmp);
                warnTmp.text = "!";
                warnTmp.fontSize = 5.4f;
                warnTmp.fontStyle = TMPro.FontStyles.Bold;
                warnTmp.color = new Color(1f, 0.96f, 0.33f, 1f);
                warnTmp.outlineWidth = 0.26f;
                warnTmp.outlineColor = Color.black;
                warnTmp.alignment = TMPro.TextAlignmentOptions.Center;
                warnTmp.sortingOrder = 27;
                warnTmp.rectTransform.sizeDelta = new Vector2(1.0f, 1.0f);

                // World-space Boss Slam Hazard Zone (on wall face/foot, separated from boss body!)
                var slamRoot = new GameObject($"BossSlamZone_{i}");
                slamRoot.transform.SetParent(poolRoot, false);
                var slamFill = new GameObject("Fill").AddComponent<SpriteRenderer>();
                slamFill.transform.SetParent(slamRoot.transform, false);
                slamFill.sprite = _solidDiscSprite;
                slamFill.color = new Color(0.95f, 0.10f, 0.10f, 0.28f);
                slamFill.transform.localScale = new Vector3(3.4f, 1.15f, 1f);
                slamFill.sortingOrder = 15;

                var slamRing = new GameObject("Ring").AddComponent<SpriteRenderer>();
                slamRing.transform.SetParent(slamRoot.transform, false);
                slamRing.sprite = _ringThickSprite;
                slamRing.color = new Color(1f, 0.26f, 0.14f, 0.92f);
                slamRing.transform.localScale = new Vector3(3.6f, 1.25f, 1f);
                slamRing.sortingOrder = 16;
                slamRoot.SetActive(false);

                // World-space Boss Telegraph charge bar & label (parented to poolRoot so scale stays crisp!)
                var btRoot = new GameObject($"BossTelegraphRoot_{i}");
                btRoot.transform.SetParent(poolRoot, false);

                var btLabelGo = new GameObject("Label");
                btLabelGo.transform.SetParent(btRoot.transform, false);
                btLabelGo.transform.localPosition = new Vector3(0f, 0.42f, 0f);
                var btLabel = btLabelGo.AddComponent<TMPro.TextMeshPro>();
                VietnameseFontHelper.ApplyTo(btLabel);
                btLabel.text = "⚠ ĐÒN ĐẬP THÀNH!";
                btLabel.fontSize = 3.2f;
                btLabel.fontStyle = TMPro.FontStyles.Bold;
                btLabel.color = new Color(1f, 0.92f, 0.25f, 1f);
                btLabel.outlineWidth = 0.28f;
                btLabel.outlineColor = new Color(0.4f, 0.02f, 0.02f, 1f);
                btLabel.alignment = TMPro.TextAlignmentOptions.Center;
                btLabel.sortingOrder = 52;
                btLabel.rectTransform.sizeDelta = new Vector2(4.4f, 0.65f);

                var btBarBg = new GameObject("BarBg").AddComponent<SpriteRenderer>();
                btBarBg.transform.SetParent(btRoot.transform, false);
                btBarBg.sprite = _whitePixelSprite;
                btBarBg.color = new Color(0.14f, 0.03f, 0.04f, 0.94f);
                btBarBg.transform.localScale = new Vector3(2.20f, 0.20f, 1f);
                btBarBg.sortingOrder = 51;

                var btBarFill = new GameObject("BarFill").AddComponent<SpriteRenderer>();
                btBarFill.transform.SetParent(btRoot.transform, false);
                btBarFill.sprite = _whitePixelSprite;
                btBarFill.color = new Color(1f, 0.28f, 0.12f, 1f);
                btBarFill.transform.localScale = new Vector3(0.01f, 0.14f, 1f);
                btBarFill.sortingOrder = 52;
                btRoot.SetActive(false);

                // Boss Stun orbiting golden stars & label cleanly above horns (2.26 local Y)
                var bsRoot = new GameObject("BossStunRoot");
                bsRoot.transform.SetParent(go.transform, false);
                bsRoot.transform.localPosition = new Vector3(0f, 2.26f, 0f);

                var bsRing = new GameObject("StunRing").AddComponent<SpriteRenderer>();
                bsRing.transform.SetParent(bsRoot.transform, false);
                bsRing.transform.localPosition = new Vector3(0f, -0.06f, 0f);
                bsRing.transform.localScale = new Vector3(1.05f, 0.28f, 1f);
                bsRing.sprite = _ringThickSprite;
                bsRing.color = new Color(1f, 0.90f, 0.20f, 0.65f);
                bsRing.sortingOrder = 50;

                var bsStars = new SpriteRenderer[3];
                for (int s = 0; s < 3; s++)
                {
                    var st = new GameObject($"Star_{s}").AddComponent<SpriteRenderer>();
                    st.transform.SetParent(bsRoot.transform, false);
                    st.sprite = _starSprite;
                    st.color = new Color(1f, 0.94f, 0.28f, 1f);
                    st.transform.localScale = Vector3.one * 0.26f;
                    st.sortingOrder = 52;
                    bsStars[s] = st;
                }

                var bsLabelGo = new GameObject("Label");
                bsLabelGo.transform.SetParent(bsRoot.transform, false);
                bsLabelGo.transform.localPosition = new Vector3(0f, 0.34f, 0f);
                var bsLabel = bsLabelGo.AddComponent<TMPro.TextMeshPro>();
                VietnameseFontHelper.ApplyTo(bsLabel);
                bsLabel.text = "⚡ CHOÁNG!";
                bsLabel.fontSize = 2.6f;
                bsLabel.fontStyle = TMPro.FontStyles.Bold;
                bsLabel.color = new Color(1f, 0.94f, 0.25f, 1f);
                bsLabel.outlineWidth = 0.26f;
                bsLabel.outlineColor = Color.black;
                bsLabel.alignment = TMPro.TextAlignmentOptions.Center;
                bsLabel.sortingOrder = 53;
                bsLabel.rectTransform.sizeDelta = new Vector2(3.2f, 0.6f);
                bsRoot.SetActive(false);

                var hpRoot = new GameObject("HpBar").transform;
                hpRoot.SetParent(go.transform, false);
                hpRoot.localPosition = new Vector3(0f, 1.55f, 0f);
                var hpBg = hpRoot.gameObject.AddComponent<SpriteRenderer>();
                hpBg.sprite = _whitePixelSprite;
                hpBg.color = new Color(0.1f, 0.1f, 0.15f, 0.85f);
                hpRoot.localScale = new Vector3(1.1f, 0.14f, 1f);
                hpBg.sortingOrder = 9;

                var hpFillGo = new GameObject("Fill");
                hpFillGo.transform.SetParent(hpRoot, false);
                hpFillGo.transform.localPosition = new Vector3(-0.5f, 0f, 0f);
                var hpFill = hpFillGo.AddComponent<SpriteRenderer>();
                hpFill.sprite = _whitePixelSprite;
                hpFill.color = new Color(0.3f, 0.95f, 0.35f, 1f);
                hpFill.sortingOrder = 10;

                _enemyPool.Add(new EnemyUnit
                {
                    Go = go,
                    Body = body,
                    OutlineBackdrop = outline,
                    Shadow = shadow,
                    ClimbHalo = climbHalo,
                    CoreGlow = coreGlow,
                    CorePinpoint = corePin,
                    ShieldOverlay = shield,
                    FreezeOverlay = freezeOv,
                    EliteRim = eliteRim,
                    CrownBadge = crownSr,
                    SpecialBadgeTmp = specTmp,
                    WeakpointOverlay = weak,
                    TelegraphHalo = telegraph,
                    ClimbWarningBg = warnBg,
                    ClimbWarning = warnTmp,
                    BossSlamZoneRoot = slamRoot,
                    BossSlamZoneFill = slamFill,
                    BossSlamZoneRing = slamRing,
                    BossTelegraphRoot = btRoot,
                    BossTelegraphBarBg = btBarBg,
                    BossTelegraphBarFill = btBarFill,
                    BossTelegraphLabel = btLabel,
                    BossStunRoot = bsRoot,
                    BossStunRing = bsRing,
                    BossStunStars = bsStars,
                    BossStunLabel = bsLabel,
                    HpBarRoot = hpRoot,
                    HpBarFill = hpFill
                });
            }

            // Projectile pool (max 120)
            for (int i = 0; i < Config.maxBullets; i++)
            {
                var go = new GameObject($"Bullet_{i}");
                go.transform.SetParent(poolRoot, false);
                go.SetActive(false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Catalog.Get("fx_bullet");
                sr.sortingOrder = 25;
                _bulletPool.Add(new ProjectileUnit { Go = go, Sr = sr });
            }

            // FX pool (max 25)
            for (int i = 0; i < Config.maxFx; i++)
            {
                var go = new GameObject($"FX_{i}");
                go.transform.SetParent(poolRoot, false);
                go.SetActive(false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 33;
                _fxPool.Add(new FxUnit { Go = go, Sr = sr });
            }

            // Pooled lightweight particles (max 64, strictly <= 150)
            int pCount = Mathf.Min(MaxParticlePoolSize, Config.maxParticles);
            for (int i = 0; i < pCount; i++)
            {
                var go = new GameObject($"Particle_{i}");
                go.transform.SetParent(poolRoot, false);
                go.SetActive(false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 35;
                _particlePool.Add(new ParticleUnit { Go = go, Sr = sr });
            }

            // Aggregated damage popups (max 16)
            for (int i = 0; i < 16; i++)
            {
                var go = new GameObject($"DmgPopup_{i}");
                go.transform.SetParent(poolRoot, false);
                go.SetActive(false);
                var tmp = go.AddComponent<TMPro.TextMeshPro>();
                VietnameseFontHelper.ApplyTo(tmp);
                tmp.fontSize = 5.4f;
                tmp.alignment = TMPro.TextAlignmentOptions.Center;
                tmp.fontStyle = TMPro.FontStyles.Bold;
                tmp.outlineWidth = 0.28f;
                tmp.outlineColor = Color.black;
                tmp.sortingOrder = 55;
                tmp.rectTransform.sizeDelta = new Vector2(3.6f, 1.1f);
                _popupPool.Add(new DamagePopup { Go = go, Tmp = tmp });
            }
        }

        public void SetWallVisual(float hpRatio)
        {
            if (_wallSr == null) return;
            // ALWAYS keep solid closed lower wall & gate (_wallFullSprite) — never open a gap under the wall!
            _wallSr.sprite = _wallFullSprite;
            FitSpriteToSize(_wallSr, 9.35f, 4.18f);
            float r = Mathf.Clamp01(hpRatio);
            _wallSr.color = r < 0.35f
                ? new Color(0.86f, 0.66f, 0.62f, 1f)
                : (r < 0.60f ? new Color(0.92f, 0.86f, 0.82f, 1f) : Color.white);

            // 3-stage procedural wall cracks (<75%, <45%, <20%)
            if (_wallCrackSr != null)
            {
                if (r < 0.20f) { _wallCrackSr.enabled = true; _wallCrackSr.sprite = _wallCrackSprites[2]; _wallCrackSr.color = new Color(0.10f, 0.08f, 0.08f, 0.92f); }
                else if (r < 0.45f) { _wallCrackSr.enabled = true; _wallCrackSr.sprite = _wallCrackSprites[1]; _wallCrackSr.color = new Color(0.12f, 0.10f, 0.10f, 0.80f); }
                else if (r < 0.75f) { _wallCrackSr.enabled = true; _wallCrackSr.sprite = _wallCrackSprites[0]; _wallCrackSr.color = new Color(0.14f, 0.12f, 0.12f, 0.62f); }
                else { _wallCrackSr.enabled = false; }
            }
        }

        public void SetTower(int slotIndex, TowerKind kind, int level)
        {
            if (slotIndex < 0 || slotIndex >= Towers.Length) return;
            var t = Towers[slotIndex];
            t.Kind = kind;
            t.Level = level;
            t.FireTimer = 0.25f;
            t.Webbed = false;
            t.WebHitsLeft = 0;
            if (t.WebOverlay != null) t.WebOverlay.enabled = false;

            if (kind == TowerKind.None || level <= 0)
            {
                t.Sr.sprite = null;
                t.Sr.enabled = false;
                if (t.Pedestal != null) t.Pedestal.color = new Color(0.18f, 0.24f, 0.32f, 0.55f);
                if (t.PedestalRim != null) t.PedestalRim.color = new Color(1f, 1f, 1f, 0f);
                if (t.ElementBadgeTmp != null) t.ElementBadgeTmp.gameObject.SetActive(false);
                return;
            }

            var theme = TowerSynergyRules.GetVisualTheme(kind);
            t.Sr.enabled = true;
            t.Sr.sprite = kind switch
            {
                TowerKind.MachineGun => _towerMachineSprite,
                TowerKind.Cannon => _towerCannonSprite,
                TowerKind.Ice => _towerIceSprite,
                TowerKind.Lightning => _towerLightningSprite,
                _ => _towerCannonSprite
            };
            float baseSc = (kind == TowerKind.Ice || kind == TowerKind.Lightning) ? 0.39f : (kind == TowerKind.MachineGun ? 0.56f : 0.54f);
            float sc = baseSc + level * 0.038f;
            t.Go.transform.localScale = Vector3.one * sc;
            t.Sr.color = level >= 3 ? new Color(1f, 0.98f, 0.92f) : Color.white;
            if (t.Pedestal != null)
                t.Pedestal.color = new Color(theme.PrimaryR * 0.25f, theme.PrimaryG * 0.25f, theme.PrimaryB * 0.25f, 0.88f);
            if (t.PedestalRim != null)
                t.PedestalRim.color = new Color(theme.PrimaryR, theme.PrimaryG, theme.PrimaryB, 0.92f);
            if (t.ElementBadgeTmp != null)
            {
                t.ElementBadgeTmp.gameObject.SetActive(true);
                t.ElementBadgeTmp.text = theme.Symbol;
                t.ElementBadgeTmp.color = new Color(theme.RimR, theme.RimG, theme.RimB, 1f);
                t.ElementBadgeTmp.transform.localPosition = new Vector3(0f, (kind == TowerKind.Ice || kind == TowerKind.Lightning) ? 3.88f : 2.35f, 0f);
            }
            t.AmbientParticleTimer = 0.2f;
        }

        public void SetRhythmVisualState(BeatNoteKind noteKind, bool fever, bool sweetSpot)
        {
            _currentBeatNote = noteKind;
            _isFeverVisual = fever;
            _isSweetSpotVisual = sweetSpot;
        }

        public void ShowPriorityLockReticle(EnemyUnit target)
        {
            if (target == null || !target.Active || _priorityReticleSr == null) return;
            _priorityReticlePos = target.Go.transform.position + Vector3.up * 0.65f;
            _priorityReticleTimer = 0.24f;
            _priorityReticleSr.enabled = true;
            _priorityReticleSr.transform.position = _priorityReticlePos;
            _priorityReticleSr.color = new Color(1f, 0.90f, 0.22f, 0.96f);
        }

        public void SpawnWallStoneDust(Vector3 pos)
        {
            int count = _reduceMotionParticles ? 2 : 5;
            for (int i = 0; i < count; i++)
            {
                Vector3 vel = new Vector3(UnityEngine.Random.Range(-1.4f, 1.4f), UnityEngine.Random.Range(-1.2f, 0.4f), 0f);
                SpawnParticle(_solidDiscSprite, pos, vel, UnityEngine.Random.Range(0.28f, 0.46f), Vector3.one * 0.16f, Vector3.one * 0.05f, new Color(0.68f, 0.66f, 0.60f, 0.88f), new Color(0.45f, 0.44f, 0.40f, 0f), 26, 2.2f);
            }
        }

        public void SpawnHeatVentBlast()
        {
            Vector3 p = new Vector3(0f, WallFootY + 0.6f, 0f);
            SpawnLayeredBlast(p, 1.55f, new Color(1f, 0.62f, 0.18f), new Color(1f, 0.34f, 0.10f), 10, 4);
        }

        public void ClearAllDynamicEntities()
        {
            for (int i = 0; i < _enemyPool.Count; i++)
            {
                _enemyPool[i].Active = false;
                _enemyPool[i].Go.SetActive(false);
                if (_enemyPool[i].BossSlamZoneRoot != null) _enemyPool[i].BossSlamZoneRoot.SetActive(false);
                if (_enemyPool[i].BossTelegraphRoot != null) _enemyPool[i].BossTelegraphRoot.SetActive(false);
                if (_enemyPool[i].BossStunRoot != null) _enemyPool[i].BossStunRoot.SetActive(false);
            }
            for (int i = 0; i < _bulletPool.Count; i++) { _bulletPool[i].Active = false; _bulletPool[i].Go.SetActive(false); }
            for (int i = 0; i < _fxPool.Count; i++) { _fxPool[i].Active = false; _fxPool[i].Go.SetActive(false); }
            for (int i = 0; i < _particlePool.Count; i++) { _particlePool[i].Active = false; _particlePool[i].Go.SetActive(false); }
            for (int i = 0; i < _popupPool.Count; i++) { _popupPool[i].Active = false; _popupPool[i].Go.SetActive(false); }
            _ultSeqActive = false;
            _heroUltPoseTimer = 0f;
            _heroShootPoseTimer = 0f;
            ActiveEnemyCount = 0;
            ActiveBulletCount = 0;
            ActiveFxCount = 0;
            ActiveParticleCount = 0;
            if (_rhythmRingRoot != null) _rhythmRingRoot.gameObject.SetActive(false);
            ClearFloatingFeedback();
        }

        public void ClearFloatingFeedback()
        {
            _judgmentPopupTimer = 0f;
            _chainDeltaTimer = 0f;
            _priorityReticleTimer = 0f;
            if (_judgmentPopupSr != null) _judgmentPopupSr.enabled = false;
            if (_judgmentShapeTmp != null) _judgmentShapeTmp.gameObject.SetActive(false);
            if (_specialBeatTmp != null) _specialBeatTmp.gameObject.SetActive(false);
            if (_priorityReticleSr != null) _priorityReticleSr.enabled = false;
            if (_chainDeltaTmp != null) _chainDeltaTmp.gameObject.SetActive(false);
            if (_overheatWorldRoot != null) _overheatWorldRoot.SetActive(false);
            if (_ultDarkenSr != null) { _ultDarkenSr.enabled = false; _ultDarkenSr.color = new Color(0.02f, 0.04f, 0.10f, 0f); }
            for (int i = 0; i < _popupPool.Count; i++)
            {
                _popupPool[i].Active = false;
                _popupPool[i].Anchor = null;
                if (_popupPool[i].Go != null) _popupPool[i].Go.SetActive(false);
            }
        }

        public bool HasActiveFloatingFeedback()
        {
            if (_judgmentPopupSr != null && _judgmentPopupSr.enabled) return true;
            if (_chainDeltaTmp != null && _chainDeltaTmp.gameObject.activeSelf) return true;
            if (_overheatWorldRoot != null && _overheatWorldRoot.activeSelf) return true;
            for (int i = 0; i < _popupPool.Count; i++)
                if (_popupPool[i].Active) return true;
            return false;
        }

        public void SetRhythmRingVisible(bool visible)
        {
            if (_rhythmRingRoot != null) _rhythmRingRoot.gameObject.SetActive(visible);
        }

        public EnemyUnit SpawnEnemy(EnemyStatDef def, float xPos, float yPos = SpawnY)
        {
            for (int i = 0; i < _enemyPool.Count; i++)
            {
                var e = _enemyPool[i];
                if (e.Active) continue;

                e.Active = true;
                e.Def = def;
                e.MaxHp = def.maxHp;
                e.Hp = def.maxHp;
                e.HasShield = def.requiresGreatForShield;
                e.Climbing = yPos >= WallFootY;
                e.AttackTimer = 0.5f;
                e.StunTimer = 0f;
                e.HitFlashTimer = 0f;
                e.AnimTimer = UnityEngine.Random.Range(0f, 1f);
                e.WeakpointGreatHits = 0;
                e.IsElite = false;
                e.IsChieftain = false;
                e.Affix1 = EnemyAffix.None;
                e.Affix2 = EnemyAffix.None;
                e.SlowTimer = 0f;
                e.FreezeTimer = 0f;
                e.IceStacks = 0;
                e.ArmorShredTimer = 0f;
                e.PreBiteTimer = 0f;
                e.BombBeatsLeft = def.countdownBeats;
                e.WebTargetSlot = -1;
                e.WebGreatHitsLeft = def.websTower ? 2 : 0;
                e.ParryWindowActive = false;
                e.HasSplitOnce = false;
                e.X = Mathf.Clamp(xPos, -LaneHalfWidth, LaneHalfWidth);
                e.Y = yPos;

                e.ClimbFrames = GetClimbFrames(def.kind);
                e.Body.sprite = (e.ClimbFrames != null && e.ClimbFrames[0] != null) ? e.ClimbFrames[0] : GetEnemySprite(def.kind);
                e.Body.color = def.kind == EnemyKind.Armor ? new Color(0.96f, 0.91f, 1.0f, 1f) : Color.white;

                e.BaseScale = def.kind switch
                {
                    EnemyKind.Boss => 1.65f,
                    EnemyKind.Armor => 0.82f,
                    EnemyKind.RhythmArmor => 0.86f,
                    EnemyKind.Shield => 0.68f,
                    EnemyKind.Explosive => 0.70f,
                    EnemyKind.CountdownBomb => 0.74f,
                    EnemyKind.Webber => 0.72f,
                    EnemyKind.Jammer => 0.72f,
                    EnemyKind.Drummer => 0.78f,
                    EnemyKind.Fast => 0.70f,
                    _ => 0.72f
                };

                if (e.FreezeOverlay != null) e.FreezeOverlay.enabled = false;
                if (e.EliteRim != null) e.EliteRim.enabled = false;
                if (e.CrownBadge != null) e.CrownBadge.enabled = false;
                if (e.SpecialBadgeTmp != null) e.SpecialBadgeTmp.gameObject.SetActive(false);

                if (e.OutlineBackdrop != null)
                {
                    bool useOutline = def.kind == EnemyKind.Armor || def.kind == EnemyKind.Boss;
                    e.OutlineBackdrop.enabled = useOutline;
                    e.OutlineBackdrop.sprite = e.Body.sprite;
                    e.OutlineBackdrop.transform.localScale = Vector3.one * (def.kind == EnemyKind.Boss ? 1.04f : 1.09f);
                    e.OutlineBackdrop.color = def.kind == EnemyKind.Boss
                        ? new Color(0.06f, 0.04f, 0.12f, 0.55f)
                        : new Color(0.05f, 0.06f, 0.11f, 0.92f);
                }
                if (e.CoreGlow != null) e.CoreGlow.enabled = def.kind == EnemyKind.Armor;
                if (e.CorePinpoint != null) e.CorePinpoint.enabled = def.kind == EnemyKind.Armor;

                e.ShieldOverlay.enabled = e.HasShield;
                e.WeakpointOverlay.enabled = def.kind == EnemyKind.Boss;
                if (e.TelegraphHalo != null) e.TelegraphHalo.enabled = false;
                if (e.BossSlamZoneRoot != null) e.BossSlamZoneRoot.SetActive(false);
                if (e.BossTelegraphRoot != null) e.BossTelegraphRoot.SetActive(false);
                if (e.BossStunRoot != null) e.BossStunRoot.SetActive(false);
                if (e.ClimbHalo != null) e.ClimbHalo.enabled = false;
                if (e.ClimbWarningBg != null) e.ClimbWarningBg.gameObject.SetActive(false);
                e.HpBarRoot.gameObject.SetActive(def.kind != EnemyKind.Boss);
                UpdateEnemyVisualTransform(e);
                e.Go.SetActive(true);
                ActiveEnemyCount++;
                if (ActiveEnemyCount > MaxEnemyCountSeen) MaxEnemyCountSeen = ActiveEnemyCount;
                return e;
            }
            return null;
        }

        public List<EnemyUnit> GetActiveEnemies()
        {
            _activeEnemiesCache.Clear();
            for (int i = 0; i < _enemyPool.Count; i++)
                if (_enemyPool[i].Active) _activeEnemiesCache.Add(_enemyPool[i]);
            return _activeEnemiesCache;
        }

        public void ApplySoftSeparation(float dt)
        {
            float maxStep = 1.85f * dt;
            const float minDistX = 0.78f;
            const float minDistY = 0.62f;

            for (int i = 0; i < _enemyPool.Count; i++)
            {
                var a = _enemyPool[i];
                if (!a.Active || a.Def.kind == EnemyKind.Boss) continue;
                for (int j = i + 1; j < _enemyPool.Count; j++)
                {
                    var b = _enemyPool[j];
                    if (!b.Active || b.Def.kind == EnemyKind.Boss) continue;

                    if (!CombatRules.ComputeSoftSeparationDelta(a.X, a.Y, b.X, b.Y, minDistX, minDistY, maxStep, out float px, out float py))
                        continue;

                    a.X = Mathf.Clamp(a.X + px * 0.5f, -LaneHalfWidth, LaneHalfWidth);
                    b.X = Mathf.Clamp(b.X - px * 0.5f, -LaneHalfWidth, LaneHalfWidth);

                    if (a.Y < WallTopY - 0.15f)
                        a.Y = Mathf.Clamp(a.Y + py * 0.5f, SpawnY, WallTopY);
                    if (b.Y < WallTopY - 0.15f)
                        b.Y = Mathf.Clamp(b.Y - py * 0.5f, SpawnY, WallTopY);
                }
            }
        }

        public EnemyUnit PickPriorityTarget(bool requireEngageZone = true)
        {
            float engageMinY = GetEffectiveEngageMinY();
            EnemyUnit best = null;
            float bestScore = float.MinValue;
            for (int i = 0; i < _enemyPool.Count; i++)
            {
                var e = _enemyPool[i];
                if (!e.Active) continue;
                if (requireEngageZone && !CombatRules.IsTargetInEngageZone(e.Y, engageMinY)) continue;
                float score = e.Y * 10f;
                if (e.Def.kind == EnemyKind.Boss) score += 25f;
                else if (e.HasShield) score += 12f;
                else if (e.Def.kind == EnemyKind.Explosive) score += 8f;
                if (score > bestScore) { bestScore = score; best = e; }
            }
            return best;
        }

        public void TriggerHeroShootPose(bool isUltimate)
        {
            if (isUltimate) _heroUltPoseTimer = 0.55f;
            else _heroShootPoseTimer = 0.22f;
        }

        public void ShowJudgment(RhythmGrade grade, int chainDelta = 0)
        {
            if (_judgmentPopupSr == null) return;
            string key = grade == RhythmGrade.Great ? "fx_great" : (grade == RhythmGrade.Good ? "fx_good" : "fx_miss");
            _judgmentPopupSr.sprite = Catalog.Get(key);
            _judgmentPopupSr.enabled = _judgmentPopupSr.sprite != null;
            float scale = grade == RhythmGrade.Great ? 0.50f : (grade == RhythmGrade.Miss ? 0.46f : 0.44f);
            _judgmentPopupSr.transform.localScale = Vector3.one * scale;
            // Pinned strictly at one stable position directly above the rhythm ring, overwriting previous!
            Vector3 jPos = new Vector3(Mathf.Clamp(_lastRingPos.x, -2.5f, 2.5f), Mathf.Clamp(_lastRingPos.y + 0.92f, -2.5f, 5.2f), 0f);
            _judgmentPopupSr.transform.position = jPos;
            _judgmentPopupSr.color = Color.white;
            _judgmentPopupTimer = 0.25f;

            // Accessibility shape marker (color + distinct shape!)
            if (_judgmentShapeTmp != null)
            {
                _judgmentShapeTmp.text = grade == RhythmGrade.Great ? "★" : (grade == RhythmGrade.Good ? "●" : "✕");
                _judgmentShapeTmp.color = grade == RhythmGrade.Great
                    ? new Color(1f, 0.92f, 0.22f)
                    : (grade == RhythmGrade.Good ? new Color(0.28f, 0.98f, 0.72f) : new Color(1f, 0.28f, 0.24f));
                _judgmentShapeTmp.transform.position = jPos + new Vector3(-1.12f, 0f, 0f);
                _judgmentShapeTmp.gameObject.SetActive(true);
            }

            if (_chainDeltaTmp != null && chainDelta != 0)
            {
                _chainDeltaTmp.text = chainDelta > 0 ? $"+{chainDelta} CHUỖI" : $"{chainDelta} CHUỖI";
                _chainDeltaTmp.fontSize = 4.0f;
                _chainDeltaTmp.color = grade == RhythmGrade.Great
                    ? new Color(1f, 0.90f, 0.22f)
                    : (grade == RhythmGrade.Good ? new Color(0.32f, 0.98f, 0.72f) : new Color(1f, 0.30f, 0.26f));
                _chainDeltaTmp.transform.position = jPos + new Vector3(0.0f, 0.44f, 0f);
                _chainDeltaTmp.gameObject.SetActive(true);
                _chainDeltaTimer = 0.25f;
            }
        }

        public void ClearCalloutsContaining(string substr)
        {
            for (int i = 0; i < _popupPool.Count; i++)
            {
                var p = _popupPool[i];
                if (p.Active && p.Tmp != null && p.Tmp.text != null && p.Tmp.text.Contains(substr))
                {
                    p.Active = false;
                    p.Go.SetActive(false);
                }
            }
        }

        public void ShowCalloutText(Vector3 pos, string text, Color color, float yOffset = 1.65f)
        {
            // Keep at most 1 callout popup active so battlefield labels never stack!
            for (int i = 0; i < _popupPool.Count; i++)
            {
                var o = _popupPool[i];
                if (o.Active && o.Anchor == null)
                {
                    o.Active = false;
                    o.Go.SetActive(false);
                }
            }

            float targetX = Mathf.Clamp(pos.x, -2.8f, 2.8f);
            float targetY = pos.y + yOffset;
            if (_judgmentPopupSr != null && _judgmentPopupSr.enabled && Vector2.Distance(new Vector2(targetX, targetY), _judgmentPopupSr.transform.position) < 1.35f)
                targetY = Mathf.Clamp(_judgmentPopupSr.transform.position.y + 1.45f, 1.4f, 4.2f);

            for (int i = 0; i < _popupPool.Count; i++)
            {
                var p = _popupPool[i];
                if (p.Active) continue;
                p.Active = true;
                p.Age = 0f;
                p.Duration = 0.78f;
                p.AccumulatedDamage = 0;
                p.Anchor = null;
                p.Tmp.text = text;
                p.Tmp.fontSize = 4.6f;
                p.Tmp.color = color;
                p.Go.transform.position = new Vector3(targetX, targetY, 0f);
                p.Go.SetActive(true);
                return;
            }
        }

        public void SpawnProjectile(Vector3 start, EnemyUnit target, bool fromHero, bool isCannon, bool pierce, float speed, float damage, float blastRadius, float knockback, RhythmGrade grade, bool isIce = false, bool isLightning = false, bool isShrapnel = false, bool beatEmpowered = false)
        {
            for (int i = 0; i < _bulletPool.Count; i++)
            {
                var b = _bulletPool[i];
                if (b.Active) continue;

                b.Active = true;
                b.FromHero = fromHero;
                b.IsCannon = isCannon;
                b.IsIce = isIce;
                b.IsLightning = isLightning;
                b.IsShrapnel = isShrapnel;
                b.BeatEmpowered = beatEmpowered;
                b.Pierce = pierce;
                b.PierceLeft = pierce ? 2 : 0;
                b.Speed = speed;
                b.Damage = damage;
                b.BlastRadius = blastRadius;
                b.Knockback = knockback;
                b.Grade = grade;
                b.Target = target;
                b.TargetPos = target != null && target.Active ? target.Go.transform.position + Vector3.up * 0.6f : Vector3.down * 3f;
                b.Life = 1.8f;
                b.HitSet.Clear();

                b.Go.transform.position = start;
                b.Sr.sprite = Catalog.Get(isIce ? "fx_ice" : (isLightning ? "fx_lightning" : (isCannon ? "fx_explosion" : "fx_bullet")));
                b.Sr.color = isIce ? new Color(0.28f, 0.96f, 1f)
                    : (isLightning ? new Color(0.82f, 0.42f, 1f)
                    : (isShrapnel ? new Color(0.65f, 0.96f, 1f)
                    : (fromHero ? (grade == RhythmGrade.Great ? (_isSweetSpotVisual ? new Color(1f, 0.56f, 0.16f) : new Color(1f, 0.92f, 0.35f)) : Color.white)
                    : (isCannon ? new Color(1f, 0.65f, 0.2f) : new Color(0.75f, 0.95f, 1f)))));
                float baseScale = isCannon ? 0.22f : (isIce ? 0.20f : (isLightning ? 0.22f : (isShrapnel ? 0.14f : (fromHero ? 0.36f : 0.22f))));
                b.Go.transform.localScale = Vector3.one * (beatEmpowered ? baseScale * 1.32f : baseScale);
                b.Go.SetActive(true);
                ActiveBulletCount++;
                if (ActiveBulletCount > MaxBulletCountSeen) MaxBulletCountSeen = ActiveBulletCount;
                return;
            }
        }

        public void SpawnFx(string spriteKey, Vector3 pos, float duration, float startScale, float endScale, Color tint, bool driftUp = false, int sortingOrder = 33)
        {
            for (int i = 0; i < _fxPool.Count; i++)
            {
                var fx = _fxPool[i];
                if (fx.Active) continue;

                var sp = Catalog.Get(spriteKey);
                if (sp == null) return;

                fx.Active = true;
                fx.Age = 0f;
                fx.Duration = duration;
                fx.StartScale = Vector3.one * startScale;
                fx.EndScale = Vector3.one * endScale;
                fx.StartColor = tint;
                fx.DriftUp = driftUp;
                fx.Sr.sprite = sp;
                fx.Sr.color = tint;
                fx.Sr.sortingOrder = sortingOrder;
                fx.Go.transform.position = pos;
                fx.Go.transform.localScale = fx.StartScale;
                fx.Go.SetActive(true);
                ActiveFxCount++;
                if (ActiveFxCount > MaxFxCountSeen) MaxFxCountSeen = ActiveFxCount;
                return;
            }
        }

        public void SpawnParticle(Sprite sprite, Vector3 pos, Vector3 velocity, float duration, Vector3 startScale, Vector3 endScale, Color startColor, Color endColor, int sortingOrder = 35, float drag = 2.5f, float spinSpeed = 0f)
        {
            if (sprite == null) return;
            for (int i = 0; i < _particlePool.Count; i++)
            {
                var pt = _particlePool[i];
                if (pt.Active) continue;
                pt.Active = true;
                pt.Age = 0f;
                pt.Duration = Mathf.Max(0.05f, duration);
                pt.Velocity = velocity;
                pt.Drag = drag;
                pt.SpinSpeed = spinSpeed;
                pt.StartScale = startScale;
                pt.EndScale = endScale;
                pt.StartColor = startColor;
                pt.EndColor = endColor;
                pt.UseBeamRotation = false;
                pt.Sr.sprite = sprite;
                pt.Sr.color = startColor;
                pt.Sr.sortingOrder = sortingOrder;
                pt.Go.transform.position = pos;
                pt.Go.transform.localScale = startScale;
                pt.Go.transform.rotation = Quaternion.identity;
                pt.Go.SetActive(true);
                ActiveParticleCount++;
                if (ActiveParticleCount > MaxParticleCountSeen) MaxParticleCountSeen = ActiveParticleCount;
                return;
            }
        }

        public void SpawnBeam(Vector3 from, Vector3 to, Color color, float width, float duration, int sortingOrder = 34)
        {
            Vector3 diff = to - from;
            float len = diff.magnitude;
            if (len < 0.05f) return;

            for (int i = 0; i < _particlePool.Count; i++)
            {
                var pt = _particlePool[i];
                if (pt.Active) continue;
                pt.Active = true;
                pt.Age = 0f;
                pt.Duration = Mathf.Max(0.05f, duration);
                pt.Velocity = Vector3.zero;
                pt.Drag = 0f;
                pt.SpinSpeed = 0f;
                pt.StartScale = new Vector3(len / Mathf.Max(0.01f, _beamSprite.bounds.size.x), width, 1f);
                pt.EndScale = new Vector3(len / Mathf.Max(0.01f, _beamSprite.bounds.size.x), width * 0.15f, 1f);
                pt.StartColor = color;
                pt.EndColor = new Color(color.r, color.g, color.b, 0f);
                pt.UseBeamRotation = true;
                pt.Sr.sprite = _beamSprite;
                pt.Sr.color = color;
                pt.Sr.sortingOrder = sortingOrder;
                pt.Go.transform.position = (from + to) * 0.5f;
                pt.Go.transform.localScale = pt.StartScale;
                float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;
                pt.Go.transform.rotation = Quaternion.Euler(0, 0, angle);
                pt.Go.SetActive(true);
                ActiveParticleCount++;
                if (ActiveParticleCount > MaxParticleCountSeen) MaxParticleCountSeen = ActiveParticleCount;
                return;
            }
        }

        public void TriggerWeakpointPunch()
        {
            _weakpointHitPunchTimer = 0.22f;
        }

        public void SpawnLayeredBlast(Vector3 pos, float scale, Color coreColor, Color ringColor, int sparkCount, int smokeCount)
        {
            // Layer 1: fast bright core flash (brief so it doesn't blind)
            SpawnParticle(_solidDiscSprite, pos, Vector3.zero, 0.15f, Vector3.one * (0.34f * scale), Vector3.one * (1.28f * scale), new Color(1f, 0.98f, 0.88f, 0.96f), new Color(coreColor.r, coreColor.g, coreColor.b, 0f), 35, 0f);
            // Layer 2: rich explosion sprite fireball
            SpawnFx("fx_explosion", pos, 0.34f, 0.32f * scale, 0.95f * scale, coreColor, false, 33);
            // Layer 3: elliptical 2.5D ground shockwave ring
            SpawnParticle(_ringThickSprite, pos, Vector3.zero, 0.40f, new Vector3(0.45f * scale, 0.30f * scale, 1f), new Vector3(2.75f * scale, 1.82f * scale, 1f), ringColor, new Color(ringColor.r, ringColor.g, ringColor.b, 0f), 34, 0f);

            // Layer 4: crisp thin radial sparks + tumbling debris chunks
            int sparks = IsLowQuality ? Mathf.Max(3, sparkCount / 2) : sparkCount;
            for (int i = 0; i < sparks; i++)
            {
                float ang = (i / (float)sparks) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.22f, 0.22f);
                float spd = UnityEngine.Random.Range(3.2f, 6.8f) * scale;
                Vector3 vel = new Vector3(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd, 0f);
                Color sCol = i % 2 == 0 ? new Color(1f, 0.94f, 0.48f, 1f) : new Color(1f, 0.54f, 0.16f, 1f);
                SpawnParticle(_beamSprite, pos, vel, UnityEngine.Random.Range(0.28f, 0.46f), new Vector3(0.52f * scale, 0.14f * scale, 1f), new Vector3(0.16f * scale, 0.05f * scale, 1f), sCol, new Color(sCol.r, sCol.g, sCol.b, 0f), 36, 4.0f, 0f);
                OrientLastSpawnedParticle(ang * Mathf.Rad2Deg);
            }

            int debris = IsLowQuality ? 2 : Mathf.Max(3, smokeCount);
            for (int i = 0; i < debris; i++)
            {
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float spd = UnityEngine.Random.Range(2.4f, 5.2f) * scale;
                Vector3 vel = new Vector3(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd + 0.8f, 0f);
                Color dCol = i % 2 == 0 ? new Color(0.95f, 0.48f, 0.16f, 0.95f) : new Color(0.28f, 0.22f, 0.18f, 0.92f);
                SpawnParticle(_solidDiscSprite, pos, vel, UnityEngine.Random.Range(0.38f, 0.56f), new Vector3(0.16f * scale, 0.10f * scale, 1f), new Vector3(0.08f * scale, 0.05f * scale, 1f), dCol, new Color(dCol.r, dCol.g, dCol.b, 0f), 36, 2.8f, UnityEngine.Random.Range(320f, 640f));
            }

            // Layer 5: soft lingering smoke puffs (low alpha so battlefield stays clean)
            int smokes = IsLowQuality ? 2 : smokeCount;
            for (int i = 0; i < smokes; i++)
            {
                Vector3 offset = new Vector3(UnityEngine.Random.Range(-0.35f, 0.35f), UnityEngine.Random.Range(-0.2f, 0.35f), 0f) * scale;
                Vector3 vel = new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f), UnityEngine.Random.Range(0.5f, 1.3f), 0f);
                SpawnParticle(_circleSprite, pos + offset, vel, UnityEngine.Random.Range(0.45f, 0.65f), Vector3.one * (0.45f * scale), Vector3.one * (1.35f * scale), new Color(0.26f, 0.22f, 0.20f, 0.42f), new Color(0.18f, 0.18f, 0.22f, 0f), 31, 1.6f);
            }
        }

        private void OrientLastSpawnedParticle(float angleDeg)
        {
            for (int p = _particlePool.Count - 1; p >= 0; p--)
            {
                if (_particlePool[p].Active && _particlePool[p].Age == 0f)
                {
                    _particlePool[p].Go.transform.rotation = Quaternion.Euler(0, 0, angleDeg);
                    break;
                }
            }
        }

        public void SpawnChainArc(Vector3 from, Vector3 to, Color color)
        {
            SpawnBeam(from, to, new Color(1f, 0.96f, 0.60f, 0.98f), 0.22f, 0.32f, 35);
            SpawnBeam(from, to, color, 0.42f, 0.36f, 34);
            Vector3 mid = (from + to) * 0.5f;
            SpawnFx("fx_lightning", mid, 0.32f, 0.35f, 0.62f, new Color(1f, 0.78f, 0.25f, 0.95f), false, 35);
            SpawnLayeredBlast(to, 0.68f, new Color(1f, 0.78f, 0.28f), new Color(1f, 0.48f, 0.12f), 5, 2);
        }

        public void SpawnOverheatSmokeAtHero()
        {
            Vector3 m = GetHeroMuzzlePos();
            for (int i = 0; i < 3; i++)
            {
                Vector3 vel = new Vector3(UnityEngine.Random.Range(-0.6f, 0.6f), UnityEngine.Random.Range(1.0f, 1.8f), 0f);
                SpawnParticle(_circleSprite, m, vel, 0.52f, Vector3.one * 0.24f, Vector3.one * 0.72f, new Color(0.95f, 0.38f, 0.20f, 0.62f), new Color(0.28f, 0.24f, 0.24f, 0f), 28, 1.2f);
            }
        }

        public void TriggerUltimateSequence(List<EnemyUnit> targets, bool isTrueUltimate = false)
        {
            _ultSeqActive = true;
            _ultSeqAge = 0f;
            _ultSeqPhase = 0;
            _ultCenter = new Vector3(0f, -1.75f, 0f);
            _ultTargetPositions.Clear();
            if (targets != null)
            {
                for (int i = 0; i < targets.Count && i < 8; i++)
                    if (targets[i] != null && targets[i].Active)
                        _ultTargetPositions.Add(targets[i].Go.transform.position + Vector3.up * 0.6f);
            }
            TriggerHeroShootPose(true);
            ShakeScreen(isTrueUltimate ? 0.42f : 0.30f);

            // Local darken backdrop behind blast (never darkens HUD or rhythm ring!)
            if (_ultDarkenSr != null)
            {
                _ultDarkenSr.enabled = true;
                _ultDarkenSr.color = new Color(0.02f, 0.04f, 0.12f, isTrueUltimate ? 0.56f : 0.38f);
            }

            // Phase 1 (t = 0.00): Hero muzzle charge + converging volley bolts
            Vector3 heroPos = GetHeroMuzzlePos();
            Color coreCol = isTrueUltimate ? new Color(1f, 0.46f, 0.10f, 1f) : new Color(1f, 0.90f, 0.28f, 0.98f);
            SpawnParticle(_ringThickSprite, heroPos, Vector3.zero, 0.24f, Vector3.one * 0.28f, Vector3.one * (isTrueUltimate ? 1.8f : 1.35f), coreCol, new Color(1f, 0.55f, 0.12f, 0f), 36, 0f);
            SpawnFx("fx_muzzle", heroPos, 0.22f, 0.35f, isTrueUltimate ? 1.15f : 0.85f, new Color(1f, 0.95f, 0.65f, 1f), false, 36);
            SpawnBeam(heroPos + new Vector3(-0.25f, 0f, 0f), _ultCenter, isTrueUltimate ? new Color(1f, 0.45f, 0.12f, 0.98f) : new Color(0.40f, 0.96f, 1f, 0.95f), isTrueUltimate ? 0.26f : 0.16f, 0.18f, 35);
            SpawnBeam(heroPos, _ultCenter, new Color(1f, 0.94f, 0.52f, 1f), isTrueUltimate ? 0.36f : 0.24f, 0.20f, 36);
            SpawnBeam(heroPos + new Vector3(0.25f, 0f, 0f), _ultCenter, isTrueUltimate ? new Color(1f, 0.45f, 0.12f, 0.98f) : new Color(0.40f, 0.96f, 1f, 0.95f), isTrueUltimate ? 0.26f : 0.16f, 0.18f, 35);
            for (int i = 0; i < _ultTargetPositions.Count && i < 6; i++)
                SpawnBeam(_ultCenter, _ultTargetPositions[i], isTrueUltimate ? new Color(1f, 0.72f, 0.22f, 0.95f) : new Color(0.45f, 0.96f, 1f, 0.90f), 0.14f, 0.22f, 35);
        }

        private void TickUltimateSequence(float dt)
        {
            if (!_ultSeqActive) return;
            _ultSeqAge += dt;

            if (_ultSeqPhase == 0 && _ultSeqAge >= 0.07f)
            {
                _ultSeqPhase = 1;
                // Phase 2: Ground scorch crater + deep contrast halo + white-hot core + fireball + starburst + DOUBLE elliptical ground shockwaves + 14 rays + 8 tumbling debris chunks
                SpawnParticle(_circleSprite, _ultCenter, Vector3.zero, 0.85f, new Vector3(1.20f, 0.75f, 1f), new Vector3(3.10f, 1.85f, 1f), new Color(0.14f, 0.07f, 0.04f, 0.62f), new Color(0.08f, 0.06f, 0.05f, 0f), 29, 0f);
                SpawnParticle(_ringThickSprite, _ultCenter, Vector3.zero, 0.36f, new Vector3(0.65f, 0.42f, 1f), new Vector3(2.95f, 1.82f, 1f), new Color(0.09f, 0.06f, 0.22f, 0.78f), new Color(0.06f, 0.05f, 0.14f, 0f), 32, 0f);
                SpawnParticle(_solidDiscSprite, _ultCenter, Vector3.zero, 0.20f, Vector3.one * 0.45f, Vector3.one * 1.85f, new Color(1f, 0.99f, 0.92f, 0.96f), new Color(1f, 0.72f, 0.22f, 0f), 36, 0f);
                SpawnFx("fx_explosion", _ultCenter, 0.36f, 0.40f, 1.35f, new Color(1f, 0.86f, 0.48f, 0.96f), false, 33);
                SpawnFx("fx_ultimate", _ultCenter, 0.44f, 0.48f, 1.65f, Color.white, false, 34);
                SpawnParticle(_ringThickSprite, _ultCenter, Vector3.zero, 0.46f, new Vector3(0.55f, 0.34f, 1f), new Vector3(3.85f, 2.30f, 1f), new Color(1f, 0.84f, 0.22f, 0.98f), new Color(1f, 0.42f, 0.10f, 0f), 35, 0f);
                SpawnParticle(_ringThinSprite, _ultCenter, Vector3.zero, 0.56f, new Vector3(0.75f, 0.46f, 1f), new Vector3(5.10f, 3.05f, 1f), new Color(0.35f, 0.96f, 1f, 0.94f), new Color(0.18f, 0.55f, 1f, 0f), 34, 0f);

                int rays = IsLowQuality ? 8 : 14;
                for (int i = 0; i < rays; i++)
                {
                    float ang = (i / (float)rays) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.14f, 0.14f);
                    float spd = UnityEngine.Random.Range(4.5f, 9.2f);
                    Vector3 vel = new Vector3(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd, 0f);
                    Color sc = i % 3 == 0 ? new Color(0.45f, 0.98f, 1f, 1f) : new Color(1f, 0.90f, 0.32f, 1f);
                    SpawnParticle(_beamSprite, _ultCenter, vel, UnityEngine.Random.Range(0.34f, 0.54f), new Vector3(0.62f, 0.14f, 1f), new Vector3(0.20f, 0.05f, 1f), sc, new Color(sc.r, sc.g, sc.b, 0f), 36, 3.4f);
                    OrientLastSpawnedParticle(ang * Mathf.Rad2Deg);
                }

                int debris = IsLowQuality ? 4 : 8;
                for (int i = 0; i < debris; i++)
                {
                    float ang = (i / (float)debris) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.25f, 0.25f);
                    float spd = UnityEngine.Random.Range(3.2f, 6.6f);
                    Vector3 vel = new Vector3(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd * 0.72f + 1.0f, 0f);
                    Color dc = i % 2 == 0 ? new Color(1f, 0.58f, 0.16f, 0.96f) : new Color(0.24f, 0.20f, 0.18f, 0.95f);
                    SpawnParticle(_solidDiscSprite, _ultCenter, vel, UnityEngine.Random.Range(0.48f, 0.68f), new Vector3(0.22f, 0.14f, 1f), new Vector3(0.10f, 0.06f, 1f), dc, new Color(dc.r, dc.g, dc.b, 0f), 36, 2.4f, UnityEngine.Random.Range(360f, 720f));
                }

                for (int i = 0; i < _ultTargetPositions.Count && i < 6; i++)
                    SpawnFx("fx_lightning", _ultTargetPositions[i], 0.32f, 0.38f, 0.68f, Color.white, false, 35);
            }

            if (_ultSeqPhase == 1 && _ultSeqAge >= 0.22f)
            {
                _ultSeqPhase = 2;
                // Phase 3: Trailing golden shockwave ripple + soft smoke + rising embers
                SpawnParticle(_ringThinSprite, _ultCenter, Vector3.zero, 0.42f, new Vector3(1.40f, 0.85f, 1f), new Vector3(5.40f, 3.25f, 1f), new Color(1f, 0.82f, 0.28f, 0.60f), new Color(1f, 0.48f, 0.14f, 0f), 33, 0f);

                int puffs = IsLowQuality ? 4 : 6;
                for (int i = 0; i < puffs; i++)
                {
                    Vector3 off = new Vector3(UnityEngine.Random.Range(-1.6f, 1.6f), UnityEngine.Random.Range(-0.9f, 0.9f), 0f);
                    Vector3 vel = new Vector3(off.x * 0.42f, UnityEngine.Random.Range(0.7f, 1.4f), 0f);
                    SpawnParticle(_circleSprite, _ultCenter + off, vel, 0.65f, Vector3.one * 0.65f, Vector3.one * 1.85f, new Color(0.28f, 0.24f, 0.22f, 0.36f), new Color(0.18f, 0.20f, 0.24f, 0f), 31, 1.5f);
                }

                int embers = IsLowQuality ? 4 : 8;
                for (int i = 0; i < embers; i++)
                {
                    Vector3 off = new Vector3(UnityEngine.Random.Range(-2.1f, 2.1f), UnityEngine.Random.Range(-1.0f, 0.8f), 0f);
                    Vector3 vel = new Vector3(UnityEngine.Random.Range(-0.7f, 0.7f), UnityEngine.Random.Range(1.4f, 2.8f), 0f);
                    SpawnParticle(_solidDiscSprite, _ultCenter + off, vel, UnityEngine.Random.Range(0.55f, 0.78f), Vector3.one * 0.14f, Vector3.one * 0.04f, new Color(1f, 0.86f, 0.32f, 0.95f), new Color(1f, 0.35f, 0.10f, 0f), 36, 1.0f);
                }
                _ultSeqActive = false;
            }
        }

        public void AddDamagePopup(EnemyUnit enemy, int dmg, Color color, bool isImportant = true)
        {
            if (dmg <= 0 || enemy == null) return;
            OnDamagePopupHint?.Invoke(enemy.Def.displayName, dmg);
            // Hide tiny tower tick numbers so battlefield stays clean; show big hits / Great / Crits
            if (!isImportant && dmg < 75) return;

            int activeDmgPopups = 0;
            for (int i = 0; i < _popupPool.Count; i++)
            {
                var p = _popupPool[i];
                if (!p.Active || p.Anchor == null) continue;
                activeDmgPopups++;
                if (p.Anchor == enemy && p.Age < 0.28f)
                {
                    p.AccumulatedDamage += dmg;
                    p.Tmp.text = p.AccumulatedDamage.ToString();
                    p.Tmp.color = color;
                    return;
                }
            }
            if (activeDmgPopups >= 4) return;

            Vector3 basePos = enemy.Go.transform.position + new Vector3(0f, 1.38f, 0f);
            basePos.y = Mathf.Max(basePos.y, -3.5f);
            if (_judgmentPopupSr != null && _judgmentPopupSr.enabled && Vector2.Distance(basePos, _judgmentPopupSr.transform.position) < 0.95f)
                return;

            for (int i = 0; i < _popupPool.Count; i++)
            {
                var p = _popupPool[i];
                if (p.Active) continue;
                p.Active = true;
                p.Age = 0f;
                p.Duration = 0.55f;
                p.AccumulatedDamage = dmg;
                p.Anchor = enemy;
                p.Tmp.text = dmg.ToString();
                p.Tmp.fontSize = 5.0f;
                p.Tmp.color = color;
                int nearCount = 0;
                for (int k = 0; k < _popupPool.Count; k++)
                {
                    var o = _popupPool[k];
                    if (o == p || !o.Active) continue;
                    if (Vector2.Distance(o.Go.transform.position, basePos) < 0.65f)
                        nearCount++;
                }
                if (nearCount > 0)
                {
                    float side = (nearCount % 2 == 1) ? 1f : -1f;
                    int tier = (nearCount + 1) / 2;
                    basePos.x = Mathf.Clamp(basePos.x + side * 0.42f * tier, -3.2f, 3.2f);
                    basePos.y += 0.34f * tier;
                }
                p.Go.transform.position = basePos;
                p.Go.SetActive(true);
                return;
            }
        }

        public void ShakeScreen(float duration = 0.14f)
        {
            if (!IsLowQuality && !_reduceMotionParticles) _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        public void TickVisuals(float dt, EnemyUnit target, float beatProgress01, bool isBattleActive, bool isOverheated, float overheatProgress01)
        {
            // Subtle BPM bounce on Hero & Towers synced to beat progress
            float bpmPulse = isBattleActive ? (Mathf.Pow(Mathf.Abs(Mathf.Cos(beatProgress01 * Mathf.PI)), 6f) * 0.055f) : 0f;
            if (_heroSr != null)
            {
                float hs = 0.80f * (1f + bpmPulse);
                _heroSr.transform.localScale = new Vector3(hs, hs * (1f - bpmPulse * 0.35f), 1f);
            }

            // Sweet-spot barrel glow (Heat 70-95%)
            if (_sweetGlowSr != null)
            {
                if (isBattleActive && _isSweetSpotVisual)
                {
                    _sweetGlowSr.enabled = true;
                    float gAlpha = 0.45f + 0.28f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 10f));
                    _sweetGlowSr.color = new Color(1f, 0.48f, 0.10f, gAlpha);
                }
                else
                {
                    _sweetGlowSr.enabled = false;
                }
            }

            // Ultimate local darken fade-out
            if (_ultDarkenSr != null && _ultDarkenSr.enabled)
            {
                var uc = _ultDarkenSr.color;
                uc.a = Mathf.Max(0f, uc.a - dt * 1.15f);
                _ultDarkenSr.color = uc;
                if (uc.a <= 0.01f) _ultDarkenSr.enabled = false;
            }

            // Priority target golden reticle fade-out
            if (_priorityReticleTimer > 0f && _priorityReticleSr != null)
            {
                _priorityReticleTimer -= dt;
                float t = Mathf.Clamp01(_priorityReticleTimer / 0.24f);
                _priorityReticleSr.transform.localScale = Vector3.one * Mathf.Lerp(0.85f, 1.30f, t);
                _priorityReticleSr.color = new Color(1f, 0.90f, 0.22f, t);
                if (_priorityReticleTimer <= 0f) _priorityReticleSr.enabled = false;
            }

            // Hero animation
            _heroAnimTimer += dt * 5f;
            if (_heroUltPoseTimer > 0f)
            {
                _heroUltPoseTimer -= dt;
                if (_heroUltSprite != null) _heroSr.sprite = _heroUltSprite;
            }
            else if (_heroShootPoseTimer > 0f)
            {
                _heroShootPoseTimer -= dt;
                int fi = Mathf.Clamp((int)((0.22f - _heroShootPoseTimer) / 0.055f), 0, 3);
                if (_heroShootFrames[fi] != null) _heroSr.sprite = _heroShootFrames[fi];
            }
            else
            {
                int fi = ((int)_heroAnimTimer) % 4;
                if (_heroIdleFrames[fi] != null) _heroSr.sprite = _heroIdleFrames[fi];
            }

            // Tower recoil recovery + BPM bounce + elemental ambient sparks + web overlay
            for (int i = 0; i < Towers.Length; i++)
            {
                var t = Towers[i];
                if (t.EmpowerTimer > 0f) t.EmpowerTimer = Mathf.Max(0f, t.EmpowerTimer - dt);
                if (t.WebOverlay != null) t.WebOverlay.enabled = t.Webbed;
                if (t.Recoil > 0f)
                {
                    t.Recoil = Mathf.Max(0f, t.Recoil - dt * 6f);
                    t.Go.transform.position = t.BasePos + Vector3.up * (t.Recoil * 0.18f);
                    t.Muzzle.enabled = t.Recoil > 0.55f;
                }
                else
                {
                    t.Go.transform.position = t.BasePos + Vector3.up * (bpmPulse * 0.7f);
                    if (t.Muzzle != null) t.Muzzle.enabled = false;
                }

                if (isBattleActive && !IsLowQuality && !_reduceMotionParticles && (t.Kind == TowerKind.Ice || t.Kind == TowerKind.Lightning) && t.Level > 0)
                {
                    t.AmbientParticleTimer -= dt;
                    if (t.AmbientParticleTimer <= 0f)
                    {
                        bool isIce = t.Kind == TowerKind.Ice;
                        t.AmbientParticleTimer = isIce ? 0.55f : 0.48f;
                        Vector3 spPos = t.BasePos + new Vector3(UnityEngine.Random.Range(-0.42f, 0.42f), UnityEngine.Random.Range(0.55f, 1.15f), 0f);
                        if (isIce)
                        {
                            SpawnParticle(_starSprite, spPos, new Vector3(UnityEngine.Random.Range(-0.18f, 0.18f), -0.42f, 0f), 0.55f, Vector3.one * 0.16f, Vector3.one * 0.04f, new Color(0.68f, 0.98f, 1f, 0.92f), new Color(0.30f, 0.90f, 1f, 0f), 22, 0.4f, 120f);
                        }
                        else
                        {
                            SpawnParticle(_beamSprite, spPos, new Vector3(UnityEngine.Random.Range(-0.45f, 0.45f), UnityEngine.Random.Range(0.15f, 0.65f), 0f), 0.24f, new Vector3(0.36f, 0.09f, 1f), new Vector3(0.10f, 0.04f, 1f), new Color(1f, 0.88f, 0.30f, 0.96f), new Color(0.76f, 0.34f, 1f, 0f), 22, 1.5f, 0f);
                            OrientLastSpawnedParticle(UnityEngine.Random.Range(0f, 360f));
                        }
                    }
                }
            }

            // Judgment popup fade (pinned, strictly <= 0.25s!)
            if (_judgmentPopupTimer > 0f)
            {
                _judgmentPopupTimer -= dt;
                float t = Mathf.Clamp01(_judgmentPopupTimer / 0.25f);
                _judgmentPopupSr.color = new Color(1f, 1f, 1f, t);
                if (_judgmentShapeTmp != null)
                {
                    var sc = _judgmentShapeTmp.color;
                    _judgmentShapeTmp.color = new Color(sc.r, sc.g, sc.b, t);
                }
                if (_judgmentPopupTimer <= 0f)
                {
                    _judgmentPopupSr.enabled = false;
                    if (_judgmentShapeTmp != null) _judgmentShapeTmp.gameObject.SetActive(false);
                }
            }

            if (_chainDeltaTimer > 0f && _chainDeltaTmp != null)
            {
                _chainDeltaTimer -= dt;
                float t = Mathf.Clamp01(_chainDeltaTimer / 0.25f);
                var c = _chainDeltaTmp.color;
                _chainDeltaTmp.color = new Color(c.r, c.g, c.b, t);
                if (_chainDeltaTimer <= 0f) _chainDeltaTmp.gameObject.SetActive(false);
            }

            // Compact multi-layer world rhythm ring: always visible during active Battle, never obscures target or boss
            if (_weakpointHitPunchTimer > 0f) _weakpointHitPunchTimer = Mathf.Max(0f, _weakpointHitPunchTimer - dt);
            if (_rhythmRingRoot != null)
            {
                _rhythmRingRoot.gameObject.SetActive(isBattleActive);
                if (isBattleActive)
                {
                    if (target != null && target.Active)
                    {
                        float yOff = target.Def.kind == EnemyKind.Boss
                            ? (0.77f * target.Go.transform.localScale.y)
                            : 0.52f;
                        _lastRingPos = target.Go.transform.position + Vector3.up * yOff;
                    }
                    else
                    {
                        _lastRingPos = new Vector3(0f, -1.5f, 0f);
                    }
                    _rhythmRingRoot.position = _lastRingPos;

                    bool inGreatWindow = beatProgress01 > 0.86f || beatProgress01 < 0.14f;
                    float haloDiam = Mathf.Lerp(1.44f, 0.46f, beatProgress01);
                    _ringContractingHalo.transform.localScale = Vector3.one * haloDiam;

                    if (isOverheated)
                    {
                        Color hot = new Color(1f, 0.25f, 0.14f, 0.96f);
                        _ringGoodZone.color = new Color(0.85f, 0.22f, 0.12f, 0.55f);
                        _ringGreatZone.color = hot;
                        _ringCenterDot.color = new Color(1f, 0.55f, 0.15f, 1f);
                        _ringContractingHalo.color = hot;
                        _overheatWorldRoot.SetActive(true);
                        float fill = Mathf.Clamp01(overheatProgress01);
                        _overheatBarFill.transform.localScale = new Vector3(1.36f * fill, 0.13f, 1f);
                        _overheatBarFill.transform.localPosition = new Vector3(-0.68f + fill * 0.68f, 0f, 0f);
                    }
                    else
                    {
                        if (_currentBeatNote == BeatNoteKind.Forbidden)
                        {
                            _ringGoodZone.color = new Color(0.92f, 0.16f, 0.48f, 0.92f);
                            _ringGreatZone.color = new Color(1f, 0.14f, 0.28f, 1f);
                            _ringCenterDot.color = new Color(1f, 0.20f, 0.42f, 1f);
                            _ringContractingHalo.color = new Color(0.96f, 0.22f, 0.62f, 0.98f);
                            if (_specialBeatTmp != null)
                            {
                                _specialBeatTmp.text = "✕ CẤM BẤM!";
                                _specialBeatTmp.color = new Color(1f, 0.34f, 0.52f);
                                _specialBeatTmp.transform.position = _lastRingPos + new Vector3(0f, -0.82f, 0f);
                                _specialBeatTmp.gameObject.SetActive(true);
                            }
                        }
                        else if (_currentBeatNote == BeatNoteKind.HoldStart || _currentBeatNote == BeatNoteKind.HoldRelease)
                        {
                            _ringGoodZone.color = new Color(0.18f, 0.88f, 1f, 0.94f);
                            _ringGreatZone.color = new Color(1f, 0.88f, 0.22f, 1f);
                            _ringCenterDot.color = new Color(0.35f, 0.98f, 1f, 1f);
                            _ringContractingHalo.color = new Color(0.28f, 0.94f, 1f, 0.98f);
                            if (_specialBeatTmp != null)
                            {
                                _specialBeatTmp.text = _currentBeatNote == BeatNoteKind.HoldStart ? "GIỮ..." : "THẢ!";
                                _specialBeatTmp.color = new Color(0.45f, 0.98f, 1f);
                                _specialBeatTmp.transform.position = _lastRingPos + new Vector3(0f, -0.82f, 0f);
                                _specialBeatTmp.gameObject.SetActive(true);
                            }
                        }
                        else if (_currentBeatNote == BeatNoteKind.Parry || _currentBeatNote == BeatNoteKind.LastStandGold)
                        {
                            _ringGoodZone.color = new Color(1f, 0.82f, 0.16f, 0.98f);
                            _ringGreatZone.color = new Color(1f, 0.98f, 0.45f, 1f);
                            _ringCenterDot.color = new Color(1f, 0.98f, 0.65f, 1f);
                            _ringContractingHalo.color = new Color(1f, 0.88f, 0.20f, 1f);
                            if (_specialBeatTmp != null)
                            {
                                _specialBeatTmp.text = _currentBeatNote == BeatNoteKind.Parry ? "⚡ PHẢN ĐÒN!" : "★ PHÁCH VÀNG!";
                                _specialBeatTmp.color = new Color(1f, 0.94f, 0.30f);
                                _specialBeatTmp.transform.position = _lastRingPos + new Vector3(0f, -0.82f, 0f);
                                _specialBeatTmp.gameObject.SetActive(true);
                            }
                        }
                        else
                        {
                            _ringGoodZone.color = _isFeverVisual ? new Color(1f, 0.72f, 0.18f, 0.94f) : new Color(0.18f, 0.96f, 0.68f, 0.88f);
                            _ringGreatZone.color = inGreatWindow
                                ? new Color(1f, 0.96f, 0.38f, 1f)
                                : new Color(1f, 0.88f, 0.24f, 0.92f);
                            _ringCenterDot.color = new Color(1f, 0.96f, 0.60f, 1f);
                            Color outer = _isFeverVisual
                                ? new Color(1f, 0.86f, 0.20f, 0.98f)
                                : (inGreatWindow ? new Color(1f, 0.92f, 0.25f, 1f) : new Color(0.32f, 0.96f, 1f, 0.94f));
                            _ringContractingHalo.color = outer;
                            if (_specialBeatTmp != null) _specialBeatTmp.gameObject.SetActive(false);
                        }
                        _overheatWorldRoot.SetActive(false);
                    }
                }
            }

            // Advance multi-phase Ultimate VFX
            TickUltimateSequence(dt);

            // Update FX pool
            for (int i = 0; i < _fxPool.Count; i++)
            {
                var fx = _fxPool[i];
                if (!fx.Active) continue;
                fx.Age += dt;
                float n = Mathf.Clamp01(fx.Age / fx.Duration);
                fx.Go.transform.localScale = Vector3.Lerp(fx.StartScale, fx.EndScale, n);
                if (fx.DriftUp) fx.Go.transform.position += Vector3.up * (dt * 1.1f);
                fx.Sr.color = new Color(fx.StartColor.r, fx.StartColor.g, fx.StartColor.b, fx.StartColor.a * (1f - n));
                if (fx.Age >= fx.Duration)
                {
                    fx.Active = false;
                    fx.Go.SetActive(false);
                }
            }

            // Update Particle pool
            for (int i = 0; i < _particlePool.Count; i++)
            {
                var pt = _particlePool[i];
                if (!pt.Active) continue;
                pt.Age += dt;
                float n = Mathf.Clamp01(pt.Age / pt.Duration);
                if (pt.Velocity.sqrMagnitude > 0.0001f)
                {
                    pt.Go.transform.position += pt.Velocity * dt;
                    pt.Velocity *= Mathf.Max(0f, 1f - pt.Drag * dt);
                }
                if (pt.SpinSpeed != 0f)
                    pt.Go.transform.Rotate(0f, 0f, pt.SpinSpeed * dt);
                pt.Go.transform.localScale = Vector3.Lerp(pt.StartScale, pt.EndScale, n);
                pt.Sr.color = Color.Lerp(pt.StartColor, pt.EndColor, n);
                if (pt.Age >= pt.Duration)
                {
                    pt.Active = false;
                    pt.Go.SetActive(false);
                }
            }

            // Update Popups
            for (int i = 0; i < _popupPool.Count; i++)
            {
                var p = _popupPool[i];
                if (!p.Active) continue;
                p.Age += dt;
                p.Go.transform.position += Vector3.up * (dt * 1.25f);
                var c = p.Tmp.color;
                p.Tmp.color = new Color(c.r, c.g, c.b, 1f - Mathf.Clamp01(p.Age / p.Duration));
                if (p.Age >= p.Duration)
                {
                    p.Active = false;
                    p.Go.SetActive(false);
                }
            }

            // World-only micro-shake (NEVER shakes camera or UI/Rhythm Ring!)
            if (_shakeTimer > 0f && !_reduceMotionParticles)
            {
                _shakeTimer -= dt;
                _rootShakeOffset = new Vector3(UnityEngine.Random.Range(-0.11f, 0.11f), UnityEngine.Random.Range(-0.11f, 0.11f), 0f);
            }
            else
            {
                _rootShakeOffset = Vector3.zero;
            }
            if (_root != null) _root.localPosition = _rootShakeOffset;
            if (_rhythmRingRoot != null && _rhythmRingRoot.gameObject.activeSelf)
                _rhythmRingRoot.position = _lastRingPos - _rootShakeOffset;
            if (_cam != null) _cam.transform.position = _camBasePos;

            RefreshEnemyStatusLabels(isBattleActive);
            RecountActive();
        }

        private void RefreshEnemyStatusLabels(bool isBattleActive)
        {
            ActiveEnemyLabelCount = 0;
            if (!isBattleActive)
            {
                for (int i = 0; i < _enemyPool.Count; i++)
                {
                    var u = _enemyPool[i];
                    if (u.SpecialBadgeTmp != null && u.SpecialBadgeTmp.gameObject.activeSelf)
                        u.SpecialBadgeTmp.gameObject.SetActive(false);
                }
                return;
            }

            _labelCandidates.Clear();
            for (int i = 0; i < _enemyPool.Count; i++)
            {
                var e = _enemyPool[i];
                if (!e.Active || e.SpecialBadgeTmp == null) continue;
                float ly = e.Go.transform.position.y + 1.98f * e.Go.transform.localScale.y;
                _labelCandidates.Add(new EnemyLabelCandidate(
                    i, e.X, ly, e.Def.kind, e.IsElite, e.IsChieftain, e.BombBeatsLeft, e.WebGreatHitsLeft > 0));
            }

            bool judgeActive = _judgmentPopupSr != null && _judgmentPopupSr.enabled;
            Vector3 judgePos = judgeActive ? _judgmentPopupSr.transform.position : _lastRingPos;
            FloatingLabelRules.SelectVisibleLabels(
                _labelCandidates,
                judgePos.x,
                judgePos.y,
                judgeActive,
                _selectedLabelIndices);

            // Hide all first
            for (int i = 0; i < _enemyPool.Count; i++)
            {
                var e = _enemyPool[i];
                if (e.SpecialBadgeTmp != null && e.SpecialBadgeTmp.gameObject.activeSelf)
                    e.SpecialBadgeTmp.gameObject.SetActive(false);
            }

            for (int s = 0; s < _selectedLabelIndices.Count; s++)
            {
                var c = _labelCandidates[_selectedLabelIndices[s]];
                var e = _enemyPool[c.Index];
                string txt = FloatingLabelRules.GetCompactLabel(c, out _);
                if (string.IsNullOrEmpty(txt) || e.SpecialBadgeTmp == null) continue;

                e.SpecialBadgeTmp.gameObject.SetActive(true);
                if (e.LastSpecialBadgeText != txt)
                {
                    e.LastSpecialBadgeText = txt;
                    e.SpecialBadgeTmp.text = txt;
                }
                e.SpecialBadgeTmp.color = c.Kind == EnemyKind.CountdownBomb
                    ? (c.BombBeatsLeft <= 1 ? new Color(1f, 0.92f, 0.18f) : new Color(1f, 0.45f, 0.22f))
                    : (c.Kind == EnemyKind.Webber ? Color.white
                    : (c.IsChieftain ? new Color(1f, 0.72f, 0.20f)
                    : (c.IsElite ? new Color(1f, 0.92f, 0.30f)
                    : (c.Kind == EnemyKind.RhythmArmor ? new Color(0.70f, 0.92f, 1f)
                    : (c.Kind == EnemyKind.Jammer ? new Color(1f, 0.42f, 0.86f)
                    : new Color(1f, 0.72f, 0.24f))))));
                ActiveEnemyLabelCount++;
            }
        }

        public void UpdateBossTelegraphVisual(EnemyUnit boss, bool telegraphActive, float progress01, bool stunned, float stunRemaining, float animTime)
        {
            if (boss == null || boss.Def.kind != EnemyKind.Boss) return;

            if (stunned)
            {
                if (boss.BossSlamZoneRoot != null) boss.BossSlamZoneRoot.SetActive(false);
                if (boss.BossTelegraphRoot != null) boss.BossTelegraphRoot.SetActive(false);
                if (boss.TelegraphHalo != null) boss.TelegraphHalo.enabled = false;
                if (boss.WeakpointOverlay != null) boss.WeakpointOverlay.enabled = false;
                if (boss.BossStunRoot != null)
                {
                    boss.BossStunRoot.SetActive(true);
                    boss.BossStunRoot.transform.localPosition = new Vector3(0f, 2.26f, 0f);
                    if (boss.BossStunRing != null)
                    {
                        float wob = 1.05f + 0.08f * Mathf.Sin(animTime * 8f);
                        boss.BossStunRing.transform.localScale = new Vector3(wob, 0.28f, 1f);
                        boss.BossStunRing.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(animTime * 5f) * 6f);
                    }
                    if (boss.BossStunStars != null)
                    {
                        for (int s = 0; s < boss.BossStunStars.Length; s++)
                        {
                            var st = boss.BossStunStars[s];
                            if (st == null) continue;
                            float a = animTime * 4.5f + (s / (float)boss.BossStunStars.Length) * Mathf.PI * 2f;
                            st.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.56f, -0.06f + Mathf.Sin(a) * 0.14f, 0f);
                            st.transform.localRotation = Quaternion.Euler(0, 0, animTime * 140f + s * 40f);
                        }
                    }
                    if (boss.BossStunLabel != null)
                    {
                        int tenths = Mathf.CeilToInt(stunRemaining * 10f);
                        if (tenths != _lastBossStunTenths)
                        {
                            _lastBossStunTenths = tenths;
                            boss.BossStunLabel.text = $"⚡ CHOÁNG {tenths * 0.1f:0.0}s";
                        }
                    }
                }
                // Gentle warm-gold tint keeps dragon purple body & wings vivid
                boss.Body.color = new Color(1f, 0.94f, 0.80f, 1f);
                return;
            }

            if (boss.BossStunRoot != null) boss.BossStunRoot.SetActive(false);
            if (boss.WeakpointOverlay != null)
            {
                boss.WeakpointOverlay.enabled = true;
                float wpBase = boss.WeakpointOverlay.sprite != null
                    ? 0.72f / Mathf.Max(0.1f, boss.WeakpointOverlay.sprite.bounds.size.x)
                    : 0.24f;
                float punch = _weakpointHitPunchTimer > 0f ? 1.25f : 1.0f;
                float pulse = 1.0f + 0.12f * Mathf.Abs(Mathf.Sin(animTime * 7f));
                boss.WeakpointOverlay.transform.localScale = Vector3.one * (wpBase * pulse * punch);
                boss.WeakpointOverlay.transform.localPosition = new Vector3(0f, 0.77f, 0f);
            }

            if (telegraphActive)
            {
                float p = Mathf.Clamp01(progress01);
                // Ground Slam Danger Zone cleanly at the wall foot (below the wooden gate crest)
                float zoneY = WallFootY + 0.12f;
                Vector3 zonePos = new Vector3(Mathf.Clamp(boss.X, -2.2f, 2.2f), zoneY, 0f);

                if (boss.BossSlamZoneRoot != null)
                {
                    boss.BossSlamZoneRoot.SetActive(true);
                    boss.BossSlamZoneRoot.transform.position = zonePos;
                    float flash = 0.18f + 0.10f * Mathf.Abs(Mathf.Sin(animTime * 9f));
                    if (boss.BossSlamZoneFill != null)
                    {
                        // Expanding inner charge fill matching telegraph progress
                        boss.BossSlamZoneFill.color = new Color(0.88f, 0.10f, 0.10f, 0.24f + p * flash);
                        float fw = Mathf.Lerp(1.0f, 3.0f, p);
                        boss.BossSlamZoneFill.transform.localScale = new Vector3(fw, fw * 0.24f, 1f);
                    }
                    if (boss.BossSlamZoneRing != null)
                    {
                        float rw = 3.10f + 0.14f * Mathf.Sin(animTime * 8f);
                        boss.BossSlamZoneRing.transform.localScale = new Vector3(rw, rw * 0.24f, 1f);
                        boss.BossSlamZoneRing.color = new Color(0.95f, 0.24f, 0.14f, 0.62f + 0.26f * Mathf.Abs(Mathf.Sin(animTime * 9f)));
                    }
                }
                if (boss.BossTelegraphRoot != null)
                {
                    boss.BossTelegraphRoot.SetActive(true);
                    boss.BossTelegraphRoot.transform.position = zonePos + new Vector3(0f, 0.72f, 0f);
                    if (boss.BossTelegraphBarFill != null)
                    {
                        float w = 2.10f * Mathf.Max(0.02f, p);
                        boss.BossTelegraphBarFill.transform.localScale = new Vector3(w, 0.14f, 1f);
                        boss.BossTelegraphBarFill.transform.localPosition = new Vector3(-1.05f + w * 0.5f, 0f, 0f);
                    }
                }
                if (boss.TelegraphHalo != null)
                {
                    boss.TelegraphHalo.enabled = true;
                    boss.TelegraphHalo.color = new Color(1f, 0.18f, 0.12f, 0.45f);
                    boss.TelegraphHalo.transform.localScale = new Vector3(1.65f, 0.48f, 1f);
                }
                boss.Body.color = Color.Lerp(Color.white, new Color(1f, 0.78f, 0.70f), p * 0.35f);
            }
            else
            {
                if (boss.BossSlamZoneRoot != null) boss.BossSlamZoneRoot.SetActive(false);
                if (boss.BossTelegraphRoot != null) boss.BossTelegraphRoot.SetActive(false);
                if (boss.TelegraphHalo != null)
                {
                    boss.TelegraphHalo.enabled = true;
                    boss.TelegraphHalo.color = new Color(1f, 0.22f, 0.18f, 0.20f);
                    boss.TelegraphHalo.transform.localScale = new Vector3(1.55f, 0.44f, 1f);
                }
                boss.Body.color = Color.white;
            }
        }

        public void UpdateEnemyVisualTransform(EnemyUnit e)
        {
            float bounce = e.StunTimer > 0f ? 0f : Mathf.Abs(Mathf.Sin(e.AnimTimer * 1.4f)) * 0.06f;
            e.Go.transform.position = new Vector3(e.X, e.Y + bounce, 0f);
            float depth = Mathf.InverseLerp(WallTopY, SpawnY, e.Y);
            float scale = e.BaseScale * Mathf.Lerp(0.88f, 1.12f, depth);
            if (e.Def.kind == EnemyKind.Boss && e.StunTimer <= 0f)
            {
                // Subtle living wing-breathing scale
                float sx = scale * (1f + 0.03f * Mathf.Sin(e.AnimTimer * 1.6f));
                float sy = scale * (1f - 0.02f * Mathf.Sin(e.AnimTimer * 1.6f));
                e.Go.transform.localScale = new Vector3(sx, sy, 1f);
            }
            else
            {
                // Pre-bite swell warning right before attacking wall
                float preBite = (e.PreBiteTimer > 0f) ? (1f + 0.16f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 18f))) : 1f;
                e.Go.transform.localScale = Vector3.one * (scale * preBite);
            }

            if (e.FreezeOverlay != null)
            {
                e.FreezeOverlay.enabled = e.FreezeTimer > 0f;
                e.FreezeOverlay.sortingOrder = Mathf.Clamp(Mathf.RoundToInt((10f - e.Y) * 2f), 2, 24) + 2;
            }
            if (e.EliteRim != null)
            {
                e.EliteRim.enabled = e.IsElite || e.IsChieftain;
                e.EliteRim.color = e.IsChieftain ? new Color(1f, 0.56f, 0.14f, 0.96f) : new Color(1f, 0.88f, 0.18f, 0.92f);
            }
            if (e.CrownBadge != null) e.CrownBadge.enabled = e.IsChieftain;
            // Enemy status text badges are now strictly filtered in RefreshEnemyStatusLabels() (max 2, zero overlap)!

            int order = Mathf.Clamp(Mathf.RoundToInt((10f - e.Y) * 2f), 2, 24);
            e.Body.sortingOrder = order;
            e.Shadow.sortingOrder = order - 2;
            if (e.OutlineBackdrop != null && e.OutlineBackdrop.enabled)
            {
                e.OutlineBackdrop.sprite = e.Body.sprite;
                e.OutlineBackdrop.sortingOrder = order - 1;
            }
            if (e.CoreGlow != null && e.CoreGlow.enabled)
            {
                e.CoreGlow.sortingOrder = order + 1;
                float cp = 0.72f + 0.28f * Mathf.Abs(Mathf.Sin(e.AnimTimer * 2.2f));
                e.CoreGlow.color = new Color(1f, 0.56f, 0.12f, 0.85f * cp);
            }
            if (e.CorePinpoint != null && e.CorePinpoint.enabled) e.CorePinpoint.sortingOrder = order + 2;
            e.ShieldOverlay.sortingOrder = order + 1;
            e.WeakpointOverlay.sortingOrder = 42;

            bool isClimbingNonBoss = e.Climbing && e.Def.kind != EnemyKind.Boss;
            if (isClimbingNonBoss)
            {
                bool atTop = e.Y >= WallTopY - 0.60f;
                e.Shadow.transform.localPosition = new Vector3(0f, 0.14f, 0f);
                e.Shadow.color = new Color(0f, 0f, 0f, 0.84f);
                e.Shadow.transform.localScale = new Vector3(1.32f, 0.42f, 1f);
                if (e.OutlineBackdrop != null)
                {
                    e.OutlineBackdrop.enabled = true;
                    e.OutlineBackdrop.sprite = e.Body.sprite;
                    e.OutlineBackdrop.transform.localPosition = new Vector3(0f, -0.04f, 0f);
                    e.OutlineBackdrop.transform.localScale = Vector3.one * 1.07f;
                    e.OutlineBackdrop.color = new Color(0.04f, 0.05f, 0.08f, 0.85f);
                    e.OutlineBackdrop.sortingOrder = order - 1;
                }
                if (e.ClimbHalo != null)
                {
                    e.ClimbHalo.enabled = true;
                    e.ClimbHalo.transform.localScale = Vector3.one * 1.42f;
                    e.ClimbHalo.sortingOrder = order - 1;
                    float pulse = 0.36f + 0.22f * Mathf.Abs(Mathf.Sin(e.AnimTimer * 2.5f));
                    e.ClimbHalo.color = atTop
                        ? new Color(1f, 0.24f, 0.14f, pulse)
                        : new Color(1f, 0.76f, 0.24f, 0.44f);
                }
                if (e.ClimbWarningBg != null)
                {
                    e.ClimbWarningBg.gameObject.SetActive(true);
                    float wScale = atTop ? 0.58f : 0.48f;
                    e.ClimbWarningBg.transform.localScale = Vector3.one * wScale;
                    e.ClimbWarningBg.color = atTop
                        ? new Color(1f, 0.14f, 0.12f, 1f)
                        : new Color(0.95f, 0.42f, 0.10f, 0.96f);
                    e.ClimbWarningBg.sortingOrder = order + 6;
                    if (e.ClimbWarning != null) e.ClimbWarning.sortingOrder = order + 7;
                }
            }
            else if (e.Def.kind == EnemyKind.Boss)
            {
                e.Shadow.transform.localPosition = new Vector3(0f, 0.06f, 0f);
                e.Shadow.color = new Color(0f, 0f, 0f, 0.72f);
                e.Shadow.transform.localScale = new Vector3(2.25f, 0.56f, 1f);
                if (e.ClimbHalo != null) e.ClimbHalo.enabled = false;
                if (e.ClimbWarningBg != null) e.ClimbWarningBg.gameObject.SetActive(false);
            }
            else if (e.Def.kind == EnemyKind.Armor)
            {
                // Stronger contact shadow grounding stone golem firmly off grey stone floor
                e.Shadow.transform.localPosition = new Vector3(0f, 0.06f, 0f);
                e.Shadow.color = new Color(0f, 0f, 0f, 0.80f);
                e.Shadow.transform.localScale = new Vector3(1.52f, 0.48f, 1f);
                if (e.ClimbHalo != null) e.ClimbHalo.enabled = false;
                if (e.ClimbWarningBg != null) e.ClimbWarningBg.gameObject.SetActive(false);
            }
            else
            {
                e.Shadow.transform.localPosition = new Vector3(0f, 0.06f, 0f);
                e.Shadow.color = new Color(0f, 0f, 0f, 0.58f);
                e.Shadow.transform.localScale = new Vector3(1.28f, 0.38f, 1f);
                if (e.OutlineBackdrop != null) e.OutlineBackdrop.enabled = false;
                if (e.ClimbHalo != null) e.ClimbHalo.enabled = false;
                if (e.ClimbWarningBg != null) e.ClimbWarningBg.gameObject.SetActive(false);
            }

            e.ShieldOverlay.enabled = e.HasShield;
            float hpRatio = Mathf.Clamp01(e.Hp / Mathf.Max(1f, e.MaxHp));
            e.HpBarFill.transform.localScale = new Vector3(hpRatio, 1f, 1f);
            e.HpBarFill.transform.localPosition = new Vector3(-0.5f + hpRatio * 0.5f, 0f, 0f);
        }

        public void KillEnemy(EnemyUnit e)
        {
            e.Active = false;
            e.Go.SetActive(false);
            if (e.BossSlamZoneRoot != null) e.BossSlamZoneRoot.SetActive(false);
            if (e.BossTelegraphRoot != null) e.BossTelegraphRoot.SetActive(false);
            RecountActive();
        }

        public List<ProjectileUnit> GetActiveProjectiles() => _bulletPool;

        public Vector3 GetHeroMuzzlePos() => new Vector3(0.32f, 3.82f, 0f);

        private void RecountActive()
        {
            int ec = 0, bc = 0, fc = 0, pc = 0;
            for (int i = 0; i < _enemyPool.Count; i++) if (_enemyPool[i].Active) ec++;
            for (int i = 0; i < _bulletPool.Count; i++) if (_bulletPool[i].Active) bc++;
            for (int i = 0; i < _fxPool.Count; i++) if (_fxPool[i].Active) fc++;
            for (int i = 0; i < _particlePool.Count; i++) if (_particlePool[i].Active) pc++;
            ActiveEnemyCount = ec;
            ActiveBulletCount = bc;
            ActiveFxCount = fc;
            ActiveParticleCount = pc;
            if (ec > MaxEnemyCountSeen) MaxEnemyCountSeen = ec;
            if (bc > MaxBulletCountSeen) MaxBulletCountSeen = bc;
            if (fc > MaxFxCountSeen) MaxFxCountSeen = fc;
            if (pc > MaxParticleCountSeen) MaxParticleCountSeen = pc;
        }

        private Sprite[] GetClimbFrames(EnemyKind kind)
        {
            return kind switch
            {
                EnemyKind.Normal => Catalog.GetSequence("enemy_normal_climb", 4),
                EnemyKind.Fast => Catalog.GetSequence("enemy_fast_climb", 4),
                EnemyKind.Shield => Catalog.GetSequence("enemy_shield_climb", 4),
                // Boss always renders vivid winged purple boss_dragon.png instead of pale-grey climb sheet
                EnemyKind.Boss => null,
                _ => null
            };
        }

        private Sprite GetEnemySprite(EnemyKind kind)
        {
            return kind switch
            {
                EnemyKind.Normal => Catalog.Get("enemy_normal"),
                EnemyKind.Fast => Catalog.Get("enemy_fast"),
                EnemyKind.Armor => Catalog.Get("enemy_armor"),
                EnemyKind.Shield => Catalog.Get("enemy_shield"),
                EnemyKind.Explosive => Catalog.Get("enemy_explosive"),
                EnemyKind.Boss => Catalog.Get("boss_dragon"),
                EnemyKind.Webber => Catalog.Get("enemy_flying") ?? Catalog.Get("enemy_fast"),
                EnemyKind.Jammer => Catalog.Get("enemy_healer") ?? Catalog.Get("enemy_normal"),
                EnemyKind.RhythmArmor => Catalog.Get("enemy_elite") ?? Catalog.Get("enemy_armor"),
                EnemyKind.Drummer => Catalog.Get("enemy_breaker") ?? Catalog.Get("enemy_armor"),
                EnemyKind.CountdownBomb => Catalog.Get("enemy_explosive"),
                _ => Catalog.Get("enemy_normal")
            };
        }

        private static Sprite CreateWallCrackSprite(int w, int h, int stage)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var clear = new Color(0, 0, 0, 0);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, clear);

            // Deterministic jagged lightning-like stone cracks scaling with stage 1..3
            int branches = stage == 1 ? 3 : (stage == 2 ? 6 : 10);
            var rng = new System.Random(101 + stage * 37);
            for (int b = 0; b < branches; b++)
            {
                float x = (float)(w * (0.14 + 0.72 * rng.NextDouble()));
                float y = (float)(h * (0.28 + 0.56 * rng.NextDouble()));
                int segs = 12 + stage * 6;
                float dx = (float)(rng.NextDouble() * 2.0 - 1.0) * 3.5f;
                float dy = (float)(rng.NextDouble() * 2.0 - 1.0) * 3.5f;
                for (int s = 0; s < segs; s++)
                {
                    int px = Mathf.Clamp((int)x, 1, w - 2);
                    int py = Mathf.Clamp((int)y, 1, h - 2);
                    tex.SetPixel(px, py, Color.white);
                    tex.SetPixel(px + 1, py, new Color(1, 1, 1, 0.85f));
                    if (stage >= 2) tex.SetPixel(px, py + 1, new Color(1, 1, 1, 0.65f));
                    x += dx + (float)(rng.NextDouble() * 4.0 - 2.0);
                    y += dy + (float)(rng.NextDouble() * 4.0 - 2.0);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        private SpriteRenderer CreateLayer(string name, Sprite sp, Vector3 pos, Vector3 targetSizeOrScale, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = order;
            if (sp != null && (name.StartsWith("BG_") || name == "SkyMountainBlend" || name == "WallShadowGrad"))
                FitSpriteToSize(sr, targetSizeOrScale.x, targetSizeOrScale.y);
            else
                go.transform.localScale = targetSizeOrScale;
            return sr;
        }

        private static void FitSpriteToSize(SpriteRenderer sr, float width, float height)
        {
            if (sr.sprite == null) return;
            var b = sr.sprite.bounds.size;
            sr.transform.localScale = new Vector3(width / Mathf.Max(0.01f, b.x), height / Mathf.Max(0.01f, b.y), 1f);
        }

        private static Sprite CreateSolidSprite(Color c)
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var cols = new Color[16];
            for (int i = 0; i < 16; i++) cols[i] = c;
            tex.SetPixels(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        }

        private static Sprite CreateCircleSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                    float a = Mathf.Clamp01(1f - d * d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite CreateSolidDiscSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                    float a = Mathf.Clamp01((1f - d) * 14f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite CreateRingSprite(int size, float innerR, float outerR)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float r = size * 0.5f;
            float mid = (innerR + outerR) * 0.5f;
            float halfW = (outerR - innerR) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                    float distFromMid = Mathf.Abs(d - mid);
                    float a = Mathf.Clamp01((halfW - distFromMid) * 28f + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite CreateBeamSprite(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float vy = Mathf.Abs((y + 0.5f) / h - 0.5f) * 2f;
                float ay = Mathf.Clamp01(1f - vy * vy);
                for (int x = 0; x < w; x++)
                {
                    float vx = Mathf.Abs((x + 0.5f) / w - 0.5f) * 2f;
                    float ax = Mathf.Clamp01((1f - vx) * 5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, ay * ax));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), h);
        }

        private static Sprite CreateVerticalMistSprite(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h; // 0 bottom -> 1 top
                float a = Mathf.Sin(ny * Mathf.PI);
                a = a * a;
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), h);
        }

        private static Sprite CreateStarSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float c = (size - 1) * 0.5f;
            float outerR = size * 0.46f;
            float innerR = size * 0.20f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx) - Mathf.PI * 0.5f;
                    // 5-point star radius envelope
                    float sector = Mathf.PI * 2f / 5f;
                    float a = Mathf.Repeat(ang, sector) - sector * 0.5f;
                    float t = Mathf.Abs(a) / (sector * 0.5f);
                    float rLimit = Mathf.Lerp(innerR, outerR, t);
                    float alpha = Mathf.Clamp01((rLimit - dist) * 1.4f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite CreateTopShadowGradSprite(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h; // 1 top -> 0 bottom
                float a = ny * ny;
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), h);
        }
    }
}
