using UnityEngine;

namespace WeaponLab
{
    public sealed class EnemyHealth : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maximumHealth = 3;
        [SerializeField] private ExperiencePickup experiencePrefab;
        [SerializeField, Min(1)] private int experienceReward = 1;
        public int CurrentHealth { get; private set; }
        public int MaximumHealth => maximumHealth;
        public bool HasExperienceDrop => experiencePrefab != null;
        public bool IsDead { get; private set; }
        public event System.Action<EnemyHealth> Died;
        private bool configured;
        private double damageRemainder;
        private void Awake() => CurrentHealth = Mathf.Max(1, maximumHealth);
        public void InitializeHealth(int maximum)
        {
            if (IsDead || configured || maximum < 1 || CurrentHealth != maximumHealth) throw new System.InvalidOperationException("Invalid enemy life initialization");
            configured = true;
            maximumHealth = CurrentHealth = maximum;
        }

        public void RetireWithoutRewards()
        {
            GetComponent<BossAttack>()?.Retire();
            GetComponent<EnemySkill>()?.Retire();
            IsDead = true;
            CurrentHealth = 0;
            var chase = GetComponent<EnemyChase>();
            if (chase != null) chase.enabled = false;
            foreach (var collider in GetComponentsInChildren<Collider2D>()) collider.enabled = false;
            var body = GetComponent<Rigidbody2D>();
            if (body != null) body.simulated = false;
            Destroy(gameObject);
        }

        public void TakeDamage(int damage) => ApplyDamage(damage);

        public int ApplyDamage(int damage)
        {
            if (IsDead || damage <= 0) return 0;
            var skill=GetComponent<EnemySkill>();
            double scaled=damage*(double)(skill != null ? skill.DamageMultiplier : 1)+damageRemainder;
            int whole=(int)System.Math.Min(int.MaxValue,System.Math.Floor(scaled+1e-6));
            damageRemainder=System.Math.Max(0, scaled-System.Math.Floor(scaled+1e-6));
            int actualDamage = Mathf.Min(CurrentHealth, whole);
            if(actualDamage <= 0) { CombatPresentation.Emit(this, FeedbackCue.Hit, transform.position); return 0; }
            CurrentHealth -= actualDamage;
            if (CurrentHealth == 0) IsDead = true;
            CombatPresentation.Emit(this, FeedbackCue.Hit, transform.position);
            if (CurrentHealth > 0) return actualDamage;
            CombatPresentation.Emit(this, FeedbackCue.Kill, transform.position);
            IsDead = true;
            GetComponent<BossAttack>()?.Retire();
            if (experiencePrefab != null)
            {
                var body = GetComponent<Rigidbody2D>();
                Vector3 dropPosition = body != null ? (Vector3)body.position : transform.position;
                var pickup = Instantiate(experiencePrefab, dropPosition, Quaternion.identity);
                pickup.SetAmount(experienceReward);
            }
            var chase = GetComponent<EnemyChase>();
            if (chase != null) chase.enabled = false;
            foreach (var collider in GetComponentsInChildren<Collider2D>()) collider.enabled = false;
            try
            {
                Died?.Invoke(this);
            }
            finally
            {
                Destroy(gameObject);
            }
            return actualDamage;
        }
    }
}
