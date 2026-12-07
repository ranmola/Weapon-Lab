using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using WeaponLab;
using Object = UnityEngine.Object;

public static class Task006DVerification
{
    public static string Result = "Not run";
    private static StageManager stage;
    private static ShopManager shop;
    private static EnemySpawner spawn;
    private static readonly List<string> rows = new List<string>();
    private static BindingFlags Flags => BindingFlags.Instance | BindingFlags.NonPublic;
    private static void Check(bool ok,string text) => rows.Add((ok?"PASS ":"FAIL ")+text);
    private static void Call(string name) => typeof(StageManager).GetMethod(name,Flags).Invoke(stage,null);
    private static void Finish() { typeof(StageManager).GetProperty("RemainingSeconds").GetSetMethod(true).Invoke(stage,new object[]{0f}); Call("Update");Call("LateUpdate"); }
    private static void NewRun() { if(!stage.TryStartNewRun(stage.RunId,out string reason))throw new Exception(reason); }
    private static void Continue() { if(!stage.TryContinue(stage.RunId,stage.PhaseId,shop.SessionId,out string reason))throw new Exception(reason); }
    private static void ToBoss(int number)
    {
        NewRun();
        while(stage.StageNumber<number)
        {
            if(stage.CurrentBoss!=null) {stage.CurrentBoss.TakeDamage(10000);Call("LateUpdate");}
            else Finish();
            Continue();
        }
        shop.Health.GetComponent<PlayerAutoWeapon>().enabled=false;
    }
    private static void Click(GameObject go)
    {
        var data=new PointerEventData(EventSystem.current);
        ExecuteEvents.Execute(go,data,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(go,data,ExecuteEvents.pointerClickHandler);
    }
    public static async void NaturalRun()
    {
        stage=Object.FindAnyObjectByType<StageManager>();shop=Object.FindAnyObjectByType<ShopManager>();spawn=Object.FindAnyObjectByType<EnemySpawner>();
        var log=new List<string>();bool background=Application.runInBackground;Application.runInBackground=true;
        var clock=System.Diagnostics.Stopwatch.StartNew();
        try
        {
            NewRun();int previous=0;
            while(stage.State!=RunStageState.Failed&&stage.State!=RunStageState.Victory&&clock.Elapsed.TotalSeconds<900)
            {
                if(stage.StageNumber!=previous){previous=stage.StageNumber;log.Add("ENTER "+previous+" elapsed="+clock.Elapsed.TotalSeconds.ToString("F2")+" HP="+shop.Health.CurrentHealth+" Gold="+shop.Wallet.Balance);}
                if(stage.State==RunStageState.Shop)
                {
                    var ui=Object.FindAnyObjectByType<ShopUI>();var button=(UnityEngine.UI.Button)new SerializedObject(ui).FindProperty("continueButton").objectReferenceValue;
                    Click(button.gameObject);
                }
                await Task.Delay(20);
            }
            log.Add("RESULT state="+stage.State+" stage="+stage.StageNumber+" elapsed="+clock.Elapsed.TotalSeconds.ToString("F3")+" HP="+shop.Health.CurrentHealth+" Gold="+shop.Wallet.Balance);
            log.Add("POLICY actual 30/60 configurations, default shooting/spawning/contact, stationary player, UI continue without purchases. No time skipping, healing, bonus Gold or Buff grants.");
        }
        catch(Exception exception){log.Add("ERROR "+exception);}
        finally{System.IO.File.WriteAllText("Reports/Task006D_NaturalAttempt.txt",string.Join("\n",log));NewRun();stage.enabled=false;stage.enabled=true;Application.runInBackground=background;}
    }
    public static async void Run()
    {
        if(!Application.isPlaying||Result=="Running")return;
        Result="Running";rows.Clear();stage=Object.FindAnyObjectByType<StageManager>();shop=Object.FindAnyObjectByType<ShopManager>();spawn=Object.FindAnyObjectByType<EnemySpawner>();
        bool background=Application.runInBackground;Application.runInBackground=true;
        try
        {
            NewRun();shop.Health.TryReduceMaxHealth(2);for(int i=0;i<5;i++)shop.Buffs.TryAddBuff("damage",out _);shop.Buffs.TryAddBuff("scatter",out _);
            var weapon=shop.Health.GetComponent<PlayerAutoWeapon>();
            for(int number=1;number<=15;number++)
            {
                rows.Add("ENTER "+number+" phase="+stage.PhaseId+" Gold="+shop.Wallet.Balance+" HP="+shop.Health.CurrentHealth+"/"+shop.Health.MaxHealth);
                if(number%5==0)
                {
                    var boss=stage.CurrentBoss;var data=new SerializedObject(boss.GetComponent<EnemyChase>());data.FindProperty("moveSpeed").floatValue=0;data.ApplyModifiedPropertiesWithoutUndo();
                    boss.GetComponent<Rigidbody2D>().position=new Vector2(3,0);boss.transform.position=new Vector2(3,0);Physics2D.SyncTransforms();
                    Check(spawn.ActiveCount==1&&spawn.SpawnBoss()==null,"single Boss "+number);
                    int initial=boss.CurrentHealth;var hitWait=System.Diagnostics.Stopwatch.StartNew();while(boss!=null&&boss.CurrentHealth==initial&&hitWait.Elapsed.TotalSeconds<2)await Task.Delay(20);Check(boss==null||boss.CurrentHealth<initial,"PHYSICS auto shots damage Boss "+number);
                    var clock=System.Diagnostics.Stopwatch.StartNew();while(stage.State==RunStageState.Combat&&clock.Elapsed.TotalSeconds<10)await Task.Delay(20);
                    Check(shop.Wallet.Balance==30*(number/5),"exact cumulative Boss credits at "+number);
                }
                else Finish();
                Check(stage.StageNumber==number&&shop.Health.MaxHealth==8&&weapon.Damage==6,"number and run growth preserved at "+number);
                if(number<15) {Check(stage.State==RunStageState.Shop,"shop at "+number);Continue();}
            }
            Check(stage.State==RunStageState.Victory&&!shop.IsOpen&&Time.timeScale==0&&!weapon.enabled&&!spawn.enabled,"final Victory has no shop and stops battle");
            Check(!stage.CanStartStage(16,out _,out _)&&!stage.TryContinue(stage.RunId,stage.PhaseId,shop.SessionId,out _),"sixteenth and terminal continue rejected");
            string oldRun=stage.RunId;Click(GameObject.Find("StageActionButton"));Check(stage.StageNumber==1&&shop.Health.CurrentHealth==10&&shop.Wallet.Balance==0&&weapon.Damage==1&&!stage.TryStartNewRun(oldRun,out _),"UI Victory restart and stale run rejection");
            ToBoss(15);stage.CurrentBoss.GetComponent<EnemyChase>().enabled=false;stage.CurrentBoss.GetComponentInChildren<EnemyContactDamage>().enabled=false;
            var timer=System.Diagnostics.Stopwatch.StartNew();while(stage.State==RunStageState.Combat&&timer.Elapsed.TotalSeconds<66)await Task.Delay(20);
            rows.Add("REAL TIME final Boss timeout seconds="+timer.Elapsed.TotalSeconds.ToString("F3"));
            Check(stage.State==RunStageState.Failed&&shop.Wallet.Balance==60,"final Boss alive timeout fails without final credit");
            Click(GameObject.Find("StageActionButton"));Check(stage.StageNumber==1&&shop.Health.CurrentHealth==10&&shop.Wallet.Balance==0,"UI failure restart");
            ToBoss(15);typeof(StageManager).GetProperty("RemainingSeconds").GetSetMethod(true).Invoke(stage,new object[]{0f});stage.CurrentBoss.TakeDamage(1000);Call("LateUpdate");Check(stage.State==RunStageState.Failed&&shop.Wallet.Balance==60,"deadline zero rejects final kill");
            ToBoss(15);stage.CurrentBoss.TakeDamage(1000);shop.Health.TakeDamage(1000);Call("LateUpdate");Check(stage.State==RunStageState.Failed&&shop.Wallet.Balance==60,"same-frame player death wins");
            ToBoss(15);int notices=0;Action throwing=()=>{throw new Exception("Expected006DObserver");};Action following=()=>notices++;
            shop.Wallet.Changed+=throwing;shop.Wallet.Changed+=following;stage.CurrentBoss.TakeDamage(1000);Call("LateUpdate");shop.Wallet.Changed-=throwing;shop.Wallet.Changed-=following;
            Check(notices==1&&shop.Wallet.Balance==90&&stage.State==RunStageState.Victory,"isolated throwing observer retains HUD/credit/victory");
            ToBoss(15);string run=stage.RunId;bool queued=false;Action restart=()=>{if(shop.Wallet.Balance==90)queued=stage.TryStartNewRun(run,out _);};shop.Wallet.Changed+=restart;stage.CurrentBoss.TakeDamage(1000);Call("LateUpdate");shop.Wallet.Changed-=restart;Check(queued&&stage.StageNumber==1&&shop.Wallet.Balance==0&&stage.State==RunStageState.Combat,"reward notification restart safely deferred");
            ToBoss(15);Action disable=()=>{if(shop.Wallet.Balance==90)stage.enabled=false;};shop.Wallet.Changed+=disable;stage.CurrentBoss.TakeDamage(1000);Call("LateUpdate");shop.Wallet.Changed-=disable;Check(!stage.HasControl&&Time.timeScale==1,"notification disable releases control safely");stage.enabled=true;
            ToBoss(5);var obstruction=new GameObject("SpawnBlockFixture");var box=obstruction.AddComponent<BoxCollider2D>();box.size=new Vector2(100,100);NewRun();
            while(stage.StageNumber<4){Finish();Continue();}Finish();Physics2D.SyncTransforms();bool next=stage.TryContinue(stage.RunId,stage.PhaseId,shop.SessionId,out _);Check(!next&&stage.State==RunStageState.Failed,"occupied Boss arena fails safely");Object.DestroyImmediate(obstruction);ToBoss(5);Check(stage.CurrentBoss!=null,"obstruction removal permits Boss retry");
        }
        catch(Exception exception){rows.Add("FAIL "+exception);}
        finally{if(!stage.enabled)stage.enabled=true;NewRun();stage.enabled=false;stage.enabled=true;Application.runInBackground=background;Result=string.Join("\n",rows);System.IO.File.WriteAllText("Reports/Task006D_Technical.txt",Result);}
    }
}


