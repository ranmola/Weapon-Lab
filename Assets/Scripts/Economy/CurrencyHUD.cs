using UnityEngine;
using UnityEngine.UI;

namespace WeaponLab
{
    public sealed class CurrencyHUD : MonoBehaviour
    {
        [SerializeField] private CurrencyManager wallet;
        [SerializeField] private Text label;
        [SerializeField] private bool compact;

        private void OnEnable()
        {
            if (wallet == null || label == null)
            {
                Debug.LogError("CurrencyHUD requires wallet and text references.", this);
                enabled = false;
                return;
            }
            wallet.Changed += Refresh;
            Refresh();
        }
        private void OnDisable()
        {
            if (wallet != null) wallet.Changed -= Refresh;
        }
        private void Refresh() => label.text = (compact?"":"Gold ") + wallet.Balance;
    }
}
