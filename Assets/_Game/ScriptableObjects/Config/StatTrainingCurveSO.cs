using Game.Core;
using UnityEngine;

namespace Game.Progression
{
    /// <summary>Price of one trained point while the base stat is at or above <see cref="fromStat"/>.</summary>
    [System.Serializable]
    public struct StatTrainingBand
    {
        [Tooltip("The band applies from this base stat up to the next band's. The lowest band also covers anything below it.")]
        [Min(0)] public int fromStat;
        [Tooltip("Learning points per trained point. Training always costs LP: at least 1.")]
        [Min(1)] public int lpPerPoint;
        [Tooltip("Gold per trained point. 0 = no gold.")]
        [Min(0)] public int goldPerPoint;

        public StatTrainingBand(int fromStat, int lpPerPoint, int goldPerPoint)
        {
            this.fromStat = fromStat;
            this.lpPerPoint = lpPerPoint;
            this.goldPerPoint = goldPerPoint;
        }
    }

    /// <summary>
    /// What trainers charge per base stat point, by band of the current base stat (spec-tiered-stat-training-costs).
    /// <c>ProgressionConfigSO.statTrainingCurve</c> is the default for every trainer; a stat teach choice can reference
    /// another curve (<c>TeachChoiceOption.trainingCurveOverride</c>). Priced by <see cref="StatTraining.Quote"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Config/Stat Training Curve", fileName = "StatTrainingCurve_")]
    public class StatTrainingCurveSO : ScriptableObject
    {
#if UNITY_EDITOR
        private const string TAG = "[Progression]";
#endif

        [Tooltip("Price bands. The last one (highest fromStat) has no upper end. Order doesn't matter.")]
        public StatTrainingBand[] bands = System.Array.Empty<StatTrainingBand>();

        public bool HasBands => bands != null && bands.Length > 0;

        /// <summary>Band pricing the next point at <paramref name="baseStat"/>. Requires <see cref="HasBands"/>.</summary>
        public StatTrainingBand BandFor(int baseStat)
        {
            int lowest = 0;
            int match = -1;
            for (int i = 0; i < bands.Length; i++)
            {
                if (bands[i].fromStat < bands[lowest].fromStat) lowest = i;
                if (bands[i].fromStat <= baseStat && (match < 0 || bands[i].fromStat > bands[match].fromStat)) match = i;
            }
            return bands[match < 0 ? lowest : match];
        }

#if UNITY_EDITOR
        // [Min] only clamps a field being edited: a band added from scratch starts at 0 LP.
        private void OnValidate()
        {
            if (bands == null) return;
            for (int i = 0; i < bands.Length; i++)
            {
                bands[i].lpPerPoint = Mathf.Max(1, bands[i].lpPerPoint);
                bands[i].goldPerPoint = Mathf.Max(0, bands[i].goldPerPoint);
                for (int j = 0; j < i; j++)
                    if (bands[j].fromStat == bands[i].fromStat)
                        GameLog.Warn(TAG, $"{name}: bands {j} and {i} both start at {bands[i].fromStat} — only the first is used");
            }
        }
#endif
    }
}
