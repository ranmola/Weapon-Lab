using System;
using System.Collections.Generic;
using UnityEngine;

namespace WeaponLab
{
    public readonly struct ShopRefreshQuote
    {
        public string SessionId { get; }
        public ShopKind Kind { get; }
        public int Version { get; }
        public int SuccessfulRefreshes { get; }
        public int Cost { get; }
        internal ShopRefreshQuote(string session, ShopKind kind, int version, int count, int cost)
        {
            SessionId = session; Kind = kind; Version = version; SuccessfulRefreshes = count; Cost = cost;
        }
    }

    public sealed class ShopOffer
    {
        public string Id { get; }
        public ShopItemDefinition Item { get; }
        public string ItemId { get; }
        public string BuffId { get; }
        public bool Sold { get; internal set; }
        internal ShopOffer(ShopItemDefinition item)
        {
            Id = Guid.NewGuid().ToString("N"); Item = item; ItemId = item.Id; BuffId = item.Buff.Id;
        }
    }

    public sealed class ShopManager : MonoBehaviour
    {
        [SerializeField] private CurrencyManager wallet;
        [SerializeField] private PlayerHealth health;
        [SerializeField] private BuffManager buffs;
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private PlayerAutoWeapon weapon;
        [SerializeField] private EnemySpawner spawner;
        [SerializeField] private ShopItemDefinition[] items;
        [SerializeField] private StageManager stageOwner;
        public StageManager StageOwner => stageOwner;
        private readonly List<ShopOffer> goldOffers = new List<ShopOffer>();
        private readonly List<ShopOffer> bloodOffers = new List<ShopOffer>();
        private readonly HashSet<string> boughtOnce = new HashSet<string>(StringComparer.Ordinal);
        private readonly int[] refreshCounts = new int[2];
        private readonly int[] refreshVersions = new int[2];
        private bool busy, endRequested, ownsPause;
        private bool movementWasEnabled, weaponWasEnabled, spawnerWasEnabled;
        private float previousTimeScale;
        public CurrencyManager Wallet => wallet;
        public PlayerHealth Health => health;
        public BuffManager Buffs => buffs;
        public string SessionId { get; private set; }
        public bool IsOpen { get; private set; }
        public bool IsVisible { get; private set; }
        public bool IsBusy => busy || (wallet != null && wallet.PurchaseLocked) ||
            (health != null && health.PurchaseLocked) || (buffs != null && buffs.PurchaseLocked);
        public event Action Changed;
        public event Action TransactionCompleted;
#if UNITY_EDITOR
        // Set through reflection by the editor verification fixture only.
        private Action<string> commitProbe = null;
        private Action<string> refreshProbe = null;
#endif

        public IReadOnlyList<ShopOffer> GetOffers(ShopKind kind)
        {
            if (kind == ShopKind.Gold) return goldOffers.AsReadOnly();
            if (kind == ShopKind.Blood) return bloodOffers.AsReadOnly();
            return Array.Empty<ShopOffer>();
        }
        public bool WasBoughtOnce(string itemId) => boughtOnce.Contains(itemId);

        public bool ValidateCatalog(out string reason)
        {
            reason = null;
            if (wallet == null || health == null || buffs == null || movement == null || weapon == null || spawner == null)
                reason = "Shop dependencies are missing.";
            else if (wallet.gameObject.scene != gameObject.scene || health.gameObject.scene != gameObject.scene ||
                buffs.gameObject != health.gameObject || movement.gameObject != health.gameObject || weapon.gameObject != health.gameObject || spawner.gameObject.scene != gameObject.scene)
                reason = "Shop dependencies must belong to this run and player.";
            else if (items == null) reason = "Shop catalog is not configured.";
            if (reason != null || !buffs.ValidateCatalog(out reason)) return false;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in items)
            {
                if (item == null) { reason = "Shop catalog contains a null item."; return false; }
                if (!item.Validate(out reason)) return false;
                if (!ids.Add(item.Id)) { reason = "Duplicate shop item ID: " + item.Id; return false; }
                if (!buffs.TryGetBuff(item.Buff.Id, out var registered, out _, out reason)) return false;
                if (registered != item.Buff) { reason = "Item references a different Buff resource with the same ID."; return false; }
            }
            return true;
        }

