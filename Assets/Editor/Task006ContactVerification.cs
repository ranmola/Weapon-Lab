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

public static class Task006ContactVerification
{
    public static string Result = "Not run";
    private static readonly List<string> results = new List<string>();
    private static readonly List<Object> fixtures = new List<Object>();
    private static StageManager stage;
    private static ShopManager shop;
    private static EnemySpawner spawner;
    private static PlayerAutoWeapon weapon;
    private static PlayerMovement movement;
    private static Rigidbody2D body;
    private static StageConfig[] originalStages;
    private static StageConfig normalConfig, fastConfig;
    private static BindingFlags Private => BindingFlags.Instance | BindingFlags.NonPublic;
    private static void Check(bool ok, string name) => results.Add((ok ? "PASS " : "FAIL ") + name);
    private static object Field(object target, string name) => target.GetType().GetField(name, Private).GetValue(target);
    private static void Set(object target, string name, object value) => target.GetType().GetField(name, Private).SetValue(target, value);
    private static void Call(StageManager target, string name) => typeof(StageManager).GetMethod(name, Private).Invoke(target, null);
    private static void Callback(EnemyContactDamage contact, Collider2D other) =>
        typeof(EnemyContactDamage).GetMethod("OnTriggerStay2D", Private).Invoke(contact, new object[] { other });
    private static Text HPText => GameObject.Find("HealthText").GetComponent<Text>();
    private static void Position(Vector2 point)
    {
        body.position = point; body.transform.position = point; body.linearVelocity = Vector2.zero;
        Physics2D.SyncTransforms();
    }
    private static void NewRun(bool fast = false, bool liveCatalog = false)
    {
        var catalog = (StageConfig[])originalStages.Clone();
        if (!liveCatalog) catalog[0] = fast ? fastConfig : normalConfig;
        Set(stage, "stages", catalog);
        if (!stage.TryStartNewRun(stage.RunId, out string reason)) throw new Exception(reason);
        weapon.enabled = false; movement.enabled = false; spawner.enabled = false;
        Position(Vector2.zero);
    }
    private static void Finish()
    {
        typeof(StageManager).GetProperty("RemainingSeconds").GetSetMethod(true).Invoke(stage, new object[] { 0f });
        Call(stage, "Update"); Call(stage, "LateUpdate");
        if(stage.State==RunStageState.Loot)
        {
            typeof(StageManager).GetProperty("LootRemainingSeconds").GetSetMethod(true).Invoke(stage,new object[]{0f});
            Call(stage,"LateUpdate");
        }
    }
    private static EnemyHealth Spawn(Vector2 point, bool stationary = false)
    {
        if (!spawner.TrySpawn()) throw new Exception("Expected valid Run006 spawner location.");
        var enemy = spawner.transform.GetChild(spawner.transform.childCount - 1).GetComponent<EnemyHealth>();
        enemy.GetComponent<Rigidbody2D>().position = point; enemy.transform.position = point;
        if (stationary)
        {
            var data = new SerializedObject(enemy.GetComponent<EnemyChase>());
            data.FindProperty("moveSpeed").floatValue = 0; data.ApplyModifiedPropertiesWithoutUndo();
        }
        Physics2D.SyncTransforms();
        return enemy;
    }
    private static async Task WaitUntil(Func<bool> condition, int timeoutMs)
    {
        var clock = Stopwatch.StartNew();
        while (!condition() && clock.ElapsedMilliseconds < timeoutMs) await Task.Delay(10);
    }
    private static async Task WaitGame(float duration)
    {
        float until = Time.time + duration;
        var clock = Stopwatch.StartNew();
        while (Time.time < until && stage.State == RunStageState.Combat && clock.Elapsed.TotalSeconds < duration * 2 + 2)
            await Task.Delay(10);
    }
    private static void Click(GameObject go)
    {
        var data = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
        ExecuteEvents.Execute(go, data, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(go, data, ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(go, data, ExecuteEvents.pointerClickHandler);
    }
    private static Projectile Shot(Vector2 position, Vector2 direction, int penetration)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<Projectile>("Assets/Prefabs/Combat/Projectile.prefab");
        var shot = Object.Instantiate(prefab, position, Quaternion.identity);
        shot.Launch(direction, body.transform, 1, penetration);
        return shot;
    }
    private static StageConfig CloneConfig(StageConfig source, bool fast)
    {
        var config = Object.Instantiate(source); fixtures.Add(config);
        var data = new SerializedObject(config);
        data.FindProperty("normalWeight").floatValue = fast ? 0 : 1;
        data.FindProperty("fastWeight").floatValue = fast ? 1 : 0;
        data.ApplyModifiedPropertiesWithoutUndo();
        return config;
    }

    public static async void Run(string reportPath = "Reports/Task006B_ContactResults.txt", string errorPath = "Reports/Task006B_ContactExpectedErrors.txt")
    {
        if (!Application.isPlaying || Result == "Running") return;
        Result = "Running"; results.Clear(); fixtures.Clear();
        stage = Object.FindAnyObjectByType<StageManager>(); shop = Object.FindAnyObjectByType<ShopManager>();
        spawner = Object.FindAnyObjectByType<EnemySpawner>();
        weapon = shop.Health.GetComponent<PlayerAutoWeapon>(); movement = shop.Health.GetComponent<PlayerMovement>();
        body = shop.Health.GetComponent<Rigidbody2D>();
        originalStages = (StageConfig[])Field(stage, "stages");
        var originalItems = (ShopItemDefinition[])Field(shop, "items");
        normalConfig = CloneConfig(originalStages[0], false); fastConfig = CloneConfig(originalStages[0], true);
        bool background = Application.runInBackground; Application.runInBackground = true;
        int expectedErrors = 0;
        Application.LogCallback logger = (message, stack, type) =>
        {
            if (type == LogType.Error && message.Contains("EnemyContactDamage requires initialization")) expectedErrors++;
        };
        Application.logMessageReceived += logger;
        try
        {
            results.Add("FIXTURE contact cases isolate automatic shots/spawn and use temporary Normal/Fast weight clones. Natural thirty-second case restores all actual stage configurations, shooting, spawning and damage.");
            NewRun(); Finish();
            int nextBattles = 0, failures = 0;
            Action killTransition = () =>
            {
                if (stage.State == RunStageState.Transition) shop.Health.TakeDamage(100);
                if (stage.State == RunStageState.Combat) nextBattles++;
                if (stage.State == RunStageState.Failed) failures++;
            };
            stage.Changed += killTransition;
            bool continued = stage.TryContinue(stage.RunId, stage.PhaseId, shop.SessionId, out _);
            stage.Changed -= killTransition;
            Check(!continued && stage.State == RunStageState.Failed && stage.StageNumber == 1 && failures == 1 && nextBattles == 0 && !spawner.IsStageRunning,
                "INTERFACE continuation Transition death fails once without starting next-stage combat");
            NewRun(); Finish(); nextBattles = failures = 0;
            Action killClose = () => { if (!shop.IsOpen && stage.State == RunStageState.Transition) shop.Health.TakeDamage(100); };
            Action observe = () => { if (stage.State == RunStageState.Combat) nextBattles++; if (stage.State == RunStageState.Failed) failures++; };
            shop.Changed += killClose; stage.Changed += observe;
            continued = stage.TryContinue(stage.RunId, stage.PhaseId, shop.SessionId, out _);
            shop.Changed -= killClose; stage.Changed -= observe;
            Check(!continued && stage.State == RunStageState.Failed && failures == 1 && nextBattles == 0 && stage.StageNumber == 1,
                "INTERFACE death in shop-close notification also blocks next battle");
            NewRun();
            Check(shop.Health.CurrentHealth == 10 && stage.StageNumber == 1, "new run remains usable after continuation death rejection");

            foreach (bool fast in new[] { false, true })
            foreach (bool diagonal in new[] { false, true })
            {
                NewRun(fast);
                var enemy = Spawn(diagonal ? new Vector2(-3, -3) : new Vector2(-3, 0));
                float started = Time.time;
                await WaitUntil(() => shop.Health.CurrentHealth < 10, 4000);
                Check(shop.Health.CurrentHealth == 9 && HPText.text == "HP 9 / 10" && enemy != null,
                    "TRIGGER " + (fast ? "Fast" : "Normal") + (diagonal ? " diagonal" : " axial") + " natural chase reaches sensor and deals one");
                results.Add("MEASUREMENT " + (fast ? "Fast" : "Normal") + (diagonal ? " diagonal" : " axial") + " first hit game seconds=" + (Time.time - started).ToString("F3"));
                if (!fast && !diagonal)
                {
                    float firstHit = Time.time;
                    await WaitGame(0.3f); Check(shop.Health.CurrentHealth == 9, "TRIGGER continuous stay is blocked inside global 0.75-second immunity");
                    await WaitUntil(() => shop.Health.CurrentHealth == 8, 1200);
                    Check(shop.Health.CurrentHealth == 8 && Time.time - firstHit >= 0.73f, "TRIGGER staying naturally damages again after immunity expires");
                }
            }

            NewRun();
            var contactEnemy = Spawn(new Vector2(-1, 0), true);
            await WaitUntil(() => shop.Health.CurrentHealth == 9, 500);
            Position(new Vector2(4, 0)); await WaitGame(0.85f);
            Check(shop.Health.CurrentHealth == 9 && !contactEnemy.GetComponentInChildren<CircleCollider2D>().IsTouching(body.GetComponent<BoxCollider2D>()),
                "TRIGGER actual exit stops damage even after immunity expires");
            Position(Vector2.zero); await WaitUntil(() => shop.Health.CurrentHealth == 8, 500);
            Check(shop.Health.CurrentHealth == 8, "TRIGGER actual re-entry after immunity can damage");
            Position(new Vector2(4, 0)); await WaitGame(0.1f); Position(Vector2.zero); await WaitGame(0.1f);
            Check(shop.Health.CurrentHealth == 8, "TRIGGER quick exit and re-entry preserve remaining immunity");

            NewRun();
            var extraCollider = body.gameObject.AddComponent<CircleCollider2D>(); extraCollider.radius = 0.4f; extraCollider.isTrigger = true; fixtures.Add(extraCollider);
            var left = Spawn(new Vector2(-1, 0), true); var right = Spawn(new Vector2(1, 0), true);
            await WaitGame(0.12f);
            Check(shop.Health.CurrentHealth == 9 && left.GetComponentInChildren<CircleCollider2D>().IsTouching(body.GetComponent<BoxCollider2D>()) && right.GetComponentInChildren<CircleCollider2D>().IsTouching(extraCollider),
                "TRIGGER two enemies and two player colliders share one damage window");
            await WaitGame(0.3f); Check(shop.Health.CurrentHealth == 9, "TRIGGER multiple colliders cannot stack damage during immunity");
            await WaitUntil(() => shop.Health.CurrentHealth == 8, 1000);
            Check(shop.Health.CurrentHealth == 8, "TRIGGER simultaneous continued contacts apply only one next hit");
            Object.DestroyImmediate(extraCollider);

            NewRun(); contactEnemy = Spawn(new Vector2(-1, 0), true);
            await WaitUntil(() => shop.Health.CurrentHealth == 9, 500);
            var contact = contactEnemy.GetComponentInChildren<EnemyContactDamage>();
            Time.timeScale = 0; Callback(contact, body.GetComponent<BoxCollider2D>()); await Task.Delay(200);
            Check(shop.Health.CurrentHealth == 9, "CONTROLLED paused combat contact callback is rejected");
            Time.timeScale = 1;
            var stranger = new GameObject("ForeignPlayerFixture"); stranger.transform.position = new Vector3(100, 100, 0);
            stranger.AddComponent<PlayerHealth>(); var strangerCollider = stranger.AddComponent<BoxCollider2D>(); fixtures.Add(stranger);
            shop.Health.ResetForNewRun(); Callback(contact, strangerCollider);
            Check(shop.Health.CurrentHealth == 10 && stranger.GetComponent<PlayerHealth>().CurrentHealth == 10, "CONTROLLED sensor rejects another player object instead of looking up by tag");

            NewRun();
            var orphan = Spawn(new Vector2(-1, 0), true);
            var oldContact = orphan.GetComponentInChildren<EnemyContactDamage>();
            ((List<EnemyChase>)Field(spawner, "enemies")).Remove(orphan.GetComponent<EnemyChase>());
            string run = stage.RunId, phase = stage.PhaseId;
            Finish(); Callback(oldContact, body.GetComponent<BoxCollider2D>());
            Check(shop.Health.CurrentHealth == 10 && !orphan.IsDead && stage.State == RunStageState.Shop, "CONTROLLED orphaned old-phase callback cannot damage in shop");
            stage.TryContinue(stage.RunId, stage.PhaseId, shop.SessionId, out _); weapon.enabled = spawner.enabled = movement.enabled = false;
            Callback(oldContact, body.GetComponent<BoxCollider2D>()); await WaitGame(0.1f);
            Check(shop.Health.CurrentHealth == 10 && stage.RunId == run && stage.PhaseId != phase, "TRIGGER and callback live orphan cannot damage a new phase");
            NewRun(); Callback(oldContact, body.GetComponent<BoxCollider2D>()); await WaitGame(0.1f);
            Check(shop.Health.CurrentHealth == 10 && stage.RunId != run, "TRIGGER and callback live orphan cannot damage a replacement run");
            orphan.GetComponent<EnemyKillReward>().SuppressReward(); orphan.RetireWithoutRewards();

            NewRun(); contactEnemy = Spawn(new Vector2(-1, 0), true); contact = contactEnemy.GetComponentInChildren<EnemyContactDamage>();
            int coins = contactEnemy.GetComponent<EnemyKillReward>().Coins;
            contactEnemy.TakeDamage(100); Callback(contact, body.GetComponent<BoxCollider2D>());
            Check(!contact.GetComponent<Collider2D>().enabled && shop.Health.CurrentHealth == 10 && shop.Wallet.Balance == 0 && Object.FindAnyObjectByType<RunLoot>().GoldDropped == coins,
                "CONTROLLED enemy death immediately disables sensor and delayed callback cannot damage");
            NewRun(); contactEnemy = Spawn(new Vector2(-1, 0), true); contact = contactEnemy.GetComponentInChildren<EnemyContactDamage>();
            int deathEvents = 0; contactEnemy.Died += _ => deathEvents++;
            NewRun(); Callback(contact, body.GetComponent<BoxCollider2D>());
            Check(shop.Health.CurrentHealth == 10 && shop.Wallet.Balance == 0 && deathEvents == 0 && !contact.GetComponent<Collider2D>().enabled,
                "CONTROLLED new-run cleanup immediately rejects retired sensor without Gold/XP/death credit");

            NewRun();
            var missing = new GameObject("UninitializedContactFixture"); missing.transform.position = new Vector3(100, 100, 0); fixtures.Add(missing);
            missing.AddComponent<EnemyHealth>(); var sensorObject = new GameObject("Sensor"); sensorObject.transform.SetParent(missing.transform, false);
            sensorObject.AddComponent<CircleCollider2D>().isTrigger = true;
            var unbound = sensorObject.AddComponent<EnemyContactDamage>(); await Task.Delay(100);
            if (EditorApplication.isPaused)
            {
                results.Add("FIXTURE resumed Editor Error Pause caused by the expected missing-initialization error.");
                EditorApplication.isPaused = false;
                await Task.Delay(50);
            }
            Check(expectedErrors == 1 && !unbound.enabled && !unbound.GetComponent<Collider2D>().enabled, "CONFIG missing initialization reports once and disables damage");
            Object.DestroyImmediate(missing);

            NewRun(); var target = Spawn(new Vector2(3, 0), true);
            var mode = Physics2D.simulationMode;
            try
            {
                Physics2D.simulationMode = SimulationMode2D.Script;
                var shot = Shot(new Vector2(0.65f, 0), Vector2.right, 1);
                bool sensorOnly = false;
                for (int i = 0; i < 15 && target.CurrentHealth == 3; i++)
                {
                    Physics2D.Simulate(0.02f);
                    if (shot.GetComponent<Collider2D>().IsTouching(target.GetComponentInChildren<CircleCollider2D>()) && !shot.GetComponent<Collider2D>().IsTouching(target.GetComponent<BoxCollider2D>()))
                        sensorOnly |= target.CurrentHealth == 3 && (int)Field(shot, "remainingPenetration") == 1 && shot.GetComponent<Collider2D>().enabled;
                }
                Check(sensorOnly, "PHYSICS manual solver sensor crossing preserves projectile damage and penetration");
                Check(target.CurrentHealth == 2 && shot.GetComponent<Collider2D>().enabled && (int)Field(shot, "remainingPenetration") == 0,
                    "PHYSICS same projectile hits actual enemy body exactly once after sensor");
                var second = Spawn(new Vector2(5, 0), true);
                for (int i = 0; i < 20 && second.CurrentHealth == 3; i++) Physics2D.Simulate(0.02f);
                Check(second.CurrentHealth == 2 && target.CurrentHealth == 2 && !shot.GetComponent<Collider2D>().enabled,
                    "PHYSICS extra hit allowance reaches second enemy then consumes without duplicate first-target damage");
            }
            finally { Physics2D.simulationMode = mode; }
            NewRun(); target = Spawn(new Vector2(3, 0), true); mode = Physics2D.simulationMode;
            try
            {
                Physics2D.simulationMode = SimulationMode2D.Script;
                var graze = Shot(new Vector2(0.65f, 0.6f), Vector2.right, 1);
                bool touched = false;
                for (int i = 0; i < 25; i++) { Physics2D.Simulate(0.02f); touched |= graze.GetComponent<Collider2D>().IsTouching(target.GetComponentInChildren<CircleCollider2D>()); }
                Check(touched && target.CurrentHealth == 3 && graze.GetComponent<Collider2D>().enabled && (int)Field(graze, "remainingPenetration") == 1,
                    "PHYSICS sensor-only grazing never damages or consumes projectile");
            }
            finally { Physics2D.simulationMode = mode; }
            target.GetComponent<BoxCollider2D>().enabled = false;
            Check(weapon.FindTarget() == null, "target query ignores sensor when real hit body is disabled");
            target.GetComponent<BoxCollider2D>().enabled = true;
            Check(weapon.FindTarget() == target.GetComponent<EnemyChase>(), "target query still selects valid enemy center/body");
            bool occupied = (bool)typeof(EnemySpawner).GetMethod("IsOccupied", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { new Vector2(3, 0.55f), new Vector2(0.1f, 0.1f) });
            Check(!occupied, "placement occupancy ignores damage Trigger outside solid enemy body");

            NewRun(); var killer = Spawn(new Vector2(-3, 0));
            var hpSequence = new List<int>(); bool hudCoherent = true; failures = 0;
            Action healthChange = () => { hpSequence.Add(shop.Health.CurrentHealth); hudCoherent &= HPText.text == "HP " + shop.Health.CurrentHealth + " / " + shop.Health.MaxHealth; };
            Action countFailure = () => { if (stage.State == RunStageState.Failed) failures++; };
            shop.Health.Changed += healthChange; stage.Changed += countFailure;
            await WaitUntil(() => stage.State == RunStageState.Failed, 12000);
            shop.Health.Changed -= healthChange; stage.Changed -= countFailure;
            bool sequence = hpSequence.Count == 10;
            for (int i = 0; i < hpSequence.Count; i++) sequence &= hpSequence[i] == 9 - i;
            results.Add("MEASUREMENT death HP sequence=" + string.Join(",", hpSequence) + " HUD=" + hudCoherent + " failures=" + failures + " state=" + stage.State + " Gold=" + shop.Wallet.Balance);
            Check(sequence && hudCoherent && failures == 1 && shop.Health.IsDead && stage.State == RunStageState.Failed && spawner.ActiveCount == 0 && shop.Wallet.Balance == 0 && !weapon.enabled && !spawner.enabled,
                "TRIGGER FULL CHAIN normal chase -> ten legal contact hits -> coherent HP HUD -> one failure -> rewardless cleanup");
            bool failedBeforeRestart = stage.State == RunStageState.Failed && shop.Health.IsDead;
            Click(GameObject.Find("StageActionButton"));
            Check(failedBeforeRestart && stage.State == RunStageState.Combat && stage.StageNumber == 1 && shop.Health.CurrentHealth == 10 && shop.Health.MaxHealth == 10 && !shop.Health.IsDead && shop.Wallet.Balance == 0 && weapon.Damage == 1 && weapon.AttackRange == 7,
                "UI EVENT restart after real contact death restores complete default run");

            NewRun(liveCatalog: true); movement.enabled = false; weapon.enabled = true; spawner.enabled = true;
            var arena=spawner.ArenaBounds;
            var route = new[] { new Vector2(arena.xMax*.8f, arena.yMin*.8f), new Vector2(arena.xMax*.8f, arena.yMax*.8f),
                new Vector2(arena.xMin*.8f, arena.yMax*.8f), new Vector2(arena.xMin*.8f, arena.yMin*.8f) };
            int waypoint = 0, liveHits = 0; bool allSensorsEnabled = true;
            Action countHit = () => { if (stage.State == RunStageState.Combat) liveHits++; };
            shop.Health.Changed += countHit;
            var survival = Stopwatch.StartNew();
            while ((stage.State == RunStageState.Combat || stage.State == RunStageState.Loot) && survival.Elapsed.TotalSeconds < 42)
            {
                movement.enabled=false;
                Vector2 delta = route[waypoint] - body.position;
                if (delta.magnitude < 0.35f) waypoint = (waypoint + 1) % route.Length;
                body.linearVelocity = (route[waypoint] - body.position).normalized * 5;
                foreach (var liveSensor in spawner.GetComponentsInChildren<EnemyContactDamage>())
                    if (!liveSensor.GetComponentInParent<EnemyHealth>().IsDead) allSensorsEnabled &= liveSensor.enabled && liveSensor.GetComponent<Collider2D>().enabled;
                await Task.Delay(10);
            }
            survival.Stop(); body.linearVelocity = Vector2.zero; shop.Health.Changed -= countHit;
            results.Add("MEASUREMENT live contact-enabled thirty-second survival wall=" + survival.Elapsed.TotalSeconds.ToString("F3") + " HP=" + shop.Health.CurrentHealth + " damageEvents=" + liveHits + " Gold=" + shop.Wallet.Balance + " state=" + stage.State + " editorPaused=" + EditorApplication.isPaused);
            Check(stage.State == RunStageState.Shop && stage.StageNumber == 1 && stage.RemainingSeconds == 0 && !shop.Health.IsDead && allSensorsEnabled && survival.Elapsed.TotalSeconds >= 34.5 && survival.Elapsed.TotalSeconds < 42,
                "LIVE JOINT real thirty-second survival plus five-second Loot with enabled Run006 damage and controlled speed-five movement enters shop");
            if (stage.State != RunStageState.Shop) throw new Exception("Live survival must reach shop before joint purchase/continue.");
            var goldItem = AssetDatabase.LoadAssetAtPath<ShopItemDefinition>("Assets/Data/TestShop/test-gold-damage.asset");
            var bloodItem = AssetDatabase.LoadAssetAtPath<ShopItemDefinition>("Assets/Data/TestShop/test-blood-range.asset");
            Set(shop, "items", new[] { goldItem, bloodItem });
            if (shop.Health.CurrentHealth < 4) shop.Health.Heal(10);
            if (shop.Wallet.Balance < 10) shop.Wallet.Add(10 - shop.Wallet.Balance);
            float immunity = (float)Field(shop.Health, "invulnerableUntil"); int hp = shop.Health.CurrentHealth;
            foreach (ShopKind kind in Enum.GetValues(typeof(ShopKind)))
            {
                shop.TryPreviewRefresh(shop.SessionId, kind, out var quote, out _);
                if (!shop.TryRefresh(quote.SessionId, quote.Kind, quote.Version, out string reason)) throw new Exception(reason);
                if (!shop.TryPurchase(shop.SessionId, shop.GetOffers(kind)[0].Id, out reason)) throw new Exception(reason);
            }
            Check(shop.Health.CurrentHealth == hp - 1 && (float)Field(shop.Health, "invulnerableUntil") == immunity && weapon.Damage == 2 && shop.IsOpen,
                "JOINT shop refresh/current-HP purchase retains separate payment immunity semantics after live survival");
            if (!stage.TryContinue(stage.RunId, stage.PhaseId, shop.SessionId, out string nextReason)) throw new Exception(nextReason);
            weapon.enabled = spawner.enabled = movement.enabled = false; Position(Vector2.zero);
            hp = shop.Health.CurrentHealth; Spawn(new Vector2(-3, 0));
            await WaitUntil(() => shop.Health.CurrentHealth < hp, 4000);
            Check(stage.StageNumber == 2 && shop.Health.CurrentHealth == hp - 1 && HPText.text == "HP " + (hp - 1) + " / 10",
                "TRIGGER JOINT new-stage spawned enemy receives new identities and damages after shop continuation");
            NewRun(); var finalEnemy = Spawn(new Vector2(-1, 0), true); var finalContact = finalEnemy.GetComponentInChildren<EnemyContactDamage>();
            typeof(StageManager).GetProperty("RemainingSeconds").GetSetMethod(true).Invoke(stage, new object[] { 0f }); Call(stage, "Update");
            shop.Health.TrySpendCurrentHealth(9); Callback(finalContact, body.GetComponent<BoxCollider2D>()); Call(stage, "LateUpdate");
            Check(stage.State == RunStageState.Failed && !shop.IsOpen && shop.Health.IsDead, "CONTROLLED zero countdown and lethal sensor callback prioritize death");
            Check(Object.FindObjectsByType<ExperiencePickup>().Length == 0 && Object.FindObjectsByType<PlayerExperience>().Length == 0,
                "006 contact lifecycle introduces no experience flow");
        }
        catch (Exception exception) { results.Add("FAIL exception " + exception); }
        finally
        {
            Time.timeScale = 1; Set(stage, "stages", originalStages); Set(shop, "items", originalItems);
            if (stage.enabled) stage.TryStartNewRun(stage.RunId, out _);
            stage.enabled = false;
            shop.Health.ResetForNewRun(); shop.Wallet.ResetForNewRun(); shop.Buffs.ResetForNewRun(out _);
            foreach (var fixture in fixtures) if (fixture != null) Object.DestroyImmediate(fixture);
            stage.enabled = true;
            Application.runInBackground = background; Application.logMessageReceived -= logger;
            Result = string.Join("\n", results); System.IO.File.WriteAllText(reportPath, Result);
            System.IO.File.WriteAllText(errorPath, "Expected uninitialized contact errors=" + expectedErrors);
        }
    }
}
