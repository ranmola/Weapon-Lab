using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.EventSystems;
using WeaponLab;
using Object = UnityEngine.Object;

public sealed class Task007IRecorder : MonoBehaviour
{
    public bool Recording = true;
    public string Segment = "Shop";
    public readonly List<string> Frames = new List<string>();
    private IEnumerator Start()
    {
        int index = 0;
        while (Recording)
        {
            yield return new WaitForEndOfFrame();
            var source = ScreenCapture.CaptureScreenshotAsTexture();
            var target = RenderTexture.GetTemporary(960,540);
            Graphics.Blit(source,target);
            var previous = RenderTexture.active; RenderTexture.active = target;
            var image = new Texture2D(960,540,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,960,540),0,0); image.Apply(); RenderTexture.active = previous;
            string path = "Captures/Task007I/Frames/" + (index++).ToString("D4") + "_" + Segment + ".jpg";
            File.WriteAllBytes(path,image.EncodeToJPG(82));
            Frames.Add(path+","+Time.frameCount+","+Time.timeAsDouble.ToString("F6")+","+Time.realtimeSinceStartupAsDouble.ToString("F6"));
            Destroy(source); Destroy(image); RenderTexture.ReleaseTemporary(target);
            yield return new WaitForSecondsRealtime(.115f);
        }
    }
}

