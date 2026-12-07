using UnityEngine;

namespace WeaponLab
{
    public enum BuffEffect { RapidFire, Scatter, Penetration, Damage, Range, LifeSteal, Critical, Shield, MaxHealth,
        ServoBoost, MagneticPickup, LuckyChip, ImpactRounds, CryoRounds, CorrosiveRounds,
        HomingModule, WeakpointAmplifier, FieldMaintenance, BountySubsidy, HeavyCore,
        FragmentationMagazine, RicochetMatrix, ExplosiveRounds, LastStandOverclock,
        CombatRecycler, RetaliationCapacitor, OrbitalBlade, SupportDrone, BackupBattery }

    [CreateAssetMenu(menuName = "Weapon Lab/Buff Definition")]
    public sealed class BuffDefinition : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField, TextArea] private string description;
        [SerializeField] private int maximumLevel = 1;
        [SerializeField] private BuffEffect effect;
        [SerializeField] private float intervalMultiplier = 0.9f;
        [SerializeField] private float minimumInterval = 0.2f;
        [SerializeField] private float scatterAngle = 15;
        [SerializeField] private int amountPerLevel = 1;
        [SerializeField] private float rangePerLevel = 1;
        [SerializeField] private float[] rates = new float[0];
        [SerializeField] private float criticalMultiplier = 2;
        [SerializeField] private Sprite icon;
        [SerializeField] private string requiredBuffId;
        [SerializeField] private int lastShopStage;
        [SerializeField] private float[] secondaryRates = new float[0];
        public Sprite Icon => icon;
        public string RequiredBuffId => requiredBuffId;
        public int LastShopStage => lastShopStage;
        public float SecondaryAt(int level) => secondaryRates[level - 1];
        public float RateAt(int level) => rates[level - 1];
        public float CriticalMultiplier => criticalMultiplier;

        public string Id => id;
        public string DisplayName => displayName;
        public string Description => description;
        public int MaximumLevel => maximumLevel;
        public BuffEffect Effect => effect;
        public float IntervalMultiplier => intervalMultiplier;
        public float MinimumInterval => minimumInterval;
        public float ScatterAngle => scatterAngle;
        public int AmountPerLevel => amountPerLevel;
        public float RangePerLevel => rangePerLevel;

        public bool Validate(out string reason)
        {
            reason = null;
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim()) reason = "Buff ID must be nonempty without surrounding whitespace.";
            else if (string.IsNullOrWhiteSpace(displayName) || string.IsNullOrWhiteSpace(description)) reason = "Buff requires a display name and description.";
            else if (maximumLevel <= 0) reason = "Buff maximum level must be positive.";
            else if (!System.Enum.IsDefined(typeof(BuffEffect), effect)) reason = "Unsupported Buff effect.";
            else if (effect == BuffEffect.RapidFire && (!WeaponStats.Finite(intervalMultiplier) || intervalMultiplier <= 0 || intervalMultiplier > 1 || !WeaponStats.Finite(minimumInterval) || minimumInterval <= 0)) reason = "Rapid-fire multiplier must be in (0,1] and minimum interval must be finite and positive.";
            else if (effect == BuffEffect.Scatter && (!WeaponStats.Finite(scatterAngle) || scatterAngle <= 0 || scatterAngle > 90)) reason = "Scatter angle must be in (0,90].";
            else if ((effect == BuffEffect.Damage || effect == BuffEffect.Penetration) && amountPerLevel <= 0) reason = "Integer increment must be positive.";
            else if (effect == BuffEffect.Range && (!WeaponStats.Finite(rangePerLevel) || rangePerLevel <= 0)) reason = "Range increment must be finite and positive.";
            else if (effect == BuffEffect.LifeSteal || effect == BuffEffect.Critical)
            {
                if (rates == null || rates.Length != maximumLevel) reason = "Special Buff requires one rate per level.";
                else foreach (float rate in rates)
                    if (!WeaponStats.Finite(rate) || rate <= 0 || rate > 1) { reason = "Special Buff rates must be in (0,1]."; break; }
                if (reason == null && effect == BuffEffect.Critical && (!WeaponStats.Finite(criticalMultiplier) || criticalMultiplier < 1))
                    reason = "Critical multiplier must be finite and at least one.";
            }
            else if (effect == BuffEffect.Shield && maximumLevel != 1) reason = "Shield unlock has one level.";
            else if (effect == BuffEffect.MaxHealth && amountPerLevel <= 0) reason = "Health capacity increment must be positive.";
            if (reason == null && effect >= BuffEffect.ServoBoost)
            {
                if (rates == null || rates.Length != maximumLevel) reason = "Expansion requires one cumulative value per level.";
                else foreach (float value in rates)
                    if (!WeaponStats.Finite(value) || value <= 0) { reason = "Expansion values must be finite and positive."; break; }
                if (reason == null && (effect == BuffEffect.ExplosiveRounds || effect == BuffEffect.HeavyCore) &&
                    (secondaryRates == null || secondaryRates.Length != maximumLevel)) reason = "Effect requires one secondary value per level.";
                if (reason == null && (effect == BuffEffect.ExplosiveRounds || effect == BuffEffect.HeavyCore))
                    foreach (float value in secondaryRates)
                        if (!WeaponStats.Finite(value) || value <= 0) { reason = "Secondary effect value is invalid."; break; }
                if (reason == null)
                {
                    bool count = effect == BuffEffect.FieldMaintenance || effect == BuffEffect.BountySubsidy ||
                        effect == BuffEffect.HeavyCore || effect == BuffEffect.RicochetMatrix ||
                        effect == BuffEffect.CombatRecycler || effect == BuffEffect.SupportDrone;
                    bool fraction = effect == BuffEffect.LuckyChip || effect == BuffEffect.CryoRounds ||
                        effect == BuffEffect.CorrosiveRounds || effect == BuffEffect.ExplosiveRounds ||
                        effect == BuffEffect.FragmentationMagazine || effect == BuffEffect.LastStandOverclock ||
                        effect == BuffEffect.OrbitalBlade || effect == BuffEffect.BackupBattery;
                    foreach (float value in rates)
                    {
                        if (count && (value != Mathf.Floor(value) || (double)value > int.MaxValue)) { reason = "Count/damage values must be supported positive integers."; break; }
                        if (fraction && value > 1) { reason = "Probability/fraction values must not exceed one."; break; }
                        if (effect == BuffEffect.SupportDrone && value > 2) { reason = "At most two drones are supported."; break; }
                        if (effect == BuffEffect.WeakpointAmplifier && value < 1) { reason = "Critical multiplier must be at least one."; break; }
                    }
                }
                if (lastShopStage < 0 || lastShopStage > 15) reason = "Shop stage window is invalid.";
            }
            return reason == null;
        }
    }
}
