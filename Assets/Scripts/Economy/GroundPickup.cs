using UnityEngine;

namespace WeaponLab
{
    [RequireComponent(typeof(CircleCollider2D))]
    public sealed class GroundPickup : MonoBehaviour
    {
        private RunLoot loot;
        private PlayerHealth player;
        private string run, batch;
        private bool consumed;
        public PickupKind Kind { get; private set; }
        public int Amount { get; private set; }
        internal void Initialize(RunLoot owner, PlayerHealth target, string runId, string batchId, PickupKind kind, int amount)
        {
            loot = owner; player = target; run = runId; batch = batchId; Kind = kind; Amount = amount;
        }
        private void Update()
        {
            if (consumed || loot == null || player == null || !loot.IsAuthorized(run, batch)) return;
            if (Kind == PickupKind.Health && player.CurrentHealth >= player.MaxHealth) return;
            var buffs = player.GetComponent<BuffManager>();
            var runtime = player.GetComponent<BuffRuntime>();
            float bonus = buffs != null ? buffs.EffectiveStats.expansion.pickupBonus : 0;
            if (bonus <= 0 || runtime == null) return;
            float reach = GetComponent<CircleCollider2D>().bounds.extents.x + player.GetComponent<Collider2D>().bounds.extents.magnitude;
            Vector2 position = player.GetComponent<Rigidbody2D>().position;
            if (Vector2.Distance(transform.position, position) > reach * (1 + bonus)) return;
            transform.position = Vector2.MoveTowards(transform.position, position, runtime.Tuning.magnetSpeed * Time.deltaTime);
            // Collection remains owned by the real Trigger callback and RunLoot.TryCollect.
        }
        private void OnTriggerEnter2D(Collider2D other) => Collect(other);
        private void OnTriggerStay2D(Collider2D other) => Collect(other);
        private void Collect(Collider2D other)
        {
            if (consumed || loot == null || other.GetComponentInParent<PlayerHealth>() != player) return;
            loot.TryCollect(this, run, batch);
        }
        internal void Retire()
        {
            consumed = true;
            GetComponent<Collider2D>().enabled = false;
            Destroy(gameObject);
        }
    }
}
