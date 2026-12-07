using System;
using UnityEngine;

namespace WeaponLab
{
    public sealed class PlayerExperience : MonoBehaviour
    {
        [SerializeField] private int currentLevel = 1;
        [SerializeField] private int currentXP;
        public int Level => currentLevel;
        public int XP => currentXP;
        public int RequiredXP => 5 + (currentLevel - 1) * 3;
        public event Action Changed;
        public event Action<int> LevelsEarned;
        public void AddExperience(int amount)
        {
            if (amount <= 0) return;
            currentXP += amount;
            int earned = 0;
            while (currentXP >= RequiredXP)
            {
                currentXP -= RequiredXP;
                currentLevel++;
                earned++;
            }
            Changed?.Invoke();
            if (earned > 0) LevelsEarned?.Invoke(earned);
        }
    }
}
