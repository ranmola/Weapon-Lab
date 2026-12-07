using System;
using UnityEngine;

namespace WeaponLab
{
    public enum RunStageState { Preparing, Combat, Transition, Shop, Failed, Victory, Loot }

    [DefaultExecutionOrder(100)]
    public sealed partial class StageManager : MonoBehaviour
    {
        [SerializeField] private StageConfig[] stages;
        [SerializeField] private SceneShop sceneShop;
        [SerializeField] private ShopManager shop;
        [SerializeField] private PlayerHealth health;
        [SerializeField] private CurrencyManager wallet;
        [SerializeField] private BuffManager buffs;
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private PlayerAutoWeapon weapon;
        [SerializeField] private EnemySpawner spawner;
        [SerializeField] private RunLoot loot;
        [SerializeField, Min(0.1f)] private float lootDuration = 5;
        public float LootRemainingSeconds { get; private set; }
        private Rigidbody2D body;
        private Vector3 initialPosition;
        private float initialRotation, previousTimeScale;
        private double lastCombatTime;
        private EnemyHealth boss;
        private bool bossStage, bossDefeated;
        private bool bossExpiredAtDeadline;
        private string finalBossLootRun, finalBossLootPhase;
        private Action bossCredit;
        private bool settlingReward, initializingBuffs;
        public EnemyHealth CurrentBoss => boss;
        private bool movementWasEnabled, weaponWasEnabled, spawnerWasEnabled;
        private bool ownsControl, changing, releaseRequested, deathPending, completionPending, draining;
        private enum PendingAction { None, Restart, Continue, Menu }
        private float settingsTimeScale;
        public string SettingsId { get; private set; }
        public bool SettingsOpen => SettingsId != null;
        public int ResultGold { get; private set; }
        public int ResultStage { get; private set; }
        public string ResultReason { get; private set; }
        private string resultRun;
        private RunStageState resultState;

        public bool OpenSettings(string run, out string window)
        {
            window = SettingsId;
            if (TutorialInputBlocked || run != RunId || !ownsControl || changing || shop.IsBusy || SettingsOpen) return false;
            settingsTimeScale = Time.timeScale;
            SettingsId = window = NewIdentity(); Time.timeScale = 0; Notify(); return true;
        }
        public bool CloseSettings(string run, string window)
        {
            if (run != RunId || window == null || window != SettingsId) return false;
            SettingsId = null; Time.timeScale = settingsTimeScale;
            lastCombatTime = Time.realtimeSinceStartupAsDouble; Notify(); return true;
        }
        public bool ReturnToMenu(string run, out string reason)
        {
            if (!Available(run, out reason)) return false;
            if (shop.IsBusy || changing) return Queue(PendingAction.Menu, run, null, null, out reason);
            changing = true;
            try
            {
                EnterTransition();
                if (!shop.ResetManagedSession(this, out reason)) return false;
                RunId = NewIdentity();
                buffs.ResetForNewRun(out _); wallet.ResetForNewRun(); health.ResetForNewRun();
                health.transform.position = initialPosition; body.position = initialPosition; body.linearVelocity = Vector2.zero;
                weapon.ResetForNewRun(); deathPending = false;
                State = RunStageState.Preparing; StageNumber = 1; RemainingSeconds = 0; LastError = null; Notify(); return true;
            }
            finally { changing = false; DrainPending(); }
        }
        private PendingAction pendingAction;
        private string pendingRun, pendingPhase, pendingSession;

        public RunStageState State { get; private set; } = RunStageState.Preparing;
        public string RunId { get; private set; }
        public string PhaseId { get; private set; }
        public int StageNumber { get; private set; } = 1;
        public float RemainingSeconds { get; private set; }
        public string LastError { get; private set; }
        public bool HasControl => ownsControl;
        public bool CanInteractWithShop => !TutorialInputBlocked && !SettingsOpen && ownsControl && isActiveAndEnabled && State == RunStageState.Shop && health != null && !health.IsDead;
        public event Action Changed;
#if UNITY_EDITOR
        private Action<string> transitionProbe = null;
#endif

