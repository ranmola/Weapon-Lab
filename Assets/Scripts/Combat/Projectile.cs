using System.Collections.Generic;
using UnityEngine;

namespace WeaponLab
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class Projectile : MonoBehaviour
    {
        [SerializeField, Min(.1f)] private float speed = 12;
        [SerializeField, Min(.05f)] private float lifetime = 2;
        [SerializeField, Min(1)] private int damage = 1;
        private bool consumed, auxiliary, firstHit = true;
        private Transform owner;
        private Rigidbody2D body;
        private int remainingPenetration, remainingBounces;
        private BuffManager buffs;
        private BuffRuntime runtime;
        private BuffShot shot;
        private bool requiresAuthorization;
        private string run, phase;
        private float lifeStealRate;
        private double exactDamage;
        private readonly HashSet<EnemyHealth> hitEnemies = new HashSet<EnemyHealth>();
        public Transform Owner => owner;
        public int ShotDamage => damage;
        public double CurrentDamage => exactDamage;
        public bool IsCritical { get; private set; }
        public bool IsAuxiliary => auxiliary;
        public string ShotId => shot != null ? shot.id : null;
        public int RicochetCount { get; private set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            Destroy(gameObject, Mathf.Max(.05f, lifetime));
        }
        public void Launch(Vector2 direction, Transform shooter, int shotDamage, int extraPenetration = 0,
            float criticalChance = 0, float criticalMultiplier = 2, float healingRate = 0, BuffShot snapshot = null)
        {
            owner = shooter;
            buffs = owner != null ? owner.GetComponent<BuffManager>() : null;
            runtime = owner != null ? owner.GetComponent<BuffRuntime>() : null;
            requiresAuthorization = buffs != null && buffs.Stage != null;
            if (requiresAuthorization) { run = buffs.Stage.RunId; phase = buffs.Stage.PhaseId; }
            if (snapshot != null)
            {
                if (runtime == null || snapshot.owner != runtime) { Consume(); return; }
                run = snapshot.run; phase = snapshot.phase;
            }
            shot = snapshot;
            remainingBounces = snapshot != null ? (int)snapshot.stats.ricochets : 0;
            lifeStealRate = healingRate;
            IsCritical = criticalChance > 0 && (Random.value < criticalChance || criticalChance == 1);
            damage = Mathf.Max(1, shotDamage);
            if (IsCritical && WeaponStats.Finite(criticalMultiplier) && criticalMultiplier >= 1)
                damage = (int)System.Math.Min(int.MaxValue, System.Math.Round((double)damage * criticalMultiplier));
            exactDamage = IsCritical && snapshot != null
                ? System.Math.Min(int.MaxValue, (double)shotDamage * criticalMultiplier) : damage;
            remainingPenetration = Mathf.Max(0, extraPenetration);
            var collider = GetComponent<Collider2D>();
            if (owner != null)
                foreach (var ownerCollider in owner.GetComponentsInChildren<Collider2D>())
                    Physics2D.IgnoreCollision(collider, ownerCollider);
            body.linearVelocity = direction.normalized * speed;
        }
        public void LaunchAuxiliary(Vector2 direction, Transform shooter, double amount, EnemyHealth excluded, float seconds)
        {
            Launch(direction, shooter, 1);
            auxiliary = true;
            exactDamage = amount;
            if (excluded != null) hitEnemies.Add(excluded);
            Destroy(gameObject, Mathf.Min(lifetime, seconds));
        }
        private void FixedUpdate()
        {
            if (consumed || Time.timeScale <= 0) return;
            if (requiresAuthorization && (buffs == null || !buffs.AuthorizesShot(run, phase))) { Consume(); return; }
            if (shot == null || shot.stats.homingDegrees <= 0 || runtime == null) return;
            var target = runtime.FindTarget(body.position, shot.tuning.homingRadius, hitEnemies);
            if (target == null) return;
            Vector2 desired = target.GetComponent<Rigidbody2D>().position - body.position;
            float angle = Vector2.SignedAngle(body.linearVelocity, desired);
            float turn = Mathf.Clamp(angle, -shot.stats.homingDegrees * Time.fixedDeltaTime, shot.stats.homingDegrees * Time.fixedDeltaTime);
            body.linearVelocity = Quaternion.Euler(0, 0, turn) * body.linearVelocity;
        }
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (Time.timeScale <= 0 || consumed) return;
            if (other.GetComponentInParent<EnemyContactDamage>() != null || other.GetComponentInParent<GroundPickup>() != null) return;
            if (owner != null && (other.transform == owner || other.transform.IsChildOf(owner))) return;
            if (requiresAuthorization && (buffs == null || !buffs.AuthorizesShot(run, phase))) { Consume(); return; }
            var chase = other.GetComponentInParent<EnemyChase>();
            var health = chase != null ? chase.GetComponent<EnemyHealth>() : null;
            if (health != null && !health.IsDead)
            {
                if (runtime != null && !runtime.IsTarget(health)) return;
                if (!hitEnemies.Add(health)) return;
                Vector2 point = body.position;
                MonsterFXActor.Safe(health, fx => fx.HitAt(point));
                Vector2 direction = body.linearVelocity.normalized;
                // Preserve the old Launch contract for scenes and tools without a shot context.
                bool legacy = shot == null && !auxiliary;
                if (legacy) { if (remainingPenetration == 0) Consume(); else remainingPenetration--; }
                int actual;
                if (auxiliary || RicochetCount > 0 || exactDamage != damage)
                    actual = runtime != null ? runtime.DealFractional(health, exactDamage, run, phase, !auxiliary) : health.ApplyDamage((int)exactDamage);
                else actual = health.ApplyDamage(damage);
                if (!auxiliary && buffs != null) buffs.RecordDamage(actual, lifeStealRate, run, phase);
                if (legacy) return;
                if (consumed || (requiresAuthorization && !buffs.AuthorizesShot(run, phase))) { Consume(); return; }
                if (shot != null && runtime != null) runtime.MainHit(shot, health, point, direction, firstHit);
                firstHit = false;
                if (consumed || (requiresAuthorization && !buffs.AuthorizesShot(run, phase))) { Consume(); return; }
                if (auxiliary) { Consume(); return; }
                if (remainingPenetration > 0) { remainingPenetration--; return; }
                if (remainingBounces > 0 && runtime != null)
                {
                    var next = runtime.FindTarget(point, shot.tuning.ricochetRadius, hitEnemies);
                    if (next != null)
                    {
                        remainingBounces--; RicochetCount++; runtime.RicochetHops++;
                        exactDamage *= shot.tuning.ricochetRetention;
                        body.linearVelocity = (next.GetComponent<Rigidbody2D>().position - point).normalized * speed;
                        CombatPresentation.BuffPulse(this, Color.yellow, point, .24f, .12f);
                        return;
                    }
                }
                Consume();
            }
            else if (!other.isTrigger && other.GetComponentInParent<PlayerMovement>() == null && chase == null) Consume();
        }
        private void Consume()
        {
            if (consumed) return;
            consumed = true;
            body.linearVelocity = Vector2.zero;
            GetComponent<Collider2D>().enabled = false;
            body.simulated = false;
            Destroy(gameObject);
        }
        public void Retire() => Consume();
    }
}
