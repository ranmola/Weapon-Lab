using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WeaponLab;
using Object = UnityEngine.Object;

public static class Task005BCurrencyVerification
{
    public static string Result = "Not run";
    private static readonly List<string> results = new List<string>();
    private static void Check(bool condition, string name) => results.Add((condition ? "PASS " : "FAIL ") + name);
    private static void Clear()
    {
        foreach (var reward in Object.FindObjectsByType<EnemyKillReward>()) reward.SuppressReward();
        foreach (var enemy in Object.FindObjectsByType<EnemyHealth>()) Object.DestroyImmediate(enemy.gameObject);
        foreach (var projectile in Object.FindObjectsByType<Projectile>()) Object.DestroyImmediate(projectile.gameObject);
    }

    private static EnemyHealth Spawn(EnemySpawner spawner, bool fast)
    {
        var so = new SerializedObject(spawner);
        so.FindProperty("normalWeight").floatValue = fast ? 0 : 1;
        so.FindProperty("fastWeight").floatValue = fast ? 1 : 0;
        so.ApplyModifiedPropertiesWithoutUndo();
        if (!spawner.TrySpawn()) throw new Exception("Expected a legal spawn location.");
        return spawner.transform.GetChild(spawner.transform.childCount - 1).GetComponent<EnemyHealth>();
    }