        private void Awake()
        {
            if (health == null) return;
            body = health.GetComponent<Rigidbody2D>();
            initialPosition = health.transform.position;
            if (body != null) initialRotation = body.rotation;
        }

        private void OnEnable()
        {
            if (ownsControl) { releaseRequested = false; return; }
            if (!ValidateDependencies(out string reason))
            {
                State = RunStageState.Failed; LastError = reason; Notify(); return;
            }
            previousTimeScale = Time.timeScale;
            movementWasEnabled = movement.enabled;
            weaponWasEnabled = weapon.enabled;
            spawnerWasEnabled = spawner.enabled;
            ownsControl = true;
            health.Died += OnPlayerDied;
            shop.TransactionCompleted += DrainPending;
            RunId = NewIdentity(); PhaseId = NewIdentity();
            LastError = null;
            State = RunStageState.Preparing; StageNumber = 1; RemainingSeconds = 0;
            StopAndClear();
            Notify();
        }

        private void OnDisable()
        {
            releaseRequested = true;
            DrainPending();
        }

        private static string NewIdentity() => Guid.NewGuid().ToString("N");

        private void Update()
        {
            if (SettingsOpen || TutorialOpen) return;
            if (State == RunStageState.Loot && !changing)
            {
                if (health.IsDead) { OnPlayerDied(); return; }
                LootRemainingSeconds = Mathf.Max(0, LootRemainingSeconds - Time.deltaTime);
                return;
            }
            if (State != RunStageState.Combat || changing) return;
            if (health.IsDead) { OnPlayerDied(); return; }
            AdvanceClock();
        }

        private void AdvanceClock()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            float delta = Mathf.Min(Time.maximumDeltaTime, (float)Math.Max(0, now - lastCombatTime));
            RemainingSeconds = Mathf.Max(0, RemainingSeconds - delta * Time.timeScale);
            lastCombatTime = now;
            if (RemainingSeconds == 0) completionPending = true;
        }

        private void LateUpdate()
        {
            DrainPending();
            if (SettingsOpen || TutorialOpen) return;
            if (State == RunStageState.Loot && LootRemainingSeconds <= 0 && !changing)
            { FinishLoot(); return; }
            if (State == RunStageState.Combat && bossStage && !changing)
            {
                if (health.IsDead) { OnPlayerDied(); return; }
                if (bossDefeated)
                {
                    var credit = bossCredit;
                    string settledRun = RunId, settledPhase = PhaseId;
                    bossCredit = null;
                    changing = settlingReward = true;
                    try { credit?.Invoke(); }
                    finally { changing = settlingReward = false; DrainPending(); }
                    if (ownsControl && isActiveAndEnabled && RunId == settledRun && PhaseId == settledPhase && State == RunStageState.Combat && !health.IsDead) CompleteNormalStage();
                    return;
                }
                if ((boss == null || boss.IsDead) && !bossExpiredAtDeadline)
                { changing = true; try { FailCore("Boss was removed without a valid kill."); } finally { changing = false; DrainPending(); } }
                else if (RemainingSeconds <= 0)
                {
                    if (StageNumber == 5 || StageNumber == 10) CompleteNormalStage();
                    else
                    { changing = true; try { FailCore("最终Boss挑战超时"); } finally { changing = false; DrainPending(); } }
                }
                return;
            }
            if (State != RunStageState.Combat || !completionPending || changing) return;
            if (health.IsDead) { OnPlayerDied(); return; }
            CompleteNormalStage();
        }

