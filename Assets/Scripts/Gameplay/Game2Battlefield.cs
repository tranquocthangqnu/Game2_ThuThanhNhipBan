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

        // World coordinates for orthographicSize = 8 (vertical -8..+8, 9:16 width -4.5..+4.5)
        public const float WallTopY = 3.20f;
        public const float WallFootY = 0.85f;
        public const float SpawnY = -7.0f;
        public const float LaneHalfWidth = 3.25f;
        public const float WorldWidth = 9.0f;

        private Transform _root;
        private SpriteRenderer _skySr, _mountainSr, _courtyardSr, _wallSr, _wallDangerSr, _heroSr;
        private SpriteRenderer _rhythmTargetRing, _judgmentPopupSr;
        private float _wallDangerTimer;
        private Vector3 _lastRingPos = new Vector3(0f, 0f, 0f);
        private float _judgmentPopupTimer;
        private float _heroAnimTimer;
        private float _heroShootPoseTimer;
        private float _heroUltPoseTimer;
        private float _shakeTimer;
        private Vector3 _camBasePos;
        private Camera _cam;

        private Sprite[] _heroIdleFrames;
        private Sprite[] _heroShootFrames;
        private Sprite _heroUltSprite;
        private Sprite _wallFullSprite;
        private Sprite _wallDamagedSprite;
        private Sprite _towerMachineSprite;
        private Sprite _towerCannonSprite;

        private readonly List<EnemyUnit> _enemyPool = new List<EnemyUnit>();
        private readonly List<ProjectileUnit> _bulletPool = new List<ProjectileUnit>();
        private readonly List<FxUnit> _fxPool = new List<FxUnit>();
        private readonly List<DamagePopup> _popupPool = new List<DamagePopup>();
        public readonly TowerSlotView[] Towers = new TowerSlotView[2];

        private Sprite _whitePixelSprite;
        private Sprite _circleSprite;

        public int ActiveEnemyCount { get; private set; }
        public int ActiveBulletCount { get; private set; }
        public int ActiveFxCount { get; private set; }
        public int MaxEnemyCountSeen { get; private set; }
        public int MaxBulletCountSeen { get; private set; }
        public int MaxFxCountSeen { get; private set; }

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

            _heroIdleFrames = catalog.GetSequence("hero_idle", 4);
            _heroShootFrames = catalog.GetSequence("hero_shoot", 4);
            _heroUltSprite = catalog.Get("hero_ultimate");
            _wallFullSprite = catalog.Get("bg_wall_front");
            _wallDamagedSprite = catalog.Get("wall_damaged");
            _towerMachineSprite = catalog.Get("tower_machine");
            _towerCannonSprite = catalog.Get("tower_cannon");

            BuildEnvironment();
            BuildHeroAndTowers();
            BuildPools();
        }

        public static void FitCameraToAspect(Camera cam, float aspect)
        {
            if (cam == null) return;
            cam.orthographicSize = Mathf.Max(8.0f, 4.55f / Mathf.Max(0.35f, aspect));
        }

        public void TriggerWallDangerFlash(float duration = 0.28f)
        {
            // Keep screen/wall clean without red horizontal rectangle obscuring climbing enemies.
            _wallDangerTimer = 0f;
            if (_wallDangerSr != null) _wallDangerSr.color = new Color(1f, 0.16f, 0.12f, 0f);
        }

        private void BuildEnvironment()
        {
            // Sky & islands behind upper fortress
            _skySr = CreateLayer("BG_Sky", Catalog.Get("bg_sky_islands"), new Vector3(0f, 6.2f, 0f), new Vector3(13.5f, 6.8f, 1f), -50);
            _mountainSr = CreateLayer("BG_Mountains", Catalog.Get("bg_mountains_waterfalls"), new Vector3(0f, 4.9f, 0f), new Vector3(13.0f, 4.6f, 1f), -40);

            // Sealed stone courtyard below wall
            _courtyardSr = CreateLayer("BG_Courtyard", Catalog.Get("bg_stone_courtyard"), new Vector3(0f, -3.7f, 0f), new Vector3(12.2f, 12.2f, 1f), -30);

            // Complete solid fortress wall (completely sealed bottom — zero black gaps/tunnels)
            _wallSr = CreateLayer("BG_WallFront", _wallFullSprite, new Vector3(0f, 2.55f, 0f), new Vector3(11.4f, 4.35f, 1f), -10);

            // Red danger flash overlay on top wall when enemies attack
            _wallDangerSr = CreateLayer("WallDangerFlash", _whitePixelSprite, new Vector3(0f, 3.15f, 0f), new Vector3(11.4f, 0.72f, 1f), 11);
            _wallDangerSr.color = new Color(1f, 0.18f, 0.12f, 0f);

            // Solid dark stone foundation trim right where courtyard meets wall
            var seam = CreateLayer("WallSeam", _whitePixelSprite, new Vector3(0f, 0.72f, 0f), new Vector3(10.8f, 0.35f, 1f), -12);
            seam.color = new Color(0.18f, 0.22f, 0.28f, 0.75f);

            // Side crystal decorations framing the courtyard cleanly without blocking lanes
            var crys = Catalog.Get("deco_crystal");
            if (crys != null)
            {
                CreateLayer("Deco_Crystal_L1", crys, new Vector3(-4.05f, -1.6f, 0f), new Vector3(0.72f, 0.72f, 1f), -8);
                var r1 = CreateLayer("Deco_Crystal_R1", crys, new Vector3(4.05f, -1.6f, 0f), new Vector3(0.72f, 0.72f, 1f), -8);
                r1.flipX = true;
                CreateLayer("Deco_Crystal_L2", crys, new Vector3(-4.15f, -5.0f, 0f), new Vector3(0.84f, 0.84f, 1f), -7);
                var r2 = CreateLayer("Deco_Crystal_R2", crys, new Vector3(4.15f, -5.0f, 0f), new Vector3(0.84f, 0.84f, 1f), -7);
                r2.flipX = true;
            }
        }

        private void BuildHeroAndTowers()
        {
            // Hero standing prominently in the center of the wall battlement (-14% scale so never crowds towers)
            var heroGo = new GameObject("Hero");
            heroGo.transform.SetParent(_root, false);
            heroGo.transform.position = new Vector3(0f, 3.55f, 0f);
            _heroSr = heroGo.AddComponent<SpriteRenderer>();
            _heroSr.sprite = _heroIdleFrames[0] != null ? _heroIdleFrames[0] : Catalog.Get("hero_idle");
            _heroSr.sortingOrder = 15;
            heroGo.transform.localScale = Vector3.one * 0.82f;

            // Subtle contact shadow under hero
            var heroShadow = CreateLayer("HeroShadow", _circleSprite, new Vector3(0f, 3.58f, 0f), new Vector3(1.42f, 0.40f, 1f), 14);
            heroShadow.color = new Color(0f, 0f, 0f, 0.46f);

            // Compact judgment popup anchored near active rhythm ring (never obscures enemy)
            var judgeGo = new GameObject("JudgmentPopup");
            judgeGo.transform.SetParent(_root, false);
            judgeGo.transform.position = new Vector3(0f, 5.2f, 0f);
            _judgmentPopupSr = judgeGo.AddComponent<SpriteRenderer>();
            _judgmentPopupSr.sortingOrder = 60;
            _judgmentPopupSr.enabled = false;

            // Target reticle + shrinking rhythm ring on enemy
            var ringGo = new GameObject("TargetRhythmRing");
            ringGo.transform.SetParent(_root, false);
            _rhythmTargetRing = ringGo.AddComponent<SpriteRenderer>();
            _rhythmTargetRing.sprite = Catalog.Get("fx_rhythm_ring");
            _rhythmTargetRing.sortingOrder = 40;
            _rhythmTargetRing.enabled = false;

            // Two fixed tower slots inward so never clipped on 9:16, 9:19.5, 9:20
            Vector3[] slotPositions = { new Vector3(-2.55f, 3.45f, 0f), new Vector3(2.55f, 3.45f, 0f) };
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject($"TowerSlot_{i}");
                go.transform.SetParent(_root, false);
                go.transform.position = slotPositions[i];
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 12;

                var muzzleGo = new GameObject("Muzzle");
                muzzleGo.transform.SetParent(go.transform, false);
                muzzleGo.transform.localPosition = new Vector3(0f, -0.35f, 0f);
                var mSr = muzzleGo.AddComponent<SpriteRenderer>();
                mSr.sprite = Catalog.Get("fx_muzzle");
                mSr.sortingOrder = 22;
                mSr.enabled = false;

                Towers[i] = new TowerSlotView
                {
                    SlotIndex = i,
                    Kind = TowerKind.None,
                    Level = 0,
                    BasePos = slotPositions[i],
                    Go = go,
                    Sr = sr,
                    Muzzle = mSr
                };
            }
        }

        private void BuildPools()
        {
            var poolRoot = new GameObject("Pools").transform;
            poolRoot.SetParent(_root, false);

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

                var body = go.AddComponent<SpriteRenderer>();
                body.sortingOrder = 5;

                var shield = new GameObject("Shield").AddComponent<SpriteRenderer>();
                shield.transform.SetParent(go.transform, false);
                shield.transform.localPosition = new Vector3(0f, 0.65f, 0f);
                shield.transform.localScale = Vector3.one * 0.48f;
                shield.sprite = Catalog.Get("fx_ice");
                shield.color = new Color(0.35f, 0.85f, 1f, 0.65f);
                shield.sortingOrder = 7;
                shield.enabled = false;

                var telegraph = new GameObject("TelegraphHalo").AddComponent<SpriteRenderer>();
                telegraph.transform.SetParent(go.transform, false);
                telegraph.transform.localPosition = new Vector3(0f, 0.10f, 0f);
                telegraph.transform.localScale = new Vector3(1.35f, 0.42f, 1f);
                telegraph.sprite = _circleSprite;
                telegraph.color = new Color(1f, 0.16f, 0.16f, 0f);
                telegraph.sortingOrder = 3;
                telegraph.enabled = false;

                var weak = new GameObject("Weakpoint").AddComponent<SpriteRenderer>();
                weak.transform.SetParent(go.transform, false);
                weak.transform.localPosition = new Vector3(0f, 0.72f, 0f);
                weak.transform.localScale = Vector3.one * 0.22f;
                weak.sprite = Catalog.Get("fx_weakpoint");
                weak.sortingOrder = 14;
                weak.enabled = false;

                var warnBgGo = new GameObject("ClimbWarningBg");
                warnBgGo.transform.SetParent(go.transform, false);
                warnBgGo.transform.localPosition = new Vector3(0f, 1.85f, 0f);
                warnBgGo.transform.localScale = Vector3.one * 0.68f;
                var warnBg = warnBgGo.AddComponent<SpriteRenderer>();
                warnBg.sprite = _circleSprite;
                warnBg.color = new Color(0.95f, 0.12f, 0.12f, 0.98f);
                warnBg.sortingOrder = 26;
                warnBgGo.SetActive(false);

                var warnGo = new GameObject("ClimbWarning");
                warnGo.transform.SetParent(warnBgGo.transform, false);
                warnGo.transform.localPosition = Vector3.zero;
                var warnTmp = warnGo.AddComponent<TMPro.TextMeshPro>();
                VietnameseFontHelper.ApplyTo(warnTmp);
                warnTmp.text = "!";
                warnTmp.fontSize = 7.4f;
                warnTmp.fontStyle = TMPro.FontStyles.Bold;
                warnTmp.color = new Color(1f, 0.96f, 0.33f, 1f);
                warnTmp.outlineWidth = 0.22f;
                warnTmp.outlineColor = Color.black;
                warnTmp.alignment = TMPro.TextAlignmentOptions.Center;
                warnTmp.sortingOrder = 27;
                warnTmp.rectTransform.sizeDelta = new Vector2(1.0f, 1.0f);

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
                    Shadow = shadow,
                    ShieldOverlay = shield,
                    WeakpointOverlay = weak,
                    TelegraphHalo = telegraph,
                    ClimbWarningBg = warnBg,
                    ClimbWarning = warnTmp,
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
                sr.sortingOrder = 35;
                _fxPool.Add(new FxUnit { Go = go, Sr = sr });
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
                tmp.outlineWidth = 0.25f;
                tmp.outlineColor = Color.black;
                tmp.sortingOrder = 55;
                tmp.rectTransform.sizeDelta = new Vector2(3f, 1f);
                _popupPool.Add(new DamagePopup { Go = go, Tmp = tmp });
            }
        }

        public void SetWallVisual(float hpRatio)
        {
            if (_wallSr == null) return;
            if (hpRatio < 0.5f && _wallDamagedSprite != null)
            {
                _wallSr.sprite = _wallDamagedSprite;
                _wallSr.transform.localScale = new Vector3(1.82f, 0.90f, 1f);
            }
            else
            {
                _wallSr.sprite = _wallFullSprite;
                FitSpriteToSize(_wallSr, 10.6f, 4.35f);
            }
        }

        public void SetTower(int slotIndex, TowerKind kind, int level)
        {
            if (slotIndex < 0 || slotIndex >= Towers.Length) return;
            var t = Towers[slotIndex];
            t.Kind = kind;
            t.Level = level;
            t.FireTimer = 0.25f;

            if (kind == TowerKind.None || level <= 0)
            {
                t.Sr.sprite = null;
                t.Sr.enabled = false;
                return;
            }

            t.Sr.enabled = true;
            t.Sr.sprite = kind == TowerKind.MachineGun ? _towerMachineSprite : _towerCannonSprite;
            float sc = kind == TowerKind.MachineGun ? (0.62f + level * 0.05f) : (0.58f + level * 0.05f);
            t.Go.transform.localScale = Vector3.one * sc;
            t.Sr.color = level >= 3 ? new Color(1f, 0.96f, 0.8f) : Color.white;
        }

        public void ClearAllDynamicEntities()
        {
            for (int i = 0; i < _enemyPool.Count; i++) { _enemyPool[i].Active = false; _enemyPool[i].Go.SetActive(false); }
            for (int i = 0; i < _bulletPool.Count; i++) { _bulletPool[i].Active = false; _bulletPool[i].Go.SetActive(false); }
            for (int i = 0; i < _fxPool.Count; i++) { _fxPool[i].Active = false; _fxPool[i].Go.SetActive(false); }
            for (int i = 0; i < _popupPool.Count; i++) { _popupPool[i].Active = false; _popupPool[i].Go.SetActive(false); }
            ActiveEnemyCount = 0;
            ActiveBulletCount = 0;
            ActiveFxCount = 0;
            if (_rhythmTargetRing != null) _rhythmTargetRing.enabled = false;
            if (_judgmentPopupSr != null) _judgmentPopupSr.enabled = false;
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
                e.X = Mathf.Clamp(xPos, -LaneHalfWidth, LaneHalfWidth);
                e.Y = yPos;

                e.ClimbFrames = GetClimbFrames(def.kind);
                e.Body.sprite = (e.ClimbFrames != null && e.ClimbFrames[0] != null) ? e.ClimbFrames[0] : GetEnemySprite(def.kind);
                e.Body.color = Color.white;

                e.BaseScale = def.kind switch
                {
                    EnemyKind.Boss => 1.70f,
                    EnemyKind.Armor => 0.78f,
                    EnemyKind.Shield => 0.68f,
                    EnemyKind.Explosive => 0.70f,
                    EnemyKind.Fast => 0.70f,
                    _ => 0.72f
                };

                e.ShieldOverlay.enabled = e.HasShield;
                e.WeakpointOverlay.enabled = def.kind == EnemyKind.Boss;
                if (e.TelegraphHalo != null) e.TelegraphHalo.enabled = def.kind == EnemyKind.Boss;
                if (e.ClimbWarningBg != null) e.ClimbWarningBg.gameObject.SetActive(false);
                e.HpBarRoot.gameObject.SetActive(def.kind != EnemyKind.Boss); // Boss uses top HUD bar
                UpdateEnemyVisualTransform(e);
                e.Go.SetActive(true);

                RecountActive();
                return e;
            }
            return null;
        }

        public List<EnemyUnit> GetActiveEnemies()
        {
            var list = new List<EnemyUnit>(ActiveEnemyCount);
            for (int i = 0; i < _enemyPool.Count; i++)
                if (_enemyPool[i].Active) list.Add(_enemyPool[i]);
            return list;
        }

        public EnemyUnit PickPriorityTarget()
        {
            EnemyUnit best = null;
            float bestScore = float.MinValue;
            for (int i = 0; i < _enemyPool.Count; i++)
            {
                var e = _enemyPool[i];
                if (!e.Active) continue;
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

        public void ShowJudgment(RhythmGrade grade)
        {
            if (_judgmentPopupSr == null) return;
            string key = grade == RhythmGrade.Great ? "fx_great" : (grade == RhythmGrade.Good ? "fx_good" : "fx_miss");
            _judgmentPopupSr.sprite = Catalog.Get(key);
            _judgmentPopupSr.enabled = _judgmentPopupSr.sprite != null;
            _judgmentPopupSr.transform.localScale = Vector3.one * (grade == RhythmGrade.Great ? 0.48f : 0.42f);
            _judgmentPopupSr.transform.position = new Vector3(Mathf.Clamp(_lastRingPos.x, -2.6f, 2.6f), Mathf.Clamp(_lastRingPos.y + 1.05f, -5.0f, 5.4f), 0f);
            _judgmentPopupSr.color = Color.white;
            _judgmentPopupTimer = 0.50f;
        }

        public void ShowCalloutText(Vector3 pos, string text, Color color)
        {
            for (int i = 0; i < _popupPool.Count; i++)
            {
                var p = _popupPool[i];
                if (p.Active) continue;
                p.Active = true;
                p.Age = 0f;
                p.Duration = 0.72f;
                p.AccumulatedDamage = 0;
                p.Anchor = null;
                p.Tmp.text = text;
                p.Tmp.color = color;
                p.Go.transform.position = pos + new Vector3(0f, 1.35f, 0f);
                p.Go.SetActive(true);
                return;
            }
        }

        public void SpawnProjectile(Vector3 start, EnemyUnit target, bool fromHero, bool isCannon, bool pierce, float speed, float damage, float blastRadius, float knockback, RhythmGrade grade)
        {
            for (int i = 0; i < _bulletPool.Count; i++)
            {
                var b = _bulletPool[i];
                if (b.Active) continue;

                b.Active = true;
                b.FromHero = fromHero;
                b.IsCannon = isCannon;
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
                b.Sr.sprite = Catalog.Get(isCannon ? "fx_explosion" : "fx_bullet");
                b.Sr.color = fromHero ? (grade == RhythmGrade.Great ? new Color(1f, 0.92f, 0.35f) : Color.white) : (isCannon ? new Color(1f, 0.65f, 0.2f) : new Color(0.75f, 0.95f, 1f));
                b.Go.transform.localScale = Vector3.one * (isCannon ? 0.22f : (fromHero ? 0.36f : 0.22f));
                b.Go.SetActive(true);
                RecountActive();
                return;
            }
        }

        public void SpawnFx(string spriteKey, Vector3 pos, float duration, float startScale, float endScale, Color tint, bool driftUp = false)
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
                fx.Go.transform.position = pos;
                fx.Go.transform.localScale = fx.StartScale;
                fx.Go.SetActive(true);
                RecountActive();
                return;
            }
        }

        public void AddDamagePopup(EnemyUnit enemy, int dmg, Color color)
        {
            if (dmg <= 0 || enemy == null) return;
            OnDamagePopupHint?.Invoke(enemy.Def.displayName, dmg);

            // Aggregate onto existing popup anchored to same enemy if fresh
            for (int i = 0; i < _popupPool.Count; i++)
            {
                var p = _popupPool[i];
                if (p.Active && p.Anchor == enemy && p.Age < 0.28f)
                {
                    p.AccumulatedDamage += dmg;
                    p.Tmp.text = p.AccumulatedDamage.ToString();
                    p.Tmp.color = color;
                    return;
                }
            }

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
                p.Tmp.color = color;
                p.Go.transform.position = enemy.Go.transform.position + new Vector3(UnityEngine.Random.Range(-0.25f, 0.25f), 1.35f, 0f);
                p.Go.SetActive(true);
                return;
            }
        }

        public void ShakeScreen(float duration = 0.14f)
        {
            if (!IsLowQuality) _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        public void TickVisuals(float dt, EnemyUnit target, float beatProgress01)
        {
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

            // Tower recoil recovery
            for (int i = 0; i < Towers.Length; i++)
            {
                var t = Towers[i];
                if (t.Recoil > 0f)
                {
                    t.Recoil = Mathf.Max(0f, t.Recoil - dt * 6f);
                    t.Go.transform.position = t.BasePos + Vector3.up * (t.Recoil * 0.18f);
                    t.Muzzle.enabled = t.Recoil > 0.55f;
                }
                else if (t.Muzzle != null) t.Muzzle.enabled = false;
            }

            // Wall red danger flash fade
            if (_wallDangerSr != null)
            {
                if (_wallDangerTimer > 0f)
                {
                    _wallDangerTimer -= dt;
                    float a = Mathf.Clamp01(_wallDangerTimer / 0.28f) * 0.45f;
                    _wallDangerSr.color = new Color(1f, 0.16f, 0.12f, a);
                }
                else
                {
                    _wallDangerSr.color = new Color(1f, 0.16f, 0.12f, 0f);
                }
            }

            // Judgment popup fade right above rhythm ring
            if (_judgmentPopupTimer > 0f)
            {
                _judgmentPopupTimer -= dt;
                float t = Mathf.Clamp01(_judgmentPopupTimer / 0.42f);
                _judgmentPopupSr.color = new Color(1f, 1f, 1f, t);
                _judgmentPopupSr.transform.position += Vector3.up * (dt * 0.55f);
                if (_judgmentPopupTimer <= 0f) _judgmentPopupSr.enabled = false;
            }

            // Target rhythm ring contracts cleanly with high contrast
            if (target != null && target.Active)
            {
                _rhythmTargetRing.enabled = true;
                _lastRingPos = target.Go.transform.position + Vector3.up * 0.55f;
                _rhythmTargetRing.transform.position = _lastRingPos;
                float ringScale = Mathf.Lerp(0.66f, 0.30f, beatProgress01);
                _rhythmTargetRing.transform.localScale = Vector3.one * ringScale;
                _rhythmTargetRing.color = beatProgress01 > 0.84f || beatProgress01 < 0.12f
                    ? new Color(1f, 0.92f, 0.25f, 0.92f)
                    : new Color(0.32f, 0.96f, 1f, 0.72f);
            }
            else
            {
                _rhythmTargetRing.enabled = false;
            }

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

            // Update Popups
            for (int i = 0; i < _popupPool.Count; i++)
            {
                var p = _popupPool[i];
                if (!p.Active) continue;
                p.Age += dt;
                p.Go.transform.position += Vector3.up * (dt * 1.35f);
                var c = p.Tmp.color;
                p.Tmp.color = new Color(c.r, c.g, c.b, 1f - Mathf.Clamp01(p.Age / p.Duration));
                if (p.Age >= p.Duration)
                {
                    p.Active = false;
                    p.Go.SetActive(false);
                }
            }

            // Camera micro-shake
            if (_cam != null)
            {
                if (_shakeTimer > 0f)
                {
                    _shakeTimer -= dt;
                    _cam.transform.position = _camBasePos + new Vector3(UnityEngine.Random.Range(-0.12f, 0.12f), UnityEngine.Random.Range(-0.12f, 0.12f), 0f);
                }
                else
                {
                    _cam.transform.position = _camBasePos;
                }
            }

            RecountActive();
        }

        public void UpdateEnemyVisualTransform(EnemyUnit e)
        {
            // Subtle vertical step bounce synced to animation timer so enemies step instead of sliding
            float bounce = e.StunTimer > 0f ? 0f : Mathf.Abs(Mathf.Sin(e.AnimTimer * 1.4f)) * 0.06f;
            e.Go.transform.position = new Vector3(e.X, e.Y + bounce, 0f);
            // Perspective depth scaling: slightly smaller near wall foot, larger near bottom
            float depth = Mathf.InverseLerp(WallTopY, SpawnY, e.Y);
            float scale = e.BaseScale * Mathf.Lerp(0.88f, 1.12f, depth);
            e.Go.transform.localScale = Vector3.one * scale;

            int order = Mathf.Clamp(Mathf.RoundToInt((10f - e.Y) * 2f), 2, 24);
            e.Body.sortingOrder = order;
            e.Shadow.sortingOrder = order - 1;
            e.ShieldOverlay.sortingOrder = order + 1;
            e.WeakpointOverlay.sortingOrder = order + 3;
            if (e.TelegraphHalo != null)
            {
                e.TelegraphHalo.sortingOrder = order - 1;
                if (e.Def.kind == EnemyKind.Boss && e.StunTimer <= 0f)
                {
                    float pulse = 0.28f + 0.18f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f));
                    e.TelegraphHalo.enabled = true;
                    e.TelegraphHalo.color = new Color(1f, 0.16f, 0.14f, pulse);
                    float s = 1.32f + 0.14f * Mathf.Sin(Time.unscaledTime * 5f);
                    e.TelegraphHalo.transform.localScale = new Vector3(s, s * 0.32f, 1f);
                }
                else
                {
                    e.TelegraphHalo.enabled = false;
                }
            }
            if (e.Def.kind == EnemyKind.Boss && e.WeakpointOverlay.enabled)
            {
                float wp = 0.20f + 0.04f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 7f));
                e.WeakpointOverlay.transform.localScale = Vector3.one * wp;
                e.WeakpointOverlay.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            }
            if (e.ClimbWarningBg != null)
            {
                bool showWarn = e.Climbing && e.Def.kind != EnemyKind.Boss;
                e.ClimbWarningBg.gameObject.SetActive(showWarn);
                if (showWarn)
                {
                    float wp = 0.86f + 0.14f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 8f));
                    e.ClimbWarningBg.color = new Color(0.95f, 0.12f, 0.12f, wp);
                    e.ClimbWarningBg.sortingOrder = order + 6;
                    if (e.ClimbWarning != null) e.ClimbWarning.sortingOrder = order + 7;
                }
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
            RecountActive();
        }

        public List<ProjectileUnit> GetActiveProjectiles()
        {
            return _bulletPool;
        }

        public Vector3 GetHeroMuzzlePos() => new Vector3(0.3f, 3.85f, 0f);

        private void RecountActive()
        {
            int ec = 0, bc = 0, fc = 0;
            for (int i = 0; i < _enemyPool.Count; i++) if (_enemyPool[i].Active) ec++;
            for (int i = 0; i < _bulletPool.Count; i++) if (_bulletPool[i].Active) bc++;
            for (int i = 0; i < _fxPool.Count; i++) if (_fxPool[i].Active) fc++;
            ActiveEnemyCount = ec;
            ActiveBulletCount = bc;
            ActiveFxCount = fc;
            if (ec > MaxEnemyCountSeen) MaxEnemyCountSeen = ec;
            if (bc > MaxBulletCountSeen) MaxBulletCountSeen = bc;
            if (fc > MaxFxCountSeen) MaxFxCountSeen = fc;
        }

        private Sprite[] GetClimbFrames(EnemyKind kind)
        {
            return kind switch
            {
                EnemyKind.Normal => Catalog.GetSequence("enemy_normal_climb", 4),
                EnemyKind.Fast => Catalog.GetSequence("enemy_fast_climb", 4),
                EnemyKind.Shield => Catalog.GetSequence("enemy_shield_climb", 4),
                EnemyKind.Boss => Catalog.GetSequence("boss_climb", 4),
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
                _ => Catalog.Get("enemy_normal")
            };
        }

        private SpriteRenderer CreateLayer(string name, Sprite sp, Vector3 pos, Vector3 targetSizeOrScale, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = order;
            if (sp != null && (name.StartsWith("BG_") || name == "WallSeam"))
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
    }
}
