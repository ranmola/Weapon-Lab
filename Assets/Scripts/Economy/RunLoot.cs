using System;
using System.Collections.Generic;
using UnityEngine;

namespace WeaponLab
{
    public enum PickupKind { Gold, Health }

    // Owns a scene-local batch, whose lifetime spans Combat and Loot, independently of damage identities.
    public sealed class RunLoot : MonoBehaviour
    {
        [SerializeField] private StageManager stage;
        [SerializeField] private EnemySpawner arena;
        [SerializeField] private PlayerHealth player;
        [SerializeField] private CurrencyManager wallet;
        [SerializeField] private GroundPickup goldPrefab, healthPrefab;
        [SerializeField, Range(0, 1)] private float healthProbability = 0.05f;
        [SerializeField, Min(1)] private int healthAmount = 1;
        private readonly HashSet<GroundPickup> items = new HashSet<GroundPickup>();
        public string BatchId { get; private set; }
        public string RunId { get; private set; }
        public int ActiveCount => items.Count;
        public int Kills { get; private set; }
        public long GoldDropped { get; private set; }
        public long GoldCollected { get; private set; }
        public long GoldDiscarded { get; private set; }
        public int HealthDropped { get; private set; }
        public int HealthCollected { get; private set; }
        public int HealthRestored { get; private set; }
        public float HealthProbability
        {
            get
            {
                var buffs = player != null ? player.GetComponent<BuffManager>() : null;
                float chance = buffs != null ? buffs.EffectiveStats.expansion.healthDropChance : 0;
                return chance > 0 ? chance : healthProbability;
            }
        }
        public bool Validate() => stage != null && arena != null && player != null && wallet != null &&
            goldPrefab != null && healthPrefab != null && healthAmount > 0 &&
            WeaponStats.Finite(healthProbability) && healthProbability >= 0 && healthProbability <= 1 &&
            stage.gameObject.scene == gameObject.scene && player.gameObject.scene == gameObject.scene && wallet.gameObject.scene == gameObject.scene;

        public void BeginBatch(string run)
        {
            ClearBatch();
            RunId = run;
            BatchId = Guid.NewGuid().ToString("N");
            Kills = HealthDropped = HealthCollected = HealthRestored = 0;
            GoldDropped = GoldCollected = GoldDiscarded = 0;
        }

        public bool IsAuthorized(string run, string batch) => isActiveAndEnabled && !string.IsNullOrEmpty(BatchId) &&
            run == RunId && batch == BatchId && stage != null && stage.HasControl && stage.isActiveAndEnabled &&
            stage.RunId == run && (stage.State == RunStageState.Combat || stage.State == RunStageState.Loot) &&
            player != null && !player.IsDead && player.isActiveAndEnabled && Time.timeScale > 0;

        internal sealed class DeathCredit
        {
            internal readonly string Id = Guid.NewGuid().ToString("N");
            internal readonly string Run, Batch, Phase;
            private readonly RunLoot owner;
            private bool executing, claimed;
            internal DeathCredit(RunLoot source, string run, string batch, string phase)
            { owner = source; Run = run; Batch = batch; Phase = phase; }
            internal bool TryClaim(BuffRuntime claimant)
            {
                if (claimed || !executing || owner == null || claimant == null || !claimant.isActiveAndEnabled ||
                    owner.player.GetComponent<BuffRuntime>() != claimant || !owner.IsAuthorized(Run, Batch) ||
                    !owner.stage.CanSettleKillCredit(owner.player, Run, Phase)) return false;
                claimed = true;
                return true;
            }
            internal void NotifyRecycler()
            {
                executing = true;
                try { owner.player.GetComponent<BuffRuntime>()?.OnLegalKill(this); }
                finally { executing = false; }
            }
        }