        private bool ValidateDependencies(out string reason)
        {
            reason = null;
            if (shop == null || health == null || wallet == null || buffs == null || movement == null || weapon == null || spawner == null || body == null || loot == null || !loot.Validate() || !WeaponStats.Finite(lootDuration) || lootDuration <= 0)
                reason = "Stage dependencies are missing.";
            else if (shop.StageOwner != this || shop.Health != health || shop.Wallet != wallet || shop.Buffs != buffs ||
                movement.gameObject != health.gameObject || weapon.gameObject != health.gameObject ||
                health.gameObject.scene != gameObject.scene || spawner.gameObject.scene != gameObject.scene)
                reason = "Stage dependencies do not belong to this run.";
            if (reason != null) return false;
            return shop.ValidateCatalog(out reason) && spawner.ValidateReferences(out reason);
        }

        public bool CanStartStage(int number, out StageConfig config, out string reason)
        {
            config = null; reason = null;
            if (number < 1 || number > 15) { reason = "Stage number is outside this run."; return false; }
            if (stages == null) { reason = "Stage catalog is missing."; return false; }
            foreach (var entry in stages)
            {
                if (entry == null || entry.Number != number) continue;
                if (config != null) { reason = "Duplicate stage number."; return false; }
                config = entry;
            }
            if (config == null) { reason = "Stage configuration is missing: " + number; return false; }
            if (!config.Validate(out reason)) return false;
            if (config.Kind == StageKind.Boss)
            {
                var prefab = config.BossPrefab;
                if (prefab == null || prefab.GetComponent<EnemyHealth>() == null ||
                    prefab.GetComponent<EnemyKillReward>() == null || prefab.GetComponent<EnemyKillReward>().Coins <= 0 ||
                    prefab.GetComponentInChildren<EnemyContactDamage>() == null ||
                    prefab.GetComponent<EnemyHealth>().MaximumHealth <= 0 || prefab.GetComponent<EnemyHealth>().HasExperienceDrop ||
                    prefab.GetComponent<BoxCollider2D>() == null || prefab.GetComponentInChildren<EnemyContactDamage>().Damage <= 0 ||
                    !prefab.GetComponentInChildren<EnemyContactDamage>().GetComponent<Collider2D>().isTrigger)
                { reason = "Boss stage " + number + " has missing or unsupported Boss configuration."; return false; }
            }
            return true;
        }

        public bool TryStartNewRun(string expectedRunId, out string reason)
        {
            reason = null;
            if (SettingsOpen) { reason = "Close settings before starting a run."; return false; }
            if (!Available(expectedRunId, out reason)) return false;
            if (settlingReward) return Queue(PendingAction.Restart, expectedRunId, null, null, out reason);
            if (changing) { reason = "Stage transition is in progress."; return false; }
            if (!ValidateDependencies(out reason) || !CanStartStage(1, out var first, out reason)) return Reject(reason);
            if (shop.IsBusy) return Queue(PendingAction.Restart, expectedRunId, null, null, out reason);
            return StartNewRun(first, out reason);
        }

        private bool StartNewRun(StageConfig first, out string reason)
        {
            reason = null; changing = true;
            try
            {
                EnterTransition();
                RunId = NewIdentity();
                if (!shop.ResetManagedSession(this, out reason)) throw new InvalidOperationException(reason);
                Probe("AfterShopReset");
                if (!buffs.ResetForNewRun(out reason)) throw new InvalidOperationException(reason);
                Probe("AfterBuffReset");
                wallet.ResetForNewRun();
                Probe("AfterWalletReset");
                health.ResetForNewRun();
                deathPending = false;
                Probe("AfterHealthReset");
                if (wallet.Balance != 0 || health.IsDead || health.CurrentHealth != health.MaxHealth || health.SacrificedMaxHealth != 0)
                    throw new InvalidOperationException("Run resource reset did not complete.");
                health.transform.position = initialPosition;
                body.position = initialPosition;
                body.rotation = initialRotation;
                body.linearVelocity = Vector2.zero; body.angularVelocity = 0;
                Physics2D.SyncTransforms();
                weapon.ResetForNewRun();
                Probe("BeforeBattle");
                BeginBattle(first);
                Notify();
                return true;
            }
            catch (Exception exception)
            {
                reason = "New run could not start: " + exception.Message;
                FailCore(reason);
                return false;
            }
            finally { changing = false; DrainPending(); if (tutorial != null) tutorial.TryOpenCombat(); }
        }

