using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using WeaponLab;
using Object = UnityEngine.Object;

public static class Task005CBuffVerification
{
    public static string Result = "Not run";
    private static readonly List<string> results = new List<string>();
    private static readonly string[] ids = { "rapid-fire", "scatter", "penetration", "damage", "range" };
    private static void Check(bool ok, string name) => results.Add((ok ? "PASS " : "FAIL ") + name);
    private static void Add(BuffManager manager, string id, int count)
    {
        for (int i = 0; i < count; i++)
            if (!manager.TryAddBuff(id, out string reason)) throw new Exception(reason);
    }
    private static void Clear()
    {
        foreach (var reward in Object.FindObjectsByType<EnemyKillReward>()) reward.SuppressReward();
        foreach (var enemy in Object.FindObjectsByType<EnemyHealth>()) Object.DestroyImmediate(enemy.gameObject);
        foreach (var projectile in Object.FindObjectsByType<Projectile>()) Object.DestroyImmediate(projectile.gameObject);
    }
    private static void Catalog(BuffManager manager, BuffDefinition[] definitions)
    {
        var so = new SerializedObject(manager); var array = so.FindProperty("definitions"); array.arraySize = definitions.Length;
        for (int i = 0; i < definitions.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = definitions[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }
    private static void SetInt(BuffDefinition definition, string field, int value)
    {
        var so = new SerializedObject(definition); so.FindProperty(field).intValue = value; so.ApplyModifiedPropertiesWithoutUndo();
    }
    private static EnemyHealth Enemy(Vector2 position, PlayerAutoWeapon weapon, EnemySpawner spawner, CurrencyManager wallet)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Run005/NormalEnemy005.prefab");
        var go = Object.Instantiate(prefab, position, Quaternion.identity);
        go.GetComponent<EnemyKillReward>().Initialize(wallet);
        var chase = go.GetComponent<EnemyChase>(); chase.Initialize(weapon.transform, spawner.ArenaBounds);
        var so = new SerializedObject(chase); so.FindProperty("moveSpeed").floatValue = 0; so.ApplyModifiedPropertiesWithoutUndo();
        go.GetComponent<Rigidbody2D>().position = position;
        var health = go.GetComponent<EnemyHealth>();
        typeof(EnemyHealth).GetProperty("CurrentHealth").GetSetMethod(true).Invoke(health, new object[] { 20 });
        Physics2D.SyncTransforms(); return health;
    }

    public static async void Run(string reportPath = "Reports/Task005C_BuffResults.txt")
    {
        if (!Application.isPlaying || Result == "Running") return;
        Result = "Running"; results.Clear();
        var manager = Object.FindAnyObjectByType<BuffManager>();
        var weapon = manager.GetComponent<PlayerAutoWeapon>();
        var movement = manager.GetComponent<PlayerMovement>();
        var body = manager.GetComponent<Rigidbody2D>();
        var spawner = Object.FindAnyObjectByType<EnemySpawner>();
        var wallet = Object.FindAnyObjectByType<CurrencyManager>();
        bool background = Application.runInBackground;
        var position = body.position;
        var definitions = new BuffDefinition[5]; var originalJSON = new string[5];
        for (int i = 0; i < ids.Length; i++)
        {
            definitions[i] = AssetDatabase.LoadAssetAtPath<BuffDefinition>("Assets/Data/Buffs/" + ids[i] + ".asset");
            originalJSON[i] = EditorJsonUtility.ToJson(definitions[i]);
        }
        var temporary = new List<BuffDefinition>();
        int notifications = 0; bool coherentEvents = true;
        Action changed = () => { notifications++; coherentEvents &= manager.EffectiveStats.Equals(weapon.EffectiveStats); };
        Application.runInBackground = true; spawner.enabled = false; weapon.enabled = false; movement.enabled = false;
        body.position = Vector2.zero; body.linearVelocity = Vector2.zero;
        try
        {
            Clear(); manager.Changed += changed;
            Check(manager.ValidateCatalog(out _), "five valid definitions with unique stable IDs");
            bool zero = true;
            foreach (var id in ids) zero &= manager.TryGetBuff(id, out _, out int level, out _) && level == 0;
            Check(zero && weapon.AttackInterval == 0.6f && weapon.Damage == 1 && weapon.AttackRange == 7 && !weapon.EffectiveStats.scatter && weapon.EffectiveStats.penetration == 0, "first Awake ordering yields zero ranks and base weapon");
            int before = notifications; var initial = weapon.EffectiveStats;
            Check(!manager.TryAddBuff(null, out var reason) && !string.IsNullOrEmpty(reason) && !manager.TryAddBuff("unknown", out reason) && !string.IsNullOrEmpty(reason) && notifications == before && initial.Equals(weapon.EffectiveStats), "null and unknown IDs fail without state or events");
            foreach (var id in ids)
            {
                manager.TryGetBuff(id, out var definition, out _, out _);
                for (int level = 1; level <= definition.MaximumLevel; level++)
                {
                    before = notifications;
                    bool added = manager.TryAddBuff(id, out reason);
                    manager.TryGetBuff(id, out _, out int actual, out _);
                    Check(added && actual == level && notifications == before + 1, "one level and one event " + id + " " + level);
                    if (id == "rapid-fire") Check(Mathf.Abs(weapon.AttackInterval - Mathf.Max(0.2f, 0.6f * Mathf.Pow(0.9f, level))) < 0.00001f, "rapid multiplier at level " + level);
                }
                before = notifications; var stats = weapon.EffectiveStats;
                Check(!manager.TryAddBuff(id, out reason) && !string.IsNullOrEmpty(reason) && notifications == before && stats.Equals(weapon.EffectiveStats), "cap rejection has no effects " + id);
            }
            Check(coherentEvents, "notifications observe already-committed ranks and effective stats");
            var combined = manager.EffectiveStats;
            Check(Mathf.Abs(combined.attackInterval - 0.354294f) < 0.00001f && combined.damage == 6 && combined.attackRange == 12 && combined.scatter && combined.penetration == 3, "combined default maximum stats");
            before = notifications;
            for (int i = 0; i < 20; i++) manager.Recalculate(out _);
            manager.enabled = false; manager.enabled = true;
            Check(combined.Equals(weapon.EffectiveStats) && notifications == before, "repeat recalculation and component enable preserve ranks and stats without stacking");
            bool blocked = false;
            try { weapon.ConfigureUpgrades(0, false, 0, 0, 0); } catch (InvalidOperationException) { blocked = true; }
            Check(blocked && combined.Equals(weapon.EffectiveStats), "005 BuffManager excludes legacy stat writer");
            manager.ResetForNewRun(out _);
            for (int i = ids.Length - 1; i >= 0; i--) Add(manager, ids[i], definitions[i].MaximumLevel);
            Check(combined.Equals(manager.EffectiveStats), "reverse acquisition order gives identical combined stats");
            var reversed = (BuffDefinition[])definitions.Clone(); Array.Reverse(reversed); Catalog(manager, reversed); manager.Recalculate(out _);
            Check(combined.Equals(manager.EffectiveStats), "catalog list order does not determine effect or identity"); Catalog(manager, definitions);
            var ws = new SerializedObject(weapon); ws.FindProperty("attackInterval").floatValue = 0.21f; ws.ApplyModifiedPropertiesWithoutUndo(); manager.Recalculate(out _);
            Check(weapon.AttackInterval == 0.2f, "controlled base interval observes configured 0.2 floor");
            ws.Update(); ws.FindProperty("attackInterval").floatValue = 0.6f; ws.ApplyModifiedPropertiesWithoutUndo(); manager.ResetForNewRun(out _);
            before = notifications; manager.ResetForNewRun(out _);
            Check(notifications == before && initial.Equals(weapon.EffectiveStats), "repeat new-run reset remains base and emits no spurious change");
            // Mutate only transient copies for invalid-data and extensibility checks.
            var copy = Object.Instantiate(definitions[3]); temporary.Add(copy);
            Catalog(manager, new[] { copy, copy }); before = notifications;
            Check(!manager.TryAddBuff(copy.Id, out reason) && reason.Contains("Duplicate") && notifications == before && initial.Equals(weapon.EffectiveStats), "duplicate catalog ID rejected atomically");
            Catalog(manager, new BuffDefinition[] { null }); Check(!manager.CanAddBuff("damage", out reason) && reason.Contains("null"), "null definition rejected");
            Catalog(manager, Array.Empty<BuffDefinition>()); Check(!manager.CanAddBuff("damage", out reason) && reason.Contains("empty"), "empty catalog rejected");
            Catalog(manager, new[] { copy });
            var invalidSettings = new SerializedObject(copy); invalidSettings.FindProperty("id").stringValue = " "; invalidSettings.ApplyModifiedPropertiesWithoutUndo();
            Check(!manager.TryAddBuff("damage", out reason) && !string.IsNullOrEmpty(reason), "blank definition ID rejected");
            invalidSettings.Update(); invalidSettings.FindProperty("id").stringValue = "custom-damage"; invalidSettings.ApplyModifiedPropertiesWithoutUndo();
            SetInt(copy, "maximumLevel", 0); Check(!manager.CanAddBuff(copy.Id, out reason), "illegal cap rejected"); SetInt(copy, "maximumLevel", 7);
            SetInt(copy, "effect", 99); Check(!manager.CanAddBuff(copy.Id, out reason) && reason.Contains("Unsupported"), "unsupported effect rejected"); SetInt(copy, "effect", (int)BuffEffect.Damage);
            SetInt(copy, "amountPerLevel", 0); Check(!manager.CanAddBuff(copy.Id, out reason), "illegal effect parameter rejected");
            SetInt(copy, "amountPerLevel", int.MaxValue); before = notifications;
            Check(!manager.TryAddBuff(copy.Id, out reason) && reason.Contains("capacity") && notifications == before && initial.Equals(weapon.EffectiveStats), "aggregate overflow rejected before rank or stats commit");
            SetInt(copy, "amountPerLevel", 2); copy.name = "RenamedAsset";
            Add(manager, "custom-damage", 7);
            Check(weapon.Damage == 15 && !manager.CanAddBuff("custom-damage", out _), "transient SO cap 7 and increment 2 exceed legacy clamp and survive asset rename");
            manager.ResetForNewRun(out _); Catalog(manager, definitions); manager.Recalculate(out _);
            // Snapshot a base shot, then upgrade while it is in flight.
            var first = Enemy(new Vector2(2, 0), weapon, spawner, wallet);
            var second = Enemy(new Vector2(3, 0), weapon, spawner, wallet);
            await Task.Delay(700); Check(weapon.TryFire(), "base single-shot still fires");
            Check(Object.FindObjectsByType<Projectile>().Length == 1, "zero-rank mode emits one projectile");
            Add(manager, "damage", 5); Add(manager, "penetration", 3);
            await Task.Delay(350);
            Check(first.CurrentHealth == 19 && second.CurrentHealth == 20, "in-flight base shot retains damage 1 and zero extra penetration after upgrades");
            Clear();
            var targets = new List<EnemyHealth>(); for (int i = 0; i < 5; i++) targets.Add(Enemy(new Vector2(2 + i, 0), weapon, spawner, wallet));
            await Task.Delay(700); weapon.TryFire(); var penetrating = Object.FindAnyObjectByType<Projectile>(); manager.ResetForNewRun(out _);
            await Task.Delay(145);
            if (penetrating != null) { penetrating.SendMessage("OnTriggerEnter2D", targets[0].GetComponent<Collider2D>()); penetrating.SendMessage("OnTriggerEnter2D", targets[0].GetComponent<Collider2D>()); }
            Check(targets[0].CurrentHealth == 14, "same enemy repeated callback receives upgraded damage only once");
            await Task.Delay(400);
            bool four = true; for (int i = 0; i < 4; i++) four &= targets[i].CurrentHealth == 14;
            Check(four && targets[4].CurrentHealth == 20 && penetrating == null, "in-flight upgraded shot retains damage 6 and three penetrations after reset, stops at four enemies");
            Clear(); Add(manager, "scatter", 1); Add(manager, "damage", 5); Add(manager, "range", 5); Add(manager, "rapid-fire", 5);
            var far = Enemy(new Vector2(8, 0), weapon, spawner, wallet);
            await Task.Delay(60);
            var selected = weapon.FindTarget();
            Check(selected != null && selected.GetComponent<EnemyHealth>() == far && weapon.AttackRange == 12,
                "actual upgraded targeting includes distance 8 inside range 12; range=" + weapon.AttackRange + " player=" + body.position);
            Clear();
            var spreadTargets = new List<EnemyHealth>();
            foreach (float angle in new[] { -15f, 0f, 15f })
            {
                Vector2 direction = Quaternion.Euler(0, 0, angle) * Vector2.right;
                spreadTargets.Add(Enemy(direction * (angle == 0 ? 2.5f : 3), weapon, spawner, wallet));
            }
            await Task.Delay(700); weapon.TryFire(); var angles = new List<float>();
            foreach (var projectile in Object.FindObjectsByType<Projectile>()) { var v = projectile.GetComponent<Rigidbody2D>().linearVelocity; angles.Add(Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg); }
            angles.Sort(); Check(angles.Count == 3 && Mathf.Abs(angles[0] + 15) < 0.1f && Mathf.Abs(angles[1]) < 0.1f && Mathf.Abs(angles[2] - 15) < 0.1f, "Buff scatter emits exactly three configured directions");
            for (int i = 0; i < 20; i++) { manager.Recalculate(out _); manager.ResetForNewRun(out _); }
            Check(!weapon.TryFire(), "continuous apply and reset cannot bypass active shot cooldown");
            Time.timeScale = 0; Check(!weapon.TryFire(), "paused weapon cannot fire"); Time.timeScale = 1;
            await Task.Delay(350); bool spreadHits = true; foreach (var target in spreadTargets) spreadHits &= target.CurrentHealth == 14;
            Check(spreadHits, "three Buff-generated shots physically hit for upgraded damage 6");
            Clear(); wallet.ResetForNewRun(); Add(manager, "damage", 5);
            if (!spawner.TrySpawn()) throw new Exception("Expected legal reward target spawn.");
            var real = spawner.transform.GetChild(spawner.transform.childCount - 1).GetComponent<EnemyHealth>();
            int realReward = real.GetComponent<EnemyKillReward>().Coins;
            real.GetComponent<Rigidbody2D>().position = new Vector2(2, 0);
            var cs = new SerializedObject(real.GetComponent<EnemyChase>()); cs.FindProperty("moveSpeed").floatValue = 0; cs.ApplyModifiedPropertiesWithoutUndo(); Physics2D.SyncTransforms();
            await Task.Delay(700); weapon.enabled = true; await Task.Delay(650); weapon.enabled = false;
            Check(real == null && wallet.Balance == realReward && GameObject.Find("GoldText").GetComponent<Text>().text == "Gold " + realReward, "CHAIN Buff increment -> damage 6 -> automatic shot -> real Trigger kill -> configured reward -> Gold HUD");
            var health = manager.GetComponent<PlayerHealth>(); health.ResetForNewRun(); health.TakeDamage(1); health.Heal(1);
            Check(health.CurrentHealth == 10 && GameObject.Find("HealthText").GetComponent<Text>().text == "HP 10 / 10", "targeted HP damage heal HUD regression");
            manager.ResetForNewRun(out _); bool unchanged = true;
            for (int i = 0; i < definitions.Length; i++) unchanged &= originalJSON[i] == EditorJsonUtility.ToJson(definitions[i]);
            Check(unchanged, "all five SO resources unchanged by runtime increments and resets");
        }
        catch (Exception exception) { results.Add("FAIL exception " + exception); }
        finally
        {
            Catalog(manager, definitions); manager.ResetForNewRun(out _);
            foreach (var definition in temporary) Object.DestroyImmediate(definition);
            Clear(); wallet.ResetForNewRun(); manager.GetComponent<PlayerHealth>().ResetForNewRun();
            body.position = position; body.linearVelocity = Vector2.zero; movement.enabled = true; weapon.enabled = true; spawner.enabled = true;
            manager.Changed -= changed; Time.timeScale = 1; Application.runInBackground = background;
            Result = string.Join("\n", results); System.IO.File.WriteAllText(reportPath, Result);
        }
    }
}
