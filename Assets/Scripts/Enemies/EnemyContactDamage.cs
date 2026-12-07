using UnityEngine;

namespace WeaponLab
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class EnemyContactDamage : MonoBehaviour
    {
        [SerializeField, Min(1)] private int damage = 1;
        private Collider2D sensor;
        private EnemyHealth enemy;
        private PlayerHealth player;
        private StageManager stage;
        private string runId, phaseId;
        private bool initialized;
        public int Damage => damage;

        private void Awake()
        {
            sensor = GetComponent<Collider2D>();
            enemy = GetComponentInParent<EnemyHealth>();
        }

        private void OnEnable()
        {
            if (sensor != null) sensor.enabled = enemy != null && !enemy.IsDead;
        }

        private void OnDisable()
        {
            if (sensor != null) sensor.enabled = false;
        }

        private void Start()
        {
            if (initialized) return;
            Debug.LogError("EnemyContactDamage requires initialization by this run's spawner.", this);
            enabled = false;
        }

        public bool Initialize(PlayerHealth target, StageManager controller, string run, string phase, out string reason)
        {
            reason = null;
            if (initialized) { reason = "Contact damage instance is already bound to a life and cannot be rebound."; return false; }
            if (enemy == null || enemy.IsDead || sensor == null || !sensor.isTrigger || damage <= 0)
                reason = "Contact damage requires a living enemy, Trigger sensor and positive damage.";
            else if (target == null || controller == null || target.gameObject.scene != gameObject.scene ||
                controller.gameObject.scene != gameObject.scene || !controller.CanBindContact(target, run, phase))
                reason = "Contact damage requires its explicit current-run player, controller and combat identities.";
            if (reason != null) { enabled = false; return false; }
            player = target; stage = controller; runId = run; phaseId = phase;
            initialized = true;
            return true;
        }

        private void OnTriggerEnter2D(Collider2D other) => TryDamage(other);
        private void OnTriggerStay2D(Collider2D other) => TryDamage(other);

        private void TryDamage(Collider2D other)
        {
            var skill=enemy != null ? enemy.GetComponent<EnemySkill>() : null;
            if (skill != null && !skill.Authorized) return;
            if (!initialized || !isActiveAndEnabled || sensor == null || !sensor.enabled ||
                enemy == null || enemy.IsDead || !enemy.isActiveAndEnabled || player == null || !player.isActiveAndEnabled ||
                stage == null || !stage.CanReceiveContactDamage(player, runId, phaseId) || other == null ||
                other.GetComponentInParent<PlayerHealth>() != player) return;
            // A lethal hit can synchronously retire this enemy through StageManager.
            var victim = player;
            var attacker = enemy.GetComponent<ActorAnimation>();
            int before = victim.CurrentHealth;
            var buffs = victim.GetComponent<BuffManager>();
            bool shield = buffs != null && buffs.ShieldAvailable;
            var runtime = victim.GetComponent<BuffRuntime>();
            bool batterySpent = runtime != null && runtime.BatterySpent;
            victim.TakeDamage(damage);
            if (attacker != null && victim != null &&
                (victim.CurrentHealth < before || (shield && !buffs.ShieldAvailable) ||
                (runtime != null && !batterySpent && runtime.BatterySpent)))
            {
                attacker.ContactAttack();
                MonsterFXActor.Safe(enemy, fx => fx.Contact(other.ClosestPoint(sensor.bounds.center)));
            }
        }
    }
}
