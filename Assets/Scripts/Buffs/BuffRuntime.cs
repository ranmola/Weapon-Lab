using System;
using System.Collections.Generic;
using UnityEngine;

namespace WeaponLab
{
    [Serializable]
    public struct BuffCombatTuning
    {
        public float magnetSpeed, impactSeconds, controlCooldown, slowFraction, slowSeconds;
        public float corrosionFraction, corrosionSeconds, homingRadius, fragmentAngle, fragmentLifetime;
        public float ricochetRadius, ricochetRetention, explosionRadius, retaliationRadius, retaliationCooldown;
        public float bladeRadius, bladeDegrees, bladeHitRadius, bladeHitInterval, droneRange, droneInterval;
        public static BuffCombatTuning Default => new BuffCombatTuning
        {
            magnetSpeed = 8, impactSeconds = .1f, controlCooldown = .25f, slowFraction = .3f, slowSeconds = 1.5f,
            corrosionFraction = .5f, corrosionSeconds = 3, homingRadius = 3, fragmentAngle = 35, fragmentLifetime = .6f,
            ricochetRadius = 3, ricochetRetention = .8f, explosionRadius = 1.2f, retaliationRadius = 2.5f, retaliationCooldown = 2,
            bladeRadius = 1.4f, bladeDegrees = 180, bladeHitRadius = .28f, bladeHitInterval = .5f, droneRange = 4.5f, droneInterval = 1
        };
    }

    // Shared once per successful volley, including all three scatter projectiles.
    public sealed class BuffShot
    {
        public BuffRuntime owner;
        public string run, phase, id;
        public int baseDamage;
        public BuffExpansionStats stats;
        public BuffCombatTuning tuning;
        public bool exploded;
    }

    public sealed class BuffRuntime : MonoBehaviour
    {
        [SerializeField] private EnemySpawner spawner;
        [SerializeField] private RunLoot loot;
        [SerializeField] private Projectile auxiliaryPrefab;
        [SerializeField] private BuffCombatTuning tuning = BuffCombatTuning.Default;
        [SerializeField] private Sprite bladeSprite, droneSprite;
        private BuffManager buffs;
        private PlayerHealth health;
        private Rigidbody2D body;
        private StageManager stage;
        private string boundRun, damagePhase, begunPhase, paidPhase;
        private readonly Dictionary<EnemyHealth, double> fractions = new Dictionary<EnemyHealth, double>();
        private readonly Dictionary<EnemyHealth, double> mainFractions = new Dictionary<EnemyHealth, double>();
        private readonly Dictionary<EnemyHealth, float> bladeDeadlines = new Dictionary<EnemyHealth, float>();
        private readonly List<BuffCompanion> companions = new List<BuffCompanion>();
        private int killProgress;
        private bool batterySpent;
        private float combatClock, retaliationDeadline, bladeAngle;
        private ulong shotNumber;
        public int KillProgress => killProgress;
        public bool BatterySpent => batterySpent;
        public int MainHits { get; private set; }
        public int RicochetHops { get; internal set; }
        public int AuxiliaryHits { get; private set; }
        public int FragmentSpawns { get; private set; }
        public int ExplosionCount { get; private set; }
        public int RetaliationCount { get; private set; }
        public BuffCombatTuning Tuning => tuning;
        public BuffExpansionStats Stats => buffs.EffectiveStats.expansion;
        public Rigidbody2D Body => body;
        public StageManager Stage => stage;
        public bool IsCombat => stage != null && CanFight(stage.RunId, stage.PhaseId);
        public float BladeAngle => bladeAngle;

