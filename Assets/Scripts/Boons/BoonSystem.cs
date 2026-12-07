using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Revenant
{
    /// <summary>
    /// Koşu boyunca alınan lütufları tutar, teklif üretir ve oyuncu/kılıç için türetilmiş değerleri hesaplar.
    /// </summary>
    public class BoonSystem : MonoBehaviour
    {
        public static BoonSystem I { get; private set; }

        [Tooltip("Tüm lütuf tanımları (Assets/Data/Boons)")]
        public BoonDefinition[] pool;

        readonly Dictionary<BoonId, int> stacks = new Dictionary<BoonId, int>();
        readonly List<BoonDefinition> owned = new List<BoonDefinition>();

        public event Action Changed;
        public IReadOnlyList<BoonDefinition> Owned => owned;

        void Awake() => I = this;

        public int Stacks(BoonId id) => stacks.TryGetValue(id, out var n) ? n : 0;
        public bool Has(BoonId id) => Stacks(id) > 0;

        public BoonDefinition Definition(BoonId id)
        {
            foreach (var b in pool) if (b.id == id) return b;
            return null;
        }

        /// <summary>Ağırlıklı nadirlikle, tekrarsız teklif. rarityBoost elit odalar için.</summary>
        public List<BoonDefinition> RollOffers(int count, int rarityBoost)
        {
            var candidates = new List<BoonDefinition>();
            foreach (var b in pool)
                if (Stacks(b.id) < b.maxStacks) candidates.Add(b);

            int fortune = MetaUpgrades.FortuneLevel;
            float wCommon = Mathf.Max(10f, 60f - fortune * 8f - rarityBoost * 25f);
            float wRare = 30f + fortune * 5f + rarityBoost * 12f;
            float wEpic = 10f + fortune * 3f + rarityBoost * 13f;

            var result = new List<BoonDefinition>();
            for (int i = 0; i < count && candidates.Count > 0; i++)
            {
                float total = 0f;
                foreach (var c in candidates) total += Weight(c);
                float r = Random.value * total;
                BoonDefinition pick = candidates[candidates.Count - 1];
                foreach (var c in candidates)
                {
                    r -= Weight(c);
                    if (r <= 0f) { pick = c; break; }
                }
                result.Add(pick);
                candidates.Remove(pick);
            }
            return result;

            float Weight(BoonDefinition b) => b.rarity switch
            {
                BoonRarity.Rare => wRare,
                BoonRarity.Epic => wEpic,
                _ => wCommon
            };
        }

        public void Add(BoonDefinition boon)
        {
            if (boon == null) return;
            int n = Stacks(boon.id) + 1;
            stacks[boon.id] = n;
            if (!owned.Contains(boon)) owned.Add(boon);

            var player = GameManager.I != null ? GameManager.I.player : null;
            if (player != null) player.OnBoonsChanged(boon.id);
            Changed?.Invoke();
        }

        // ---------------------------------------------------------------- türetilmiş değerler

        public int DamageBonus => Stacks(BoonId.HeavyCurse);
        public float HitRadiusMultiplier => 1f + 0.2f * Stacks(BoonId.HeavyCurse);
        public float BladeScale => 1f + 0.15f * Stacks(BoonId.HeavyCurse);
        public float SpeedMultiplier => (1f + 0.2f * Stacks(BoonId.QuickHand)) * (1f - 0.08f * Stacks(BoonId.HeavyCurse));
        public float FlightTimeMultiplier => 1f + 0.2f * Stacks(BoonId.QuickHand);
        public int MaxChargeBonus => Stacks(BoonId.EndlessEcho);
        public float SoulGainMultiplier => 1f + 0.5f * Stacks(BoonId.SoulHarvester);
        public float TeleportCostReduction => 10f * Stacks(BoonId.SoulHarvester);
        public float PerfectWindowMultiplier => Has(BoonId.PerfectRhythm) ? 2f : 1f;
        public int PerfectChargeBonus => Has(BoonId.PerfectRhythm) ? 2 : 1;
        public int ExtraDashCharges => Stacks(BoonId.SecondWind);
        public float MaxHealthBonus => 25f * Stacks(BoonId.BoneArmor);
        public float TeleportRadiusMultiplier => 1f + 0.5f * Stacks(BoonId.GraveWave);
        public float TeleportStun => Has(BoonId.GraveWave) ? 1.5f : 0f;
        public float WrathGainMultiplier => 1f + 0.4f * Stacks(BoonId.SeedOfWrath);
        public float StormDurationBonus => 1.5f * Stacks(BoonId.SeedOfWrath);
    }
}
