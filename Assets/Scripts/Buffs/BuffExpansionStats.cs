using System;
using UnityEngine;
namespace WeaponLab
{
    [Serializable]
    public struct BuffExpansionStats
    {
        public float moveBonus, pickupBonus, healthDropChance, knockback, chillChance, corrosionChance;
        public float homingDegrees, maintenance, bounty, fragmentation, ricochets, explosionChance, explosionFraction;
        public float lastStandMultiplier, recyclerThreshold, retaliation, orbital, drones, backupFraction;
        public bool IsValid => Valid(moveBonus) && Valid(pickupBonus) && Valid(healthDropChance) && healthDropChance <= 1 &&
            Valid(knockback) && Valid(chillChance) && chillChance <= 1 && Valid(corrosionChance) && corrosionChance <= 1 &&
            Valid(homingDegrees) && Valid(maintenance) && Valid(bounty) && Valid(fragmentation) && Valid(ricochets) &&
            Valid(explosionChance) && explosionChance <= 1 && Valid(explosionFraction) && Valid(lastStandMultiplier) &&
            lastStandMultiplier <= 1 && Valid(recyclerThreshold) && Valid(retaliation) && Valid(orbital) &&
            Valid(drones) && drones <= 2 && Valid(backupFraction) && backupFraction <= 1;
        private static bool Valid(float value) => WeaponStats.Finite(value) && value >= 0;
    }

    public sealed partial class BuffManager
    {
        public int Level(string id) => levels.TryGetValue(id, out int rank) ? rank : 0;
        private void OnEnable() { if (health != null) health.Changed += HealthChanged; }
        private void OnDisable() { if (health != null) health.Changed -= HealthChanged; }
        private void HealthChanged()
        {
            if (PurchaseLocked || health == null || health.IsDead) return;
            // Health does not re-publish while SynchronizeCombatState clamps its maximum.
            Recalculate(out _);
        }
        private void ApplyMovement() => GetComponent<PlayerMovement>()?.SetSpeedMultiplier(1 + effectiveStats.expansion.moveBonus);
        private static void ApplyExpansion(BuffDefinition definition, int rank, ref WeaponStats stats, ref double interval, ref long damage)
        {
            float value = definition.RateAt(rank);
            switch (definition.Effect)
            {
                case BuffEffect.ServoBoost: stats.expansion.moveBonus += value; break;
                case BuffEffect.MagneticPickup: stats.expansion.pickupBonus = value; break;
                case BuffEffect.LuckyChip: stats.expansion.healthDropChance = value; break;
                case BuffEffect.ImpactRounds: stats.expansion.knockback = value; break;
                case BuffEffect.CryoRounds: stats.expansion.chillChance = value; break;
                case BuffEffect.CorrosiveRounds: stats.expansion.corrosionChance = value; break;
                case BuffEffect.HomingModule: stats.expansion.homingDegrees = value; break;
                case BuffEffect.WeakpointAmplifier: stats.criticalMultiplier = Mathf.Max(stats.criticalMultiplier, value); break;
                case BuffEffect.FieldMaintenance: stats.expansion.maintenance = value; break;
                case BuffEffect.BountySubsidy: stats.expansion.bounty = value; break;
                case BuffEffect.HeavyCore: damage += (long)value; interval *= definition.SecondaryAt(rank); break;
                case BuffEffect.FragmentationMagazine: stats.expansion.fragmentation = value; break;
                case BuffEffect.RicochetMatrix: stats.expansion.ricochets = value; break;
                case BuffEffect.ExplosiveRounds: stats.expansion.explosionChance = value; stats.expansion.explosionFraction = definition.SecondaryAt(rank); break;
                case BuffEffect.LastStandOverclock: stats.expansion.lastStandMultiplier = value; break;
                case BuffEffect.CombatRecycler: stats.expansion.recyclerThreshold = value; break;
                case BuffEffect.RetaliationCapacitor: stats.expansion.retaliation = value; break;
                case BuffEffect.OrbitalBlade: stats.expansion.orbital = value; break;
                case BuffEffect.SupportDrone: stats.expansion.drones = value; break;
                case BuffEffect.BackupBattery: stats.expansion.backupFraction = value; break;
            }
        }
    }
}
