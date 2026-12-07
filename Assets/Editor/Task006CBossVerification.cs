using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using WeaponLab;
using Object = UnityEngine.Object;

public static class Task006CBossVerification
{
    public static string Result = "Not run";
    private static StageManager stage;
    private static ShopManager shop;
    private static EnemySpawner spawner;
    private static readonly List<string> rows = new List<string>();
    private static void Check(bool ok, string name) => rows.Add((ok ? "PASS " : "FAIL ") + name);
    private static void Call(string name) => typeof(StageManager).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(stage, null);
    private static void Set(string name, object value) => typeof(StageManager).GetProperty(name).GetSetMethod(true).Invoke(stage, new[] { value });
    private static void ToFourthShop()
    {
        if (!stage.TryStartNewRun(stage.RunId, out string reason)) throw new Exception(reason);
        for (int i = 1; i <= 4; i++)
        {
            Set("RemainingSeconds", 0f); Call("Update"); Call("LateUpdate");
            if (i < 4 && !stage.TryContinue(stage.RunId, stage.PhaseId, shop.SessionId, out reason)) throw new Exception(reason);
        }
    }
    private static void Boss()
    {
        ToFourthShop();
        if (!stage.TryContinue(stage.RunId, stage.PhaseId, shop.SessionId, out string reason)) throw new Exception(reason);
    }
    public static async void Run()
    {
        if (!Application.isPlaying || Result == "Running") return;
        Result = "Running"; rows.Clear();
        stage = Object.FindAnyObjectByType<StageManager>(); shop = Object.FindAnyObjectByType<ShopManager>(); spawner = Object.FindAnyObjectByType<EnemySpawner>();
        var weapon = shop.Health.GetComponent<PlayerAutoWeapon>();
        bool background = Application.runInBackground; Application.runInBackground = true;
        try
        {
            Boss();
            Check(stage.StageNumber == 5 && stage.RemainingSeconds == 60 && spawner.ActiveCount == 1 && !spawner.TrySpawn(), "stage four shop enters one-Boss sixty-second stage without normal spawning");
            var boss = stage.CurrentBoss;
            var data = new UnityEditor.SerializedObject(boss.GetComponent<EnemyChase>()); data.FindProperty("moveSpeed").floatValue = 0; data.ApplyModifiedPropertiesWithoutUndo();
            boss.GetComponent<Rigidbody2D>().position = new Vector2(3, 0); boss.transform.position = new Vector2(3, 0); Physics2D.SyncTransforms();
            await Task.Delay(1600);
            Check(boss.CurrentHealth < 20, "PHYSICS automatic weapon targets and damages real Boss through sensor");
            for(int i=0;i<5;i++) shop.Buffs.TryAddBuff("damage",out _);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while(stage.State==RunStageState.Combat && clock.Elapsed.TotalSeconds<8) await Task.Delay(20);
            Check(stage.State==RunStageState.Shop && stage.StageNumber==5 && shop.Wallet.Balance==30, "PHYSICS Boss kill -> deferred thirty Gold -> fifth-stage shop");
            Check(GameObject.Find("GoldText").GetComponent<UnityEngine.UI.Text>().text=="Gold 30", "Boss credit updates HUD");
            string run=stage.RunId, phase=stage.PhaseId, session=shop.SessionId;
            Check(stage.TryContinue(run,phase,session,out _) && stage.StageNumber==6 && shop.Wallet.Balance==30 && weapon.Damage==6, "sixth stage preserves Buff and Gold");
            Check(!stage.TryContinue(run,phase,session,out _), "old Boss shop continue identity rejected");
            Boss(); weapon.enabled=false;
            stage.CurrentBoss.GetComponent<EnemyChase>().enabled=false;
            stage.CurrentBoss.GetComponentInChildren<EnemyContactDamage>().enabled=false;
            rows.Add("FIXTURE timeout isolates player contact and shooting while actual sixty-second timer and living Boss remain active.");
            clock.Restart();
            while(stage.State==RunStageState.Combat && clock.Elapsed.TotalSeconds<66) await Task.Delay(20);
            rows.Add("MEASUREMENT actual timeout wall seconds="+clock.Elapsed.TotalSeconds.ToString("F3"));
            Check(stage.State==RunStageState.Failed && shop.Wallet.Balance==0 && spawner.ActiveCount==0, "REAL TIME sixty-second live Boss timeout fails without credit");
            Boss(); weapon.enabled=false; var old=stage.CurrentBoss;
            Set("RemainingSeconds",0f); old.TakeDamage(100); Call("LateUpdate");
            Check(stage.State==RunStageState.Failed && shop.Wallet.Balance==0, "zero-time kill rejected and unrewarded");
            Boss(); weapon.enabled=false; stage.CurrentBoss.TakeDamage(100); shop.Health.TakeDamage(100); Call("LateUpdate");
            Check(stage.State==RunStageState.Failed && shop.Wallet.Balance==0, "same-frame player death wins over Boss death without credit");
            Boss(); weapon.enabled=false; old=stage.CurrentBoss; stage.TryStartNewRun(stage.RunId,out _); old.TakeDamage(100); Call("LateUpdate");
            Check(stage.StageNumber==1 && shop.Wallet.Balance==0 && shop.Health.CurrentHealth==10, "restart retires Boss and invalidates old damage/reward");
            Boss(); weapon.enabled=false; Object.Destroy(stage.CurrentBoss.gameObject); await Task.Delay(100);
            Check(stage.State==RunStageState.Failed && shop.Wallet.Balance==0, "external Boss destruction fails safely");
            var field=typeof(StageManager).GetField("stages",BindingFlags.NonPublic|BindingFlags.Instance);var original=(StageConfig[])field.GetValue(stage);var copies=(StageConfig[])original.Clone();
            foreach(int index in new[]{9,14}){copies[index]=Object.Instantiate(original[index]);var settings=new UnityEditor.SerializedObject(copies[index]);settings.FindProperty("bossPrefab").objectReferenceValue=null;settings.ApplyModifiedPropertiesWithoutUndo();}
            try{field.SetValue(stage,copies);Check(!stage.CanStartStage(10,out _,out _)&&!stage.CanStartStage(15,out _,out _), "missing tenth/fifteenth configuration fixtures stay blocked");}
            finally{field.SetValue(stage,original);Object.DestroyImmediate(copies[9]);Object.DestroyImmediate(copies[14]);}
        }
        catch(Exception exception){ rows.Add("FAIL "+exception); }
        finally
        {
            stage.TryStartNewRun(stage.RunId,out _); stage.enabled=false; stage.enabled=true;
            Application.runInBackground=background;
            Result=string.Join("\n",rows); System.IO.File.WriteAllText("Reports/Task006C_BossResults.txt",Result);
        }
    }
}