        public bool TryContinue(string expectedRunId, string expectedPhaseId, string session, out string reason)
        {
            reason = null;
            if (TutorialInputBlocked) { reason = "Close the tutorial before continuing."; return false; }
            if (SettingsOpen) { reason = "Close settings before continuing."; return false; }
            if (!Available(expectedRunId, out reason)) return false;
            if (changing || State != RunStageState.Shop || expectedPhaseId != PhaseId || session != shop.SessionId || !shop.IsOpen)
            { reason = "Stage or shop request is closed, stale or already transitioning."; return false; }
            if (health.IsDead) { OnPlayerDied(); reason = "Player is dead."; return false; }
            if (!ValidateDependencies(out reason) || !CanStartStage(StageNumber + 1, out var next, out reason)) return Reject(reason);
            if (shop.IsBusy) return Queue(PendingAction.Continue, expectedRunId, expectedPhaseId, session, out reason);
            changing = true;
            try
            {
                EnterTransition();
                if (!shop.EndManagedSession(this, out reason)) throw new InvalidOperationException(reason);
                if (health.IsDead || deathPending)
                {
                    reason = "Player died during stage continuation.";
                    FailCore(reason);
                    return false;
                }
                BeginBattle(next);
                Notify();
                return true;
            }
            catch (Exception exception)
            {
                reason = "Next stage could not start: " + exception.Message;
                FailCore(reason);
                return false;
            }
            finally { changing = false; DrainPending(); }
        }

        private bool Available(string expectedRunId, out string reason)
        {
            reason = null;
            if (!ownsControl || !isActiveAndEnabled || releaseRequested || string.IsNullOrEmpty(expectedRunId) || expectedRunId != RunId)
                reason = "Run request is inactive or stale.";
            return reason == null;
        }

        private bool Reject(string reason)
        {
            LastError = reason;
            return false;
        }

        private bool Queue(PendingAction action, string run, string phase, string session, out string reason)
        {
            reason = "Stage action queued until shop transaction notifications complete.";
            if (pendingAction == PendingAction.Restart || pendingAction == action) return false;
            pendingAction = action; pendingRun = run; pendingPhase = phase; pendingSession = session;
            return true;
        }

        private void BeginBattle(StageConfig config)
        {
            if (health.IsDead || deathPending) throw new InvalidOperationException("Player cannot start combat while death is pending.");
            PhaseId = NewIdentity();
            finalBossLootRun = finalBossLootPhase = null;
            bossExpiredAtDeadline = false;
            loot.BeginBatch(RunId);
            if (!spawner.BeginStage(config, PhaseId, out string reason)) throw new InvalidOperationException(reason);
            StageNumber = config.Number;
            RemainingSeconds = config.Duration;
            lastCombatTime = Time.realtimeSinceStartupAsDouble;
            completionPending = false;
            LastError = null;
            movement.enabled = true; weapon.enabled = true;
            Time.timeScale = 1;
            State = RunStageState.Combat;
            bossStage = config.Kind == StageKind.Boss;
            if (bossStage)
            {
                boss = spawner.SpawnBoss();
                if (boss == null) throw new InvalidOperationException("No legal Boss spawn position.");
                string run = RunId, phase = PhaseId;
                var instance = boss;
                boss.GetComponent<EnemyKillReward>().DeferDeath((source, credit) =>
                {
                    if (State != RunStageState.Combat || run != RunId || phase != PhaseId || source == null || !source.IsDead ||
                        !ReferenceEquals(source, instance) || !ReferenceEquals(source, boss) || bossDefeated || health.IsDead) return;
                    AdvanceClock();
                    if (RemainingSeconds <= 0) { bossExpiredAtDeadline = true; return; }
                    bossDefeated = true;
                    bossCredit = () =>
                    {
                        if (ownsControl && isActiveAndEnabled && State == RunStageState.Combat &&
                            RunId == run && PhaseId == phase && !health.IsDead) credit();
                    };
                });
            }
            initializingBuffs = true;
            try { buffs.BeginCombat(RunId, PhaseId); }
            finally { initializingBuffs = false; }
        }

