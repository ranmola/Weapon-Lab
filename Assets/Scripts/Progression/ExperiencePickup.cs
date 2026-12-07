using UnityEngine;

namespace WeaponLab
{
    [RequireComponent(typeof(CircleCollider2D))]
    public sealed class ExperiencePickup : MonoBehaviour
    {
        [SerializeField, Min(1)] private int amount = 1;
        private bool collected;
        public int Amount => amount;
        public void SetAmount(int value) => amount = Mathf.Max(1, value);
        private void OnTriggerEnter2D(Collider2D other)
        {
            var experience = other.GetComponentInParent<PlayerExperience>();
            if (collected || experience == null) return;
            collected = true;
            GetComponent<Collider2D>().enabled = false;
            experience.AddExperience(amount);
            Destroy(gameObject);
        }
    }
}
