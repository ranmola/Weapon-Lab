using UnityEngine;

namespace WeaponLab
{
    public enum EnemyArchetype
    {
        Patrol, Cutter, Sentry, AcidCarrier, SplitShell, Bomber,
        Charger, Bastion, Engineer, Interdictor, Courier, Breacher, Hive, Overseer, Drone, Pod
    }

    [CreateAssetMenu(menuName = "Weapon Lab/Enemy Definition")]
    public sealed class EnemyDefinition : ScriptableObject
    {
        [SerializeField] private string stableId;
        [SerializeField] private string displayName;
        [SerializeField] private EnemyArchetype archetype;
        [SerializeField] private EnemyChase prefab;
        [SerializeField] private Vector3Int healthByEra = new Vector3Int(3, 7, 12);
        [SerializeField] private Vector3Int coinsByEra = new Vector3Int(2, 2, 2);
        [SerializeField] private float speed = 1.6f;
        [SerializeField] private float eliteHealthMultiplier = 1;
        [SerializeField] private bool elite;
        public string Id => stableId;
        public string DisplayName => displayName;
        public EnemyArchetype Archetype => archetype;
        public EnemyChase Prefab => prefab;
        public float Speed => speed;
        public bool IsElite => elite;
        private static int EraValue(Vector3Int values, int number) => number <= 5 ? values.x : number <= 10 ? values.y : values.z;
        public int Health(StageConfig stage) => elite ? Mathf.Max(1, Mathf.RoundToInt(stage.EliteHealth * eliteHealthMultiplier)) : EraValue(healthByEra, stage.Number);
        public int Coins(int number) => EraValue(coinsByEra, number);
        public bool Validate(out string reason)
        {
            reason = null;
            if (string.IsNullOrWhiteSpace(stableId)) reason = "Enemy stable ID is empty.";
            else if (prefab == null || prefab.GetComponent<EnemyHealth>() == null) reason = "Enemy prefab or health is missing.";
            else if (prefab.GetComponent<Rigidbody2D>() == null || prefab.GetComponent<BoxCollider2D>() == null || prefab.GetComponent<EnemyKillReward>() == null)
                reason = "Enemy requires a physics body, entity collider and independent reward component.";
            else if (!WeaponStats.Finite(speed) || speed < 0 || !WeaponStats.Finite(eliteHealthMultiplier) || eliteHealthMultiplier <= 0) reason = "Enemy speed or health multiplier is invalid.";
            else if (healthByEra.x < 1 || healthByEra.y < 1 || healthByEra.z < 1 || coinsByEra.x < 1 || coinsByEra.y < 1 || coinsByEra.z < 1) reason = "Enemy life and rewards must be positive.";
            return reason == null;
        }
    }

    [System.Serializable]
    public sealed class EnemySpawnEntry
    {
        public EnemyDefinition definition;
        [Min(0)] public float weight = 1;
        public static bool ValidatePool(EnemySpawnEntry[] pool, out string reason)
        {
            reason = null;
            if (pool == null || pool.Length == 0) return true;
            var ids = new System.Collections.Generic.HashSet<string>(System.StringComparer.Ordinal);
            double total = 0;
            foreach (var entry in pool)
            {
                if (entry == null || entry.definition == null) { reason = "Configured enemy pool contains an empty entry."; return false; }
                if (!entry.definition.Validate(out reason)) return false;
                if (!ids.Add(entry.definition.Id)) { reason = "Duplicate enemy ID: " + entry.definition.Id; return false; }
                if (!WeaponStats.Finite(entry.weight) || entry.weight < 0) { reason = "Invalid weight: " + entry.definition.Id; return false; }
                total += entry.weight;
            }
            if (total <= 0 || total > float.MaxValue) reason = "Configured enemy pool requires a finite positive total weight.";
            return reason == null;
        }
    }
}