        private void EnterTransition(bool preserveLoot = false)
        {
            State = RunStageState.Transition;
            PhaseId = NewIdentity();
            completionPending = false;
            StopAndClear(preserveLoot);
            Notify();
        }

        private void StopAndClear(bool preserveLoot = false)
        {
            CancelTutorial();
            if (sceneShop != null) sceneShop.Leave();
            SettingsId = null;
            if (!preserveLoot)
            {
                finalBossLootRun = finalBossLootPhase = null;
                if (loot != null) { loot.ClearBatch(); LootRemainingSeconds = 0; }
            }
            boss = null; bossStage = bossDefeated = false; bossCredit = null;
            Time.timeScale = 0;
            if (movement != null) movement.enabled = false;
            if (weapon != null) { weapon.enabled = false; weapon.ClearProjectiles(); }
            if (spawner != null) spawner.ClearStage();
            if (body != null) { body.linearVelocity = Vector2.zero; body.angularVelocity = 0; }
        }

        private void CompleteNormalStage()
        {
            if (State != RunStageState.Combat || changing) return;
            bool finalBossKilled = bossStage && bossDefeated;
            if (StageNumber == 15 && !finalBossKilled)
            { changing = true; try { FailCore("Final Boss completion has no legal kill."); } finally { changing = false; DrainPending(); } return; }
            changing = true;
            try
            {
                string completedRun = RunId, completedPhase = PhaseId;
                EnterTransition(true);
                if (health.IsDead || deathPending) { FailCore("Player died."); return; }
                State = RunStageState.Loot;
                if (StageNumber == 15 && finalBossKilled)
                { finalBossLootRun = RunId; finalBossLootPhase = PhaseId; }
                LootRemainingSeconds = lootDuration;
                movement.enabled = true;
                Time.timeScale = 1;
                health.GetComponent<BuffRuntime>()?.CompletedStage(completedRun, completedPhase);
                Notify();
            }
            finally { changing = false; DrainPending(); }
        }

        private void FinishLoot()
        {
            if (State != RunStageState.Loot || changing) return;
            bool finalBossCompleted = RunId == finalBossLootRun && PhaseId == finalBossLootPhase;
            changing = true;
            try
            {
                EnterTransition();
                if (health.IsDead || deathPending) { FailCore("Player died."); return; }
                if (StageNumber == 15)
                {
                    if (!finalBossCompleted) { FailCore("Final Boss completion identity is invalid."); return; }
                    shop.EndManagedSession(this, out _);
                    if (health.IsDead || deathPending) { FailCore("Player died before victory."); return; }
                    State = RunStageState.Victory;
                    Notify();
                    return;
                }
                State = RunStageState.Shop;
                if (!shop.BeginManagedSession(this, out string reason)) throw new InvalidOperationException(reason);
                if (sceneShop != null) { sceneShop.Enter(); movement.enabled = true; Time.timeScale = 1; }
                Notify();
            }
            catch (Exception exception) { FailCore("Shop could not open: " + exception.Message); }
            finally { changing = false; DrainPending(); if (tutorial != null) tutorial.TryOpenShop(); }
        }

        public bool TryShowShop(out string reason)
        {
            reason = null;
            if (!CanInteractWithShop || !shop.IsOpen || shop.IsBusy)
            { reason = "The managed shop opens after a completed normal stage."; return false; }
            shop.SetVisible(true);
            return true;
        }

        // Initialization and committed death credits are valid inside their specific transition scopes.
        // Combat hits retain the stricter changing-lock exclusion below.
        internal bool CanInitializeCombat(PlayerHealth target, string run, string phase) =>
            initializingBuffs && CanBindContact(target, run, phase) && !releaseRequested && !deathPending;