        private void Awake()
        {
            buffs = GetComponent<BuffManager>();
            health = GetComponent<PlayerHealth>();
            body = GetComponent<Rigidbody2D>();
            stage = buffs.Stage;
        }
        private void OnEnable() { if (stage != null) stage.Changed += StageChanged; }
        private void OnDisable()
        {
            if (stage != null) stage.Changed -= StageChanged;
            GetComponent<PlayerAutoWeapon>()?.ClearProjectiles();
            ClearTransient();
        }
        private void StageChanged()
        {
            if (boundRun != stage.RunId) ResetForNewRun();
            if (damagePhase != stage.PhaseId || stage.State != RunStageState.Combat)
            {
                fractions.Clear(); mainFractions.Clear(); bladeDeadlines.Clear();
                damagePhase = stage.PhaseId;
            }
            if (stage.State == RunStageState.Preparing || stage.State == RunStageState.Failed || stage.State == RunStageState.Victory)
                ClearTransient();
        }
        public bool CanFight(string run, string phase) => isActiveAndEnabled && stage != null && !buffs.PurchaseLocked &&
            stage.CanReceiveContactDamage(health, run, phase);
        public bool IsTarget(EnemyHealth enemy) => isActiveAndEnabled && enemy != null && !enemy.IsDead && enemy.isActiveAndEnabled &&
            spawner != null && spawner.IsCurrentEnemy(enemy) && enemy.GetComponent<EnemyChase>().isActiveAndEnabled;
        public EnemyHealth FindTarget(Vector2 position, float radius, HashSet<EnemyHealth> excluded = null)
        {
            EnemyHealth nearest = null;
            float distance = radius * radius;
            foreach (var collider in Physics2D.OverlapCircleAll(position, radius))
            {
                if (collider.GetComponentInParent<EnemyContactDamage>() != null) continue;
                var enemy = collider.GetComponentInParent<EnemyHealth>();
                if (!IsTarget(enemy) || (excluded != null && excluded.Contains(enemy))) continue;
                float value = (enemy.GetComponent<Rigidbody2D>().position - position).sqrMagnitude;
                if (value > distance) continue;
                if (value == distance && nearest != null && enemy.GetInstanceID() > nearest.GetInstanceID()) continue;
                nearest = enemy; distance = value;
            }
            return nearest;
        }
        public BuffShot CaptureShot(WeaponStats stats) => new BuffShot
        {
            owner = this, run = stage.RunId, phase = stage.PhaseId,
            id = stage.RunId + "/" + (++shotNumber), baseDamage = stats.damage, stats = stats.expansion, tuning = tuning
        };
        public int DealFractional(EnemyHealth target, double amount, string run, string phase, bool mainDamage = false)
        {
            if (!CanFight(run, phase) || !IsTarget(target) || double.IsNaN(amount) || double.IsInfinity(amount) || amount <= 0) return 0;
            if (damagePhase != phase) { fractions.Clear(); mainFractions.Clear(); damagePhase = phase; }
            var bucket = mainDamage ? mainFractions : fractions;
            bucket.TryGetValue(target, out double credit);
            int whole = Accumulate(ref credit, amount);
            bucket[target] = credit;
            if (whole == 0) return 0;
            AuxiliaryHits++;
            int actual = target.ApplyDamage(whole);
            if (target == null || target.IsDead) { fractions.Remove(target); mainFractions.Remove(target); }
            return actual;
        }
        internal static int Accumulate(ref double credit, double amount)
        {
            credit += amount;
            int whole = (int)Math.Min(int.MaxValue, Math.Floor(credit + .000001));
            credit -= whole;
            return whole;
        }
        public void MainHit(BuffShot shot, EnemyHealth target, Vector2 point, Vector2 direction, bool firstHit)
        {
            if (shot.owner != this || !CanFight(shot.run, shot.phase)) return;
            MainHits++;
            if (firstHit && shot.stats.fragmentation > 0)
            {
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector2 turn = Quaternion.Euler(0, 0, sign * shot.tuning.fragmentAngle) * direction;
                    SpawnAuxiliary(point, turn, shot.baseDamage * shot.stats.fragmentation, target, shot.tuning.fragmentLifetime);
                    FragmentSpawns++;
                }
            }
            if (!shot.exploded && shot.stats.explosionChance > 0 && UnityEngine.Random.value < shot.stats.explosionChance)
            {
                shot.exploded = true;
                ExplosionCount++;
                AreaDamage(point, shot.tuning.explosionRadius, shot.baseDamage * shot.stats.explosionFraction, target, shot.run, shot.phase);
                if (CanFight(shot.run, shot.phase))
                    CombatPresentation.BuffPulse(this, new Color(1,.45f,.1f), point, shot.tuning.explosionRadius, .22f);
            }
            if (!IsTarget(target) || (shot.stats.knockback <= 0 && shot.stats.chillChance <= 0 && shot.stats.corrosionChance <= 0)) return;
            var status = target.GetComponent<EnemyBuffStatus>() ?? target.gameObject.AddComponent<EnemyBuffStatus>();
            status.Bind(this, shot.run, shot.phase);
            if (shot.stats.knockback > 0) status.Push(direction, shot.stats.knockback, shot.tuning);
            if (shot.stats.chillChance > 0 && UnityEngine.Random.value < shot.stats.chillChance) status.Chill(shot.tuning);
            if (shot.stats.corrosionChance > 0 && UnityEngine.Random.value < shot.stats.corrosionChance)
                status.Corrode(shot.baseDamage * shot.tuning.corrosionFraction, shot.tuning.corrosionSeconds);
        }
        public void SpawnAuxiliary(Vector2 position, Vector2 direction, double amount, EnemyHealth excluded = null, float lifetime = 2)
        {
            if (!IsCombat || auxiliaryPrefab == null) return;
            var projectile = Instantiate(auxiliaryPrefab, position, Quaternion.identity);
            projectile.LaunchAuxiliary(direction, transform, amount, excluded, lifetime);
        }
        private void AreaDamage(Vector2 point, float radius, double amount, EnemyHealth excluded, string run, string phase)
        {
            var visited = new HashSet<EnemyHealth>();
            foreach (var collider in Physics2D.OverlapCircleAll(point, radius))
            {
                if (collider.GetComponentInParent<EnemyContactDamage>() != null) continue;
                var enemy = collider.GetComponentInParent<EnemyHealth>();
                if (enemy == excluded || !IsTarget(enemy) || !visited.Add(enemy)) continue;
                DealFractional(enemy, amount, run, phase);
            }
        }
        public void OnDamageTaken(string run, string phase)
        {
            if (!CanFight(run, phase) || Stats.retaliation <= 0 || combatClock < retaliationDeadline) return;
            retaliationDeadline = combatClock + tuning.retaliationCooldown;
            RetaliationCount++;
            AreaDamage(body.position, tuning.retaliationRadius, buffs.EffectiveStats.damage * Stats.retaliation, null, run, phase);
            if (CanFight(run, phase)) CombatPresentation.BuffPulse(this, Color.cyan, body.position, tuning.retaliationRadius, .25f);
        }
        public bool TryBackup(out int restored)
        {
            restored = 0;
            if (!IsCombat || batterySpent || Stats.backupFraction <= 0) return false;
            batterySpent = true;
            restored = Mathf.Max(1, Mathf.CeilToInt(health.MaxHealth * Stats.backupFraction));
            return true;
        }
        internal void OnLegalKill(RunLoot.DeathCredit credit)
        {
            if (!isActiveAndEnabled || buffs.PurchaseLocked || credit == null || !credit.TryClaim(this)) return;
            if (Stats.recyclerThreshold <= 0) return;
            killProgress++;
            int threshold = (int)Stats.recyclerThreshold;
            while (killProgress >= threshold)
            {
                killProgress -= threshold;
                health.HealFromCombat(1);
            }
        }
        public void BeginCombat(string run, string phase)
        {
            if (!isActiveAndEnabled || buffs.PurchaseLocked || stage == null || begunPhase == phase ||
                !stage.CanInitializeCombat(health, run, phase)) return;
            boundRun = run; begunPhase = phase; damagePhase = phase;
            fractions.Clear(); mainFractions.Clear(); bladeDeadlines.Clear();
            health.HealFromCombat((int)Stats.maintenance);
        }
        public void CompletedStage(string run, string phase)
        {
            if (!isActiveAndEnabled || stage.RunId != run || phase != begunPhase || paidPhase == phase || health.IsDead ||
                stage.State != RunStageState.Loot || Stats.bounty <= 0) return;
            if (loot.SpawnCompletionGold((int)Stats.bounty)) paidPhase = phase;
        }
        public void BladeContact(Vector2 point)
        {
            if (!IsCombat || Stats.orbital <= 0) return;
            var visited = new HashSet<EnemyHealth>();
            foreach (var collider in Physics2D.OverlapCircleAll(point, tuning.bladeHitRadius))
            {
                if (collider.GetComponentInParent<EnemyContactDamage>() != null) continue;
                var enemy = collider.GetComponentInParent<EnemyHealth>();
                if (!IsTarget(enemy) || !visited.Add(enemy) || (bladeDeadlines.TryGetValue(enemy,out float deadline) && combatClock < deadline)) continue;
                bladeDeadlines[enemy] = combatClock + tuning.bladeHitInterval;
                DealFractional(enemy, buffs.EffectiveStats.damage * Stats.orbital, stage.RunId, stage.PhaseId);
            }
        }
        private void Update()
        {
            if (stage == null || buffs.PurchaseLocked) return;
            if (boundRun != stage.RunId) ResetForNewRun();
            if (Time.timeScale <= 0) return;
            if (stage.State != RunStageState.Combat && stage.State != RunStageState.Loot && stage.State != RunStageState.Shop) return;
            int desired = (Stats.orbital > 0 ? 1 : 0) + (int)Stats.drones;
            if (companions.Count != desired)
            {
                ClearCompanions();
                if (Stats.orbital > 0) CreateCompanion(true, 0, bladeSprite);
                for (int i = 0; i < (int)Stats.drones; i++) CreateCompanion(false, i, droneSprite);
            }
            if (IsCombat) { combatClock += Time.deltaTime; bladeAngle += tuning.bladeDegrees * Time.deltaTime; }
        }
        private void CreateCompanion(bool blade, int index, Sprite sprite)
        {
            var go = new GameObject(blade ? "Buff Orbital Blade" : "Buff Support Drone", typeof(SpriteRenderer));
            go.transform.position = body.position;
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite; renderer.sortingOrder = 10;
            renderer.transform.localScale = Vector3.one * (blade ? .55f : .7f) / sprite.bounds.size.y;
            var companion = go.AddComponent<BuffCompanion>();
            companion.Initialize(this, blade, index);
            companions.Add(companion);
        }
        private void ClearCompanions()
        {
            foreach (var companion in companions) if (companion != null) { companion.gameObject.SetActive(false); Destroy(companion.gameObject); }
            companions.Clear();
        }
        private void ClearTransient()
        {
            ClearCompanions(); fractions.Clear(); mainFractions.Clear(); bladeDeadlines.Clear();
            if (spawner != null)
                foreach (var status in spawner.GetComponentsInChildren<EnemyBuffStatus>(true))
                    if (status.Owner == this) status.Clear();
        }
        public void ResetForNewRun()
        {
            ClearTransient(); killProgress = 0; batterySpent = false; combatClock = retaliationDeadline = bladeAngle = 0;
            MainHits = RicochetHops = AuxiliaryHits = FragmentSpawns = ExplosionCount = RetaliationCount = 0;
            boundRun = stage != null ? stage.RunId : null; damagePhase = begunPhase = paidPhase = null; shotNumber = 0;
        }
        internal struct TransactionState { internal int kills; internal bool battery; internal float clock, deadline; }
        internal TransactionState CaptureState() => new TransactionState { kills = killProgress, battery = batterySpent, clock = combatClock, deadline = retaliationDeadline };
        internal void RestoreState(TransactionState state) { killProgress = state.kills; batterySpent = state.battery; combatClock = state.clock; retaliationDeadline = state.deadline; }
    }
}
