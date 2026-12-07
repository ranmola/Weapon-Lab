using UnityEngine;
using UnityEngine.UI;

namespace WeaponLab
{
    public sealed class PlayerHealthHUD : MonoBehaviour
    {
        [SerializeField] private PlayerHealth health;
        [SerializeField] private Text label;
        [SerializeField] private bool compact;

        private void OnEnable()
        {
            if (health == null || label == null)
            {
                Debug.LogError("PlayerHealthHUD requires health and text references.", this);
                enabled = false;
                return;
            }
            health.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (health != null) health.Changed -= Refresh;
        }

        private void Refresh() => label.text = (compact?"":"HP ") + health.CurrentHealth + " / " + health.MaxHealth;
    }
}
