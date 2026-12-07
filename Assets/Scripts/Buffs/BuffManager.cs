using System;
using System.Collections.Generic;
using UnityEngine;

namespace WeaponLab
{
    public sealed partial class BuffManager : MonoBehaviour
    {
        [SerializeField] private PlayerAutoWeapon weapon;
        [SerializeField] private BuffDefinition[] definitions;
        [SerializeField] private WeaponStats effectiveStats;
        [SerializeField] private PlayerHealth health;
        [SerializeField] private StageManager stage;
        private double healingCredit;
        private bool shieldAvailable;
        private string shieldRun, shieldPhase;
        public double HealingCredit => healingCredit;
        public bool ShieldAvailable => shieldAvailable;
        public StageManager Stage => stage;
        private Dictionary<string, int> levels = new Dictionary<string, int>(StringComparer.Ordinal);
        internal bool PurchaseLocked { get; set; }
        public WeaponStats EffectiveStats => effectiveStats;
        public event Action Changed;

        private void Awake()
        {
            if (!ValidateCatalog(out string reason) || !weapon.ClaimStats(this) || !Recalculate(out reason))
                Debug.LogError("BuffManager initialization failed: " + (reason ?? "weapon ownership conflict"), this);
        }
        private void OnDestroy()
        {
            if (weapon != null) weapon.ReleaseStats(this);
        }

        public bool ValidateCatalog(out string reason)
        {
            reason = null;
            if (weapon == null || weapon.gameObject != gameObject) reason = "BuffManager requires its player's weapon reference.";
            else if (!weapon.CanWriteStats(this)) reason = "Weapon stats are owned by another BuffManager.";
            else if (definitions == null || definitions.Length == 0) reason = "Buff catalog is empty.";
            if (reason != null) return false;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var definition in definitions)
            {
                if (definition == null) { reason = "Buff catalog contains a null definition."; return false; }
                if (!definition.Validate(out reason)) return false;
                if (definition.Effect >= BuffEffect.LifeSteal &&
                    (health == null || health.gameObject != gameObject || stage == null || stage.gameObject.scene != gameObject.scene))
                { reason = "Special Buffs require explicit player health and run-stage references."; return false; }
                if (!ids.Add(definition.Id)) { reason = "Duplicate Buff ID: " + definition.Id; return false; }
            }
            return true;
        }

        public bool TryGetBuff(string id, out BuffDefinition definition, out int level, out string reason)
        {
            definition = null; level = 0;
            if (!ValidateCatalog(out reason)) return false;
            if (string.IsNullOrWhiteSpace(id)) { reason = "Buff ID is empty."; return false; }
            foreach (var entry in definitions)
            {
                if (entry.Id != id) continue;
                definition = entry;
                levels.TryGetValue(id, out level);
                return true;
            }
            reason = "Unknown Buff ID: " + id;
            return false;
        }

        public bool CanAddBuff(string id, out string reason) => PlanAddition(id, out _, out _, out reason);

        private bool PlanAddition(string id, out Dictionary<string, int> nextLevels, out WeaponStats stats, out string reason)
        {
            nextLevels = null; stats = default;
            if (!TryGetBuff(id, out var definition, out int level, out reason)) return false;
            if (!string.IsNullOrEmpty(definition.RequiredBuffId) && Level(definition.RequiredBuffId) == 0)
            { reason = "需要先获得暴击核心"; return false; }
            if (definition.LastShopStage > 0 && stage != null && stage.StageNumber > definition.LastShopStage)
            { reason = "已超过商品出现关卡"; return false; }
            if (level >= definition.MaximumLevel) { reason = "Buff is already at maximum level."; return false; }
            nextLevels = new Dictionary<string, int>(levels, StringComparer.Ordinal);
            nextLevels[id] = level + 1;
            return Calculate(nextLevels, out stats, out reason);
        }

        public bool TryAddBuff(string id, out string reason)
        {
            if (PurchaseLocked) { reason = "Buff mutation blocked during purchase notifications."; return false; }
            if (!PreparePurchase(id, out var plan, out reason) || !CommitPurchase(plan, out reason)) return false;
            Changed?.Invoke();
            return true;
        }

