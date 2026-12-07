using System.Collections.Generic;
using UnityEngine;

namespace WeaponLab
{
    public sealed class EnemySpawner : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private BoxCollider2D leftWall, rightWall, bottomWall, topWall;
        [SerializeField] private EnemyChase normalPrefab, fastPrefab;
        [SerializeField] private EnemyChase elitePrefab;
        private readonly List<EnemyChase> elites = new List<EnemyChase>();
        private EnemyHealth registeredBoss;
        private bool bossSpawned;
        private float eliteCountdown;
        internal bool IsCurrentEnemy(EnemyHealth enemy) => stageRunning && enemy != null && enemies.Contains(enemy.GetComponent<EnemyChase>());
        public int ReinforcementCount => ActiveCount - (registeredBoss != null && !registeredBoss.IsDead ? 1 : 0);
        public int EliteCount { get { elites.RemoveAll(e => e == null || e.GetComponent<EnemyHealth>().IsDead); return elites.Count; } }
        [SerializeField] private CurrencyManager currency;
        [SerializeField] private StageManager stageOwner;
        [SerializeField] private RunLoot loot;
        [SerializeField] private bool preferViewEdge;
        [SerializeField] private Camera spawnCamera;
        [SerializeField, Min(0)] private float normalWeight = 4, fastWeight = 1;
        [SerializeField, Min(1)] private int maximumEnemies = 35;
        [SerializeField, Min(0.05f)] private float initialInterval = 2, minimumInterval = 0.4f;
        [SerializeField, Min(1)] private float rampDuration = 120;
        [SerializeField, Min(0)] private float firstSpawnDelay = 0.5f, minimumPlayerDistance = 3;
        [SerializeField, Min(1)] private int placementAttempts = 40;
        private readonly List<EnemyChase> enemies = new List<EnemyChase>();
        private float elapsed, countdown, nextDiagnostic;
        private StageConfig stageConfig;
        private bool stageControlled, stageRunning;
        public float ElapsedStageTime => elapsed;
        public float SpawnCountdown => countdown;
        public int TotalSpawnedThisStage { get; private set; }
        public string StageToken { get; private set; }
        public bool IsStageRunning => stageControlled && stageRunning;
        public int ActiveCount { get { enemies.RemoveAll(e => e == null || e.GetComponent<EnemyHealth>().IsDead); return enemies.Count; } }
        public Rect ArenaBounds => Rect.MinMaxRect(leftWall.bounds.max.x, bottomWall.bounds.max.y,
            rightWall.bounds.min.x, topWall.bounds.min.y);
        public float IntervalAt(float seconds)
        {
            float initial = stageConfig != null ? stageConfig.InitialInterval : initialInterval;
            float minimum = stageConfig != null ? stageConfig.MinimumInterval : minimumInterval;
            float ramp = stageConfig != null ? stageConfig.RampDuration : rampDuration;
            return Mathf.Lerp(Mathf.Max(0.05f, initial), Mathf.Clamp(minimum, 0.05f, Mathf.Max(0.05f, initial)),
                Mathf.Clamp01(seconds / Mathf.Max(1, ramp)));
        }

        public bool ValidateReferences(out string reason)
        {
            reason = null;
            if (player == null || leftWall == null || rightWall == null || bottomWall == null || topWall == null || normalPrefab == null || fastPrefab == null)
                reason = "EnemySpawner: missing player, wall or prefab reference.";
            else if (stageOwner != null && (loot == null || !loot.Validate()))
                reason = "Managed EnemySpawner requires its run's configured loot owner.";
            return reason == null;
        }

        public bool BeginStage(StageConfig config, string token, out string reason)
        {
            reason = null;
            if (config == null || string.IsNullOrEmpty(token)) { reason = "Stage configuration or identity is missing."; return false; }
            if (!config.Validate(out reason) || !ValidateReferences(out reason)) return false;
            stageConfig = config;
            StageToken = token;
            stageControlled = stageRunning = true;
            elapsed = nextDiagnostic = 0;
            ranged.Clear(); acidPools.Clear();
            courierPending=config.Kind==StageKind.Normal && config.Number>=3 && config.Courier!=null && Random.value<.2f;
            courierSpawned=false; courierAttempts=0; courierNext=8;
            countdown = config.FirstSpawnDelay;
            TotalSpawnedThisStage = 0;
            bossSpawned = false; registeredBoss = null; elites.Clear(); eliteCountdown = config.EliteFirstDelay;
            enabled = true;
            return true;
        }

        public void StopStage()
        {
            stageControlled = true;
            stageRunning = false;
            enabled = false;
        }

