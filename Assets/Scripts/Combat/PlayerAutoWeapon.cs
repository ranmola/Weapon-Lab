using UnityEngine;

namespace WeaponLab
{
    public sealed class PlayerAutoWeapon : MonoBehaviour
    {
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField, Min(0)] private float attackRange = 7;
        [SerializeField, Min(0.01f)] private float attackInterval = 0.6f;
        [SerializeField, Min(1)] private int damage = 1;
        [SerializeField, Min(0)] private float muzzleOffset = 0.65f;
        private float nextAttackTime;
        private Rigidbody2D body;
        private WeaponStats effectiveStats;
        private bool statsApplied;
        private BuffManager statsOwner;
        private bool useLegacyStats;
        private int legacyRapid, legacyPenetration, legacyDamage, legacyRange;
        private bool legacyScatter;
        public WeaponStats BaseStats => new WeaponStats { attackInterval = attackInterval,
            attackRange = attackRange, damage = damage, scatterAngle = 15, criticalMultiplier = 2 };
        public WeaponStats EffectiveStats => useLegacyStats || !statsApplied ? LegacyStats() : effectiveStats;
        public float AttackInterval => EffectiveStats.attackInterval;
        public float AttackRange => EffectiveStats.attackRange;
        public int Damage => EffectiveStats.damage;
        internal bool CanWriteStats(BuffManager owner) => statsOwner == null || statsOwner == owner;
        internal bool ClaimStats(BuffManager owner)
        {
            if (!CanWriteStats(owner)) return false;
            statsOwner = owner;
            return true;
        }
        internal void ReleaseStats(BuffManager owner)
        {
            if (statsOwner == owner) statsOwner = null;
        }
        internal bool ApplyStats(WeaponStats stats, BuffManager owner)
        {
            if (!CanWriteStats(owner) || !stats.IsValid) return false;
            effectiveStats = stats;
            statsApplied = true;
            useLegacyStats = false;
            nextAttackTime = Mathf.Min(nextAttackTime, Time.time + stats.attackInterval);
            return true;
        }

        internal struct PurchaseState
        {
            internal WeaponStats effective;
            internal bool applied, legacy;
            internal float deadline;
        }
        internal PurchaseState CapturePurchaseState() => new PurchaseState
        {
            effective = effectiveStats, applied = statsApplied, legacy = useLegacyStats, deadline = nextAttackTime
        };
        internal void RestorePurchaseState(PurchaseState state)
        {
            effectiveStats = state.effective; statsApplied = state.applied;
            useLegacyStats = state.legacy; nextAttackTime = state.deadline;
        }
        public void ConfigureUpgrades(int rapid, bool spread, int pierce, int extraDamage, int extraRange)
        {
            if (statsOwner != null) throw new System.InvalidOperationException("Weapon stats are owned by BuffManager.");
            legacyRapid = Mathf.Clamp(rapid, 0, 5);
            legacyScatter = spread;
            legacyPenetration = Mathf.Clamp(pierce, 0, 3);
            legacyDamage = Mathf.Clamp(extraDamage, 0, 5);
            legacyRange = Mathf.Clamp(extraRange, 0, 5);
            ApplyStats(LegacyStats(), null);
            useLegacyStats = true;
        }

        private WeaponStats LegacyStats()
        {
            var stats = BaseStats;
            stats.attackInterval = Mathf.Max(0.2f, attackInterval * Mathf.Pow(0.9f, legacyRapid));
            stats.scatter = legacyScatter;
            stats.penetration = legacyPenetration;
            stats.damage += legacyDamage;
            stats.attackRange += legacyRange;
            return stats;
        }
        private Vector2 Position => body != null ? body.position : (Vector2)transform.position;
        private void Awake() => body = GetComponent<Rigidbody2D>();
        private void Update() => TryFire();

        public void ClearProjectiles()
        {
            foreach (var projectile in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
                if (projectile.Owner == transform) projectile.Retire();
        }

        public void ResetForNewRun() => nextAttackTime = Time.time;

        public EnemyChase FindTarget()
        {
            EnemyChase nearest = null;
            float nearestDistance = AttackRange * AttackRange;
            foreach (var collider in Physics2D.OverlapCircleAll(Position, AttackRange))
            {
                if (collider.GetComponentInParent<EnemyContactDamage>() != null) continue;
                var enemy = collider.GetComponentInParent<EnemyChase>();
                var health = enemy != null ? enemy.GetComponent<EnemyHealth>() : null;
                if (enemy == null || !enemy.isActiveAndEnabled || health == null || health.IsDead) continue;
                var enemyBody = enemy.GetComponent<Rigidbody2D>();
                var enemyPosition = enemyBody != null ? enemyBody.position : (Vector2)enemy.transform.position;
                float distance = (enemyPosition - Position).sqrMagnitude;
                if (distance > nearestDistance) continue;
                var runtime = GetComponent<BuffRuntime>();
                if (runtime != null && !runtime.IsTarget(enemy.GetComponent<EnemyHealth>())) continue;
                nearestDistance = distance;
                nearest = enemy;
            }
            return nearest;
        }

        public bool TryFire()
        {
            if (Time.timeScale <= 0 || projectilePrefab == null || Time.time < nextAttackTime) return false;
            var target = FindTarget();
            if (target == null) return false;
            var targetBody = target.GetComponent<Rigidbody2D>();
            var targetPosition = targetBody != null ? targetBody.position : (Vector2)target.transform.position;
            var direction = (targetPosition - Position).normalized;
            if (direction == Vector2.zero) direction = Vector2.up;
            var stats = EffectiveStats;
            var runtime = GetComponent<BuffRuntime>();
            var snapshot = runtime != null ? runtime.CaptureShot(stats) : null;
            int count = stats.scatter ? 3 : 1;
            for (int i = 0; i < count; i++)
            {
                Vector2 shotDirection = Quaternion.Euler(0, 0, stats.scatter ? (i - 1) * stats.scatterAngle : 0) * direction;
                var projectile = Instantiate(projectilePrefab, Position + shotDirection * muzzleOffset, Quaternion.identity);
                projectile.Launch(shotDirection, transform, stats.damage, stats.penetration,
                    stats.criticalChance, stats.criticalMultiplier, stats.lifeStealRate, snapshot);
            }
            GetComponent<ActorVisual>()?.Face(direction);
            CombatPresentation.Emit(this, FeedbackCue.Shot, Position + direction * muzzleOffset);
            nextAttackTime = Time.time + AttackInterval;
            return true;
        }
    }
}