        internal sealed class PurchasePlan
        {
            internal Dictionary<string, int> levels;
            internal WeaponStats stats;
        }
        internal sealed class PurchaseState
        {
            internal Dictionary<string, int> levels;
            internal WeaponStats stats;
            internal PlayerAutoWeapon.PurchaseState weapon;
            internal double healingCredit;
            internal bool shieldAvailable;
            internal string shieldRun, shieldPhase;
            internal BuffRuntime.TransactionState runtime;
        }
        internal bool PreparePurchase(string id, out PurchasePlan plan, out string reason)
        {
            plan = null;
            if (!PlanAddition(id, out var next, out var stats, out reason)) return false;
            plan = new PurchasePlan { levels = next, stats = stats };
            return true;
        }
        internal bool CommitPurchase(PurchasePlan plan, out string reason)
        {
            reason = null;
            // HP payment has already committed silently. Re-evaluate conditional stats against that HP.
            if (!Calculate(plan.levels, out plan.stats, out reason)) return false;
            if (!weapon.ApplyStats(plan.stats, this)) { reason = "Weapon rejected stats ownership or values."; return false; }
            levels = plan.levels; effectiveStats = plan.stats;
            SynchronizeCombatState();
            return true;
        }
        internal PurchaseState CapturePurchaseState() => new PurchaseState
        {
            levels = new Dictionary<string, int>(levels, StringComparer.Ordinal),
            stats = effectiveStats, weapon = weapon.CapturePurchaseState(), healingCredit = healingCredit,
            shieldAvailable = shieldAvailable, shieldRun = shieldRun, shieldPhase = shieldPhase,
            runtime = GetComponent<BuffRuntime>() != null ? GetComponent<BuffRuntime>().CaptureState() : default
        };
        internal void RestorePurchaseState(PurchaseState state)
        {
            levels = state.levels; effectiveStats = state.stats; weapon.RestorePurchaseState(state.weapon);
            healingCredit = state.healingCredit; shieldAvailable = state.shieldAvailable;
            shieldRun = state.shieldRun; shieldPhase = state.shieldPhase;
            ApplyMovement();
            GetComponent<BuffRuntime>()?.RestoreState(state.runtime);
        }
        internal void PublishPurchaseChange() => ShopNotifications.Publish(Changed, this);

        public bool Recalculate(out string reason)
        {
            if (PurchaseLocked) { reason = "Buff mutation blocked during purchase notifications."; return false; }
            if (!ValidateCatalog(out reason) || !Calculate(levels, out var stats, out reason)) return false;
            return Commit(stats, false, out reason);
        }

        public bool ResetForNewRun(out string reason)
        {
            if (PurchaseLocked) { reason = "Buff mutation blocked during purchase notifications."; return false; }
            if (!ValidateCatalog(out reason) || !Calculate(new Dictionary<string, int>(), out var stats, out reason)) return false;
            return Commit(stats, true, out reason);
        }

        private bool Commit(WeaponStats stats, bool clear, out string reason)
        {
            reason = null;
            bool changed = !effectiveStats.Equals(stats) || (clear && levels.Count > 0);
            if (!weapon.ApplyStats(stats, this)) { reason = "Weapon rejected stats ownership or values."; return false; }
            if (clear)
            {
                levels.Clear(); healingCredit = 0; shieldAvailable = false;
                GetComponent<BuffRuntime>()?.ResetForNewRun();
                shieldRun = shieldPhase = null;
            }
            effectiveStats = stats;
            SynchronizeCombatState();
            if (changed) Changed?.Invoke();
            return true;
        }

