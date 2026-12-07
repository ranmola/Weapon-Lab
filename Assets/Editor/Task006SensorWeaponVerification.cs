using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using WeaponLab;
using Object = UnityEngine.Object;

public static class Task006SensorWeaponVerification
{
    public static string Run(string reportPath = "Reports/Task006B_SensorWeaponResults.txt")
    {
        var lines = new List<string>();
        Action<bool, string> check = (ok, name) => lines.Add((ok ? "PASS " : "FAIL ") + name);
        var stage = Object.FindAnyObjectByType<StageManager>();
        var shop = Object.FindAnyObjectByType<ShopManager>();
        var spawner = Object.FindAnyObjectByType<EnemySpawner>();
        var weapon = shop.Health.GetComponent<PlayerAutoWeapon>();
        var movement = shop.Health.GetComponent<PlayerMovement>();
        var field = typeof(StageManager).GetField("stages", BindingFlags.NonPublic | BindingFlags.Instance);
        var original = (StageConfig[])field.GetValue(stage);
        var config = Object.Instantiate(original[0]);
        var data = new SerializedObject(config);
        data.FindProperty("normalWeight").floatValue = 1; data.FindProperty("fastWeight").floatValue = 0; data.ApplyModifiedPropertiesWithoutUndo();
        var catalog = (StageConfig[])original.Clone(); catalog[0] = config; field.SetValue(stage, catalog);
        var mode = Physics2D.simulationMode;
        try
        {
            string reason;
            stage.TryStartNewRun(stage.RunId, out reason); movement.enabled = weapon.enabled = spawner.enabled = false;
            for (int i = 0; i < 3; i++) shop.Buffs.TryAddBuff("penetration", out _);
            for (int i = 0; i < 5; i++) shop.Buffs.TryAddBuff("damage", out _);
            var targets = new EnemyHealth[4];
            for (int i = 0; i < targets.Length; i++) targets[i] = Target(spawner, new Vector2(2 + i, 0));
            Physics2D.simulationMode = SimulationMode2D.Script;
            check(weapon.TryFire(), "BuffManager damage five and penetration three launch through real Run006 sensors");
            var projectile = Object.FindAnyObjectByType<Projectile>();
            for (int i = 0; i < 10 && targets[0].CurrentHealth == 20; i++) Physics2D.Simulate(0.02f);
            check(targets[0].CurrentHealth == 14, "physical body receives six damage after sensor crossing");
            var projectileBody = projectile.GetComponent<Rigidbody2D>();
            projectileBody.position = new Vector2(0.8f, 0); projectile.transform.position = new Vector2(0.8f, 0);
            Physics2D.SyncTransforms();
            for (int i = 0; i < 10; i++) Physics2D.Simulate(0.02f);
            check(targets[0].CurrentHealth == 14, "physical exit and re-entry does not damage same enemy twice");
            for (int i = 0; i < 20; i++) Physics2D.Simulate(0.02f);
            bool fourHits = true; foreach (var enemy in targets) fourHits &= enemy.CurrentHealth == 14;
            check(fourHits && !projectile.GetComponent<Collider2D>().enabled, "three extra penetrations damage four distinct Run006 bodies once and consume");

            stage.TryStartNewRun(stage.RunId, out reason); movement.enabled = weapon.enabled = spawner.enabled = false;
            shop.Buffs.TryAddBuff("scatter", out _);
            for (int i = 0; i < 5; i++) shop.Buffs.TryAddBuff("damage", out _);
            var spread = new EnemyHealth[3];
            for (int i = 0; i < spread.Length; i++) spread[i] = Target(spawner, Quaternion.Euler(0, 0, (i - 1) * 15) * new Vector2(3, 0));
            check(weapon.TryFire(), "scatter uses upgraded stats against sensor-enabled Run006 enemies");
            var angles = new List<float>();
            foreach (var shot in Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None))
            {
                if (!shot.GetComponent<Collider2D>().enabled) continue;
                Vector2 velocity = shot.GetComponent<Rigidbody2D>().linearVelocity;
                angles.Add(Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);
            }
            angles.Sort();
            check(angles.Count == 3 && Mathf.Abs(angles[0] + 15) < 0.1f && Mathf.Abs(angles[1]) < 0.1f && Mathf.Abs(angles[2] - 15) < 0.1f,
                "scatter launches three exact directions despite overlapping damage sensors");
            for (int i = 0; i < 20; i++) Physics2D.Simulate(0.02f);
            bool spreadHits = true; foreach (var enemy in spread) spreadHits &= enemy.CurrentHealth == 14;
            check(spreadHits && shop.Health.CurrentHealth == 10, "all three spread projectiles cross sensors and deal six to intended bodies without player damage");
        }
        catch (Exception exception) { lines.Add("FAIL exception " + exception); }
        finally
        {
            Physics2D.simulationMode = mode;
            field.SetValue(stage, original); stage.TryStartNewRun(stage.RunId, out _);
            stage.enabled = false; stage.enabled = true;
            Object.DestroyImmediate(config);
        }
        string result = string.Join("\n", lines);
        System.IO.File.WriteAllText(reportPath, result);
        return result;
    }

    private static EnemyHealth Target(EnemySpawner spawner, Vector2 position)
    {
        if (!spawner.TrySpawn()) throw new Exception("Could not spawn sensor test target.");
        var target = spawner.transform.GetChild(spawner.transform.childCount - 1).GetComponent<EnemyHealth>();
        var body = target.GetComponent<Rigidbody2D>(); body.position = position; target.transform.position = position;
        var data = new SerializedObject(target.GetComponent<EnemyChase>()); data.FindProperty("moveSpeed").floatValue = 0; data.ApplyModifiedPropertiesWithoutUndo();
        typeof(EnemyHealth).GetProperty("CurrentHealth").GetSetMethod(true).Invoke(target, new object[] { 20 });
        Physics2D.SyncTransforms(); return target;
    }
}
