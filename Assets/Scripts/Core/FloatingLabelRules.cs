using System;
using System.Collections.Generic;

namespace Game2.Core
{
    public readonly struct EnemyLabelCandidate
    {
        public readonly int Index;
        public readonly float X;
        public readonly float LabelY;
        public readonly EnemyKind Kind;
        public readonly bool IsElite;
        public readonly bool IsChieftain;
        public readonly int BombBeatsLeft;
        public readonly bool WebActive;

        public EnemyLabelCandidate(
            int index,
            float x,
            float labelY,
            EnemyKind kind,
            bool isElite,
            bool isChieftain,
            int bombBeatsLeft,
            bool webActive)
        {
            Index = index;
            X = x;
            LabelY = labelY;
            Kind = kind;
            IsElite = isElite;
            IsChieftain = isChieftain;
            BombBeatsLeft = bombBeatsLeft;
            WebActive = webActive;
        }
    }

    /// <summary>
    /// Deterministic floating enemy badge budget and anti-overlap filter.
    /// Guarantees at most 2 compact enemy status labels on screen at once, never colliding
    /// with active rhythm judgment popups or top/bottom HUD boundaries.
    /// </summary>
    public static class FloatingLabelRules
    {
        public const int MaxConcurrentEnemyLabels = 2;
        public const float JudgmentExclusionRadius = 1.45f;
        public const float MinPairwiseLabelDistance = 1.65f;
        public const float MinVisibleY = -3.30f;
        public const float MaxVisibleY = 4.05f;

        public static string GetCompactLabel(EnemyLabelCandidate c, out int priority)
        {
            if (c.Kind == EnemyKind.CountdownBomb && c.BombBeatsLeft > 0)
            {
                priority = c.BombBeatsLeft <= 1 ? 120 : 100;
                return $"BOM {c.BombBeatsLeft}";
            }
            if (c.Kind == EnemyKind.Webber && c.WebActive)
            {
                priority = 90;
                return "TƠ";
            }
            if (c.IsChieftain)
            {
                priority = 80;
                return "THỦ LĨNH";
            }
            if (c.IsElite)
            {
                priority = 70;
                return "TINH ANH";
            }
            if (c.Kind == EnemyKind.RhythmArmor)
            {
                priority = 50;
                return "GIÁP";
            }
            if (c.Kind == EnemyKind.Jammer)
            {
                priority = 45;
                return "NHIỄU";
            }
            if (c.Kind == EnemyKind.Drummer)
            {
                priority = 40;
                return "TRỐNG";
            }

            priority = 0;
            return null;
        }

        public static void SelectVisibleLabels(
            IList<EnemyLabelCandidate> candidates,
            float judgeX,
            float judgeY,
            bool judgeActive,
            List<int> outSelectedIndices)
        {
            outSelectedIndices.Clear();
            if (candidates == null || candidates.Count == 0) return;

            float judgeRadSq = JudgmentExclusionRadius * JudgmentExclusionRadius;
            float pairDistSq = MinPairwiseLabelDistance * MinPairwiseLabelDistance;

            for (int slot = 0; slot < MaxConcurrentEnemyLabels; slot++)
            {
                int bestCandidatePos = -1;
                int bestPriority = -1;
                float bestY = float.MinValue;

                for (int i = 0; i < candidates.Count; i++)
                {
                    var c = candidates[i];
                    if (c.LabelY < MinVisibleY || c.LabelY > MaxVisibleY) continue;

                    string lbl = GetCompactLabel(c, out int prio);
                    if (lbl == null || prio <= 0) continue;

                    if (judgeActive)
                    {
                        float jdx = c.X - judgeX;
                        float jdy = c.LabelY - judgeY;
                        if (jdx * jdx + jdy * jdy < judgeRadSq) continue;
                    }

                    bool tooClose = false;
                    for (int s = 0; s < outSelectedIndices.Count; s++)
                    {
                        int chosenPos = outSelectedIndices[s];
                        if (chosenPos == i) { tooClose = true; break; }
                        var other = candidates[chosenPos];
                        float dx = c.X - other.X;
                        float dy = c.LabelY - other.LabelY;
                        if (dx * dx + dy * dy < pairDistSq) { tooClose = true; break; }
                    }
                    if (tooClose) continue;

                    if (prio > bestPriority || (prio == bestPriority && c.LabelY > bestY))
                    {
                        bestPriority = prio;
                        bestY = c.LabelY;
                        bestCandidatePos = i;
                    }
                }

                if (bestCandidatePos < 0) break;
                outSelectedIndices.Add(bestCandidatePos);
            }
        }
    }
}