        public bool BeginSession(out string reason)
        {
            if (stageOwner != null) return stageOwner.TryShowShop(out reason);
            return OpenSession(out reason);
        }

        internal bool BeginManagedSession(StageManager owner, out string reason)
        {
            if (owner != stageOwner) { reason = "Shop stage owner mismatch."; return false; }
            return OpenSession(out reason);
        }

        private bool OpenSession(out string reason)
        {
            reason = null;
            if (busy || !isActiveAndEnabled) { reason = "Shop is busy or disabled."; return false; }
            if (!ValidateCatalog(out reason)) return false;
            if (health.IsDead) { reason = "Player is dead."; return false; }
            if (IsOpen) { SetVisible(true); return true; }
            var gold = GenerateOffers(ShopKind.Gold);
            var blood = GenerateOffers(ShopKind.Blood);
            SessionId = Guid.NewGuid().ToString("N");
            Array.Clear(refreshCounts, 0, refreshCounts.Length);
            Array.Clear(refreshVersions, 0, refreshVersions.Length);
            goldOffers.Clear(); goldOffers.AddRange(gold);
            bloodOffers.Clear(); bloodOffers.AddRange(blood);
            if (stageOwner == null)
            {
                previousTimeScale = Time.timeScale;
                movementWasEnabled = movement.enabled; weaponWasEnabled = weapon.enabled; spawnerWasEnabled = spawner.enabled;
                ownsPause = true;
                movement.enabled = false; weapon.enabled = false; spawner.enabled = false;
                Time.timeScale = 0;
            }
            IsOpen = true; IsVisible = true;
            ShopNotifications.Publish(Changed, this);
            return true;
        }

        private List<ShopItemDefinition> EligibleItems(ShopKind kind)
        {
            var candidates = new List<ShopItemDefinition>();
            foreach (var item in items)
                if (item.Shop == kind && (!item.OncePerRun || !boughtOnce.Contains(item.Id)) && buffs.CanAddBuff(item.Buff.Id, out _))
                    candidates.Add(item);
            return candidates;
        }

        private List<ShopOffer> GenerateOffers(ShopKind kind)
        {
            var candidates = EligibleItems(kind);
            var offers = new List<ShopOffer>();
            while (offers.Count < 3 && candidates.Count > 0)
            {
                double total = 0;
                foreach (var item in candidates) total += item.Weight;
                double sample = UnityEngine.Random.value * total;
                var selected = candidates[candidates.Count - 1];
                foreach (var item in candidates)
                {
                    sample -= item.Weight;
                    if (sample <= 0) { selected = item; break; }
                }
                offers.Add(new ShopOffer(selected));
                candidates.RemoveAll(item => item.Buff.Id == selected.Buff.Id);
            }
            return offers;
        }

        public void SetVisible(bool visible)
        {
            if (!IsOpen || busy) return;
            IsVisible = visible;
            ShopNotifications.Publish(Changed, this);
        }

        public void EndSession()
        {
            if (stageOwner != null)
            {
                TryEndSession(SessionId, out _);
                return;
            }
            CloseSession();
        }

        public bool TryEndSession(string session, out string reason)
        {
            reason = null;
            if (!IsOpen || string.IsNullOrEmpty(session) || session != SessionId) { reason = "Shop session is closed or stale."; return false; }
            if (stageOwner != null) return stageOwner.TryContinue(stageOwner.RunId, stageOwner.PhaseId, session, out reason);
            EndSession();
            return true;
        }

        internal bool EndManagedSession(StageManager owner, out string reason)
        {
            reason = null;
            if (owner != stageOwner || IsBusy) { reason = "Shop owner mismatch or transaction is busy."; return false; }
            CloseSession();
            return true;
        }

