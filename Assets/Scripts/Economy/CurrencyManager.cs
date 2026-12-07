using System;
using UnityEngine;

namespace WeaponLab
{
    public sealed class CurrencyManager : MonoBehaviour
    {
        private int balance;
        internal bool PurchaseLocked { get; set; }
        public int Balance => balance;
        public event Action Changed;

        // Reject the whole addition on overflow. Never wrap or partially credit.
        public bool Add(int amount)
        {
            if (!Increase(amount)) return false;
            Changed?.Invoke();
            return true;
        }

        private bool Increase(int amount)
        {
            if (PurchaseLocked || amount <= 0 || amount > int.MaxValue - balance) return false;
            balance += amount;
            return true;
        }

        internal bool AddDeferredReward(int amount)
        {
            if (!Increase(amount)) return false;
            PublishPurchaseChange();
            return true;
        }

        public bool TrySpend(int amount)
        {
            if (PurchaseLocked || !PrepareSpend(amount, out int result)) return false;
            balance = result;
            Changed?.Invoke();
            return true;
        }

        internal bool PrepareSpend(int amount, out int result)
        {
            result = balance;
            if (amount <= 0 || amount > balance) return false;
            result -= amount;
            return true;
        }
        internal void SetBalanceSilently(int value) => balance = value;
        internal void PublishPurchaseChange() => ShopNotifications.Publish(Changed, this);

        public void ResetForNewRun()
        {
            if (PurchaseLocked) return;
            if (balance == 0) return;
            balance = 0;
            Changed?.Invoke();
        }
    }
}