    public static async void Run(string reportPath = "Reports/Task005B_UnityResults.txt")
    {
        if (!Application.isPlaying || Result == "Running") return;
        Result = "Running"; results.Clear();
        var wallet = Object.FindAnyObjectByType<CurrencyManager>();
        var spawner = Object.FindAnyObjectByType<EnemySpawner>();
        var player = GameObject.Find("Player");
        var weapon = player.GetComponent<PlayerAutoWeapon>();
        var movement = player.GetComponent<PlayerMovement>();
        var body = player.GetComponent<Rigidbody2D>();
        var position = body.position;
        bool background = Application.runInBackground;
        var ss = new SerializedObject(spawner);
        float normalWeight = ss.FindProperty("normalWeight").floatValue;
        float fastWeight = ss.FindProperty("fastWeight").floatValue;
        var label = GameObject.Find("GoldText").GetComponent<Text>();
        int notifications = 0;
        Action changed = () => notifications++;
        Application.runInBackground = true; spawner.enabled = false; weapon.enabled = false; movement.enabled = false;
        body.position = Vector2.zero; body.linearVelocity = Vector2.zero;
        try
        {
            Clear();
            results.Add("FIXTURE stops combat and resets pre-existing income before wallet assertions. Prior balance=" + wallet.Balance);
            wallet.ResetForNewRun();
            Check(wallet.Balance == 0 && label.text == "Gold 0", "005 initial wallet and HUD zero");
            wallet.Changed += changed;
            Check(wallet.Add(2) && wallet.Add(4) && wallet.Balance == 6 && label.text == "Gold 6" && notifications == 2, "consecutive additions notify once each and refresh HUD");
            int count = notifications;
            Check(!wallet.Add(0) && !wallet.Add(-1) && !wallet.TrySpend(0) && !wallet.TrySpend(-1) && !wallet.TrySpend(7) && wallet.Balance == 6 && notifications == count, "invalid or insufficient operations leave balance and event count unchanged");
            Check(wallet.TrySpend(6) && wallet.Balance == 0 && label.text == "Gold 0" && notifications == count + 1, "exact spending reaches zero with one event");
            count = notifications; wallet.ResetForNewRun();
            Check(notifications == count, "reset zero balance emits no event");
            wallet.Add(int.MaxValue); count = notifications;
            Check(!wallet.Add(1) && wallet.Balance == int.MaxValue && notifications == count, "overflow rejects entire credit without wrap or notification");
            wallet.ResetForNewRun(); Check(wallet.Balance == 0 && label.text == "Gold 0", "new run reset refreshes HUD");
            var hud = label.GetComponent<CurrencyHUD>(); hud.enabled = false; wallet.Add(3); hud.enabled = true;
            Check(label.text == "Gold 3", "HUD reenable reads latest balance"); wallet.ResetForNewRun();
            var normal = Spawn(spawner, false); var reward = normal.GetComponent<EnemyKillReward>();
            Check(reward.Coins == 2 && reward.Wallet == wallet, "actual spawner normal instance bound to run wallet with reward 2");
            normal.TakeDamage(1); Check(wallet.Balance == 0, "nonlethal damage awards nothing");
            normal.TakeDamage(100); normal.TakeDamage(100);
            reward.SendMessage("OnEnemyDied", normal); reward.enabled = false; reward.enabled = true; reward.SendMessage("OnEnemyDied", normal);
            Check(wallet.Balance == 2, "lethal damage, repeated callback and component reenable award once");
            normal.gameObject.SetActive(false); normal.gameObject.SetActive(true); reward.SendMessage("OnEnemyDied", normal);
            Check(wallet.Balance == 2, "GameObject disable enable cannot rearm resolved reward");
            wallet.ResetForNewRun(); reward.SendMessage("OnEnemyDied", normal);
            Check(wallet.Balance == 0, "wallet reset cannot rearm existing resolved enemy");
            await Task.Delay(80);
            var fast = Spawn(spawner, true);
            Check(fast.GetComponent<EnemyKillReward>().Coins == 4 && fast.GetComponent<EnemyKillReward>().Wallet == wallet, "actual spawner fast instance bound with reward 4");
            fast.TakeDamage(100); await Task.Delay(80);
            Spawn(spawner, false).TakeDamage(100); await Task.Delay(80);
            Check(wallet.Balance == 6 && label.text == "Gold 6", "multiple actual spawner kills accumulate 4 plus 2");
            var disabled = Spawn(spawner, false); disabled.gameObject.SetActive(false);
            Check(wallet.Balance == 6, "disable awards nothing"); Object.Destroy(disabled.gameObject);
            var destroyed = Spawn(spawner, false); Object.Destroy(destroyed.gameObject);
            await Task.Delay(80); Check(wallet.Balance == 6, "direct destruction awards nothing");
            var suppressed = Spawn(spawner, false); suppressed.GetComponent<EnemyKillReward>().SuppressReward(); suppressed.TakeDamage(100);
            await Task.Delay(80); Check(wallet.Balance == 6, "explicit suppression before lethal cleanup awards nothing");
            foreach (int amount in new[] { 8, 30 })
            {
                var fixture = Spawn(spawner, false); var rs = new SerializedObject(fixture.GetComponent<EnemyKillReward>());
                rs.FindProperty("coins").intValue = amount; rs.ApplyModifiedPropertiesWithoutUndo();
                int before = wallet.Balance; fixture.TakeDamage(100); await Task.Delay(80);
                Check(wallet.Balance == before + amount, "configuration fixture reward " + amount);
            }
            var unbound = new GameObject("InvalidRewardFixture"); unbound.SetActive(false);
            var invalid = unbound.AddComponent<EnemyKillReward>();
            bool rejected = false; try { invalid.Initialize(null); } catch (InvalidOperationException) { rejected = true; }
            Check(rejected, "missing wallet initialization rejected explicitly"); Object.DestroyImmediate(unbound);
            var scene = SceneManager.CreateScene("RewardUnloadFixture");
            var foreignWalletObject = new GameObject("UnloadWallet"); SceneManager.MoveGameObjectToScene(foreignWalletObject, scene);
            var foreignWallet = foreignWalletObject.AddComponent<CurrencyManager>(); int unloadCredits = 0; foreignWallet.Changed += () => unloadCredits++;
            var unloadEnemy = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Run005/NormalEnemy005.prefab"));
            SceneManager.MoveGameObjectToScene(unloadEnemy, scene); var unloadReward = unloadEnemy.GetComponent<EnemyKillReward>();
            rejected = false; try { unloadReward.Initialize(wallet); } catch (InvalidOperationException) { rejected = true; }
            Check(rejected, "cross-scene wallet binding rejected"); unloadReward.Initialize(foreignWallet);
            var unload = SceneManager.UnloadSceneAsync(scene); while (!unload.isDone) await Task.Delay(20);
            Check(unloadCredits == 0, "actual additive scene unload emits no death credit");
            Clear(); wallet.ResetForNewRun();
            var target = Spawn(spawner, false); var targetBody = target.GetComponent<Rigidbody2D>(); targetBody.position = new Vector2(2, 0);
            var chaseSettings = new SerializedObject(target.GetComponent<EnemyChase>()); chaseSettings.FindProperty("moveSpeed").floatValue = 0; chaseSettings.ApplyModifiedPropertiesWithoutUndo(); Physics2D.SyncTransforms();
            weapon.enabled = true; await Task.Delay(2200); weapon.enabled = false;
            Check(target == null && wallet.Balance == 2 && label.text == "Gold 2", "PHYSICS automatic weapon -> projectile Trigger -> death -> reward -> Gold HUD");
            Check(Object.FindObjectsByType<ExperiencePickup>().Length == 0 && Object.FindObjectsByType<PlayerExperience>().Length == 0, "005 has no XP drop or growth component");
            var health = player.GetComponent<PlayerHealth>(); health.TakeDamage(1);
            Check(health.CurrentHealth == 9 && GameObject.Find("HealthText").GetComponent<Text>().text == "HP 9 / 10", "HP interface and HUD preserved alongside gold"); health.ResetForNewRun();
        }
        catch (Exception exception) { results.Add("FAIL exception " + exception); }
        finally
        {
            wallet.Changed -= changed; Clear(); wallet.ResetForNewRun();
            ss.Update(); ss.FindProperty("normalWeight").floatValue = normalWeight; ss.FindProperty("fastWeight").floatValue = fastWeight; ss.ApplyModifiedPropertiesWithoutUndo();
            body.position = position; body.linearVelocity = Vector2.zero;
            movement.enabled = true; weapon.enabled = true; spawner.enabled = true; Application.runInBackground = background;
            Result = string.Join("\n", results); System.IO.File.WriteAllText(reportPath, Result);
        }
    }
}
