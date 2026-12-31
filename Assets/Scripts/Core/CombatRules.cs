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

        public static HitResolution ResolveHeroHitEx(
            EnemyStatDef enemy,
            ref float currentHp,
            ref bool hasShield,
            ref int weakpointGreatHits,
            float heroBaseDamage,
            RhythmGrade grade,
            bool weakpointActive,
            bool isFrozen,
            bool hasArmorShred,
            bool hasRhythmArmorAffix,
            float heatDamageMult,
            float feverDamageMult,
            out bool triggeredIceShatter)
        {
            triggeredIceShatter = false;
            var res = ResolveHeroHit(enemy, ref currentHp, ref hasShield, ref weakpointGreatHits, heroBaseDamage, grade, weakpointActive);
            if (res.WasBlockedByShield) return res;

            // Undo base damage before applying extended modifiers cleanly
            currentHp += res.FinalDamage;
            float dmg = res.FinalDamage * heatDamageMult * feverDamageMult;

            if (enemy.rhythmArmorOnlyGreat || hasRhythmArmorAffix)
            {
                dmg *= (grade == RhythmGrade.Great ? 1.25f : 0.25f);
            }
            if (hasArmorShred)
            {
                dmg *= 1.25f;
            }
            if (isFrozen && grade == RhythmGrade.Great)
            {
                dmg *= 1.35f;
                triggeredIceShatter = true;
            }

            res.FinalDamage = dmg;
            currentHp -= dmg;
            if (currentHp <= 0f && enemy.explodesOnGreatKill && grade == RhythmGrade.Great)
                res.TriggeredChainExplosion = true;
            return res;
        }

        /// <summary>
        /// Smart auto-aim priority scoring per timing grade:
        /// Great -> Boss weakpoint/parry > Webber > highest wall climber > Jammer/Bomb/Drummer > Elite/Chieftain > Shield/Explosive.
        /// Good -> Nearest danger to wall.
        /// Miss -> Nearest valid target inside engage zone (never random empty space).
        /// </summary>
        public static float ScoreTargetForGrade(
            RhythmGrade grade,
            EnemyKind kind,
            float yPos,
            bool hasShield,
            bool isEliteOrChieftain,
            bool bossWeakpointOrParry,
            bool websTower)
        {
            if (grade == RhythmGrade.Miss)
            {
                return yPos * 10f;
            }
            if (grade == RhythmGrade.Good)
            {
                float s = yPos * 12f;
                if (kind == EnemyKind.Boss) s += 8f;
                return s;
            }

            // Great: smart high-value target lock
            float score = yPos * 10f;
            if (kind == EnemyKind.Boss && bossWeakpointOrParry) score += 98f;
            else if (yPos >= 2.5f) score += 90f;
            else if (websTower || kind == EnemyKind.Webber) score += 65f;
            else if (kind == EnemyKind.Boss) score += 72f;
            else if (yPos >= 1.5f) score += 50f;
            else if (kind == EnemyKind.Jammer || kind == EnemyKind.CountdownBomb || kind == EnemyKind.Drummer) score += 42f;
            else if (isEliteOrChieftain) score += 34f;
            else if (hasShield) score += 26f;
            else if (kind == EnemyKind.Explosive) score += 18f;
            return score;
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

        public const float WallDangerHpRatioThreshold = 0.35f;

        public static bool IsWallDangerActive(float wallHp, float wallMaxHp)
        {
            return wallMaxHp > 0f && (double)wallHp * 100.0 <= (double)wallMaxHp * 35.0;
        }

        public static bool CheckVictory(bool allWavesSpawned, int aliveEnemies, bool bossDead)
        {
            return allWavesSpawned && aliveEnemies <= 0 && bossDead;
        }

        public static bool IsTargetInEngageZone(float enemyY, float engageMinY)
        {
            return enemyY >= engageMinY;
        }

        public static bool ComputeSoftSeparationDelta(
            float ax,
            float ay,
            float bx,
            float by,
            float minDistX,
            float minDistY,
            float maxStep,
            out float pushX,
            out float pushY)
        {
            pushX = 0f;
            pushY = 0f;
            if (minDistX <= 0.001f || minDistY <= 0.001f || maxStep <= 0f)
                return false;

            float dx = ax - bx;
            float dy = ay - by;
            float nx = dx / minDistX;
            float ny = dy / minDistY;
            float distSq = nx * nx + ny * ny;
            if (distSq >= 1f)
                return false;

            if (distSq < 0.0001f)
            {
                // Deterministic tie-breaker when two units overlap identically
                pushX = maxStep * 0.65f;
                pushY = -maxStep * 0.12f;
                return true;
            }

            float dist = (float)System.Math.Sqrt(distSq);
            float overlap = 1f - dist;
            float dirX = nx / dist;
            float dirY = ny / dist;

            // Favor horizontal lane separation over vertical push to avoid climbing jitter
            float rawX = dirX * overlap * minDistX * 0.55f;
            float rawY = dirY * overlap * minDistY * 0.25f;
            float mag = (float)System.Math.Sqrt(rawX * rawX + rawY * rawY);
            if (mag > maxStep)
            {
                float s = maxStep / mag;
                rawX *= s;
                rawY *= s;
            }

            pushX = rawX;
            pushY = rawY;
            return true;
        }
    }
}
