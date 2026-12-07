using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using WeaponLab;
using Object = UnityEngine.Object;

public static class Task007IRVerification
{
    public static string Result = "Not run";
    private static StageManager stage;
    private static ShopManager shop;
    private static SceneShop world;
    private static EnemySpawner spawner;
    private static PlayerHealth health;
    private static BuffRuntime runtime;
    private static PlayerAutoWeapon weapon;
    private static RunLoot loot;
    private static Keyboard keyboard;
    private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly List<string> rows = new List<string>();
    private static object Field(object owner,string key) => owner.GetType().GetField(key,Private).GetValue(owner);
    private static void Set(object owner,string key,object value) => owner.GetType().GetField(key,Private).SetValue(owner,value);
    private static void Check(bool ok,string message) => rows.Add((ok?"PASS ":"FAIL ")+message+" @ frame="+Time.frameCount+" t="+Time.timeAsDouble.ToString("F3"));
    private static void Call(string method) => typeof(StageManager).GetMethod(method,Private).Invoke(stage,null);
    private static void Zero(string property) => typeof(StageManager).GetProperty(property).GetSetMethod(true).Invoke(stage,new object[]{0f});
    private static void Isolate() { spawner.enabled=false;weapon.enabled=false;weapon.ClearProjectiles(); }
    private static void EndCombat()
    {
        Zero("RemainingSeconds");Call("Update");Call("LateUpdate");
    }
    private static void OpenShop()
    {
        if(stage.State==RunStageState.Combat)EndCombat();
        if(stage.State!=RunStageState.Loot)throw new Exception("Expected Loot before shop");
        Zero("LootRemainingSeconds");Call("LateUpdate");
        if(stage.State!=RunStageState.Shop)throw new Exception("Expected managed shop");
    }
    private static async Task Walk(Vector2 goal)
    {
        health.GetComponent<PlayerMovement>().enabled=true;
        float began=Time.realtimeSinceStartup;
        while(Vector2.Distance(health.GetComponent<Rigidbody2D>().position,goal)>.14f&&Time.realtimeSinceStartup-began<5)
        {
            Vector2 delta=goal-health.GetComponent<Rigidbody2D>().position;
            var keys=new List<Key>();
            if(Mathf.Abs(delta.x)>.1f)keys.Add(delta.x>0?Key.D:Key.A);
            if(Mathf.Abs(delta.y)>.1f)keys.Add(delta.y>0?Key.W:Key.S);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys.ToArray()));
            await Task.Delay(20);
        }
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Task.Delay(50);
    }
    private static async Task Focus(int index)
    {
        Vector2 goal=(Vector2)world.targets[index].position+(index==8?Vector2.left*1.1f:Vector2.down*.95f);
        Vector2 here=health.GetComponent<Rigidbody2D>().position;
        await Walk(new Vector2(here.x,-2.7f));await Walk(new Vector2(goal.x,-2.7f));await Walk(goal);
        if(world.Focus!=index)throw new Exception("Focus mismatch expected="+index+" actual="+world.Focus);
    }
    private static async Task PressF()
    {
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F));await Task.Delay(55);
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Task.Delay(80);
    }
    private static async Task Purchase(string id,ShopKind kind)
    {
        var offers=shop.GetOffers(kind);
        var offer=offers.Single(o=>o.BuffId==id);
        int index=offers.ToList().IndexOf(offer)+(kind==ShopKind.Blood?3:0);
        int rank=shop.Buffs.Level(id);
        await Focus(index);await PressF();
        Check(offer.Sold&&shop.Buffs.Level(id)==rank+1,"actual WASD/F purchase "+id+" rank="+shop.Buffs.Level(id));
        if(!offer.Sold)throw new Exception("Purchase failed "+id);
    }
    private static async Task ContinueF()
    {
        int previous=stage.StageNumber;string old=stage.PhaseId;
        await Focus(8);await PressF();Isolate();
        Check(stage.State==RunStageState.Combat&&stage.StageNumber==previous+1&&stage.PhaseId!=old,"formal F exit TryContinue enters stage"+stage.StageNumber);
        if(stage.StageNumber!=previous+1)throw new Exception("Continue failed");
    }
    private static object CreditToken(Action action,int depth=0)
    {
        if(action==null||action.Target==null||depth>4)return null;
        foreach(var field in action.Target.GetType().GetFields(Private|BindingFlags.Public))
        {
            object value=field.GetValue(action.Target);
            if(value!=null&&value.GetType().Name=="DeathCredit")return value;
            if(value is Action nested){object found=CreditToken(nested,depth+1);if(found!=null)return found;}
        }
        return null;
    }
    private static void ReplayRecycler(object credit)
    {
        typeof(BuffRuntime).GetMethod("OnLegalKill",Private).Invoke(runtime,new[]{credit});
    }
    public static async void Run()
    {
        if(!Application.isPlaying||Result=="Running")return;
        Result="Running";rows.Clear();
        stage=Object.FindFirstObjectByType<StageManager>();shop=Object.FindFirstObjectByType<ShopManager>();
        world=Object.FindFirstObjectByType<SceneShop>();spawner=Object.FindFirstObjectByType<EnemySpawner>();health=shop.Health;
        runtime=health.GetComponent<BuffRuntime>();weapon=health.GetComponent<PlayerAutoWeapon>();loot=Object.FindFirstObjectByType<RunLoot>();
        var items=(ShopItemDefinition[])Field(shop,"items");bool background=Application.runInBackground;var originalKeyboard=Keyboard.current;
        keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();Application.runInBackground=true;
        UnityEditor.EditorWindow.GetWindow(typeof(UnityEditor.EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        int frame=Time.frameCount;double clock=Time.timeAsDouble,realtime=Time.realtimeSinceStartupAsDouble;
        Action healthObserver=null;
        try
        {
            Set(shop,"items",items.Where(i=>new[]{"field-maintenance","bounty-subsidy","servo-boost","combat-recycler","heavy-core","backup-battery"}.Contains(i.Buff.Id)).ToArray());
            if(!stage.TryStartNewRun(stage.RunId,out string reason))throw new Exception(reason);
            Isolate();shop.Wallet.Add(200);OpenShop();
            await Purchase("field-maintenance",ShopKind.Gold);await Purchase("bounty-subsidy",ShopKind.Gold);
            await Purchase("combat-recycler",ShopKind.Blood);
            await Focus(6);await PressF();
            await Purchase("field-maintenance",ShopKind.Gold);await Purchase("bounty-subsidy",ShopKind.Gold);
            Check(health.CurrentHealth==7&&shop.Wallet.Balance==96,"formal purchases leave HP7/10 and Gold96; maintenance2 bounty2 recycler1");
            bool initializedUnderLock=false;
            healthObserver=()=>{if((bool)Field(stage,"initializingBuffs")&&(bool)Field(stage,"changing"))initializedUnderLock=true;};
            health.Changed+=healthObserver;
            await ContinueF();
            health.Changed-=healthObserver;healthObserver=null;
            Check(initializedUnderLock&&health.CurrentHealth==9&&(string)Field(runtime,"begunPhase")==stage.PhaseId,"stage2 initialization accepts changing lock, records identity and heals exactly2");
            Call("Notify");Call("Notify");runtime.BeginCombat(stage.RunId,stage.PhaseId);
            Check(health.CurrentHealth==9,"same-phase notifications and repeated initialization do not heal again");
            int gold=shop.Wallet.Balance;EndCombat();
            Check(stage.State==RunStageState.Loot&&loot.GoldDropped==6,"official stage2 completion emits one ground subsidy6");
            Call("LateUpdate");Call("Notify");
            Check(loot.GoldDropped==6,"duplicate completion polling/notification does not repeat subsidy");
            Vector2 current=health.GetComponent<Rigidbody2D>().position;
            await Walk(current+Vector2.right*.9f);await Task.Delay(120);
            Check(shop.Wallet.Balance==gold+6&&loot.GoldCollected==6&&loot.GoldDiscarded==0,"real movement/Trigger picks subsidy; dropped6 collected6 discarded0");
            OpenShop();await ContinueF();OpenShop();await ContinueF();OpenShop();
            await Purchase("heavy-core",ShopKind.Blood);await Purchase("combat-recycler",ShopKind.Blood);
            Check(health.MaxHealth==8&&health.CurrentHealth==5,"formal stage4 blood purchases prepare HP5/8 for Boss test");
            await ContinueF();
            Check(stage.StageNumber==5&&health.CurrentHealth==7,"formal stage5 entry maintenance heals2 to7/8");
            var boss=stage.CurrentBoss;var body=health.GetComponent<Rigidbody2D>();
            var bossBody=boss.GetComponent<Rigidbody2D>();bossBody.position=body.position+Vector2.right*3;
            bossBody.transform.position=bossBody.position;bossBody.linearVelocity=Vector2.zero;
            Set(boss.GetComponent<EnemyChase>(),"moveSpeed",0f);Set(boss.GetComponent<BossAttack>(),"timer",100f);
            boss.GetComponentInChildren<EnemyContactDamage>().enabled=false;Physics2D.SyncTransforms();
            boss.TakeDamage(boss.CurrentHealth-1);Set(runtime,"killProgress",13);
            Action retained=null;object token=null;int healEvents=0;bool settledLocked=false;bool preclaimRejected=false;
            boss.Died+=source=>
            {
                retained=(Action)Field(stage,"bossCredit");token=CreditToken(retained);
                if(token!=null){ReplayRecycler(token);preclaimRejected=runtime.KillProgress==13&&health.CurrentHealth==7;}
            };
            healthObserver=()=>
            {
                if((bool)Field(stage,"settlingReward")&&health.CurrentHealth==8)
                {
                    healEvents++;
                    settledLocked=(bool)Field(stage,"changing")&&!runtime.CanFight(stage.RunId,stage.PhaseId);
                    if(token!=null)ReplayRecycler(token);
                }
            };
            health.Changed+=healthObserver;weapon.enabled=true;
            float start=Time.realtimeSinceStartup;
            while(stage.State==RunStageState.Combat&&Time.realtimeSinceStartup-start<2)await Task.Delay(15);
            health.Changed-=healthObserver;healthObserver=null;weapon.enabled=false;
            Check(stage.State==RunStageState.Loot&&boss==null,"actual automatic weapon projectile collision kills low-HP Boss and enters Loot");
            Check(preclaimRejected&&token!=null,"credit cannot be claimed before verified settlement window");
            Check(settledLocked&&healEvents==1&&health.CurrentHealth==8&&runtime.KillProgress==0&&loot.Kills==1,"Boss changing-lock settlement counts one kill and heals once; damage authorization stays false");
            long dropped=loot.GoldDropped;retained?.Invoke();if(token!=null){ReplayRecycler(token);ReplayRecycler(token);}
            Check(health.CurrentHealth==8&&runtime.KillProgress==0&&healEvents==1&&loot.GoldDropped==dropped,"duplicate credit and reentrant claim cannot double count/heal/drop");
            string oldRun=stage.RunId,oldPhase=stage.PhaseId;Set(runtime,"killProgress",7);
            if(!stage.TryStartNewRun(stage.RunId,out reason))throw new Exception(reason);Isolate();
            retained?.Invoke();if(token!=null)ReplayRecycler(token);runtime.BeginCombat(oldRun,oldPhase);runtime.CompletedStage(oldRun,oldPhase);
            Check(stage.RunId!=oldRun&&runtime.KillProgress==0&&health.CurrentHealth==10&&shop.Wallet.Balance==0&&loot.GoldDropped==0,"new run clears progress and rejects old credit/initialization/completion identities");
            Check(Time.frameCount>frame+100&&Time.timeAsDouble>clock+1,"LIVE frames="+(Time.frameCount-frame)+" scaledSeconds="+(Time.timeAsDouble-clock).ToString("F3")+" realSeconds="+(Time.realtimeSinceStartupAsDouble-realtime).ToString("F3"));
        }
        catch(Exception exception){rows.Add("FAIL "+exception);}
        finally
        {
            if(healthObserver!=null)health.Changed-=healthObserver;
            Set(shop,"items",items);stage.ReturnToMenu(stage.RunId,out _);spawner.enabled=true;
            InputSystem.RemoveDevice(keyboard);originalKeyboard?.MakeCurrent();Application.runInBackground=background;
            Result=string.Join("\n",rows);File.WriteAllText("Reports/Task007I-R/KeyChecks.txt",Result);
        }
    }
}
