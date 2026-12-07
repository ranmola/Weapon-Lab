using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WeaponLab;
using Object = UnityEngine.Object;

public static class Task006StageVerification
{
    public static string Result = "Not run";
    private static readonly List<string> results = new List<string>();
    private static StageManager stage;
    private static ShopManager shop;
    private static EnemySpawner spawner;
    private static PlayerAutoWeapon weapon;
    private static PlayerMovement movement;
    private static Rigidbody2D body;
    private static BindingFlags Private => BindingFlags.NonPublic | BindingFlags.Instance;
    private static void Check(bool valid, string name) => results.Add((valid ? "PASS " : "FAIL ") + name);
    private static void Set(object target, string name, object value) => target.GetType().GetField(name, Private).SetValue(target, value);
    private static void TimeRemaining(float value) => typeof(StageManager).GetProperty("RemainingSeconds").GetSetMethod(true).Invoke(stage, new object[] { value });
    private static void Invoke(string method) => typeof(StageManager).GetMethod(method, Private).Invoke(stage, null);
    private static int Count(ShopKind kind) { shop.TryGetRefreshState(kind, out int count, out _, out _); return count; }
    private static int Rank(string id) { shop.Buffs.TryGetBuff(id, out _, out int level, out _); return level; }
    private static void NewRun()
    {
        if (!stage.TryStartNewRun(stage.RunId, out string reason)) throw new Exception(reason);
    }
    private static void Finish()
    {
        TimeRemaining(0); Invoke("Update"); Invoke("LateUpdate");
        // Ordinary phase tests use a controlled Loot expiry. Separate 007 samples run its full five seconds.
        if (stage.State == RunStageState.Loot)
        {
            typeof(StageManager).GetProperty("LootRemainingSeconds").GetSetMethod(true).Invoke(stage, new object[] { 0f });
            Invoke("LateUpdate");
        }
        if (stage.State != RunStageState.Shop) throw new Exception("Expected controlled countdown to open shop: " + stage.LastError);
    }
    private static string Snapshot()
    {
        string result = stage.RunId + "/" + stage.PhaseId + "/" + stage.StageNumber + "/" + stage.RemainingSeconds + "/" + stage.State + "/" +
            shop.SessionId + "/" + shop.Wallet.Balance + "/" + shop.Health.CurrentHealth + "/" + shop.Health.MaxHealth + "/" + shop.Health.SacrificedMaxHealth;
        foreach (var id in new[] { "rapid-fire", "scatter", "penetration", "damage", "range" }) result += "/" + Rank(id);
        foreach (ShopKind kind in Enum.GetValues(typeof(ShopKind)))
        {
            shop.TryGetRefreshState(kind, out int count, out int version, out _);
            result += "/" + count + "/" + version;
            foreach (var offer in shop.GetOffers(kind)) result += "/" + offer.Id + ":" + offer.Sold;
        }
        return result;
    }
    private static void Catalog(ShopItemDefinition[] items) => Set(shop, "items", items);
    private static void Click(GameObject go)
    {
        var data = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
        ExecuteEvents.Execute(go, data, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(go, data, ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(go, data, ExecuteEvents.pointerClickHandler);
    }
    private static void Refresh(ShopKind kind)
    {
        if (!shop.TryPreviewRefresh(shop.SessionId, kind, out var quote, out string reason) ||
            !shop.TryRefresh(quote.SessionId, quote.Kind, quote.Version, out reason)) throw new Exception(reason);
    }
    private static void Buy(ShopKind kind)
    {
        if (!shop.TryPurchase(shop.SessionId, shop.GetOffers(kind)[0].Id, out string reason)) throw new Exception(reason);
    }
    private static EnemyHealth Target()
    {
        if (!spawner.TrySpawn()) throw new Exception("Could not create a real spawner target.");
        var health = spawner.transform.GetChild(spawner.transform.childCount - 1).GetComponent<EnemyHealth>();
            health.GetComponent<Rigidbody2D>().position = body.position + new Vector2(2, 0);
        var settings = new SerializedObject(health.GetComponent<EnemyChase>());
        settings.FindProperty("moveSpeed").floatValue = 0; settings.ApplyModifiedPropertiesWithoutUndo();
        Physics2D.SyncTransforms();
        return health;
    }
    private static Projectile Shot(Transform owner)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<Projectile>("Assets/Prefabs/Combat/Projectile.prefab");
        var shot = Object.Instantiate(prefab, new Vector3(0, 3, 0), Quaternion.identity);
        shot.Launch(Vector2.right, owner, 1);
        return shot;
    }
    private static bool CleanRun() => stage.State == RunStageState.Combat && stage.StageNumber == 1 && shop.Wallet.Balance == 0 &&
        shop.Health.CurrentHealth == 10 && shop.Health.MaxHealth == 10 && shop.Health.SacrificedMaxHealth == 0 && !shop.Health.IsDead &&
        Rank("damage") == 0 && Rank("scatter") == 0 && Rank("rapid-fire") == 0 && Rank("penetration") == 0 && Rank("range") == 0 &&
        weapon.Damage == 1 && weapon.AttackRange == 7 && Mathf.Approximately(weapon.AttackInterval, 0.6f) && !weapon.EffectiveStats.scatter && weapon.EffectiveStats.penetration == 0 &&
        !shop.IsOpen && shop.SessionId == null && Count(ShopKind.Gold) == 0 && Count(ShopKind.Blood) == 0 &&
        spawner.ActiveCount == 0 && spawner.TotalSpawnedThisStage == 0 && spawner.ElapsedStageTime == 0 && spawner.SpawnCountdown == 0.5f && Time.timeScale == 1;

    public static async void Run(string reportPath = "Reports/Task006A_StageResults.txt", bool isolateContactDamage = true)
    {
        if (!Application.isPlaying || Result == "Running") return;
        Result = "Running"; results.Clear();
        stage = Object.FindAnyObjectByType<StageManager>(); shop = Object.FindAnyObjectByType<ShopManager>();
        spawner = Object.FindAnyObjectByType<EnemySpawner>(); weapon = shop.Health.GetComponent<PlayerAutoWeapon>();
        movement = shop.Health.GetComponent<PlayerMovement>(); body = shop.Health.GetComponent<Rigidbody2D>();
        var originalItems = (ShopItemDefinition[])typeof(ShopManager).GetField("items", Private).GetValue(shop);
        var originalStages = (StageConfig[])typeof(StageManager).GetField("stages", Private).GetValue(stage);
        var spawnSettings = new SerializedObject(spawner);
        var originalNormal = spawnSettings.FindProperty("normalPrefab").objectReferenceValue;
        var originalFast = spawnSettings.FindProperty("fastPrefab").objectReferenceValue;
        if (isolateContactDamage)
        {
            spawnSettings.FindProperty("normalPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Run005/NormalEnemy005.prefab").GetComponent<EnemyChase>();
            spawnSettings.FindProperty("fastPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Run005/FastEnemy005.prefab").GetComponent<EnemyChase>();
            spawnSettings.ApplyModifiedPropertiesWithoutUndo();
            results.Add("FIXTURE stage regression temporarily uses Run005 enemies without contact damage. Live Run006 contact survival is verified separately.");
        }
        bool background = Application.runInBackground;
        var temporaries = new List<Object>();
        Application.runInBackground = true;
        try
        {
            Check(stage.State == RunStageState.Preparing && Time.timeScale == 0 && !movement.enabled && !weapon.enabled && !spawner.enabled, "initial preparation owns pause and stops battle");
            Check(!shop.BeginSession(out _) && !shop.ResetForNewRun(out _), "managed shop preview and direct reset cannot bypass stage flow");
            bool configsValid = originalStages.Length == 15;
            foreach (var config in originalStages) configsValid &= config.Validate(out _) && config.Duration == (config.Kind == StageKind.Boss ? 60 : 30);
            Check(configsValid, "fifteen static stage configurations include 30-second Normal and 60-second Boss boundaries");
            var clock = Stopwatch.StartNew();
            Click(GameObject.Find("StageActionButton"));
            Check(CleanRun() && stage.RemainingSeconds == 30 && movement.enabled && weapon.enabled && spawner.enabled, "UI EVENT first-stage Start initializes 30 seconds, default run resources, spawn timer and battle");
            var firstTarget = Target(); int firstReward = firstTarget.GetComponent<EnemyKillReward>().Coins;
            spawner.enabled = false;
            await Task.Delay(2200);
            results.Add("MEASUREMENT first isolated target alive=" + (firstTarget != null) + " Gold=" + shop.Wallet.Balance);
            Check(firstTarget == null && shop.Wallet.Balance == 0 && Object.FindAnyObjectByType<RunLoot>().GoldDropped >= firstReward,
                "PHYSICS first-stage automatic projectile kill drops before credit");
            Task007Verification.CollectGoldFixture();
            Check(shop.Wallet.Balance >= firstReward, "PHYSICS movement pickup credits first-stage wallet");
            spawner.enabled = true;
            Check(stage.State == RunStageState.Combat && stage.RemainingSeconds < 29 && stage.RemainingSeconds > 26, "REAL TIME battle countdown advances at normal time scale");
            while ((stage.State == RunStageState.Combat || stage.State == RunStageState.Loot) && clock.Elapsed.TotalSeconds < 42) await Task.Delay(50);
            clock.Stop();
            results.Add("MEASUREMENT actual first stage wall seconds=" + clock.Elapsed.TotalSeconds.ToString("F3"));
            Check(stage.State == RunStageState.Shop && stage.StageNumber == 1 && stage.RemainingSeconds == 0 && clock.Elapsed.TotalSeconds >= 34.5 && clock.Elapsed.TotalSeconds < 42,
                "REAL TIME thirty-second battle plus five-second Loot enters shop");
            Check(shop.IsOpen && shop.GetOffers(ShopKind.Gold).Count == 3 && shop.GetOffers(ShopKind.Blood).Count == 3 && Count(ShopKind.Gold) == 0 && Count(ShopKind.Blood) == 0,
                "automatic phase opens both three-item shops with independent free refreshes");
            float stopped = spawner.ElapsedStageTime; await Task.Delay(160);
            Check(Time.timeScale == 0 && stage.RemainingSeconds == 0 && spawner.ElapsedStageTime == stopped && !spawner.IsStageRunning && !movement.enabled && !weapon.enabled && !spawner.enabled,
                "shop freezes result, countdown, spawner, movement and weapon");

            var goldDamage = AssetDatabase.LoadAssetAtPath<ShopItemDefinition>("Assets/Data/TestShop/test-gold-damage.asset");
            var bloodDamage = AssetDatabase.LoadAssetAtPath<ShopItemDefinition>("Assets/Data/TestShop/test-blood-damage.asset");
            Catalog(new[] { goldDamage, bloodDamage });
            if (shop.Wallet.Balance < 100) shop.Wallet.Add(100 - shop.Wallet.Balance);
            Refresh(ShopKind.Gold); Refresh(ShopKind.Blood); Buy(ShopKind.Gold); Buy(ShopKind.Blood);
            shop.Health.TrySpendCurrentHealth(2);
            Check(weapon.Damage == 3 && Rank("damage") == 2 && shop.Health.CurrentHealth == 5 && shop.Health.MaxHealth == 7 && shop.Health.SacrificedMaxHealth == 3,
                "managed phase supports independent refresh and Gold/maximum-HP purchases with shared Buffs");
            var before = Snapshot(); shop.SetVisible(false); shop.BeginSession(out _);
            Check(Snapshot() == before && Count(ShopKind.Gold) == 1 && Count(ShopKind.Blood) == 1 && Time.timeScale == 0,
                "same-phase hide/show preserves identities, counts and stage pause");
            string run = stage.RunId, phase = stage.PhaseId, session = shop.SessionId;
            var oldOffer = shop.GetOffers(ShopKind.Gold)[0].Id;
            shop.TryPreviewRefresh(session, ShopKind.Gold, out var oldQuote, out _);
            int balance = shop.Wallet.Balance;
            var continueButton = (Button)new SerializedObject(Object.FindAnyObjectByType<ShopUI>()).FindProperty("continueButton").objectReferenceValue;
            Click(continueButton.gameObject);
            Check(stage.State == RunStageState.Combat && stage.StageNumber == 2 && stage.RemainingSeconds == 30 && spawner.ElapsedStageTime == 0 && spawner.TotalSpawnedThisStage == 0 && spawner.SpawnCountdown == 0.5f,
                "UI EVENT continue starts stage two with fresh thirty-second and spawn timers");
            Check(shop.Wallet.Balance == balance && shop.Health.CurrentHealth == 5 && shop.Health.MaxHealth == 7 && shop.Health.SacrificedMaxHealth == 3 && weapon.Damage == 3 && Rank("damage") == 2,
                "Gold, current/max HP, sacrifice and Buffs persist across stages");
            Check(!stage.TryContinue(run, phase, session, out _) && !shop.TryPurchase(session, oldOffer, out _) && !shop.TryRefresh(oldQuote.SessionId, oldQuote.Kind, oldQuote.Version, out _),
                "duplicate continuation and previous-stage shop/quote callbacks are stale");
            var upgradedTarget = Target(); int secondReward = upgradedTarget.GetComponent<EnemyKillReward>().Coins;
            await Task.Delay(1200);
            Check(upgradedTarget == null && Object.FindAnyObjectByType<RunLoot>().GoldDropped >= secondReward,
                "PHYSICS upgraded kill creates ground reward");
            Task007Verification.CollectGoldFixture();
            Check(upgradedTarget == null && shop.Wallet.Balance >= balance + secondReward && GameObject.Find("GoldText").GetComponent<Text>().text == "Gold " + shop.Wallet.Balance,
                "PHYSICS FULL CHAIN first-stage kill -> real thirty seconds -> clean/shop/refresh/purchase -> next stage -> upgraded projectile kill/reward/HUD");
            Finish();
            Check(stage.StageNumber == 2 && Count(ShopKind.Gold) == 0 && Count(ShopKind.Blood) == 0, "CONTROLLED next shop phase restores both independent free refreshes");

            Catalog(originalItems); NewRun();
            var enemy = Target(); var shot = Shot(weapon.transform);
            var foreign = new GameObject("Unowned stage fixture"); foreign.transform.position = new Vector3(200, 200, 0);
            var foreignHealth = foreign.AddComponent<EnemyHealth>(); var foreignShot = Shot(foreign.transform); temporaries.Add(foreign); temporaries.Add(foreignShot.gameObject);
            int credits = shop.Wallet.Balance, deathEvents = 0; enemy.Died += _ => deathEvents++;
            bool immediateRetirement = false;
            Action inspectClear = () =>
            {
                if (stage.State != RunStageState.Transition) return;
                enemy.TakeDamage(100);
                immediateRetirement = enemy.IsDead && !enemy.GetComponent<Collider2D>().enabled && !enemy.GetComponent<Rigidbody2D>().simulated &&
                    !shot.GetComponent<Collider2D>().enabled && !shot.GetComponent<Rigidbody2D>().simulated && spawner.ActiveCount == 0;
            };
            stage.Changed += inspectClear; Finish(); stage.Changed -= inspectClear;
            Check(immediateRetirement && shop.Wallet.Balance == credits && deathEvents == 0 && Object.FindObjectsByType<ExperiencePickup>().Length == 0,
                "CONTROLLED cleanup immediately retires own health, collision, projectiles and spawn occupancy without reward/death/XP");
            Check(foreignHealth.CurrentHealth == 3 && foreignShot != null && foreignShot.GetComponent<Collider2D>().enabled,
                "cleanup preserves unowned enemies and projectiles");
            await Task.Delay(80);
            Check(enemy == null && shot == null && spawner.ActiveCount == 0, "deferred destruction leaves no owned enemies or projectiles");
            Object.DestroyImmediate(foreign); Object.DestroyImmediate(foreignShot.gameObject); temporaries.Clear();
            int shopNotices = 0; Action countShop = () => { if (stage.State == RunStageState.Shop) shopNotices++; };
            stage.Changed += countShop; Invoke("LateUpdate"); Invoke("LateUpdate"); stage.Changed -= countShop;
            Check(shopNotices == 0 && stage.StageNumber == 1, "repeated late completion checks do not settle twice");

            NewRun(); int failures = 0; Action countFailure = () => { if (stage.State == RunStageState.Failed) failures++; };
            stage.Changed += countFailure;
            shop.Health.TakeDamage(100); shop.Health.TakeDamage(100); Invoke("LateUpdate");
            Check(stage.State == RunStageState.Failed && failures == 1 && !shop.IsOpen && Time.timeScale == 0 && !spawner.enabled && !weapon.enabled,
                "HEALTH INTERFACE death fails once and stops battle/shop without destroying player");
            Check(GameObject.Find("StageHeading").GetComponent<Text>().text == "本局失败" && GameObject.Find("StageActionLabel").GetComponent<Text>().text == "重新开始", "failure HUD offers actual restart button");
            stage.Changed -= countFailure;
            Click(GameObject.Find("StageActionButton")); Check(CleanRun(), "UI EVENT restart restores complete first-stage state");
            failures = 0; int shopsOpened = 0; stage.Changed += countFailure;
            Action countOpened = () => { if (stage.State == RunStageState.Shop) shopsOpened++; };
            stage.Changed += countOpened; TimeRemaining(0); Invoke("Update"); shop.Health.TakeDamage(100); Invoke("LateUpdate");
            Check(stage.State == RunStageState.Failed && failures == 1 && shopsOpened == 0 && !shop.IsOpen,
                "CONTROLLED same-frame zero timer and death prioritize failure without opening shop");
            stage.Changed -= countFailure; stage.Changed -= countOpened;
            NewRun();

            shop.Wallet.Add(50); shop.Health.TryReduceMaxHealth(4); shop.Health.TrySpendCurrentHealth(2); shop.Buffs.TryAddBuff("damage", out _);
            body.position = new Vector2(4, 3); body.linearVelocity = Vector2.one;
            string previousRun = stage.RunId; NewRun();
            Check(CleanRun() && body.position == Vector2.zero && body.linearVelocity == Vector2.zero && !stage.TryStartNewRun(previousRun, out _),
                "combat restart resets resources, sacrifice, Buffs, position, velocity and rejects repeated old run token");
            Finish(); Catalog(new[] { goldDamage, bloodDamage }); Refresh(ShopKind.Gold); Refresh(ShopKind.Blood);
            shop.Wallet.Add(50); Buy(ShopKind.Gold);
            var goldRange = AssetDatabase.LoadAssetAtPath<ShopItemDefinition>("Assets/Data/TestShop/test-gold-range.asset");
            Catalog(new[] { goldRange, bloodDamage }); Refresh(ShopKind.Gold); Buy(ShopKind.Gold);
            Check(shop.WasBoughtOnce(goldRange.Id), "one-time run purchase is recorded before restart");
            session = shop.SessionId; phase = stage.PhaseId; run = stage.RunId; oldOffer = shop.GetOffers(ShopKind.Gold)[0].Id;
            shop.TryPreviewRefresh(session, ShopKind.Blood, out oldQuote, out _);
            NewRun(); Check(CleanRun() && !shop.WasBoughtOnce(goldRange.Id), "shop-state restart resets session, levels, one-time records, refreshes and run resources");
            Finish();
            Check(!shop.TryPurchase(session, oldOffer, out _) && !shop.TryRefresh(oldQuote.SessionId, oldQuote.Kind, oldQuote.Version, out _) && !stage.TryContinue(run, phase, session, out _),
                "restart invalidates previous session, offer, quote and stage identities");

            NewRun(); Catalog(new[] { goldDamage, bloodDamage }); Finish(); shop.Wallet.Add(20);
            string pendingRun = stage.RunId; bool queued = false, repeatedRejected = false, notYetReset = false;
            Action requestRestart = () =>
            {
                if (!shop.IsBusy) return;
                queued = stage.TryStartNewRun(pendingRun, out _);
                repeatedRejected = !stage.TryStartNewRun(pendingRun, out _);
                notYetReset = stage.RunId == pendingRun && stage.State == RunStageState.Shop && Rank("damage") == 1;
            };
            shop.Buffs.Changed += requestRestart; Buy(ShopKind.Gold); shop.Buffs.Changed -= requestRestart;
            Check(queued && repeatedRejected && notYetReset && stage.RunId != pendingRun && CleanRun(),
                "purchase notification restart queues once, waits for complete notices, then resets atomically owned lifecycle");
            Finish(); shop.Wallet.Add(10); pendingRun = stage.RunId; queued = false;
            Action refreshRestart = () => { if (shop.IsBusy) queued = stage.TryStartNewRun(pendingRun, out _); };
            shop.Changed += refreshRestart; Refresh(ShopKind.Gold); shop.Changed -= refreshRestart;
            Check(queued && CleanRun() && stage.RunId != pendingRun, "refresh notification restart is deferred until transaction unlock");
            Finish(); run = stage.RunId; phase = stage.PhaseId; session = shop.SessionId; queued = false;
            Action requestContinue = () => { if (shop.IsBusy) queued = stage.TryContinue(run, phase, session, out _); };
            shop.Changed += requestContinue; Refresh(ShopKind.Gold); shop.Changed -= requestContinue;
            Check(queued && stage.StageNumber == 2 && stage.State == RunStageState.Combat && !shop.IsOpen, "refresh notification continuation waits for transaction completion");

            Catalog(originalItems); NewRun(); Finish();
            var invalidSecond = Object.Instantiate(originalStages[1]); temporaries.Add(invalidSecond);
            var badData = new SerializedObject(invalidSecond); badData.FindProperty("duration").floatValue = -1; badData.ApplyModifiedPropertiesWithoutUndo();
            var invalidCatalog = (StageConfig[])originalStages.Clone(); invalidCatalog[1] = invalidSecond; Set(stage, "stages", invalidCatalog);
            before = Snapshot();
            Check(!stage.TryContinue(stage.RunId, stage.PhaseId, shop.SessionId, out string error) && !string.IsNullOrEmpty(error) && Snapshot() == before,
                "invalid next-stage configuration preserves shop session, identities, resources and pause");
            Set(stage, "stages", originalStages);
            for (int number = 2; number <= 4; number++)
            {
                if (!stage.TryContinue(stage.RunId, stage.PhaseId, shop.SessionId, out error)) throw new Exception(error);
                Check(stage.StageNumber == number && stage.RemainingSeconds == 30, "CONTROLLED configured normal stage " + number + " starts with thirty seconds");
                Finish();
            }
            var missingBoss = Object.Instantiate(originalStages[4]); temporaries.Add(missingBoss);
            var missingBossData = new SerializedObject(missingBoss); missingBossData.FindProperty("bossPrefab").objectReferenceValue = null; missingBossData.ApplyModifiedPropertiesWithoutUndo();
            var missingBossCatalog = (StageConfig[])originalStages.Clone(); missingBossCatalog[4] = missingBoss; Set(stage, "stages", missingBossCatalog);
            before = Snapshot();
            Check(!stage.TryContinue(stage.RunId, stage.PhaseId, shop.SessionId, out error) && error.Contains("Boss") && Snapshot() == before && Time.timeScale == 0,
                "stage-five Boss preflight refuses and preserves full stage-four shop state");
            Set(stage, "stages", originalStages);
            var unavailableCatalog=(StageConfig[])originalStages.Clone();
            foreach(int index in new[]{9,14}) {var copy=Object.Instantiate(originalStages[index]);temporaries.Add(copy);var settings=new SerializedObject(copy);settings.FindProperty("bossPrefab").objectReferenceValue=null;settings.ApplyModifiedPropertiesWithoutUndo();unavailableCatalog[index]=copy;}
            Set(stage,"stages",unavailableCatalog);
            Check(!stage.CanStartStage(10, out var boss10, out _) && boss10.Kind == StageKind.Boss && boss10.Duration == 60 &&
                !stage.CanStartStage(15, out var boss15, out _) && boss15.Duration == 60,
                "stage-ten and fifteen retain Boss sixty-second boundary and remain explicitly unsupported");
            Set(stage,"stages",originalStages);

            foreach (var point in new[] { "AfterShopReset", "AfterBuffReset", "AfterWalletReset", "AfterHealthReset", "BeforeBattle" })
            {
                Set(stage, "transitionProbe", (Action<string>)(phaseName => { if (phaseName == point) throw new Exception("ExpectedStageResetFailure"); }));
                bool success = stage.TryStartNewRun(stage.RunId, out error);
                Check(!success && stage.State == RunStageState.Failed && !shop.IsOpen && Time.timeScale == 0 && !movement.enabled && !weapon.enabled && !spawner.enabled && stage.LastError.Contains("ExpectedStageResetFailure"),
                    "injected reset failure stops safely at " + point);
                Set(stage, "transitionProbe", null); NewRun(); Check(CleanRun(), "reset retry succeeds after " + point);
            }

            stage.enabled = false; Time.timeScale = 0.4f; movement.enabled = weapon.enabled = spawner.enabled = false;
            stage.enabled = true; NewRun(); stage.enabled = false;
            Check(Time.timeScale == 0.4f && !movement.enabled && !weapon.enabled && !spawner.enabled && !stage.HasControl,
                "stage disable restores owned nondefault time scale and originally disabled components");
            Time.timeScale = 1; movement.enabled = weapon.enabled = spawner.enabled = true; stage.enabled = true; NewRun();
            Finish(); shop.Wallet.Add(10); bool disableQueued = false;
            Action disableDuringNotify = () => { if (shop.IsBusy) { stage.enabled = false; disableQueued = stage.HasControl && Time.timeScale == 0; } };
            shop.Changed += disableDuringNotify; Refresh(ShopKind.Gold); shop.Changed -= disableDuringNotify;
            Check(disableQueued && !stage.HasControl && !shop.IsOpen && Time.timeScale == 1 && movement.enabled && weapon.enabled && spawner.enabled,
                "stage disable during refresh defers release until notifications complete");
            stage.enabled = true; NewRun(); Finish(); shop.enabled = false;
            Check(stage.State == RunStageState.Failed && !shop.IsOpen && Time.timeScale == 0, "managed shop disable fails safely without resuming battle");
            shop.enabled = true; NewRun();
            bool coherent = true;
            Action observe = () =>
            {
                if (stage.State == RunStageState.Combat) coherent &= movement.enabled && weapon.enabled && spawner.enabled && Time.timeScale == 1 && spawner.StageToken == stage.PhaseId;
                else if (stage.State == RunStageState.Shop) coherent &= shop.IsOpen && Time.timeScale == 0 && !movement.enabled && !weapon.enabled && !spawner.enabled;
            };
            stage.Changed += observe; Finish(); stage.TryContinue(stage.RunId, stage.PhaseId, shop.SessionId, out _); stage.Changed -= observe;
            Check(coherent, "stage observers receive completed battle or shop state");
            Check(Object.FindObjectsByType<PlayerExperience>().Length == 0 && Object.FindObjectsByType<ProgressionUI>().Length == 0 && Object.FindObjectsByType<ExperiencePickup>().Length == 0,
                "006 retains HP/Gold HUD and excludes old experience flow");
        }
        catch (Exception exception) { results.Add("FAIL exception " + exception); }
        finally
        {
            Set(stage, "transitionProbe", null); Set(stage, "stages", originalStages); Catalog(originalItems);
            shop.enabled = true;
            if (stage.enabled) stage.enabled = false;
            Time.timeScale = 1; movement.enabled = weapon.enabled = spawner.enabled = true;
            stage.enabled = true;
            stage.TryStartNewRun(stage.RunId, out _);
            stage.enabled = false;
            shop.Wallet.ResetForNewRun(); shop.Health.ResetForNewRun(); shop.Buffs.ResetForNewRun(out _);
            stage.enabled = true;
            foreach (var item in temporaries) if (item != null) Object.DestroyImmediate(item);
            spawnSettings.Update();
            spawnSettings.FindProperty("normalPrefab").objectReferenceValue = originalNormal;
            spawnSettings.FindProperty("fastPrefab").objectReferenceValue = originalFast;
            spawnSettings.ApplyModifiedPropertiesWithoutUndo();
            Application.runInBackground = background;
            Result = string.Join("\n", results); System.IO.File.WriteAllText(reportPath, Result);
        }
    }
}
