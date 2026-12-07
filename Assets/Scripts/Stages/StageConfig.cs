using UnityEngine;

namespace WeaponLab
{
    public enum StageKind { Normal, Boss }

    [CreateAssetMenu(menuName = "Weapon Lab/Stage")]
    public sealed class StageConfig : ScriptableObject
    {
        [SerializeField] private int number = 1;
        [SerializeField] private StageKind kind;
        [SerializeField] private float duration = 45;
        [SerializeField] private EnemyChase bossPrefab;
        public EnemyChase BossPrefab => bossPrefab;
        [SerializeField] private int maximumEnemies = 35;
        [SerializeField] private float initialInterval = 2, minimumInterval = 0.4f;
        [SerializeField] private float rampDuration = 120, firstSpawnDelay = 0.5f;
        [SerializeField] private float normalWeight = 4, fastWeight = 1;

        [SerializeField] private EnemySpawnEntry[] normalPool, elitePool;
        [SerializeField] private EnemyDefinition courier;
        public EnemySpawnEntry[] NormalPool => normalPool;
        public EnemySpawnEntry[] ElitePool => elitePool;
        public EnemyDefinition Courier => courier;
        public int Number => number;
        public StageKind Kind => kind;
        public float Duration => duration;
        public int MaximumEnemies => maximumEnemies;
        public float InitialInterval => initialInterval;
        public float MinimumInterval => minimumInterval;
        public float RampDuration => rampDuration;
        public float FirstSpawnDelay => firstSpawnDelay;
        public float NormalWeight => normalWeight;
        public float FastWeight => fastWeight;
        [SerializeField] private float eliteFirstDelay, eliteInterval;
        [SerializeField] private int eliteLimit, eliteHealth;
        public float EliteFirstDelay => eliteFirstDelay;
        public float EliteInterval => eliteInterval;
        public int EliteLimit => eliteLimit;
        public int EliteHealth => eliteHealth;

        public bool Validate(out string reason)
        {
            reason = null;
            if (number < 1 || number > 15) reason = "Stage number must be between 1 and 15.";
            else if (kind != (number % 5 == 0 ? StageKind.Boss : StageKind.Normal)) reason = "Stage type does not match the 5/10/15 Boss boundary.";
            else if (!WeaponStats.Finite(duration) || duration <= 0) reason = "Stage duration must be finite and positive.";
            else if (maximumEnemies < 1 || !Positive(initialInterval) || !Positive(minimumInterval) || minimumInterval > initialInterval || !Positive(rampDuration))
                reason = "Stage spawn limit or interval is invalid.";
            else if (!Nonnegative(firstSpawnDelay) || !Nonnegative(normalWeight) || !Nonnegative(fastWeight) || (double)normalWeight + fastWeight <= 0)
                reason = "Stage spawn delay or weights are invalid.";
            if (reason == null && !EnemySpawnEntry.ValidatePool(normalPool, out reason)) return false;
            if (reason == null && !EnemySpawnEntry.ValidatePool(elitePool, out reason)) return false;
            if (reason == null && courier != null && !courier.Validate(out reason)) return false;
            return reason == null;
        }

        private static bool Positive(float value) => WeaponStats.Finite(value) && value > 0;
        private static bool Nonnegative(float value) => WeaponStats.Finite(value) && value >= 0;
    }
}