        private bool Calculate(Dictionary<string, int> ranks, out WeaponStats stats, out string reason)
        {
            stats = weapon.BaseStats; reason = null;
            var sorted = new List<BuffDefinition>(definitions);
            sorted.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            double interval = stats.attackInterval;
            float floor = stage != null ? .2f : 0;
            long damage = stats.damage, penetration = stats.penetration;
            foreach (var definition in sorted)
            {
                ranks.TryGetValue(definition.Id, out int rank);
                if (rank < 0 || rank > definition.MaximumLevel) { reason = "Stored rank exceeds configured cap: " + definition.Id; return false; }
                if (rank == 0) continue;
                switch (definition.Effect)
                {
                    case BuffEffect.RapidFire:
                        interval *= Math.Pow(definition.IntervalMultiplier, rank);
                        floor = Mathf.Max(floor, definition.MinimumInterval);
                        break;
                    case BuffEffect.Scatter:
                        stats.scatterAngle = stats.scatter ? Mathf.Max(stats.scatterAngle, definition.ScatterAngle) : definition.ScatterAngle;
                        stats.scatter = true;
                        break;
                    case BuffEffect.Penetration: penetration += (long)definition.AmountPerLevel * rank; break;
                    case BuffEffect.Damage: damage += (long)definition.AmountPerLevel * rank; break;
                    case BuffEffect.Range: stats.attackRange += definition.RangePerLevel * rank; break;
                    case BuffEffect.LifeSteal: stats.lifeStealRate = Mathf.Max(stats.lifeStealRate, definition.RateAt(rank)); break;
                    case BuffEffect.Critical:
                        stats.criticalChance = Mathf.Max(stats.criticalChance, definition.RateAt(rank));
                        stats.criticalMultiplier = Mathf.Max(stats.criticalMultiplier, definition.CriticalMultiplier);
                        break;
                    case BuffEffect.Shield: stats.shield = true; break;
                    case BuffEffect.MaxHealth: stats.bonusMaxHealth = checked(stats.bonusMaxHealth + definition.AmountPerLevel * rank); break;
                    default: ApplyExpansion(definition, rank, ref stats, ref interval, ref damage); break;
                }
            }
            int maximum = health != null ? Mathf.Max(3, health.InitialMaxHealth + stats.bonusMaxHealth - health.SacrificedMaxHealth) : 10;
            if (stats.expansion.lastStandMultiplier > 0 && health != null && Mathf.Min(health.CurrentHealth, maximum) <= maximum * .35f)
                interval *= stats.expansion.lastStandMultiplier;
            stats.attackInterval = (float)Math.Max(interval, floor);
            if (damage > int.MaxValue || penetration > int.MaxValue) { reason = "Buff result exceeds integer capacity."; return false; }
            stats.damage = (int)damage; stats.penetration = (int)penetration;
            if (!stats.IsValid) { reason = "Buff result contains invalid or overflowing weapon stats."; return false; }
            return true;
        }

        private void SynchronizeCombatState()
        {
            if (health != null) health.SetMaxHealthBonus(effectiveStats.bonusMaxHealth);
            ApplyMovement();
            if (!effectiveStats.shield) shieldAvailable = false;
            if (effectiveStats.lifeStealRate == 0) healingCredit = 0;
            ClearHealingAtFullHealth();
        }
        internal void ClearHealingAtFullHealth()
        {
            if (health != null && health.CurrentHealth >= health.MaxHealth) healingCredit = 0;
        }
        internal void BeginCombat(string run, string phase)
        {
            if (stage == null || !stage.CanInitializeCombat(health, run, phase) || (shieldRun == run && shieldPhase == phase)) return;
            shieldRun = run; shieldPhase = phase;
            shieldAvailable = effectiveStats.shield;
            GetComponent<BuffRuntime>()?.BeginCombat(run, phase);
            PublishPurchaseChange();
        }
        internal bool TryAbsorbCombatDamage()
        {
            if (PurchaseLocked || !shieldAvailable || stage == null || !stage.CanReceiveContactDamage(health, shieldRun, shieldPhase)) return false;
            shieldAvailable = false;
            // PlayerHealth publishes only after it also commits the global invulnerability deadline.
            return true;
        }
        internal bool AuthorizesShot(string run, string phase) => stage != null &&
            stage.CanReceiveContactDamage(health, run, phase);
        internal void RecordDamage(int actualDamage, float rate, string run, string phase)
        {
            if (PurchaseLocked || actualDamage <= 0 || rate <= 0 || !AuthorizesShot(run, phase)) return;
            if (health.CurrentHealth >= health.MaxHealth) { healingCredit = 0; return; }
            healingCredit += (double)actualDamage * rate;
            int healing = (int)Math.Floor(healingCredit + 0.000001);
            if (healing == 0) return;
            healingCredit = Math.Max(0, healingCredit - healing);
            health.HealFromCombat(healing);
        }
    }
}