        public void ClearStage()
        {
            StopStage();
            foreach (var enemy in enemies.ToArray())
            {
                if (enemy == null) continue;
                var reward = enemy.GetComponent<EnemyKillReward>();
                if (reward != null) reward.SuppressReward();
                enemy.GetComponent<EnemyHealth>().RetireWithoutRewards();
            }
            enemies.Clear();
            elites.Clear(); registeredBoss = null;
            elapsed = countdown = nextDiagnostic = 0;
            TotalSpawnedThisStage = 0;
        }

        public void ReleaseStageControl()
        {
            stageConfig = null;
            StageToken = null;
            stageControlled = stageRunning = false;
            elapsed = nextDiagnostic = 0;
            countdown = firstSpawnDelay;
        }

        private void Start()
        {
            if (!ValidateReferences(out string reason))
            {
                Debug.LogError(reason, this);
                enabled = false;
                return;
            }
            if (!stageControlled) countdown = firstSpawnDelay;
        }

        private void Update()
        {
            if (Time.timeScale <= 0) return;
            if (stageControlled && !stageRunning) return;
            elapsed += Time.deltaTime;
            if(courierPending && elapsed>=courierNext)
            {
                courierAttempts++; courierNext=elapsed+1;
                if(SpawnDefinition(stageConfig.Courier) || courierAttempts>=5) courierPending=false;
            }
            if (stageConfig != null && stageConfig.EliteLimit > 0)
            {
                eliteCountdown -= Time.deltaTime;
                if (eliteCountdown <= 0)
                {
                    eliteCountdown = stageConfig.EliteInterval;
                    if (!EnemySpawnEntry.ValidatePool(stageConfig.ElitePool, out string poolError)) { Debug.LogError(poolError, this); return; }
                    var definition = SelectDefinition(stageConfig.ElitePool);
                    if (EliteCount < stageConfig.EliteLimit && ReinforcementCount < stageConfig.MaximumEnemies &&
                        (definition != null ? SpawnDefinition(definition) : elitePrefab != null && SpawnPrefab(elitePrefab)))
                    {
                        var elite = enemies[enemies.Count - 1];
                        if (definition == null) elite.GetComponent<EnemyHealth>().InitializeHealth(stageConfig.EliteHealth);
                        elites.Add(elite);
                    }
                }
            }
            countdown -= Time.deltaTime;
            if (countdown > 0) return;
            countdown = IntervalAt(elapsed);
            TrySpawn();
        }

        public bool TrySpawn()
        {
            if (Time.timeScale <= 0) return false;
            if (stageControlled && !stageRunning) return false;
            int limit = stageConfig != null ? stageConfig.MaximumEnemies : maximumEnemies;
            if (player == null || ReinforcementCount >= limit) return false;
            if (stageConfig != null && !EnemySpawnEntry.ValidatePool(stageConfig.NormalPool, out string poolError))
            { Debug.LogError(poolError, this); return false; }
            var configured = stageConfig != null ? SelectDefinition(stageConfig.NormalPool) : null;
            if (configured != null) return SpawnDefinition(configured);
            float normal = stageConfig != null ? stageConfig.NormalWeight : normalWeight;
            float fast = stageConfig != null ? stageConfig.FastWeight : fastWeight;
            float total = Mathf.Max(0, normal) + Mathf.Max(0, fast);
            if (total <= 0) return false;
            var prefab = Random.value * total < Mathf.Max(0, normal) ? normalPrefab : fastPrefab;
            return SpawnPrefab(prefab);
        }

        private static EnemyDefinition SelectDefinition(EnemySpawnEntry[] pool)
        {
            if (pool == null || pool.Length == 0) return null;
            float total = 0;
            foreach (var entry in pool)
                if (entry != null && entry.definition != null && WeaponStats.Finite(entry.weight) && entry.weight > 0 && entry.definition.Validate(out _)) total += entry.weight;
            if (total <= 0) return null;
            float roll = Random.value * total;
            EnemyDefinition last = null;
            foreach (var entry in pool)
            {
                if (entry == null || entry.definition == null || !WeaponStats.Finite(entry.weight) || entry.weight <= 0 || !entry.definition.Validate(out _)) continue;
                last = entry.definition;
                roll -= entry.weight;
                if (roll <= 0) return last;
            }
            return last;
        }

        private bool SpawnDefinition(EnemyDefinition definition)
        {
            if (stageConfig == null || definition == null || ReinforcementCount >= stageConfig.MaximumEnemies) return false;
            bool courier=definition.Archetype==EnemyArchetype.Courier;
            if (courier && courierSpawned) return false;
            if (!SpawnPrefab(definition.Prefab,null,definition)) return false;
            if (courier) { courierSpawned=true;courierPending=false; }
            return true;
        }

