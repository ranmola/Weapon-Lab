using UnityEngine;

namespace WeaponLab
{
    [RequireComponent(typeof(EnemyHealth))]
    public sealed class EnemyKillReward : MonoBehaviour
    {
        [SerializeField, Min(1)] private int coins = 2;
        private EnemyHealth health;
        private CurrencyManager wallet;
        private bool resolved;
        private bool suppressed;
        private RunLoot loot;
        private bool dropsBound;
        private string dropRun, dropBatch;
        public void BindDrops(RunLoot owner)
        {
            if (owner == null || owner.gameObject.scene != gameObject.scene || (loot != null && loot != owner))
                throw new System.InvalidOperationException("Reward requires its own run's loot batch.");
            loot = owner; dropsBound = true; dropRun = owner.RunId; dropBatch = owner.BatchId;
        }
        private System.Action<EnemyHealth, System.Action> deferredDeath;
        public void DeferDeath(System.Action<EnemyHealth, System.Action> recorder) => deferredDeath = recorder;

        private sealed class Credit
        {
            internal CurrencyManager wallet;
            internal int amount;
            private bool granted;
            internal void Grant()
            {
                if (granted) return;
                granted = true;
                if (!wallet.AddDeferredReward(amount)) Debug.LogWarning("Deferred reward credit rejected.", wallet);
            }
        }
        public int Coins => coins;
        internal void ConfigureCoins(int value)
        {
            if (resolved || value < 1) throw new System.InvalidOperationException("Invalid reward initialization.");
            coins = value;
        }
        public CurrencyManager Wallet => wallet;

        private void Awake() => health = GetComponent<EnemyHealth>();
        private void OnEnable() => health.Died += OnEnemyDied;
        private void OnDisable() => health.Died -= OnEnemyDied;

        public void Initialize(CurrencyManager runWallet)
        {
            if (runWallet == null || runWallet.gameObject.scene != gameObject.scene ||
                (wallet != null && wallet != runWallet))
                throw new System.InvalidOperationException("EnemyKillReward requires its own run's scene wallet and cannot be rebound.");
            wallet = runWallet;
        }

        private void Start()
        {
            if (wallet == null) Debug.LogError("EnemyKillReward was not initialized with a run wallet.", this);
        }

        // Call before any lethal-damage cleanup path. Suppression lasts for this instance.
        public void SuppressReward() => suppressed = true;

        private void OnEnemyDied(EnemyHealth source)
        {
            if (source != health || !source.IsDead || resolved || suppressed) return;
            resolved = true;
            if (dropsBound)
            {
                if (loot == null) { Debug.LogError("Bound loot owner is missing; reward rejected.", this); return; }
                if (!loot.IsAuthorized(dropRun, dropBatch)) return;
                var body = GetComponent<Rigidbody2D>();
                var payload = loot.CaptureDeath(coins, body != null ? body.position : (Vector2)transform.position);
                if (deferredDeath != null) deferredDeath(source, payload);
                else payload();
                return;
            }
            if (deferredDeath != null)
            {
                var credit = new Credit { wallet = wallet, amount = coins };
                deferredDeath(source, credit.Grant);
                return;
            }
            if (wallet == null)
            {
                Debug.LogError("EnemyKillReward cannot award without its run wallet.", this);
                return;
            }
            if (!wallet.Add(coins)) Debug.LogWarning("EnemyKillReward credit rejected: invalid amount or wallet capacity exceeded.", this);
        }
    }
}
