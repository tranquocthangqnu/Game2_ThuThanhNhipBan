namespace Game2.Core
{
    public struct HitResolution
    {
        public float FinalDamage;
        public bool BrokeShield;
        public bool TriggeredChainExplosion;
        public bool TriggeredBossStun;
        public bool WasBlockedByShield;
    }

    public static class CombatRules
    {
        public static bool CanSpendGold(int currentGold, int cost) => currentGold >= cost;

        public static bool TrySpendGold(ref int currentGold, int cost)
        {
            if (currentGold < cost) return false;
            currentGold -= cost;
            return true;
        }

        public static HitResolution ResolveHeroHit(
            EnemyStatDef enemy,
            ref float currentHp,
            ref bool hasShield,
            ref int weakpointGreatHits,
            float heroBaseDamage,
            RhythmGrade grade,
            bool weakpointActive)
        {
            var res = new HitResolution();
            float mult = grade == RhythmGrade.Great ? 1.5f : (grade == RhythmGrade.Good ? 1.0f : 0.5f);
            float dmg = heroBaseDamage * mult;

            if (hasShield && enemy.requiresGreatForShield)
            {
                if (grade == RhythmGrade.Great)
                {
                    hasShield = false;
                    res.BrokeShield = true;
                    res.FinalDamage = dmg * 0.5f;
                    currentHp -= res.FinalDamage;
                }
                else
                {
                    res.WasBlockedByShield = true;
                    res.FinalDamage = 0f;
                }
                return res;
            }

            if (enemy.kind == EnemyKind.Armor && grade == RhythmGrade.Great)
            {
                dmg *= 1.25f;
            }

            if (enemy.kind == EnemyKind.Boss && weakpointActive && grade == RhythmGrade.Great)
            {
                dmg *= enemy.weakpointGreatMultiplier;
                weakpointGreatHits++;
                if (weakpointGreatHits >= enemy.weakpointHitsToStun)
                {
                    weakpointGreatHits = 0;
                    res.TriggeredBossStun = true;
                }
            }

            res.FinalDamage = dmg;
            currentHp -= dmg;

            if (currentHp <= 0f && enemy.explodesOnGreatKill && grade == RhythmGrade.Great)
            {
                res.TriggeredChainExplosion = true;
            }

            return res;
        }

        public static HitResolution ResolveTowerHit(
            EnemyStatDef enemy,
            ref float currentHp,
            bool hasShield,
            float towerBaseDamage)
        {
            var res = new HitResolution();
            if (hasShield && enemy.requiresGreatForShield)
            {
                res.WasBlockedByShield = true;
                res.FinalDamage = 0f;
                return res;
            }

            float dmg = towerBaseDamage * enemy.towerDamageMultiplier;
            res.FinalDamage = dmg;
            currentHp -= dmg;
            return res;
        }

        public static bool ApplyWallDamage(ref float wallHp, float damage)
        {
            wallHp -= damage;
            if (wallHp <= 0f)
            {
                wallHp = 0f;
                return true; // Defeat
            }
            return false;
        }

        public static bool CheckVictory(bool allWavesSpawned, int aliveEnemies, bool bossDead)
        {
            return allWavesSpawned && aliveEnemies <= 0 && bossDead;
        }
    }
}