        private readonly HashSet<EnemySkill> ranged = new HashSet<EnemySkill>();
        private readonly List<EnemyDanger> acidPools = new List<EnemyDanger>();
        private bool courierPending, courierSpawned;
        private int courierAttempts;
        private float courierNext;
        public bool CanAddAcid { get { acidPools.RemoveAll(p => p == null || !p.IsAcid); return acidPools.Count < 4; } }
        public void RegisterAcid(EnemyDanger pool) => acidPools.Add(pool);
        public bool IsVisible(Vector2 point) => spawnCamera == null || (spawnCamera.WorldToViewportPoint(point).x >= .03f && spawnCamera.WorldToViewportPoint(point).x <= .97f && spawnCamera.WorldToViewportPoint(point).y >= .03f && spawnCamera.WorldToViewportPoint(point).y <= .97f);
        public bool TryAcquireRanged(EnemySkill skill)
        {
            ranged.RemoveWhere(s => s == null || !s.IdentityValid);
            int cap=stageConfig.Number<=5 ? 2 : stageConfig.Number<=10 ? 3 : 4;
            if(ranged.Count>=cap && !ranged.Contains(skill)) return false;
            ranged.Add(skill); return true;
        }
        public void ReleaseRanged(EnemySkill skill) => ranged.Remove(skill);
        public EnemyHealth Summon(EnemySkill source, EnemyDefinition definition, Vector2 point, bool deathSplit=false)
        {
            if(source == null || definition == null || stageOwner == null || !stageOwner.CanReceiveContactDamage(player.GetComponent<PlayerHealth>(),source.Run,source.PhaseId) ||
                (!source.Authorized && !(deathSplit && source.Health.IsDead && source.archetype == EnemyArchetype.SplitShell)) ||
                !stageRunning || ReinforcementCount >= stageConfig.MaximumEnemies || !definition.Validate(out _)) return null;
            if(!SpawnPrefab(definition.Prefab, point, definition)) return null;
            return enemies[enemies.Count-1].GetComponent<EnemyHealth>();
        }
        public bool ReplaceWithDrone(EnemySkill podSource, EnemyDefinition definition)
        {
            if (!podSource.Authorized || definition == null || !definition.Validate(out _)) return false;
            var old = podSource.Health;
            var colliders = old.GetComponentsInChildren<Collider2D>();
            var enabled = System.Array.ConvertAll(colliders, c => c.enabled);
            foreach (var collider in colliders) collider.enabled = false;
            try
            {
                if (!SpawnPrefab(definition.Prefab,podSource.Body.position,definition,old)) return false;
                MonsterFXActor.Safe(podSource, fx => fx.Hatched());
                old.RetireWithoutRewards();
                return true;
            }
            finally
            {
                if (old != null && !old.IsDead)
                    for (int i=0;i<colliders.Length;i++) colliders[i].enabled=enabled[i];
            }
        }

        public EnemyHealth SpawnBoss()
        {
            if (!stageRunning || stageConfig == null || stageConfig.Kind != StageKind.Boss ||
                stageConfig.BossPrefab == null || bossSpawned) return null;
            if (!SpawnPrefab(stageConfig.BossPrefab)) return null;
            bossSpawned = true;
            registeredBoss = enemies[enemies.Count - 1].GetComponent<EnemyHealth>();
            return registeredBoss;
        }