        private void CloseSession()
        {
            if (busy) { endRequested = true; return; }
            if (!IsOpen && !IsVisible && !ownsPause) return;
            IsOpen = false; IsVisible = false;
            if (ownsPause)
            {
                ownsPause = false;
                if (movement != null) movement.enabled = movementWasEnabled;
                if (weapon != null) weapon.enabled = weaponWasEnabled;
                if (spawner != null) spawner.enabled = spawnerWasEnabled;
                Time.timeScale = previousTimeScale;
            }
            ShopNotifications.Publish(Changed, this);
        }
        private void OnDisable()
        {
            if (stageOwner != null) stageOwner.ShopUnavailable();
            else EndSession();
        }

        public bool ResetForNewRun(out string reason)
        {
            if (stageOwner != null) { reason = "Run resets are owned by StageManager."; return false; }
            return ResetSession(out reason);
        }

        internal bool ResetManagedSession(StageManager owner, out string reason)
        {
            if (owner != stageOwner) { reason = "Shop owner mismatch."; return false; }
            return ResetSession(out reason);
        }

        private bool ResetSession(out string reason)
        {
            reason = null;
            if (busy) { reason = "Purchase in progress."; return false; }
            CloseSession(); boughtOnce.Clear(); goldOffers.Clear(); bloodOffers.Clear(); SessionId = null;
            Array.Clear(refreshCounts, 0, refreshCounts.Length);
            Array.Clear(refreshVersions, 0, refreshVersions.Length);
            ShopNotifications.Publish(Changed, this);
            return true;
        }

        // Preview remains readable while a completed purchase is publishing its notifications.
        public bool CanPurchase(string session, string offerId, out string reason) =>
            ValidatePurchase(session, offerId, out _, out reason);

        private bool ValidatePurchase(string session, string offerId, out ShopOffer offer, out string reason)
        {
            offer = null; reason = null;
            if (!IsOpen || session != SessionId || string.IsNullOrEmpty(session)) { reason = "Shop session is closed or stale."; return false; }
            if (stageOwner != null && !stageOwner.CanInteractWithShop) { reason = "Shop is outside its managed stage."; return false; }
            if (!ValidateCatalog(out reason)) return false;
            if (health.IsDead) { reason = "Player is dead."; return false; }
            foreach (var entry in goldOffers) if (entry.Id == offerId) offer = entry;
            foreach (var entry in bloodOffers) if (entry.Id == offerId) offer = entry;
            if (offer == null) { reason = "Offer is stale or unknown."; return false; }
            if (offer.Sold) { reason = "Sold."; return false; }
            var item = offer.Item;
            if (Array.IndexOf(items, item) < 0 || item.Id != offer.ItemId || item.Buff.Id != offer.BuffId) { reason = "Offer configuration changed."; return false; }
            if (item.OncePerRun && boughtOnce.Contains(item.Id)) { reason = "One-time item already purchased."; return false; }
            if (!buffs.CanAddBuff(item.Buff.Id, out reason)) return false;
            if (item.Payment == ShopPayment.Gold)
            {
                if (!wallet.PrepareSpend(item.Price, out _)) { reason = "Insufficient Gold."; return false; }
            }
            else if (!health.PreparePayment(item.Price, item.Payment == ShopPayment.MaxHealth, out _))
            { reason = "Insufficient HP or maximum HP floor."; return false; }
            return true;
        }

