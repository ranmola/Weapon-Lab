using UnityEngine;
namespace WeaponLab
{
    // One explicit movement modifier, consumed only by EnemyChase's physics writer.
    public sealed class EnemyBuffStatus : MonoBehaviour
    {
        private BuffRuntime owner;
        private EnemyHealth health;
        private string run, phase;
        private float slowUntil, slowFraction, pushTime, nextPush, nextTick, corrosionUntil;
        private Vector2 pushRemaining;
        private double corrosionDamage;
        public float SlowFraction => Time.time < slowUntil ? slowFraction : 0;
        public bool HasCorrosion => Time.time <= corrosionUntil;
        public void Bind(BuffRuntime source, string runId, string phaseId)
        {
            if (owner != null && (owner != source || run != runId || phase != phaseId)) return;
            owner = source; run = runId; phase = phaseId; health = GetComponent<EnemyHealth>();
            enabled = true;
        }
        public BuffRuntime Owner => owner;
        public void Clear()
        {
            enabled = false;
            owner = null; health = null; run = phase = null;
            slowUntil = slowFraction = pushTime = nextPush = nextTick = corrosionUntil = 0;
            pushRemaining = Vector2.zero; corrosionDamage = 0;
        }
        private void OnDisable()
        {
            owner = null; health = null;
            slowUntil = slowFraction = pushTime = nextPush = nextTick = corrosionUntil = 0;
            pushRemaining = Vector2.zero; corrosionDamage = 0;
        }
        private bool Authorized => isActiveAndEnabled && owner != null && owner.CanFight(run, phase) && health != null && !health.IsDead;
        public void Push(Vector2 direction, float distance, BuffCombatTuning tuning)
        {
            if (!Authorized || Time.time < nextPush) return;
            nextPush = Time.time + tuning.controlCooldown;
            if (GetComponent<BossAttack>() != null) distance *= .5f;
            pushTime = tuning.impactSeconds;
            pushRemaining = direction.normalized * distance;
        }
        public void Chill(BuffCombatTuning tuning)
        {
            if (!Authorized) return;
            float strength = tuning.slowFraction * (GetComponent<BossAttack>() != null ? .5f : 1);
            slowFraction = Time.time < slowUntil ? Mathf.Max(slowFraction, strength) : strength;
            slowUntil = Time.time + tuning.slowSeconds;
            CombatPresentation.BuffPulse(this, Color.cyan, transform.position, .4f, .16f);
        }
        public void Corrode(double damage, float seconds)
        {
            if (!Authorized) return;
            if (corrosionDamage <= 0 || Time.time > corrosionUntil) nextTick = Time.time + 1;
            corrosionDamage = damage;
            corrosionUntil = Time.time + seconds;
            CombatPresentation.BuffPulse(this, new Color(.4f,1,.1f), transform.position, .4f, .16f);
        }
        public Vector2 ModifyVelocity(Vector2 velocity)
        {
            if (!Authorized) return velocity;
            Vector2 push = Vector2.zero;
            if (pushTime > 0)
            {
                float elapsed = Mathf.Min(Time.fixedDeltaTime, pushTime);
                var portion = pushRemaining * (elapsed / pushTime);
                pushRemaining -= portion; pushTime -= elapsed;
                push = portion / Time.fixedDeltaTime;
            }
            return velocity * (1 - SlowFraction) + push;
        }
        private void Update()
        {
            if (owner == null || owner.Stage == null || health == null || health.IsDead || owner.Stage.RunId != run ||
                owner.Stage.PhaseId != phase || owner.Stage.State != RunStageState.Combat)
            { Clear(); return; }
            if (!Authorized) return;
            while (corrosionDamage > 0 && Time.time >= nextTick && nextTick <= corrosionUntil + .001f)
            {
                nextTick += 1;
                owner.DealFractional(health, corrosionDamage, run, phase);
                if (health == null || health.IsDead) return;
            }
        }
    }
}
