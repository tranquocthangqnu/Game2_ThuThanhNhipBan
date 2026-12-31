using System.Collections.Generic;
using UnityEngine;
using Game2.Core;

namespace Game2.Gameplay
{
    public class EnemyUnit
    {
        public GameObject Go;
        public SpriteRenderer Body;
        public SpriteRenderer OutlineBackdrop;
        public SpriteRenderer Shadow;
        public SpriteRenderer ClimbHalo;
        public SpriteRenderer CoreGlow;
        public SpriteRenderer CorePinpoint;
        public SpriteRenderer ShieldOverlay;
        public SpriteRenderer FreezeOverlay;
        public SpriteRenderer WeakpointOverlay;
        public SpriteRenderer TelegraphHalo;
        public SpriteRenderer EliteRim;
        public SpriteRenderer CrownBadge;
        public SpriteRenderer ClimbWarningBg;
        public TMPro.TextMeshPro ClimbWarning;
        public TMPro.TextMeshPro SpecialBadgeTmp;
        public GameObject BossSlamZoneRoot;
        public SpriteRenderer BossSlamZoneFill;
        public SpriteRenderer BossSlamZoneRing;
        public GameObject BossTelegraphRoot;
        public SpriteRenderer BossTelegraphBarBg;
        public SpriteRenderer BossTelegraphBarFill;
        public TMPro.TextMeshPro BossTelegraphLabel;
        public GameObject BossStunRoot;
        public SpriteRenderer BossStunRing;
        public SpriteRenderer[] BossStunStars;
        public TMPro.TextMeshPro BossStunLabel;
        public Transform HpBarRoot;
        public SpriteRenderer HpBarFill;

        public EnemyStatDef Def;
        public bool Active;
        public float Hp;
        public float MaxHp;
        public bool HasShield;
        public bool Climbing;
        public float AttackTimer;
        public float StunTimer;
        public float HitFlashTimer;
        public float AnimTimer;
        public int WeakpointGreatHits;
        public float X;
        public float Y;
        public float BaseScale;
        public Sprite[] ClimbFrames;

        // Đợt A extended enemy states
        public bool IsElite;
        public bool IsChieftain;
        public EnemyAffix Affix1;
        public EnemyAffix Affix2;
        public float SlowTimer;
        public float FreezeTimer;
        public int IceStacks;
        public float ArmorShredTimer;
        public float PreBiteTimer;
        public int BombBeatsLeft;
        public int WebTargetSlot = -1;
        public int WebGreatHitsLeft;
        public bool ParryWindowActive;
        public bool HasSplitOnce;
        public string LastSpecialBadgeText;
    }

    public class ProjectileUnit
    {
        public GameObject Go;
        public SpriteRenderer Sr;
        public bool Active;
        public bool FromHero;
        public bool IsCannon;
        public bool IsIce;
        public bool IsLightning;
        public bool IsShrapnel;
        public bool Pierce;
        public bool BeatEmpowered;
        public int PierceLeft;
        public float Speed;
        public float Damage;
        public float BlastRadius;
        public float Knockback;
        public RhythmGrade Grade;
        public Vector3 TargetPos;
        public EnemyUnit Target;
        public float Life;
        public readonly HashSet<EnemyUnit> HitSet = new HashSet<EnemyUnit>();
    }

    public class FxUnit
    {
        public GameObject Go;
        public SpriteRenderer Sr;
        public bool Active;
        public float Age;
        public float Duration;
        public Vector3 StartScale;
        public Vector3 EndScale;
        public Color StartColor;
        public bool DriftUp;
    }

    public class ParticleUnit
    {
        public GameObject Go;
        public SpriteRenderer Sr;
        public bool Active;
        public float Age;
        public float Duration;
        public Vector3 Velocity;
        public float Drag;
        public float SpinSpeed;
        public Vector3 StartScale;
        public Vector3 EndScale;
        public Color StartColor;
        public Color EndColor;
        public bool UseBeamRotation;
    }

    public class TowerSlotView
    {
        public int SlotIndex;
        public TowerKind Kind = TowerKind.None;
        public int Level; // 0 = empty, 1..3
        public float FireTimer;
        public float Recoil;
        public float EmpowerTimer;
        public float AmbientParticleTimer;
        public bool Webbed;
        public int WebHitsLeft;
        public Vector3 BasePos;
        public GameObject Go;
        public SpriteRenderer Sr;
        public SpriteRenderer Muzzle;
        public SpriteRenderer Pedestal;
        public SpriteRenderer PedestalRim;
        public TMPro.TextMeshPro ElementBadgeTmp;
        public SpriteRenderer WebOverlay;
    }

    public class DamagePopup
    {
        public GameObject Go;
        public TMPro.TextMeshPro Tmp;
        public bool Active;
        public float Age;
        public float Duration;
        public int AccumulatedDamage;
        public EnemyUnit Anchor;
    }
}
