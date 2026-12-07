using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using WeaponLab;
using Object = UnityEngine.Object;

public static class Task003CombatVerification
{
    public static string Result = "Not run";
    private static readonly List<string> results = new List<string>();
    private static void Check(bool ok, string name) => results.Add((ok ? "PASS: " : "FAIL: ") + name);
    private static void Clear()
    {
        foreach (var p in Object.FindObjectsByType<Projectile>()) Object.DestroyImmediate(p.gameObject);
        foreach (var e in Object.FindObjectsByType<EnemyChase>()) Object.DestroyImmediate(e.gameObject);
    }
    private static EnemyChase Make(string name, Vector2 position, EnemySpawner spawner)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Combat/" + name + "EnemyCombat.prefab");
        var enemy = Object.Instantiate(prefab, position, Quaternion.identity).GetComponent<EnemyChase>();
        enemy.Initialize(GameObject.Find("Player").transform, spawner.ArenaBounds);
        var so = new SerializedObject(enemy);
        so.FindProperty("moveSpeed").floatValue = 0;
        so.ApplyModifiedPropertiesWithoutUndo();
        Physics2D.SyncTransforms();
        return enemy;
    }

    // Invoked explicitly via MCP; Task.Delay resumes on Unity's main-thread context.
    public static async void Run(string reportPath = "Reports/Task003_TestResults.txt")
    {
        if (!Application.isPlaying || Result == "Running") return;
        Result = "Running";
        results.Clear();
        var spawner = Object.FindAnyObjectByType<EnemySpawner>();
        var player = GameObject.Find("Player");
        var weapon = player.GetComponent<PlayerAutoWeapon>();
        var movement = player.GetComponent<PlayerMovement>();
        var playerBody = player.GetComponent<Rigidbody2D>();
        var originalPosition = playerBody.position;
        bool movementEnabled = movement.enabled;
        bool background = Application.runInBackground;
        Application.runInBackground = true;
        spawner.enabled = false;
        weapon.enabled = false;
        try
        {
            Clear();
            results.Add("PLAYER REGRESSION:\n" + Task001MovementVerification.Run());
            movement.enabled = false;
            playerBody.position = Vector2.zero;
            playerBody.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
            await Task.Delay(100);
            weapon.enabled = true;
            await Task.Delay(250);
            Check(Object.FindObjectsByType<Projectile>().Length == 0, "no targets: automatic weapon produces no projectiles");
            weapon.enabled = false;
            var outside = Make("Normal", new Vector2(8, 0), spawner);
            Check(weapon.FindTarget() == null && !weapon.TryFire(), "outside range excluded");
            var far = Make("Normal", new Vector2(0, 4), spawner);
            var near = Make("Normal", new Vector2(2, 0), spawner);
            Check(weapon.FindTarget() == near, "nearest valid target selected");
            Check(weapon.TryFire(), "target in range allows shot");
            Check(!weapon.TryFire(), "cooldown rejects immediate second shot");
            var bullet = Object.FindAnyObjectByType<Projectile>();
            Check(bullet != null && (bullet.GetComponent<Rigidbody2D>().linearVelocity - Vector2.right * 12).magnitude < 0.01f, "projectile direction right and speed 12");
            Check(bullet != null && Physics2D.GetIgnoreCollision(bullet.GetComponent<Collider2D>(), player.GetComponent<Collider2D>()), "owner collision ignored");
            await Task.Delay(250);
            var health = near.GetComponent<EnemyHealth>();
            Check(health.CurrentHealth == 2 && bullet == null, "physical trigger hit: exactly one damage and projectile destroyed");
            await Task.Delay(150);
            Check(health.CurrentHealth == 2 && !weapon.TryFire(), "no repeated damage and still cooling down at 0.4 seconds");
            await Task.Delay(250);
            Check(weapon.TryFire(), "shot allowed after 0.6 second interval");
            await Task.Delay(250);
            Check(health.CurrentHealth == 1, "normal enemy second hit leaves one health");
            await Task.Delay(400);
            weapon.TryFire();
            await Task.Delay(250);
            Check(near == null, "normal enemy dies on third projectile hit");
            Check(weapon.FindTarget() == far, "dead target replaced with next valid target");
            Clear();
            await Task.Delay(450);
            var fast = Make("Fast", new Vector2(2, 0), spawner);
            weapon.TryFire();
            await Task.Delay(250);
            Check(fast != null && fast.GetComponent<EnemyHealth>().CurrentHealth == 1, "fast enemy first projectile hit leaves one health");
            await Task.Delay(400);
            weapon.TryFire();
            await Task.Delay(250);
            Check(fast == null, "fast enemy dies on second projectile hit");
            Check(weapon.FindTarget() == null, "destroyed enemy no longer targetable");
            var victim = Make("Normal", new Vector2(3, 0), spawner);
            var hp = victim.GetComponent<EnemyHealth>();
            hp.TakeDamage(-1);
            Check(hp.CurrentHealth == 3, "negative damage ignored");
            hp.TakeDamage(100); hp.TakeDamage(100);
            Check(hp.IsDead && hp.CurrentHealth == 0 && !victim.GetComponent<Collider2D>().enabled && weapon.FindTarget() == null, "overkill clamped to zero; repeated death damage ignored; dead target immediately excluded");
            await Task.Delay(100);
            Check(victim == null, "dead object destroyed at frame end");
            var projectilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Combat/Projectile.prefab");
            var idle = Object.Instantiate(projectilePrefab, Vector3.zero, Quaternion.identity).GetComponent<Projectile>();
            idle.Launch(Vector2.zero, player.transform, 1);
            Check(player.GetComponent<EnemyHealth>() == null && player.GetComponent<PlayerMovement>() == movement && playerBody.position.sqrMagnitude < 0.001f, "own projectile leaves player components and physics position unchanged");
            await Task.Delay(2200);
            Check(idle == null, "unhit projectile destroyed after two-second lifetime");
            for (int i = 0; i < 100; i++) spawner.TrySpawn();
            Check(spawner.ActiveCount == 35 && !spawner.TrySpawn(), "enemy cap remains 35");
            var spawned = spawner.GetComponentInChildren<EnemyHealth>();
            spawned.TakeDamage(100);
            await Task.Delay(100);
            Check(spawner.ActiveCount == 34, "destroyed enemy releases one spawn slot");
            Check(spawner.TrySpawn() && spawner.ActiveCount == 35, "spawner fills released slot without exceeding cap");
            Clear();
            await Task.Delay(700);
            var automatic = Make("Normal", new Vector2(2, 0), spawner);
            weapon.enabled = true;
            await Task.Delay(1600);
            Check(automatic == null, "automatic Update loop fires and kills three-health enemy without input");
        }
        catch (Exception ex) { results.Add("FAIL: exception " + ex); }
        finally
        {
            weapon.enabled = false;
            Clear();
            spawner.enabled = true;
            weapon.enabled = true;
            playerBody.position = originalPosition;
            playerBody.linearVelocity = Vector2.zero;
            movement.enabled = movementEnabled;
            Application.runInBackground = background;
            Result = string.Join("\n", results);
            System.IO.Directory.CreateDirectory("Reports");
            System.IO.File.WriteAllText(reportPath, Result);
        }
    }
}