        public bool TryPurchase(string session, string offerId, out string reason)
        {
            if (!EnterTransaction(out reason)) return false;
            try
            {
                if (!ValidatePurchase(session, offerId, out var offer, out reason)) return false;
                if (!buffs.PreparePurchase(offer.BuffId, out var plan, out reason)) return false;
                var item = offer.Item;
                int oldGold = wallet.Balance;
                var oldHealth = health.CapturePaymentState();
                var oldBuffs = buffs.CapturePurchaseState();
                bool onceWasBought = boughtOnce.Contains(item.Id);
                wallet.PrepareSpend(item.Price, out int newGold);
                health.PreparePayment(item.Price, item.Payment == ShopPayment.MaxHealth, out var newHealth);
                try
                {
                    if (item.Payment == ShopPayment.Gold) wallet.SetBalanceSilently(newGold);
                    else health.RestorePaymentState(newHealth);
                    Probe("AfterPayment");
                    if (!buffs.CommitPurchase(plan, out reason)) throw new InvalidOperationException(reason);
                    Probe("AfterBuff");
                    offer.Sold = true;
                    if (item.OncePerRun) boughtOnce.Add(item.Id);
                    Probe("AfterState");
                }
                catch (Exception exception)
                {
                    wallet.SetBalanceSilently(oldGold); health.RestorePaymentState(oldHealth);
                    buffs.RestorePurchaseState(oldBuffs); offer.Sold = false;
                    if (!onceWasBought) boughtOnce.Remove(item.Id);
                    reason = "Purchase rolled back: " + exception.Message;
                    return false;
                }
                if (item.Payment == ShopPayment.Gold)
                {
                    wallet.PublishPurchaseChange();
                    if (plan.stats.bonusMaxHealth != oldBuffs.stats.bonusMaxHealth) health.PublishPurchaseChange();
                }
                else health.PublishPurchaseChange();
                buffs.PublishPurchaseChange();
                ShopNotifications.Publish(Changed, this);
                CombatPresentation.Emit(this, FeedbackCue.Purchase, Vector3.zero);
                return true;
            }
            finally
            {
                ExitTransaction();
            }
        }

        private bool EnterTransaction(out string reason)
        {
            reason = null;
            if (IsBusy || wallet == null || health == null || buffs == null)
            { reason = "Shop transaction is busy or dependencies are missing."; return false; }
            busy = true;
            wallet.PurchaseLocked = health.PurchaseLocked = buffs.PurchaseLocked = true;
            return true;
        }

        private void ExitTransaction()
        {
            wallet.PurchaseLocked = health.PurchaseLocked = buffs.PurchaseLocked = false;
            busy = false;
            if (endRequested) { endRequested = false; EndSession(); }
            ShopNotifications.Publish(TransactionCompleted, this);
        }

        public bool TryGetRefreshState(ShopKind kind, out int count, out int version, out string reason)
        {
            count = version = 0; reason = null;
            if (!ValidKind(kind)) { reason = "Unsupported shop kind."; return false; }
            count = refreshCounts[(int)kind]; version = refreshVersions[(int)kind];
            return true;
        }

        public bool TryGetNextRefreshCost(ShopKind kind, out int cost, out string reason)
        {
            cost = 0;
            if (!TryGetRefreshState(kind, out int count, out int version, out reason)) return false;
            if (count < 0 || count == int.MaxValue || version < 0 || version == int.MaxValue)
            { reason = "Refresh counter or version capacity exceeded."; return false; }
            long value = count == 0 ? 0 : kind == ShopKind.Gold ? 5L * count : 1L;
            if (value > int.MaxValue) { reason = "Refresh fee capacity exceeded."; return false; }
            cost = (int)value;
            return true;
        }

        private static bool ValidKind(ShopKind kind) => kind == ShopKind.Gold || kind == ShopKind.Blood;

        public bool TryPreviewRefresh(string session, ShopKind kind, out ShopRefreshQuote quote, out string reason)
        {
            quote = default;
            if (IsBusy) { reason = "Shop transaction is busy."; return false; }
            return BuildRefreshQuote(session, kind, out quote, out reason);
        }