        internal bool CanSettleKillCredit(PlayerHealth target, string run, string phase) =>
            CanBindContact(target, run, phase) && !releaseRequested && !deathPending && !SettingsOpen &&
            Time.timeScale > 0 && (!changing || settlingReward);

        internal bool CanReceiveContactDamage(PlayerHealth target, string run, string phase) =>
            ownsControl && isActiveAndEnabled && !changing && !releaseRequested && !deathPending &&
            State == RunStageState.Combat && Time.timeScale > 0 && target == health &&
            health != null && !health.IsDead && run == RunId && phase == PhaseId;

        internal bool CanBindContact(PlayerHealth target, string run, string phase) =>
            ownsControl && isActiveAndEnabled && State == RunStageState.Combat && target == health &&
            health != null && !health.IsDead && run == RunId && phase == PhaseId;

        public void ShopUnavailable()
        {
            if (!ownsControl || (State != RunStageState.Shop && State != RunStageState.Combat)) return;
            LastError = "Managed shop was disabled.";
            deathPending = true;
            DrainPending();
        }

        private void OnPlayerDied()
        {
            if (!ownsControl || (State != RunStageState.Combat && State != RunStageState.Loot && State != RunStageState.Shop && State != RunStageState.Transition)) return;
            deathPending = true;
            DrainPending();
        }

        private void FailCore(string reason)
        {
            State = RunStageState.Transition; PhaseId = NewIdentity();
            StopAndClear();
            shop.EndManagedSession(this, out _);
            completionPending = deathPending = false;
            LastError = reason;
            State = RunStageState.Failed;
            Notify();
        }

        private void DrainPending()
        {
            if (draining || changing || (shop != null && shop.IsBusy)) return;
            draining = true;
            try
            {
                if (releaseRequested) { ReleaseControl(); return; }
                if (deathPending)
                {
                    changing = true;
                    try { FailCore(health.IsDead ? "Player died." : LastError); }
                    finally { changing = false; }
                }
                var action = pendingAction;
                var run = pendingRun; var phase = pendingPhase; var session = pendingSession;
                pendingAction = PendingAction.None;
                if (action == PendingAction.Restart) TryStartNewRun(run, out _);
                else if (action == PendingAction.Continue) TryContinue(run, phase, session, out _);
                else if (action == PendingAction.Menu) ReturnToMenu(run, out _);
            }
            finally { draining = false; }
        }

        private void ReleaseControl()
        {
            if (!ownsControl) return;
            State = RunStageState.Transition; PhaseId = NewIdentity();
            StopAndClear();
            if (shop != null) { shop.EndManagedSession(this, out _); shop.TransactionCompleted -= DrainPending; }
            if (health != null) health.Died -= OnPlayerDied;
            if (spawner != null) { spawner.ReleaseStageControl(); spawner.enabled = spawnerWasEnabled; }
            if (movement != null) movement.enabled = movementWasEnabled;
            if (weapon != null) weapon.enabled = weaponWasEnabled;
            Time.timeScale = previousTimeScale;
            ownsControl = releaseRequested = deathPending = completionPending = false;
            pendingAction = PendingAction.None;
            State = RunStageState.Preparing; StageNumber = 1; RemainingSeconds = 0;
            Notify();
        }

        private void Notify()
        {
            if ((State == RunStageState.Failed || State == RunStageState.Victory) && (resultRun != RunId || resultState != State))
            {
                resultRun = RunId; resultState = State;
                ResultGold = wallet.Balance; ResultStage = StageNumber;
                ResultReason = health.IsDead ? "生命值耗尽" : LastError == "最终Boss挑战超时" ? LastError : "Boss超时或战斗无法继续";
            }
            ShopNotifications.Publish(Changed, this);
        }

        private void Probe(string phase)
        {
#if UNITY_EDITOR
            transitionProbe?.Invoke(phase);
#endif
        }
    }
}
