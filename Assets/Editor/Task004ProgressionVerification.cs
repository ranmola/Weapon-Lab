using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WeaponLab;
using Object = UnityEngine.Object;

public static class Task004ProgressionVerification
{
    public static string Result = "Not run";
    private static readonly List<string> results = new List<string>();
    private static void Check(bool condition, string message) => results.Add((condition ? "PASS: " : "FAIL: ") + message);
    private static void Clear()
    {
        foreach (var p in Object.FindObjectsByType<Projectile>()) Object.DestroyImmediate(p.gameObject);
        foreach (var e in Object.FindObjectsByType<EnemyChase>()) Object.DestroyImmediate(e.gameObject);
        foreach (var x in Object.FindObjectsByType<ExperiencePickup>()) Object.DestroyImmediate(x.gameObject);
    }
    private static EnemyChase Enemy(string type, Vector2 position, EnemySpawner spawner)
    {
        var enemy = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Progression/" + type + "EnemyProgression.prefab"), position, Quaternion.identity).GetComponent<EnemyChase>();
        enemy.Initialize(GameObject.Find("Player").transform, spawner.ArenaBounds);
        var so = new SerializedObject(enemy); so.FindProperty("moveSpeed").floatValue = 0; so.ApplyModifiedPropertiesWithoutUndo();
        enemy.GetComponent<Rigidbody2D>().position = position; Physics2D.SyncTransforms();
        return enemy;
    }
    public static async void Run(string reportPath = "Reports/Task004_TestResults.txt")
    {
        if (!Application.isPlaying || Result == "Running") return;
        Result = "Running"; results.Clear();
        var player = GameObject.Find("Player");
        var xp = player.GetComponent<PlayerExperience>(); var upgrades = player.GetComponent<WeaponUpgradeManager>();
        var weapon = player.GetComponent<PlayerAutoWeapon>(); var movement = player.GetComponent<PlayerMovement>();
        var body = player.GetComponent<Rigidbody2D>(); var spawner = Object.FindAnyObjectByType<EnemySpawner>();
        var originalPosition = body.position; bool background = Application.runInBackground;
        Application.runInBackground = true; spawner.enabled = false; weapon.enabled = false; movement.enabled = false;
        body.position = Vector2.zero; body.linearVelocity = Vector2.zero;
        try
        {
            Clear();
            Check(xp.Level == 1 && xp.XP == 0 && xp.RequiredXP == 5, "initial level 1 XP 0 threshold 5");
            foreach (var type in new[] { "Normal", "Fast" })
            {
                var enemy = Enemy(type, new Vector2(3, 2), spawner);
                enemy.GetComponent<EnemyHealth>().TakeDamage(100);
                await Task.Delay(80);
                var drop = Object.FindAnyObjectByType<ExperiencePickup>();
                Check(drop != null && drop.Amount == (type == "Normal" ? 1 : 2) && Vector2.Distance(drop.transform.position, new Vector2(3, 2)) < 0.01f, type + " enemy drops correct XP at death location");
                Clear();
            }
            xp.AddExperience(4);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Progression/ExperiencePickup.prefab");
            var pickup = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity).GetComponent<ExperiencePickup>();
            await Task.Delay(150);
            Check(xp.Level == 2 && xp.XP == 0 && xp.RequiredXP == 8 && pickup == null, "real Trigger pickup adds XP, levels up and destroys pickup");
            Check(Time.timeScale == 0 && upgrades.PendingChoices == 1 && upgrades.IsChoosing, "level up pauses game and queues one choice");
            Check(upgrades.Options.Count == 3 && new HashSet<WeaponUpgrade>(upgrades.Options).Count == 3, "three distinct options");
            Check(!weapon.TryFire(), "weapon does not fire while paused");
            var duplicate = Object.Instantiate(prefab, new Vector3(3, 0, 0), Quaternion.identity).GetComponent<ExperiencePickup>();
            duplicate.SendMessage("OnTriggerEnter2D", player.GetComponent<Collider2D>());
            duplicate.SendMessage("OnTriggerEnter2D", player.GetComponent<Collider2D>());
            Check(xp.XP == 1, "duplicate pickup callbacks award only once");
            var option = GameObject.Find("Option1").GetComponent<Button>();
            ExecuteEvents.Execute(option.gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
            Check(!upgrades.IsChoosing && upgrades.PendingChoices == 0 && Time.timeScale == 1, "UI pointer click applies upgrade and resumes game");
            xp.AddExperience(19);
            Check(xp.Level == 4 && xp.XP == 1 && xp.RequiredXP == 14 && upgrades.PendingChoices == 2, "overflow preserves XP and queues both levels (8 + 11)");
            upgrades.Choose(0);
            Check(Time.timeScale == 0 && upgrades.PendingChoices == 1 && upgrades.IsChoosing, "first queued selection keeps pause");
            upgrades.Choose(0);
            Check(Time.timeScale == 1 && upgrades.PendingChoices == 0, "last queued selection resumes time");
            Clear();
            // Grant enough levels to exhaust every upgrade through actual choices.
            xp.AddExperience(10000);
            bool unique = true, cappedExcluded = true, fewer = false;
            int selections = 0;
            while (upgrades.IsChoosing && selections++ < 25)
            {
                unique &= new HashSet<WeaponUpgrade>(upgrades.Options).Count == upgrades.Options.Count;
                foreach (var choice in upgrades.Options) cappedExcluded &= upgrades.Rank(choice) < WeaponUpgradeManager.Maximum(choice);
                if (upgrades.Options.Count < 3) fewer = true;
                upgrades.Choose(0);
            }
            Check(unique && cappedExcluded, "all selection sets unique and exclude maxed upgrades");
            Check(fewer, "fewer than three remaining upgrades show fewer options");
            bool capped = true; foreach (WeaponUpgrade u in Enum.GetValues(typeof(WeaponUpgrade))) capped &= upgrades.Rank(u) == WeaponUpgradeManager.Maximum(u);
            Check(capped && upgrades.AllMaxed && !upgrades.IsChoosing && Time.timeScale == 1 && upgrades.PendingChoices == 0, "all five caps reached; surplus levels cannot soft-lock game");
            Check(Mathf.Abs(weapon.AttackInterval - 0.6f * Mathf.Pow(0.9f, 5)) < 0.001f, "rapid fire applies five multiplicative 10% reductions");
            var ws = new SerializedObject(weapon); ws.FindProperty("attackInterval").floatValue = 0.21f; ws.ApplyModifiedPropertiesWithoutUndo();
            Check(Mathf.Abs(weapon.AttackInterval - 0.2f) < 0.001f, "rapid fire minimum interval clamped to 0.2");
            ws.Update(); ws.FindProperty("attackInterval").floatValue = 0.6f; ws.ApplyModifiedPropertiesWithoutUndo();
            Check(weapon.Damage == 6 && weapon.AttackRange == 12, "damage +5 and actual range +5");
            var distant = Enemy("Normal", new Vector2(8, 0), spawner);
            Check(weapon.FindTarget() == distant, "upgraded weapon targets enemy beyond original range 7");
            await Task.Delay(700);
            Check(weapon.TryFire(), "upgraded weapon fires without cooldown anomaly");
            var shots = Object.FindObjectsByType<Projectile>();
            var angles = new List<float>(); foreach (var shot in shots) { var v = shot.GetComponent<Rigidbody2D>().linearVelocity; angles.Add(Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg); }
            angles.Sort();
            Check(angles.Count == 3 && Mathf.Abs(angles[0] + 15) < 0.1f && Mathf.Abs(angles[1]) < 0.1f && Mathf.Abs(angles[2] - 15) < 0.1f, "scatter fires exactly -15, 0, +15 degree shots");
            Clear();
            // Actual normal physics flight through four separate high-health enemies.
            var targets = new List<EnemyHealth>();
            for (int i = 0; i < 4; i++)
            {
                var e = Enemy("Normal", new Vector2(2 + i, 0), spawner); var h = e.GetComponent<EnemyHealth>();
                var hs = new SerializedObject(h); hs.FindProperty("<CurrentHealth>k__BackingField");
                typeof(EnemyHealth).GetProperty("CurrentHealth").GetSetMethod(true).Invoke(h, new object[] { 20 });
                targets.Add(h);
            }
            var projectilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Combat/Projectile.prefab");
            var penetrating = Object.Instantiate(projectilePrefab, new Vector3(0.65f, 0, 0), Quaternion.identity).GetComponent<Projectile>();
            penetrating.Launch(Vector2.right, player.transform, weapon.Damage, upgrades.Rank(WeaponUpgrade.Penetration));
            await Task.Delay(160);
            penetrating.SendMessage("OnTriggerEnter2D", targets[0].GetComponent<Collider2D>());
            penetrating.SendMessage("OnTriggerEnter2D", targets[0].GetComponent<Collider2D>());
            Check(targets[0].CurrentHealth == 14, "piercing hit set prevents repeat damage to same enemy");
            await Task.Delay(450);
            bool damaged = true; foreach (var target in targets) damaged &= target.CurrentHealth == 14;
            Check(damaged && penetrating == null, "three extra penetrations hit four distinct enemies for actual upgraded damage then destroy");
            Clear();
            // Make each scatter direction hit its own target with one extra penetration.
            var spreadTargets = new List<EnemyHealth>();
            foreach (float angle in new[] { -15f, 0f, 15f })
            {
                Vector2 direction = Quaternion.Euler(0, 0, angle) * Vector2.right;
                var e = Enemy("Normal", direction * 3, spawner); spreadTargets.Add(e.GetComponent<EnemyHealth>());
                var shot = Object.Instantiate(projectilePrefab, direction * 0.65f, Quaternion.identity).GetComponent<Projectile>(); shot.Launch(direction, player.transform, 1);
            }
            await Task.Delay(400);
            bool spreadHits = true; foreach (var target in spreadTargets) spreadHits &= target.CurrentHealth == 2;
            Check(spreadHits, "all three spread directions physically hit and deal damage");
            Clear();
            int level = xp.Level;
            xp.AddExperience(xp.RequiredXP);
            Check(xp.Level > level && !upgrades.IsChoosing && Time.timeScale == 1, "future XP after all upgrades maxed continues leveling without pause");
        }
        catch (Exception ex) { results.Add("FAIL: exception " + ex); }
        finally
        {
            Clear(); body.position = originalPosition; body.linearVelocity = Vector2.zero;
            movement.enabled = true; weapon.enabled = true; spawner.enabled = true;
            if (upgrades.IsChoosing) upgrades.enabled = false;
            Time.timeScale = 1; Application.runInBackground = background;
            Result = string.Join("\n", results);
            System.IO.File.WriteAllText(reportPath, Result);
        }
    }
}
