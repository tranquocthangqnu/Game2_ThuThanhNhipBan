using System.Collections.Generic;

namespace Game2.Core
{
    /// <summary>
    /// Pure-C# validator for Game2's 10 chapters × 12 stages (120 stages) config architecture.
    /// Checks unique stable IDs, valid BPM/rhythmCycle, gold budgets, enemies, towers, and cards.
    /// </summary>
    public static class ConfigValidator
    {
        public static List<string> Validate(GameConfigData cfg)
        {
            var errors = new List<string>();
            if (cfg == null)
            {
                errors.Add("Config is null");
                return errors;
            }

            if (cfg.rhythmCycleSeconds < 0.35f || cfg.rhythmCycleSeconds > 1.2f)
                errors.Add($"Invalid rhythmCycleSeconds: {cfg.rhythmCycleSeconds}");

            if (cfg.chapters == null || cfg.chapters.Count != 10)
                errors.Add($"Expected 10 chapters, found {cfg.chapters?.Count ?? 0}");

            var chapterIds = new HashSet<string>();
            var stageIds = new HashSet<string>();
            if (cfg.chapters != null)
            {
                for (int c = 0; c < cfg.chapters.Count; c++)
                {
                    var ch = cfg.chapters[c];
                    if (string.IsNullOrWhiteSpace(ch.chapterId) || !chapterIds.Add(ch.chapterId))
                        errors.Add($"Duplicate or empty chapterId at index {c}: {ch.chapterId}");
                    if (ch.stages == null || ch.stages.Count != 12)
                        errors.Add($"Chapter {ch.chapterId} expected 12 stages, found {ch.stages?.Count ?? 0}");
                    if (string.IsNullOrWhiteSpace(ch.musicTrackId))
                        errors.Add($"Chapter {ch.chapterId} missing musicTrackId");

                    if (ch.stages != null)
                    {
                        int mainCnt = 0, specCnt = 0, bossCnt = 0;
                        for (int s = 0; s < ch.stages.Count; s++)
                        {
                            var st = ch.stages[s];
                            if (string.IsNullOrWhiteSpace(st.stageId) || !stageIds.Add(st.stageId))
                                errors.Add($"Duplicate or empty stageId: {st.stageId}");
                            if (st.bpm < 60f || st.bpm > 180f)
                                errors.Add($"Stage {st.stageId} invalid BPM: {st.bpm}");
                            if (st.goldBudget <= 0)
                                errors.Add($"Stage {st.stageId} invalid goldBudget: {st.goldBudget}");
                            if (string.IsNullOrWhiteSpace(st.musicTrackId))
                                errors.Add($"Stage {st.stageId} missing musicTrackId");
                            if (st.kind == StageKind.Main) mainCnt++;
                            else if (st.kind == StageKind.Special) specCnt++;
                            else if (st.kind == StageKind.Boss) bossCnt++;
                        }
                        if (mainCnt != 10 || specCnt != 1 || bossCnt != 1)
                            errors.Add($"Chapter {ch.chapterId} expected 10 Main + 1 Special + 1 Boss, got {mainCnt}/{specCnt}/{bossCnt}");
                    }
                }
            }

            var enemyIds = new HashSet<string>();
            foreach (var e in cfg.enemies)
            {
                if (!string.IsNullOrEmpty(e.enemyId) && !enemyIds.Add(e.enemyId))
                    errors.Add($"Duplicate enemyId: {e.enemyId}");
                if (e.maxHp <= 0f) errors.Add($"Enemy {e.kind} has non-positive HP");
            }

            var towerIds = new HashSet<string>();
            foreach (var t in cfg.towers)
            {
                if (!string.IsNullOrEmpty(t.towerId) && !towerIds.Add(t.towerId))
                    errors.Add($"Duplicate towerId: {t.towerId}");
                if (t.buildCost <= 0) errors.Add($"Tower {t.kind} invalid buildCost");
            }

            var cardIds = new HashSet<string>();
            foreach (var card in cfg.upgradeCards)
            {
                if (!string.IsNullOrEmpty(card.cardId) && !cardIds.Add(card.cardId))
                    errors.Add($"Duplicate cardId: {card.cardId}");
                if (card.cost < 0) errors.Add($"Card {card.id} negative cost");
                if (card.isPact && string.IsNullOrWhiteSpace(card.downsideText))
                    errors.Add($"Pact card {card.id} missing downsideText");
            }

            int waveGold = cfg.startBattleGold;
            foreach (var w in cfg.waves)
            {
                waveGold += w.waveClearBonus;
                foreach (var ent in w.entries)
                    waveGold += cfg.GetEnemy(ent.kind).goldReward * ent.count;
            }
            if (waveGold < 1200)
                errors.Add($"Chapter 1 total gold too low: {waveGold}");

            return errors;
        }
    }
}
