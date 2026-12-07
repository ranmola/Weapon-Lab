using System;
using UnityEngine;

namespace WeaponLab
{
    public sealed class PlayerHealth : MonoBehaviour
    {
        public const int MinimumMaxHealth = 3;
        [SerializeField, Min(MinimumMaxHealth)] private int initialMaxHealth = 10;
        [SerializeField, Min(0)] private float invulnerabilityDuration = 0.75f;
        [SerializeField] private int currentHealth;
        [SerializeField] private int maxHealth;
        [SerializeField] private int sacrificedMaxHealth;
        [SerializeField] private bool isDead;
        private float invulnerableUntil;
        private BuffManager buffs;
        private int bonusMaxHealth;
        public int BonusMaxHealth => bonusMaxHealth;
        internal void SetMaxHealthBonus(int amount)
        {
            bonusMaxHealth = amount;
            maxHealth = Mathf.Max(MinimumMaxHealth, initialMaxHealth + bonusMaxHealth - sacrificedMaxHealth);
            currentHealth = Mathf.Min(currentHealth, maxHealth);
        }
        internal bool PurchaseLocked { get; set; }

        public int InitialMaxHealth => initialMaxHealth;
        public int CurrentHealth => currentHealth;
        public int MaxHealth => maxHealth;
        public int SacrificedMaxHealth => sacrificedMaxHealth;
        public bool IsDead => isDead;
        public event Action Changed;
        public event Action Died;

        private void Awake() { buffs = GetComponent<BuffManager>(); ResetForNewRun(); }

        public void TakeDamage(int amount)
        {
            if (PurchaseLocked || amount <= 0 || isDead || Time.time < invulnerableUntil) return;
            if (buffs != null && buffs.TryAbsorbCombatDamage())
            {
                invulnerableUntil = Time.time + Mathf.Max(0, invulnerabilityDuration);
                CombatPresentation.Emit(this, FeedbackCue.Shield, transform.position);
                PublishPurchaseChange(); buffs.PublishPurchaseChange();
                return;
            }
            var runtime = GetComponent<BuffRuntime>();
            if (amount >= currentHealth && runtime != null && runtime.TryBackup(out int revived))
            {
                currentHealth = revived;
                invulnerableUntil = Time.time + 1;
                CombatPresentation.BuffPulse(this, new Color(.3f, 1, .85f), transform.position, .9f, .35f);
                GetComponent<ActorAnimation>()?.Feedback(FeedbackCue.Phase);
                PublishPurchaseChange();
                return;
            }
            string damageRun = buffs != null && buffs.Stage != null ? buffs.Stage.RunId : null;
            string damagePhase = buffs != null && buffs.Stage != null ? buffs.Stage.PhaseId : null;
            currentHealth = Mathf.Max(0, currentHealth - amount);
            invulnerableUntil = Time.time + Mathf.Max(0, invulnerabilityDuration);
            CombatPresentation.Emit(this, FeedbackCue.Hurt, transform.position);
            bool died = currentHealth == 0;
            isDead = died;
            PublishPurchaseChange();
            if (died) ShopNotifications.Publish(Died, this);
            else runtime?.OnDamageTaken(damageRun, damagePhase);
        }

        public void Heal(int amount)
        {
            if (PurchaseLocked || amount <= 0 || isDead) return;
            // Limit the addition first to avoid integer overflow for large requests.
            int restored = Mathf.Min(amount, maxHealth - currentHealth);
            if (restored == 0) return;
            currentHealth += restored;
            if (buffs != null) buffs.ClearHealingAtFullHealth();
            Changed?.Invoke();
        }
        internal void HealFromCombat(int amount)
        {
            if (PurchaseLocked || amount <= 0 || isDead) return;
            int restored = Mathf.Min(amount, maxHealth - currentHealth);
            if (restored <= 0) return;
            currentHealth += restored;
            PublishPurchaseChange();
        }

        public bool TrySpendCurrentHealth(int amount)
        {
            if (PurchaseLocked || !PreparePayment(amount, false, out var result)) return false;
            RestorePaymentState(result);
            if (buffs != null) buffs.ClearHealingAtFullHealth();
            Changed?.Invoke();
            return true;
        }

        public bool TryReduceMaxHealth(int amount)
        {
            if (PurchaseLocked || !PreparePayment(amount, true, out var result)) return false;
            RestorePaymentState(result);
            if (buffs != null) buffs.ClearHealingAtFullHealth();
            Changed?.Invoke();
            return true;
        }

        internal struct PaymentState
        {
            internal int current, maximum, sacrificed, bonus;
            internal bool dead;
            internal float invulnerableUntil;
        }
        internal PaymentState CapturePaymentState() => new PaymentState
        {
            current = currentHealth, maximum = maxHealth, sacrificed = sacrificedMaxHealth,
            dead = isDead, invulnerableUntil = invulnerableUntil, bonus = bonusMaxHealth
        };
        internal bool PreparePayment(int amount, bool maximum, out PaymentState state)
        {
            state = CapturePaymentState();
            if (amount <= 0 || isDead) return false;
            if (maximum)
            {
                if (amount > maxHealth - MinimumMaxHealth) return false;
                state.maximum -= amount;
                state.sacrificed += amount;
                state.current = Mathf.Min(state.current, state.maximum);
            }
            else
            {
                if (amount >= currentHealth) return false;
                state.current -= amount;
            }
            return true;
        }
        internal void RestorePaymentState(PaymentState state)
        {
            currentHealth = state.current; maxHealth = state.maximum; sacrificedMaxHealth = state.sacrificed;
            isDead = state.dead; invulnerableUntil = state.invulnerableUntil;
            bonusMaxHealth = state.bonus;
        }
        internal void PublishPurchaseChange()
        {
            if (buffs != null) buffs.ClearHealingAtFullHealth();
            ShopNotifications.Publish(Changed, this);
        }

        public void ResetForNewRun()
        {
            if (PurchaseLocked) return;
            maxHealth = Mathf.Max(MinimumMaxHealth, initialMaxHealth);
            bonusMaxHealth = 0;
            currentHealth = maxHealth;
            sacrificedMaxHealth = 0;
            isDead = false;
            invulnerableUntil = float.NegativeInfinity;
            if (buffs != null) buffs.ClearHealingAtFullHealth();
            Changed?.Invoke();
        }
    }
}