        internal Action CaptureDeath(int coins, Vector2 position)
        {
            string run = RunId, batch = BatchId;
            string combatPhase = stage.PhaseId;
            var credit = new DeathCredit(this, run, batch, combatPhase);
            bool healthDrop = ShouldDropHealth(UnityEngine.Random.value, HealthProbability);
            bool executed = false;
            return () =>
            {
                if (executed) return;
                executed = true;
                if (!IsAuthorized(run, batch) || !stage.CanSettleKillCredit(player, run, combatPhase) || coins <= 0) return;
                Kills++;
                credit.NotifyRecycler();
                if (!IsAuthorized(run, batch) || !stage.CanSettleKillCredit(player, run, combatPhase)) return;
                Spawn(goldPrefab, PickupKind.Gold, coins, position + (healthDrop ? Vector2.left * 0.3f : Vector2.zero));
                GoldDropped += coins;
                if (healthDrop)
                {
                    Spawn(healthPrefab, PickupKind.Health, healthAmount, position + Vector2.right * 0.3f);
                    HealthDropped++;
                }
            };
        }

        internal bool SpawnCompletionGold(int amount)
        {
            if (amount <= 0 || !IsAuthorized(RunId, BatchId) || stage.State != RunStageState.Loot) return false;
            Spawn(goldPrefab, PickupKind.Gold, amount, player.GetComponent<Rigidbody2D>().position + Vector2.right * .65f);
            GoldDropped += amount;
            return true;
        }
        public static bool ShouldDropHealth(float roll, float probability) => roll >= 0 && roll <= 1 &&
            probability > 0 && (probability == 1 || roll < probability);

        private void Spawn(GroundPickup prefab, PickupKind kind, int amount, Vector2 position)
        {
            Rect bounds = arena.ArenaBounds;
            float margin = prefab.GetComponent<CircleCollider2D>().radius * Mathf.Max(Mathf.Abs(prefab.transform.lossyScale.x), Mathf.Abs(prefab.transform.lossyScale.y)) + 0.05f;
            position.x = Mathf.Clamp(position.x, bounds.xMin + margin, bounds.xMax - margin);
            position.y = Mathf.Clamp(position.y, bounds.yMin + margin, bounds.yMax - margin);
            var item = Instantiate(prefab, position, Quaternion.identity, transform);
            item.Initialize(this, player, RunId, BatchId, kind, amount);
            items.Add(item);
        }

        internal bool TryCollect(GroundPickup item, string run, string batch)
        {
            if (!IsAuthorized(run, batch) || !items.Contains(item) || wallet.PurchaseLocked || player.PurchaseLocked) return false;
            int restored = 0;
            if (item.Kind == PickupKind.Gold)
            {
                if (item.Amount <= 0 || item.Amount > int.MaxValue - wallet.Balance) return false;
            }
            else
            {
                restored = Mathf.Min(item.Amount, player.MaxHealth - player.CurrentHealth);
                if (restored <= 0) return false;
            }
            // No observers run until the item, resource and statistics are all committed.
            Vector3 pickupPosition = item.transform.position;
            item.Retire();
            items.Remove(item);
            if (item.Kind == PickupKind.Gold)
            {
                wallet.SetBalanceSilently(wallet.Balance + item.Amount);
                GoldCollected += item.Amount;
                wallet.PublishPurchaseChange();
            }
            else
            {
                var state = player.CapturePaymentState();
                state.current += restored;
                player.RestorePaymentState(state);
                HealthCollected++;
                HealthRestored += restored;
                player.PublishPurchaseChange();
            }
            CombatPresentation.Emit(this, item.Kind == PickupKind.Gold ? FeedbackCue.Gold : FeedbackCue.Health, pickupPosition);
            return true;
        }

        public void ClearBatch()
        {
            // Revoke first, including callbacks arriving during Unity's deferred destruction.
            BatchId = null;
            RunId = null;
            foreach (var item in items)
            {
                if (item == null) continue;
                if (item.Kind == PickupKind.Gold) GoldDiscarded += item.Amount;
                item.Retire();
            }
            items.Clear();
        }
        private void OnDisable() => ClearBatch();
    }
}