public static class Task007IVerification
{
    public static string Result = "Not run";
    private static StageManager stage;
    private static ShopManager shop;
    private static SceneShop world;
    private static EnemySpawner spawner;
    private static PlayerHealth health;
    private static PlayerAutoWeapon weapon;
    private static BuffRuntime runtime;
    private static RunLoot loot;
    private static Keyboard keyboard;
    private static Task007IRecorder recorder;
    private static List<string> rows = new List<string>();
    private static BindingFlags Flags = BindingFlags.Instance|BindingFlags.NonPublic;
    private static object Field(object obj,string name) => obj.GetType().GetField(name,Flags).GetValue(obj);
    private static void Set(object obj,string name,object value) => obj.GetType().GetField(name,Flags).SetValue(obj,value);
    private static void Call(string method) => typeof(StageManager).GetMethod(method,Flags).Invoke(stage,null);
    private static void Check(bool ok,string name) => rows.Add((ok?"PASS ":"FAIL ")+name+" @ f="+Time.frameCount+" t="+Time.timeAsDouble.ToString("F3"));
    private static void Zero(string name) => typeof(StageManager).GetProperty(name).GetSetMethod(true).Invoke(stage,new object[]{0f});
    private static void Place(Rigidbody2D body,Vector2 position)
    {
        body.position = position; body.transform.position = position; body.linearVelocity = Vector2.zero;
        Physics2D.SyncTransforms();
    }
    private static void Add(string id,int count=1)
    {
        for(int i=0;i<count;i++) if(!shop.Buffs.TryAddBuff(id,out string reason)) throw new Exception(id+" "+reason);
    }
    private static void NewRun()
    {
        if(!stage.TryStartNewRun(stage.RunId,out string reason)) throw new Exception(reason);
        Isolate(); Place(health.GetComponent<Rigidbody2D>(),Vector2.zero);
        Camera.main.GetComponent<ArenaCameraFollow>().SnapToPlayer();
    }
    private static void Isolate()
    {
        spawner.enabled=false; weapon.enabled=false; health.GetComponent<PlayerMovement>().enabled=false;
        weapon.ClearProjectiles();
    }
    private static void Enter(int number)
    {
        typeof(StageManager).GetMethod("EnterTransition",Flags).Invoke(stage,new object[]{false});
        var configs=(StageConfig[])Field(stage,"stages");
        typeof(StageManager).GetMethod("BeginBattle",Flags).Invoke(stage,new object[]{configs.Single(c=>c.Number==number)});
        Call("Notify"); Isolate();
        if(stage.CurrentBoss!=null)
        {
            stage.CurrentBoss.GetComponentInChildren<EnemyContactDamage>().enabled=false;
            Set(stage.CurrentBoss.GetComponent<EnemyChase>(),"moveSpeed",0f);
            Set(stage.CurrentBoss.GetComponent<BossAttack>(),"timer",100f);
        }
    }
    private static EnemyHealth Spawn(string prefab,Vector2 position,int hp=100)
    {
        var template=(EnemyChase)Field(spawner,prefab);
        var before=spawner.GetComponentsInChildren<EnemyChase>();
        if(!(bool)typeof(EnemySpawner).GetMethod("SpawnPrefab",Flags).Invoke(spawner,new object[]{template})) throw new Exception("Spawn failed "+prefab);
        var enemy=spawner.GetComponentsInChildren<EnemyChase>().Except(before).Single();
        Set(enemy,"moveSpeed",0f);
        enemy.GetComponentInChildren<EnemyContactDamage>().enabled=false;
        Place(enemy.GetComponent<Rigidbody2D>(),position);
        var target=enemy.GetComponent<EnemyHealth>(); target.InitializeHealth(hp);
        return target;
    }
    private static async Task Wait(Func<bool> condition,float seconds)
    {
        float began=Time.realtimeSinceStartup;
        while(!condition()&&Time.realtimeSinceStartup-began<seconds) await Task.Delay(15);
    }
    private static async Task Walk(Vector2 goal)
    {
        health.GetComponent<PlayerMovement>().enabled=true;
        float began=Time.realtimeSinceStartup;
        while(Vector2.Distance(health.GetComponent<Rigidbody2D>().position,goal)>.14f&&Time.realtimeSinceStartup-began<5)
        {
            var delta=goal-health.GetComponent<Rigidbody2D>().position;
            var keys=new List<Key>();
            if(Mathf.Abs(delta.x)>.1f) keys.Add(delta.x>0?Key.D:Key.A);
            if(Mathf.Abs(delta.y)>.1f) keys.Add(delta.y>0?Key.W:Key.S);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys.ToArray()));
            await Task.Delay(20);
        }
        InputSystem.QueueStateEvent(keyboard,new KeyboardState()); await Task.Delay(50);
    }
    private static async Task Focus(int index)
    {
        Vector2 goal=(Vector2)world.targets[index].position+Vector2.down*.95f;
        var here=health.GetComponent<Rigidbody2D>().position;
        await Walk(new Vector2(here.x,-2.7f)); await Walk(new Vector2(goal.x,-2.7f)); await Walk(goal);
    }
    private static async Task PressF()
    {
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F)); await Task.Delay(60);
        InputSystem.QueueStateEvent(keyboard,new KeyboardState()); await Task.Delay(100);
    }
    private static void Click(GameObject target)
    {
        var pointer=new PointerEventData(EventSystem.current);
        ExecuteEvents.Execute(target,pointer,ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(target,pointer,ExecuteEvents.pointerClickHandler);
    }
    private static async Task Capture(string name)
    {
        ScreenCapture.CaptureScreenshot("Captures/Task007I/"+name+".png"); await Task.Delay(120);
    }
    private static async Task Group(string name,Func<Task> action)
    {
        recorder.Segment=name;
        rows.Add("GROUP "+name);
        try { await action(); }
        catch(Exception exception) { rows.Add("FAIL "+name+" "+exception); }
    }
    private static void FinishToShop()
    {
        Zero("RemainingSeconds"); Call("Update"); Call("LateUpdate");
        Zero("LootRemainingSeconds"); Call("LateUpdate");
    }
    private static Projectile FireAt(EnemyHealth target,BuffShot shot)
    {
        var template=(Projectile)Field(weapon,"projectilePrefab");
        var projectile=Object.Instantiate(template,health.GetComponent<Rigidbody2D>().position,Quaternion.identity);
        projectile.Launch(target.GetComponent<Rigidbody2D>().position-health.GetComponent<Rigidbody2D>().position,health.transform,shot.baseDamage,0,0,2,0,shot);
        return projectile;
    }
    public static async void Run()
    {
        if(!Application.isPlaying||Result=="Running") return;
        Result="Running"; rows.Clear();
        stage=Object.FindFirstObjectByType<StageManager>();shop=Object.FindFirstObjectByType<ShopManager>();world=Object.FindFirstObjectByType<SceneShop>();
        spawner=Object.FindFirstObjectByType<EnemySpawner>();health=shop.Health;weapon=health.GetComponent<PlayerAutoWeapon>();runtime=health.GetComponent<BuffRuntime>();loot=Object.FindFirstObjectByType<RunLoot>();
        var items=(ShopItemDefinition[])Field(shop,"items");
        bool background=Application.runInBackground;var oldKeyboard=Keyboard.current;var random=UnityEngine.Random.state;
        Application.runInBackground=true;keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();
        Directory.CreateDirectory("Captures/Task007I/Frames");recorder=new GameObject("007I controlled recorder").AddComponent<Task007IRecorder>();
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        int initialFrame=Time.frameCount;double began=Time.realtimeSinceStartupAsDouble, scaled=Time.timeAsDouble;
        try
        {
            await Group("Shop",async()=>
            {
                NewRun();
                var selected=items.Where(i=>new[]{"servo-boost","magnetic-pickup","weakpoint-amplifier","retaliation-capacitor","heavy-core","backup-battery"}.Contains(i.Buff.Id)).ToArray();
                Set(shop,"items",selected); shop.Wallet.Add(100); FinishToShop();
                Check(stage.State==RunStageState.Shop&&shop.GetOffers(ShopKind.Gold).All(o=>o.BuffId!="weakpoint-amplifier"),"real candidate generation excludes weakpoint without critical");
                var servo=shop.GetOffers(ShopKind.Gold).Single(o=>o.BuffId=="servo-boost");
                int slot=shop.GetOffers(ShopKind.Gold).ToList().IndexOf(servo);
                await Focus(slot);await PressF();
                Check(servo.Sold&&shop.Wallet.Balance==82&&Mathf.Abs(health.GetComponent<PlayerMovement>().EffectiveSpeed-5.4f)<.001f,"normal WASD/F buys servo for18 Gold and changes actual movement speed");
                var retaliation=shop.GetOffers(ShopKind.Blood).Single(o=>o.BuffId=="retaliation-capacitor");
                await Focus(3+shop.GetOffers(ShopKind.Blood).ToList().IndexOf(retaliation));await PressF();
                Check(retaliation.Sold&&health.CurrentHealth==7&&health.MaxHealth==10,"F buys retaliation for3 currentHP");
                var heavy=shop.GetOffers(ShopKind.Blood).Single(o=>o.BuffId=="heavy-core");
                var previous=weapon.EffectiveStats; int gold=shop.Wallet.Balance;
                Set(runtime,"killProgress",7);Set(runtime,"batterySpent",true);
                Set(shop,"commitProbe",new Action<string>(point=>{if(point=="AfterBuff")throw new InvalidOperationException("007I expected rollback probe");}));
                bool bought=shop.TryPurchase(shop.SessionId,heavy.Id,out string reason);Set(shop,"commitProbe",null);
                Check(!bought&&!heavy.Sold&&health.CurrentHealth==7&&health.MaxHealth==10&&health.SacrificedMaxHealth==0&&shop.Wallet.Balance==gold&&weapon.EffectiveStats.Equals(previous)&&runtime.KillProgress==7&&runtime.BatterySpent,"AfterBuff injected failure restores resources/ranks/stats/progress/battery and sold state");
                await Focus(3+shop.GetOffers(ShopKind.Blood).ToList().IndexOf(heavy));await PressF();
                Check(heavy.Sold&&health.MaxHealth==8&&health.CurrentHealth==7&&health.SacrificedMaxHealth==2&&weapon.Damage==3&&Mathf.Abs(weapon.AttackInterval-.75f)<.001f,"F buys heavy for2 maxHP with correct B3 and0.75 interval");
                Add("critical");string old=shop.GetOffers(ShopKind.Gold)[0].Id;
                await Focus(6);await PressF();
                Check(shop.TryGetRefreshState(ShopKind.Gold,out int count,out _,out _)&&count==1&&!shop.TryPurchase(shop.SessionId,old,out _),"real F refresh uses free quote and invalidates old offer");
                await Capture("Shop");
                stage.OpenSettings(stage.RunId,out string window);await Task.Delay(180);
                Check(!world.Interact()&&Time.timeScale==0,"settings blocks shop F and pauses movement");stage.CloseSettings(stage.RunId,window);
                Set(shop,"items",items);
            });
            await Group("IconPages",async()=>
            {
                foreach(var definition in Object.FindFirstObjectByType<ConceptHUD>().definitions)
                    if(shop.Buffs.Level(definition.Id)==0)Add(definition.Id);
                var hud=Object.FindFirstObjectByType<ConceptHUD>();
                await Task.Delay(180);Click(hud.ownedPager.transform.Find("Next").gameObject);await Task.Delay(80);
                Check(hud.ownedPageText.text=="2 / 8","29 owned buffs paginate in accepted HUD footprint");
                await Capture("HUDPage2");
                health.TakeDamage(1000);await Task.Delay(600);
                Click(hud.resultPager.transform.Find("Next").gameObject);await Task.Delay(80);
                Check(stage.State==RunStageState.Failed&&hud.resultPageText.text=="2 / 5","terminal snapshot exposes all29 buffs over five result pages");
                await Capture("ResultPage2");
            });
            await Group("MainCombo",async()=>
            {
                NewRun();Add("damage",1);Add("scatter");Add("penetration");Add("fragmentation-magazine",2);Add("ricochet-matrix",2);Add("explosive-rounds",2);
                var targets=new[]{Spawn("normalPrefab",new Vector2(2,0)),Spawn("normalPrefab",new Vector2(3.5f,0)),Spawn("elitePrefab",new Vector2(5,0)),Spawn("normalPrefab",new Vector2(6.5f,0))};
                Check(weapon.TryFire(),"official successful TryFire emits scatter volley");
                var main=Object.FindObjectsByType<Projectile>().Where(p=>!p.IsAuxiliary).ToArray();
                Check(main.Length==3&&main.Select(p=>p.ShotId).Distinct().Count()==1,"three main projectiles share one shot identity");
                foreach(var projectile in main){var payload=(BuffShot)Field(projectile,"shot");payload.stats.explosionChance=1;}
                await Task.Delay(1200);
                Check(runtime.MainHits>=4&&runtime.RicochetHops==2&&runtime.FragmentSpawns==2&&runtime.ExplosionCount==1,"real scatter/fragment/penetration/ricochet/explosion chain bounds hits="+runtime.MainHits+" hops="+runtime.RicochetHops+" fragments="+runtime.FragmentSpawns+" explosions="+runtime.ExplosionCount);
                Check(targets.All(t=>t.CurrentHealth<t.MaximumHealth),"real projectile flight reaches four distinct targets");await Capture("MainCombo");
            });
            await Group("ControlDot",async()=>
            {
                NewRun();Add("impact-rounds",3);Add("cryo-rounds",3);Add("corrosive-rounds",3);Enter(5);
                Place(health.GetComponent<Rigidbody2D>(),Vector2.zero);Place(stage.CurrentBoss.GetComponent<Rigidbody2D>(),new Vector2(-3,1));Camera.main.GetComponent<ArenaCameraFollow>().SnapToPlayer();
                var normal=Spawn("normalPrefab",new Vector2(3,0));var elite=Spawn("elitePrefab",new Vector2(2,3));var boss=stage.CurrentBoss;
                var targets=new[]{normal,elite,boss};
                foreach(var target in targets){var snapshot=runtime.CaptureShot(weapon.EffectiveStats);snapshot.stats.chillChance=snapshot.stats.corrosionChance=1;FireAt(target,snapshot);}
                await Wait(()=>targets.All(t=>t.GetComponent<EnemyBuffStatus>()!=null),1);
                Check(normal.GetComponent<EnemyBuffStatus>().SlowFraction==.3f&&elite.GetComponent<EnemyBuffStatus>().SlowFraction==.3f&&Mathf.Abs(boss.GetComponent<EnemyBuffStatus>().SlowFraction-.15f)<.0001f,"real main collisions apply normal/elite slow30% and Boss15%");
                var status=normal.GetComponent<EnemyBuffStatus>();float tick=(float)Field(status,"nextTick");
                status.Corrode(.5,3);Check((float)Field(status,"nextTick")==tick,"corrosion refresh preserves next tick instead of delaying forever");
                await Task.Delay(3300);
                Check(targets.All(t=>t.CurrentHealth<=t.MaximumHealth-2),"three real fractional corrosion schedules resolve actual HP after primary hit");
                await Capture("ControlBoss");var old=status;Enter(1);await Task.Delay(60);
                Check(old==null&&Object.FindObjectsByType<EnemyBuffStatus>().Length==0,"phase change revokes and removes old target controls and DOT");
            });
            await Group("Homing",async()=>
            {
                NewRun();Add("homing-module",2);var target=Spawn("normalPrefab",new Vector2(2,2));
                var template=(Projectile)Field(weapon,"projectilePrefab");var projectile=Object.Instantiate(template,Vector2.zero,Quaternion.identity);
                projectile.Launch(Vector2.right,health.transform,weapon.Damage,0,0,2,0,runtime.CaptureShot(weapon.EffectiveStats));
                await Task.Delay(120);Check(projectile!=null&&projectile.GetComponent<Rigidbody2D>().linearVelocity.y>0,"homing actually turns Rigidbody velocity toward off-axis target");
                await Wait(()=>target.CurrentHealth<target.MaximumHealth,2);Check(target.CurrentHealth<target.MaximumHealth,"guided main projectile physically reaches target");
            });
            await Group("LootGrowth",async()=>
            {
                NewRun();Add("lucky-chip",3);Check(Mathf.Abs(loot.HealthProbability-.11f)<.00001f,"lucky3 captures11% health-drop configuration");
                NewRun();Add("magnetic-pickup",3);health.TryReduceMaxHealth(2);
                float probability=(float)Field(loot,"healthProbability");Set(loot,"healthProbability",1f);
                var payload=(Action)typeof(RunLoot).GetMethod("CaptureDeath",Flags).Invoke(loot,new object[]{2,new Vector2(1.1f,0)});payload();Set(loot,"healthProbability",probability);
                await Walk(new Vector2(.5f,0));await Task.Delay(200);
                Check(shop.Wallet.Balance==2&&loot.HealthCollected==0&&Object.FindObjectsByType<GroundPickup>().Any(p=>p.Kind==PickupKind.Health),"actual WASD plus magnet/Trigger collects Gold while full-HP medkit remains");
                health.TakeDamage(1);await Wait(()=>loot.HealthCollected==1,1);
                Check(health.CurrentHealth==8&&health.MaxHealth==8&&health.SacrificedMaxHealth==2&&loot.HealthRestored==1,"real medkit attraction and Trigger heal preserve sacrificed maxHP");
                Add("field-maintenance",2);Add("bounty-subsidy",2);health.TrySpendCurrentHealth(2);Enter(1);
                Check(health.CurrentHealth==8,"new Combat identity maintenance heals2 without restoring max sacrifice");
                health.TrySpendCurrentHealth(1);typeof(BuffManager).GetMethod("BeginCombat",Flags).Invoke(shop.Buffs,new object[]{stage.RunId,stage.PhaseId});
                Check(health.CurrentHealth==7,"duplicate Combat initialization does not heal twice");
                Zero("RemainingSeconds");Call("Update");Call("LateUpdate");long dropped=loot.GoldDropped;
                Check(stage.State==RunStageState.Loot&&dropped==6,"successful stage creates one6-Gold bounty in current ground-loot batch");
                Call("LateUpdate");await Task.Delay(300);
                Check(loot.GoldDropped==6&&loot.GoldCollected==6&&loot.GoldDiscarded==0,"bounty real pickup conserves dropped/collected/discarded accounting");await Capture("BountyLoot");
            });
            await Group("Companions",async()=>
            {
                NewRun();Add("damage");Add("lifesteal",2);Add("critical",3);Add("support-drone",2);Add("combat-recycler");
                health.TrySpendCurrentHealth(5);Set(runtime,"killProgress",19);Add("combat-recycler");
                var target=Spawn("normalPrefab",new Vector2(2,0),1);
                await Wait(()=>target==null,3);
                Check(target==null&&runtime.KillProgress==6&&health.CurrentHealth==6&&shop.Buffs.HealingCredit==0,"real drone auxiliary kill uses upgraded recycler threshold14 and no lifesteal credit");
                Check(Object.FindObjectsByType<BuffCompanion>().Length==2,"support drone2 creates two bounded follow visuals");
                await Capture("Drones");
                NewRun();Add("damage");Add("orbital-blade");Add("combat-recycler",2);health.TrySpendCurrentHealth(5);Set(runtime,"killProgress",13);
                target=Spawn("normalPrefab",new Vector2(1.4f,0),1);await Wait(()=>target==null,3);
                Check(target==null&&health.CurrentHealth==6&&runtime.KillProgress==0,"real orbit-position physics overlap kills and participates in recycler");
                var blade=Object.FindFirstObjectByType<BuffCompanion>();
                Check(blade!=null&&Mathf.Abs(Vector2.Distance(blade.transform.position,health.GetComponent<Rigidbody2D>().position)-1.4f)<.01f,"visible blade position equals actual1.4-unit damage orbit");await Capture("Blade");
            });
            await Group("BatteryRetaliation",async()=>
            {
                NewRun();Add("damage",5);Add("last-stand-overclock",2);Add("retaliation-capacitor",2);Add("backup-battery");
                health.TrySpendCurrentHealth(7);Check(Mathf.Abs(weapon.AttackInterval-.39f)<.0001f,"HP3/10 immediately applies low-health0.65 interval multiplier");
                var target=Spawn("elitePrefab",new Vector2(1.8f,0),10);
                health.TakeDamage(1);await Task.Delay(80);
                Check(target==null&&health.CurrentHealth==2&&runtime.RetaliationCount==1,"actual accepted HP damage releases15-damage nearby retaliation and real kill");
                await Task.Delay(800);health.TakeDamage(1);Check(health.CurrentHealth==1&&runtime.RetaliationCount==1,"retaliation2-second Combat cooldown blocks second wave");
                await Task.Delay(800);health.TakeDamage(100);
                Check(health.CurrentHealth==3&&!health.IsDead&&runtime.BatterySpent&&stage.State==RunStageState.Combat&&!health.GetComponent<ActorAnimation>().DeathPlaying,"first lethal battle hit atomically revives30% and preserves live animation/stage");
                health.TakeDamage(1);Check(health.CurrentHealth==3,"battery recovery grants real1-second invulnerability");await Capture("Battery");
                await Task.Delay(1100);health.TakeDamage(100);await Task.Delay(550);
                Check(health.IsDead&&stage.State==RunStageState.Failed,"second lethal hit follows real death animation and failure snapshot");
                await Capture("Failure");
            });
            await Group("PauseCleanup",async()=>
            {
                NewRun();Add("orbital-blade");Add("support-drone",2);Add("backup-battery");
                await Task.Delay(180);float angle=runtime.BladeAngle;stage.OpenSettings(stage.RunId,out string window);await Task.Delay(220);
                Check(runtime.BladeAngle==angle&&Time.timeScale==0,"settings freezes companion motion and Combat clocks");stage.CloseSettings(stage.RunId,window);
                await Task.Delay(150);Check(runtime.BladeAngle!=angle,"settings closes and resumes companion motion");
                string oldRun=stage.RunId;NewRun();await Task.Delay(120);
                Check(stage.RunId!=oldRun&&!runtime.BatterySpent&&runtime.KillProgress==0&&Object.FindObjectsByType<BuffCompanion>().Length==0&&Object.FindObjectsByType<Projectile>().Length==0,"restart revokes old shots/companions/progress/battery");
                stage.ReturnToMenu(stage.RunId,out _);await Task.Delay(120);
                Check(stage.State==RunStageState.Preparing&&health.CurrentHealth==10&&health.MaxHealth==10&&shop.Wallet.Balance==0&&Object.FindObjectsByType<BuffCompanion>().Length==0,"menu restores clean empty run");
            });
            Check(Time.frameCount>initialFrame+100&&Time.timeAsDouble>scaled+10,"LIVE frames="+(Time.frameCount-initialFrame)+" scaledSeconds="+(Time.timeAsDouble-scaled).ToString("F3")+" realtime="+(Time.realtimeSinceStartupAsDouble-began).ToString("F3"));
        }
        finally
        {
            Set(shop,"commitProbe",null);Set(shop,"items",items);stage.ReturnToMenu(stage.RunId,out _);spawner.enabled=true;
            recorder.Recording=false;await Task.Delay(160);
            File.WriteAllLines("Reports/Task007I/Frames.csv",new[]{"path,frame,scaledTime,realtime"}.Concat(recorder.Frames));Object.Destroy(recorder.gameObject);
            InputSystem.RemoveDevice(keyboard);oldKeyboard?.MakeCurrent();UnityEngine.Random.state=random;Application.runInBackground=background;
            Result=string.Join("\n",rows);File.WriteAllText("Reports/Task007I/PlayChecks.txt",Result);
        }
    }
}