        private bool BuildRefreshQuote(string session, ShopKind kind, out ShopRefreshQuote quote, out string reason)
        {
            quote = default; reason = null;
            if (!ValidateRefreshIdentity(session, kind, out reason)) return false;
            if (!ValidateCatalog(out reason)) return false;
            if (health.IsDead) { reason = "Player is dead."; return false; }
            if (!TryGetNextRefreshCost(kind, out int cost, out reason)) return false;
            if (cost > 0 && (kind == ShopKind.Gold ? !wallet.PrepareSpend(cost, out _) : !health.PreparePayment(cost, false, out _)))
            { reason = "Insufficient refresh resource or current HP floor."; return false; }
            if (EligibleItems(kind).Count == 0) { reason = "No eligible refresh candidates."; return false; }
            quote = new ShopRefreshQuote(SessionId, kind, refreshVersions[(int)kind], refreshCounts[(int)kind], cost);
            return true;
        }

        private bool ValidateRefreshIdentity(string session, ShopKind kind, out string reason)
        {
            reason = null;
            if (!ValidKind(kind)) { reason = "Unsupported shop kind."; return false; }
            if (!IsOpen || !isActiveAndEnabled || string.IsNullOrEmpty(session) || session != SessionId)
            { reason = "Shop session is closed or stale."; return false; }
            if (stageOwner != null && !stageOwner.CanInteractWithShop) { reason = "Shop is outside its managed stage."; return false; }
            return true;
        }

        public bool TryRefresh(string session, ShopKind kind, int expectedVersion, out string reason)
        {
            if (!EnterTransaction(out reason)) return false;
            try
            {
                if (!ValidateRefreshIdentity(session, kind, out reason)) return false;
                if (expectedVersion != refreshVersions[(int)kind]) { reason = "Refresh quote is stale."; return false; }
                if (!BuildRefreshQuote(session, kind, out var quote, out reason)) return false;
                var target = kind == ShopKind.Gold ? goldOffers : bloodOffers;
                var oldOffers = new List<ShopOffer>(target);
                var oldRandom = UnityEngine.Random.state;
                int oldGold = wallet.Balance;
                var oldHealth = health.CapturePaymentState();
                int oldCount = refreshCounts[(int)kind], oldVersion = refreshVersions[(int)kind];
                try
                {
                    RefreshProbe("BeforeGeneration");
                    var replacement = GenerateOffers(kind);
                    RefreshProbe("AfterGeneration");
                    if (replacement.Count == 0) throw new InvalidOperationException("No eligible refresh candidates.");
                    if (quote.Cost > 0)
                    {
                        if (kind == ShopKind.Gold)
                        {
                            if (!wallet.PrepareSpend(quote.Cost, out int result)) throw new InvalidOperationException("Refresh Gold changed.");
                            wallet.SetBalanceSilently(result);
                        }
                        else
                        {
                            if (!health.PreparePayment(quote.Cost, false, out var result)) throw new InvalidOperationException("Refresh HP changed.");
                            health.RestorePaymentState(result);
                        }
                    }
                    RefreshProbe("AfterPayment");
                    target.Clear(); target.AddRange(replacement);
                    RefreshProbe("AfterOffers");
                    refreshCounts[(int)kind] = oldCount + 1;
                    refreshVersions[(int)kind] = oldVersion + 1;
                    RefreshProbe("AfterCounters");
                }
                catch (Exception exception)
                {
                    wallet.SetBalanceSilently(oldGold); health.RestorePaymentState(oldHealth);
                    target.Clear(); target.AddRange(oldOffers);
                    refreshCounts[(int)kind] = oldCount; refreshVersions[(int)kind] = oldVersion;
                    UnityEngine.Random.state = oldRandom;
                    reason = "Refresh rolled back: " + exception.Message;
                    return false;
                }
                if (quote.Cost > 0)
                {
                    if (kind == ShopKind.Gold) wallet.PublishPurchaseChange();
                    else health.PublishPurchaseChange();
                }
                ShopNotifications.Publish(Changed, this);
                return true;
            }
            finally { ExitTransaction(); }
        }

        private void RefreshProbe(string phase)
        {
#if UNITY_EDITOR
            refreshProbe?.Invoke(phase);
#endif
        }

        private void Probe(string phase)
        {
#if UNITY_EDITOR
            commitProbe?.Invoke(phase);
#endif
        }
    }
}
