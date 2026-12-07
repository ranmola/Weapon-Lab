using System;
using System.Collections.Generic;
using UnityEngine;

namespace WeaponLab
{
    public enum WeaponUpgrade { RapidFire, Scatter, Penetration, Damage, Range }

    [RequireComponent(typeof(PlayerExperience), typeof(PlayerAutoWeapon))]
    public sealed class WeaponUpgradeManager : MonoBehaviour
    {
        [SerializeField] private int[] ranks = new int[5];
        private PlayerExperience experience;
        private PlayerAutoWeapon weapon;
        private readonly List<WeaponUpgrade> options = new List<WeaponUpgrade>();
        private int pending;
        private bool ownsPause;
        private float previousTimeScale;
        public IReadOnlyList<WeaponUpgrade> Options => options;
        public int PendingChoices => pending;
        public bool IsChoosing => ownsPause;
        public bool AllMaxed => Available().Count == 0;
        public event Action Changed;
        public int Rank(WeaponUpgrade upgrade) => ranks[(int)upgrade];
        public static int Maximum(WeaponUpgrade upgrade) => upgrade == WeaponUpgrade.Scatter ? 1 : upgrade == WeaponUpgrade.Penetration ? 3 : 5;
        private void Awake()
        {
            experience = GetComponent<PlayerExperience>(); weapon = GetComponent<PlayerAutoWeapon>();
            ApplyWeapon();
        }
        private void OnEnable() => experience.LevelsEarned += Queue;
        private void OnDisable()
        {
            experience.LevelsEarned -= Queue;
            Resume();
        }
        private List<WeaponUpgrade> Available()
        {
            var available = new List<WeaponUpgrade>();
            foreach (WeaponUpgrade upgrade in Enum.GetValues(typeof(WeaponUpgrade)))
                if (Rank(upgrade) < Maximum(upgrade)) available.Add(upgrade);
            return available;
        }
        private void Queue(int count) { pending += count; ShowNext(); }
        private void ShowNext()
        {
            options.Clear();
            var available = Available();
            if (pending == 0 || available.Count == 0)
            {
                pending = 0;
                Resume();
                Changed?.Invoke();
                return;
            }
            if (!ownsPause) { previousTimeScale = Time.timeScale; ownsPause = true; Time.timeScale = 0; }
            while (options.Count < 3 && available.Count > 0)
            {
                int index = UnityEngine.Random.Range(0, available.Count);
                options.Add(available[index]); available.RemoveAt(index);
            }
            Changed?.Invoke();
        }
        public bool Choose(int index)
        {
            if (!ownsPause || index < 0 || index >= options.Count) return false;
            ranks[(int)options[index]]++;
            ApplyWeapon(); pending--; ShowNext();
            return true;
        }
        private void ApplyWeapon() => weapon.ConfigureUpgrades(ranks[0], ranks[1] > 0, ranks[2], ranks[3], ranks[4]);
        private void Resume()
        {
            if (ownsPause) Time.timeScale = previousTimeScale;
            ownsPause = false;
        }
        public string Describe(WeaponUpgrade upgrade)
        {
            string[] names = { "RAPID FIRE", "SCATTER MODULE", "PENETRATION", "DAMAGE BOOST", "RANGE BOOST" };
            string[] descriptions = { "Attack interval -10% (minimum 0.2s)", "Fire 3 shots at -15 / 0 / +15 degrees", "+1 additional enemy per projectile", "+1 base projectile damage", "+1 attack range" };
            return names[(int)upgrade] + "    " + Rank(upgrade) + "/" + Maximum(upgrade) + "\n" + descriptions[(int)upgrade];
        }
    }
}
