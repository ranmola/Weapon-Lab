using UnityEngine;

namespace WeaponLab
{
    public enum ShopKind { Gold, Blood }
    public enum ShopPayment { Gold, CurrentHealth, MaxHealth }

    [CreateAssetMenu(menuName = "Weapon Lab/Shop Item")]
    public sealed class ShopItemDefinition : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private BuffDefinition buff;
        [SerializeField] private ShopKind shop;
        [SerializeField] private ShopPayment payment;
        [SerializeField] private int price = 1;
        [SerializeField] private float weight = 1;
        [SerializeField] private bool oncePerRun;
        public string Id => id;
        public BuffDefinition Buff => buff;
        public ShopKind Shop => shop;
        public ShopPayment Payment => payment;
        public int Price => price;
        public float Weight => weight;
        public bool OncePerRun => oncePerRun;

        public bool Validate(out string reason)
        {
            reason = null;
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim()) reason = "Item ID is invalid.";
            else if (buff == null) reason = "Item Buff reference is missing.";
            else if (!buff.Validate(out reason)) return false;
            else if (!System.Enum.IsDefined(typeof(ShopKind), shop) || !System.Enum.IsDefined(typeof(ShopPayment), payment)) reason = "Unsupported shop or payment.";
            else if ((shop == ShopKind.Gold) != (payment == ShopPayment.Gold)) reason = "Shop and payment type conflict.";
            else if (price <= 0) reason = "Price must be positive.";
            else if (!WeaponStats.Finite(weight) || weight <= 0) reason = "Weight must be finite and positive.";
            return reason == null;
        }
    }
}
