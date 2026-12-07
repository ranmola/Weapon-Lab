using System;
using UnityEngine;

namespace WeaponLab
{
    [DefaultExecutionOrder(720)]
    public sealed class MonsterFXProjectile : MonoBehaviour
    {
        private EnemySkill source;
        public EnemySkill Source => source;
        private Rigidbody2D body;
        private FXHandle flight;
        private float headOffset;
        public static void Attach(EnemyProjectile projectile, EnemySkill owner)
        {
            try
            {
                var pool = MonsterFXPlayer.For(projectile);
                if (pool == null) return;
                var visual = projectile.gameObject.AddComponent<MonsterFXProjectile>(); visual.source = owner; visual.body = projectile.GetComponent<Rigidbody2D>();
                string id = owner.archetype == EnemyArchetype.Hive ? "hive-projectile" : owner.archetype == EnemyArchetype.Overseer ? "overseer-projectile" :
                    owner.archetype == EnemyArchetype.Interdictor ? "magnetic-orb" : "coral-projectile";
                // Measured white-core centroid across all atlas frames relative to the supplied pivot.
                // Keep atlas pivots intact, offset this single visual so the bright head sits on the real collider.
                Vector2 natural = pool.library.WorldSize(id);
                var actor = owner.GetComponent<ActorAnimation>();
                float unit = actor.source.transform.TransformVector(Vector3.up * actor.source.sprite.bounds.size.y).magnitude;
                Vector2 size = natural * unit * MonsterFXReference.Scale(owner.archetype, id);
                visual.headOffset = size.x * (id == "hive-projectile" ? .381f : id == "magnetic-orb" ? .114f : .147f);
                visual.flight = pool.Play(id, visual.body.position - visual.body.linearVelocity.normalized * visual.headOffset, visual.body.linearVelocity.normalized, size, true, null, true, false, visual);
                if (visual.flight != null)
                {
                    visual.flight.SortingOrder = 50;
                    // Preserve the original collider and its centre; only the render is replaced.
                    foreach (var renderer in projectile.GetComponentsInChildren<SpriteRenderer>()) renderer.enabled = false;
                }
            }
            catch (Exception ex) { Debug.LogWarning("Projectile FX binding: " + ex.Message, projectile); }
        }
        public static void Impact(EnemyProjectile projectile)
        {
            try
            {
                var visual = projectile.GetComponent<MonsterFXProjectile>();
                if (visual == null || visual.body == null || visual.source == null) return;
                var pool = MonsterFXPlayer.For(projectile);
                pool?.Play("armor-impact", visual.body.position, visual.body.linearVelocity.normalized, new Vector2(.6f,.4f), false, null, false, false, visual.source);
            }
            catch (Exception ex) { Debug.LogWarning("Projectile impact FX: " + ex.Message, projectile); }
        }
        public static void Stop(EnemyProjectile projectile)
        {
            try { projectile.GetComponent<MonsterFXProjectile>()?.flight?.Stop(); }
            catch (Exception ex) { Debug.LogWarning("Projectile FX cancel: " + ex.Message, projectile); }
        }
        private void LateUpdate()
        {
            if (source == null || !source.IdentityValid) { flight?.Stop(); return; }
            if (Time.timeScale > 0 && body != null) flight?.SetPose(body.position - body.linearVelocity.normalized * headOffset, body.linearVelocity.normalized);
        }
        private void OnDisable() { flight?.Stop(); }
    }
}