        private bool SpawnPrefab(EnemyChase prefab, Vector2? preferred = null, EnemyDefinition definition = null, EnemyHealth replacing = null)
        {
            if (stageConfig != null && prefab != stageConfig.BossPrefab && ReinforcementCount - (replacing != null && IsCurrentEnemy(replacing) ? 1 : 0) >= stageConfig.MaximumEnemies) return false;
            if (prefab.GetComponent<EnemyKillReward>() != null &&
                (currency == null || currency.gameObject.scene != gameObject.scene))
            {
                Debug.LogError("EnemySpawner requires a wallet in its own scene for reward-enabled enemies.", this);
                return false;
            }
            var box = prefab.GetComponent<BoxCollider2D>();
            var size = Vector2.Scale(box.size, prefab.transform.lossyScale);
            var half = size * 0.5f + Vector2.one * 0.05f;
            var arena = ArenaBounds;
            if (arena.width <= half.x * 2 || arena.height <= half.y * 2) return SkipSpawn();
            float searchAngle = Random.Range(0f, 360f);
            for (int attempt = 0; attempt < placementAttempts; attempt++)
            {
                var point = preferred.HasValue ? preferred.Value + (attempt == 0 ? Vector2.zero : new Vector2(Mathf.Cos(attempt*2.4f),Mathf.Sin(attempt*2.4f)) * (.5f + attempt*.08f)) : FindCandidate(arena, half, attempt, searchAngle);
                if (point.x < arena.xMin+half.x || point.x > arena.xMax-half.x || point.y < arena.yMin+half.y || point.y > arena.yMax-half.y) continue;
                if ((!preferred.HasValue && Vector2.Distance(point, player.position) < minimumPlayerDistance) ||
                    IsOccupied(point, size + Vector2.one * 0.1f)) continue;
                var enemy = Instantiate(prefab, point, Quaternion.identity, transform);
                var reward = enemy.GetComponent<EnemyKillReward>();
                if (definition != null)
                {
                    enemy.ConfigureSpeed(definition.Speed);
                    enemy.GetComponent<EnemyHealth>().InitializeHealth(definition.Health(stageConfig));
                    reward?.ConfigureCoins(definition.Coins(stageConfig.Number));
                }
                if (reward != null) reward.Initialize(currency);
                if (reward != null && loot != null) reward.BindDrops(loot);
                enemy.Initialize(player, arena);
                enemy.GetComponent<ActorAnimation>()?.BindStage(stageOwner);
                var attacks = enemy.GetComponent<BossAttack>();
                if (attacks != null) attacks.Initialize(player.GetComponent<PlayerHealth>(), stageOwner, stageOwner.RunId, StageToken);
                foreach (var contact in enemy.GetComponentsInChildren<EnemyContactDamage>())
                {
                    if (contact.Initialize(player.GetComponent<PlayerHealth>(), stageOwner,
                        stageOwner != null ? stageOwner.RunId : null, StageToken, out string reason)) continue;
                    Debug.LogError("EnemySpawner contact configuration failed: " + reason, this);
                    enemy.GetComponent<EnemyHealth>().RetireWithoutRewards();
                    return false;
                }
                // Enemy bodies retain wall collisions but cannot push one another into the player.
                foreach (var other in enemies)
                    if (other != null) Physics2D.IgnoreCollision(enemy.GetComponent<Collider2D>(), other.GetComponent<Collider2D>());
                enemies.Add(enemy);
                var skill=enemy.GetComponent<EnemySkill>();
                if(skill != null) skill.Initialize(player.GetComponent<PlayerHealth>(),stageOwner,this,stageOwner.RunId,StageToken);
                TotalSpawnedThisStage++;
                MonsterFXActor.Safe(enemy, fx => fx.Registered());
                return true;
            }
            return SkipSpawn();
        }

        private bool SkipSpawn()
        {
            if (Time.unscaledTime >= nextDiagnostic)
            {
                Debug.Log("EnemySpawner: no legal spawn position; skipped this spawn.", this);
                nextDiagnostic = Time.unscaledTime + 5;
            }
            return false;
        }

        private Vector2 FindCandidate(Rect arena, Vector2 half, int attempt, float searchAngle)
        {
            if (!preferViewEdge || spawnCamera == null || attempt >= placementAttempts * 3 / 4)
                return new Vector2(Random.Range(arena.xMin + half.x, arena.xMax - half.x),
                    Random.Range(arena.yMin + half.y, arena.yMax - half.y));
            // Evenly explore directions, with jitter. Clamp at walls and try other sides before fallback.
            float angle = (searchAngle + attempt * 137.508f + Random.Range(-12f, 12f)) * Mathf.Deg2Rad;
            var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float vertical = spawnCamera.orthographicSize;
            float horizontal = vertical * spawnCamera.aspect;
            float radius = Mathf.Min(horizontal / Mathf.Max(0.001f, Mathf.Abs(direction.x)),
                vertical / Mathf.Max(0.001f, Mathf.Abs(direction.y))) * Random.Range(0.8f, 0.98f);
            Vector2 point = (Vector2)player.position + direction * radius;
            point.x = Mathf.Clamp(point.x, arena.xMin + half.x, arena.xMax - half.x);
            point.y = Mathf.Clamp(point.y, arena.yMin + half.y, arena.yMax - half.y);
            return point;
        }

        private static bool IsOccupied(Vector2 point, Vector2 size)
        {
            foreach (var collider in Physics2D.OverlapBoxAll(point, size, 0))
                if (!collider.isTrigger) return true;
            return false;
        }
    }
}
