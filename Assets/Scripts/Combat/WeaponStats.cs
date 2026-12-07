using System;

namespace WeaponLab
{
    [Serializable]
    public struct WeaponStats : IEquatable<WeaponStats>
    {
        public float attackInterval;
        public float attackRange;
        public int damage;
        public int penetration;
        public bool scatter;
        public float scatterAngle;
        public float lifeStealRate;
        public float criticalChance;
        public float criticalMultiplier;
        public bool shield;
        public int bonusMaxHealth;

        public BuffExpansionStats expansion;

        public bool IsValid => expansion.IsValid && Finite(attackInterval) && attackInterval > 0 &&
            Finite(attackRange) && attackRange >= 0 && damage > 0 && penetration >= 0 && bonusMaxHealth >= 0 &&
            Finite(scatterAngle) && scatterAngle >= 0 && scatterAngle <= 90 &&
            Finite(lifeStealRate) && lifeStealRate >= 0 && lifeStealRate <= 1 &&
            Finite(criticalChance) && criticalChance >= 0 && criticalChance <= 1 && Finite(criticalMultiplier) &&
            (criticalChance == 0 || (criticalMultiplier >= 1 && (double)damage * criticalMultiplier <= int.MaxValue));
        public static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        public bool Equals(WeaponStats other) => attackInterval == other.attackInterval &&
            attackRange == other.attackRange && damage == other.damage && penetration == other.penetration &&
            scatter == other.scatter && scatterAngle == other.scatterAngle && lifeStealRate == other.lifeStealRate &&
            criticalChance == other.criticalChance && criticalMultiplier == other.criticalMultiplier && shield == other.shield && bonusMaxHealth == other.bonusMaxHealth && expansion.Equals(other.expansion);
    }
}
