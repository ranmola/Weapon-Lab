using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using WeaponLab;
using Object = UnityEngine.Object;

public static class Task008BVerification
{
    public static string Result = "Not run";
    private const BindingFlags P = BindingFlags.Instance | BindingFlags.NonPublic;
    private static StageManager stage;
    private static ShopManager shop;
    private static RunLoot loot;
    private static readonly List<string> rows = new List<string>();
    private static object Get(object target, string field) => target.GetType().GetField(field, P).GetValue(target);
    private static void Call(string method) => typeof(StageManager).GetMethod(method, P).Invoke(stage, null);
    private static void TimeLeft(string property, float value) => typeof(StageManager).GetProperty(property).GetSetMethod(true).Invoke(stage, new object[] { value });
    private static void Check(bool ok, string label) => rows.Add((ok ? "PASS " : "FAIL ") + label + " frame=" + Time.frameCount + " scaled=" + Time.timeAsDouble);
    private static Task Wait() => Task.Delay(150);
    private static void Enter(int number)
    {
        string reason;
        stage.ReturnToMenu(stage.RunId, out reason);
        stage.TryStartNewRun(stage.RunId, out reason);
        if (number != 1)
        {
            typeof(StageManager).GetMethod("EnterTransition", P).Invoke(stage, new object[] { false });
            var config = ((StageConfig[])Get(stage, "stages")).Single(c => c.Number == number);
            typeof(StageManager).GetMethod("BeginBattle", P).Invoke(stage, new object[] { config });
            Call("Notify");
        }
        shop.Health.GetComponent<PlayerAutoWeapon>().enabled = false;
        Object.FindFirstObjectByType<EnemySpawner>().enabled = false;
        if (stage.CurrentBoss != null)
        {
            var skill = stage.CurrentBoss.GetComponent<EnemySkill>(); if (skill != null) skill.enabled = false;
            var attack = stage.CurrentBoss.GetComponent<BossAttack>(); if (attack != null) attack.enabled = false;
            stage.CurrentBoss.GetComponent<EnemyChase>().enabled = false;
            foreach (var contact in stage.CurrentBoss.GetComponentsInChildren<EnemyContactDamage>()) contact.enabled = false;
        }
    }
    public static async void Run()
    {
        if (!Application.isPlaying || Result == "Running") return;
        Result = "Running"; rows.Clear(); Directory.CreateDirectory("Reports/Task008B");
        stage = Object.FindFirstObjectByType<StageManager>(); shop = Object.FindFirstObjectByType<ShopManager>(); loot = Object.FindFirstObjectByType<RunLoot>();
        string[] keys = { TutorialGuide.CombatKey, TutorialGuide.ShopKey };
        bool[] present = keys.Select(PlayerPrefs.HasKey).ToArray(); int[] values = keys.Select(k => PlayerPrefs.GetInt(k)).ToArray();
        bool background = Application.runInBackground; Application.runInBackground = true;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        try
        {
            foreach (var key in keys) PlayerPrefs.SetInt(key, 1);
            foreach (var c in (StageConfig[])Get(stage, "stages")) Check(c.Duration == (c.Number % 5 == 0 ? 120 : 45), "formal duration " + c.Number);
            Enter(1); Check(stage.RemainingSeconds == 45, "normal initial 45 seconds");
            float remain = stage.RemainingSeconds; string window; stage.OpenSettings(stage.RunId, out window);
            int frame = Time.frameCount; await Wait(); Check(Time.frameCount > frame && stage.RemainingSeconds == remain, "settings freezes Combat while frames advance");
            stage.CloseSettings(stage.RunId, window); TimeLeft("RemainingSeconds", .02f); await Wait();
            Check(stage.State == RunStageState.Loot && stage.LootRemainingSeconds > 4, "normal timeout enters five-second Loot");
            float lootTime = stage.LootRemainingSeconds; stage.OpenSettings(stage.RunId, out window); await Wait();
            Check(stage.LootRemainingSeconds == lootTime, "settings freezes Loot"); stage.CloseSettings(stage.RunId, window);
            TimeLeft("LootRemainingSeconds", 0); await Wait(); Check(stage.State == RunStageState.Shop, "normal Loot enters Shop");
            foreach (int n in new[] { 5, 10 })
            {
                Enter(n); Check(stage.RemainingSeconds == 120, "Boss initial 120 seconds " + n);
                var boss = stage.CurrentBoss; TimeLeft("RemainingSeconds", .02f); await Wait();
                Check(stage.State == RunStageState.Loot && loot.Kills == 0 && loot.GoldDropped == 0 && shop.Wallet.Balance == 0 && boss == null, "live Boss timeout retires without kill credit or drops " + n);
                TimeLeft("LootRemainingSeconds", 0); await Wait(); Check(stage.State == RunStageState.Shop, "Boss timeout Loot to Shop " + n);
                Enter(n); stage.CurrentBoss.TakeDamage(100000); await Wait();
                Check(stage.State == RunStageState.Loot && loot.Kills == 1 && loot.GoldDropped > 0 && shop.Wallet.Balance == 0, "early kill settles one ground reward before Loot " + n);
                Call("CompleteNormalStage"); Check(loot.Kills == 1, "repeated completion has no extra reward " + n);
            }
            Enter(15); TimeLeft("RemainingSeconds", .02f); await Wait();
            Check(stage.State == RunStageState.Failed && stage.ResultReason == "最终Boss挑战超时" && loot.Kills == 0, "final Boss timeout fails with precise reason");
            Enter(15); stage.CurrentBoss.TakeDamage(100000); await Wait();
            Check(stage.State == RunStageState.Loot && loot.Kills == 1 && loot.GoldDropped > 0, "final legal kill enters Loot and drops once");
            TimeLeft("LootRemainingSeconds", 0); await Wait(); Check(stage.State == RunStageState.Victory, "final kill provenance survives cleanup into Victory");
            Enter(5); Object.Destroy(stage.CurrentBoss.gameObject); await Wait(); Check(stage.State == RunStageState.Failed, "abnormal Boss destruction fails before timeout");
            Enter(5); TimeLeft("RemainingSeconds", 0); stage.CurrentBoss.TakeDamage(100000); await Wait();
            Check(stage.State == RunStageState.Loot && loot.Kills == 0, "deadline kill follows intermediate timeout rule without reward");
            Enter(15); TimeLeft("RemainingSeconds", 0); stage.CurrentBoss.TakeDamage(100000); await Wait(); Check(stage.State == RunStageState.Failed && loot.Kills == 0, "deadline final kill fails without reward");
            Enter(15); stage.CurrentBoss.TakeDamage(100000); shop.Health.TakeDamage(1000); await Wait();
            Check(stage.State == RunStageState.Failed && shop.Wallet.Balance == 0, "same-frame player death wins over deferred Boss kill");
            PlayerPrefs.DeleteKey(keys[0]); Enter(1); var guide = Object.FindFirstObjectByType<TutorialGuide>();
            float tutorialTime = stage.RemainingSeconds; await Wait(); Check(guide.Visible && stage.RemainingSeconds == tutorialTime, "tutorial freezes updated Combat duration");
        }
        catch (Exception error) { rows.Add("FAIL " + error); }
        finally
        {
            stage.ReturnToMenu(stage.RunId, out _);
            for (int i = 0; i < keys.Length; i++) if (present[i]) PlayerPrefs.SetInt(keys[i], values[i]); else PlayerPrefs.DeleteKey(keys[i]);
            PlayerPrefs.Save(); Application.runInBackground = background;
            Check(stage.State == RunStageState.Preparing && shop.Health.CurrentHealth == 10 && shop.Wallet.Balance == 0, "clean main menu restored");
            Result = rows.Count(r => r.StartsWith("PASS")) + " PASS / " + rows.Count(r => r.StartsWith("FAIL")) + " FAIL";
            File.WriteAllLines("Reports/Task008B/KeyChecks.txt", rows);
        }
    }
}
