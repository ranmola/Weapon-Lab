using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using WeaponLab;
using Object = UnityEngine.Object;

// Explicit editor-only fixtures. Never runs from a scene or changes saved asset configuration.
public static class Task007Verification
{
    public static string Result = "Not run";
    private static StageManager stage;
    private static ShopManager shop;
    private static EnemySpawner spawn;
    private static RunLoot loot;
    private static PlayerHealth hp;
    private static Rigidbody2D body;
    private static PlayerAutoWeapon weapon;
    private static readonly List<string> rows = new List<string>();
    private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    private static void Check(bool ok, string text) => rows.Add((ok ? "PASS " : "FAIL ") + text);
    private static void Set(object target, string key, object value) => target.GetType().GetField(key, Flags).SetValue(target,value);
    private static object Get(object target, string key) => target.GetType().GetField(key, Flags).GetValue(target);
    private static void Call(string key) => typeof(StageManager).GetMethod(key,Flags).Invoke(stage,null);
    private static void Remaining(string key,float value) => typeof(StageManager).GetProperty(key).GetSetMethod(true).Invoke(stage,new object[]{value});
    private static GroundPickup[] Items() => Object.FindObjectsByType<GroundPickup>().Where(x=>x.GetComponent<Collider2D>().enabled).ToArray();
    private static void Init()
    {
        stage=Object.FindAnyObjectByType<StageManager>();shop=Object.FindAnyObjectByType<ShopManager>();
        spawn=Object.FindAnyObjectByType<EnemySpawner>();loot=Object.FindAnyObjectByType<RunLoot>();
        hp=shop.Health;body=hp.GetComponent<Rigidbody2D>();weapon=hp.GetComponent<PlayerAutoWeapon>();
    }
    private static void NewRun(bool isolate=true)
    {
        if(!stage.TryStartNewRun(stage.RunId,out string reason))throw new Exception(reason);
        if(isolate){spawn.enabled=false;weapon.enabled=false;hp.GetComponent<PlayerMovement>().enabled=false;}
    }
    private static void FinishCombat() {Remaining("RemainingSeconds",0);Call("Update");Call("LateUpdate");}
    private static void FinishLoot() {Remaining("LootRemainingSeconds",0);Call("LateUpdate");}
    private static void Continue()
    {
        if(!stage.TryContinue(stage.RunId,stage.PhaseId,shop.SessionId,out string reason))throw new Exception(reason);
    }
    private static void ToStage(int number)
    {
        NewRun();
        while(stage.StageNumber<number)
        {
            if(stage.CurrentBoss!=null){stage.CurrentBoss.TakeDamage(10000);Call("LateUpdate");}
            else FinishCombat();
            FinishLoot();Continue();spawn.enabled=false;weapon.enabled=false;
        }
        hp.GetComponent<PlayerMovement>().enabled=false;
    }
    private static EnemyHealth Target(string prefab="NormalEnemy006", Vector2? position=null)
    {
        var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Run006/"+prefab+".prefab").GetComponent<EnemyChase>();
        int before=spawn.TotalSpawnedThisStage;
        bool ok=(bool)typeof(EnemySpawner).GetMethod("SpawnPrefab",Flags).Invoke(spawn,new object[]{source});
        if(!ok)throw new Exception("Target spawn failed");
        var target=spawn.transform.GetChild(spawn.transform.childCount-1).GetComponent<EnemyHealth>();
        Set(target.GetComponent<EnemyChase>(),"moveSpeed",0f);
        target.GetComponentInChildren<EnemyContactDamage>().enabled=false;
        var p=position??(body.position+new Vector2(3,0));target.GetComponent<Rigidbody2D>().position=p;target.transform.position=p;Physics2D.SyncTransforms();
        if(spawn.TotalSpawnedThisStage!=before+1)throw new Exception("Unregistered fixture");
        return target;
    }
    private static void Simulate(Action action)
    {
        var mode=Physics2D.simulationMode;
        try {Physics2D.simulationMode=SimulationMode2D.Script;action();}
        finally {body.linearVelocity=Vector2.zero;Physics2D.simulationMode=mode;}
    }
    private static void WalkTo(Vector2 destination)
    {
        hp.GetComponent<PlayerMovement>().enabled=false;
        Simulate(()=>
        {
            for(int i=0;i<600&&Vector2.Distance(body.position,destination)>.08f;i++)
            {
                body.linearVelocity=Vector2.ClampMagnitude((destination-body.position)/.02f,5);
                Physics2D.Simulate(.02f);
            }
            body.linearVelocity=Vector2.zero;Physics2D.Simulate(.02f);
        });
    }
    public static void CollectGoldFixture()
    {
        Init();
        foreach(var item in Items().Where(x=>x.Kind==PickupKind.Gold)) WalkTo(item.transform.position);
    }
    private static void Click(GameObject button)
    {
        var data=new PointerEventData(EventSystem.current);
        ExecuteEvents.Execute(button,data,ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(button,data,ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(button,data,ExecuteEvents.pointerClickHandler);
    }
    private static void Write(string name) => System.IO.File.WriteAllText("Reports/Task007A/"+name+".txt",string.Join("\n",rows));
    public static async void Run()
    {
        if(!Application.isPlaying||Result=="Running")return;
        Result="Running";rows.Clear();Init();bool background=Application.runInBackground;Application.runInBackground=true;
        try
        {
            Check(stage.State==RunStageState.Preparing&&loot.ActiveCount==0,"initial preparation has empty drops");
            Check(loot.HealthProbability==.05f,"configured test health probability is five percent");
            Check(!RunLoot.ShouldDropHealth(0,0)&&RunLoot.ShouldDropHealth(0,1)&&RunLoot.ShouldDropHealth(1,1)&&
                RunLoot.ShouldDropHealth(.04999f,.05f)&&!RunLoot.ShouldDropHealth(.05f,.05f),"INTERFACE zero/full probability and strict threshold");
            Set(loot,"healthProbability",0f);NewRun();
            var normal=Target();normal.TakeDamage(1);Check(loot.ActiveCount==0&&shop.Wallet.Balance==0,"nonlethal damage produces neither drop nor direct credit");
            normal.transform.position=new Vector2(-4,-1);normal.GetComponent<Rigidbody2D>().position=new Vector2(4,1);
            normal.TakeDamage(100);normal.TakeDamage(100);normal.gameObject.SetActive(false);normal.gameObject.SetActive(true);
            var coin=Items().Single();
            Check(coin.Amount==2&&loot.GoldDropped==2&&shop.Wallet.Balance==0&&Vector2.Distance(coin.transform.position,new Vector2(4,1))<.01f,"actual normal instance death captures Rigidbody position and drops exactly two without direct credit");
            normal.GetComponent<EnemyKillReward>().SendMessage("OnEnemyDied",normal);
            Check(loot.Kills==1&&loot.ActiveCount==1,"duplicate death notification and enable cycle cannot repeat drop");
            WalkTo(coin.transform.position);
            Check(shop.Wallet.Balance==2&&loot.GoldCollected==2&&loot.ActiveCount==0,"PHYSICS controlled rigidbody movement enters gold Trigger and credits once");
            Check(GameObject.Find("GoldText").GetComponent<UnityEngine.UI.Text>().text=="Gold 2","gold HUD synchronizes after physical pickup");
            coin.SendMessage("OnTriggerEnter2D",hp.GetComponent<Collider2D>());
            Check(shop.Wallet.Balance==2,"late duplicate pickup callback remains inert");
            NewRun();Target(position:new Vector2(-100,-100)).TakeDamage(100);
            var boundItem=Items().Single();var pickupBounds=boundItem.GetComponent<Collider2D>().bounds;var arenaBounds=spawn.ArenaBounds;
            Check(pickupBounds.min.x>=arenaBounds.xMin&&pickupBounds.min.y>=arenaBounds.yMin,"drop clamp keeps whole pickup inside arena");
            NewRun();Target().TakeDamage(100);coin=Items().Single();Time.timeScale=0;coin.SendMessage("OnTriggerStay2D",hp.GetComponent<Collider2D>());
            Check(shop.Wallet.Balance==0&&coin.GetComponent<Collider2D>().enabled,"pause blocks pickup without consumption");Time.timeScale=1;
            var extra=new GameObject("TemporaryPlayerCollider");extra.transform.SetParent(hp.transform,false);extra.AddComponent<CircleCollider2D>().isTrigger=true;
            WalkTo(coin.transform.position);Check(shop.Wallet.Balance==2&&loot.GoldCollected==2,"PHYSICS multiple player colliders consume once");Object.DestroyImmediate(extra);
            NewRun();var fast=Target("FastEnemy006");fast.TakeDamage(100);
            Check(Items().Single().Amount==4&&shop.Wallet.Balance==0,"actual fast instance drops four before pickup");WalkTo(Items().Single().transform.position);
            Check(shop.Wallet.Balance==4,"PHYSICS fast gold pickup credits four");
            NewRun();var elite=Target();Set(elite.GetComponent<EnemyKillReward>(),"coins",8);elite.TakeDamage(100);
            Check(Items().Single().Amount==8&&shop.Wallet.Balance==0,"CONFIG FIXTURE elite eight, no real elite resource introduced");
            NewRun();var destroyed=Target();Object.DestroyImmediate(destroyed.gameObject);var retired=Target();retired.RetireWithoutRewards();var disabled=Target();disabled.gameObject.SetActive(false);
            Check(loot.Kills==0&&loot.ActiveCount==0,"direct destruction, rewardless retirement and disable produce no drops");
            NewRun();Target().TakeDamage(100);int count=loot.ActiveCount;Target();FinishCombat();
            Check(stage.State==RunStageState.Loot&&loot.ActiveCount==count&&shop.Wallet.Balance==0&&hp.GetComponent<PlayerMovement>().enabled&&!weapon.enabled&&!spawn.enabled&&spawn.ActiveCount==0,"Combat to Loot clears enemies without rewards and preserves drops and movement");
            string batch=loot.BatchId;float left=stage.LootRemainingSeconds;Call("LateUpdate");
            Check(loot.BatchId==batch&&stage.LootRemainingSeconds==left,"duplicate settlement does not reset Loot countdown");
            var oldItem=Items().Single();FinishLoot();oldItem.SendMessage("OnTriggerEnter2D",hp.GetComponent<Collider2D>());
            Check(stage.State==RunStageState.Shop&&loot.ActiveCount==0&&loot.BatchId==null&&shop.Wallet.Balance==0&&loot.GoldDiscarded==2,"Loot end revokes batch before discard, late callbacks cannot credit");
            Set(loot,"healthProbability",1f);NewRun();Target().TakeDamage(100);var health=Items().Single(x=>x.Kind==PickupKind.Health);
            Check(Items().Length==2&&loot.HealthDropped==1,"100 percent health fixture still drops independent gold");WalkTo(health.transform.position);
            Check(health.GetComponent<Collider2D>().enabled&&hp.CurrentHealth==10,"PHYSICS full HP leaves health pack on ground");
            hp.TryReduceMaxHealth(2);hp.TrySpendCurrentHealth(1);Simulate(()=>{Physics2D.Simulate(.02f);Physics2D.Simulate(.02f);});
            Check(hp.CurrentHealth==8&&hp.MaxHealth==8&&hp.SacrificedMaxHealth==2&&loot.HealthCollected==1&&loot.HealthRestored==1,"PHYSICS staying in health Trigger after deficit heals one and preserves max sacrifice");
            Check(GameObject.Find("HealthText").GetComponent<UnityEngine.UI.Text>().text=="HP 8 / 8","health pickup HUD shows reduced maximum correctly");
            NewRun();hp.TrySpendCurrentHealth(1);Target().TakeDamage(100);health=Items().Single(x=>x.Kind==PickupKind.Health);
            int healthNotices=0;Action badHealth=()=>throw new Exception("Expected007HealthObserver");Action goodHealth=()=>healthNotices++;
            hp.Changed+=badHealth;hp.Changed+=goodHealth;WalkTo(health.transform.position);hp.Changed-=badHealth;hp.Changed-=goodHealth;
            Check(hp.CurrentHealth==10&&healthNotices==1&&loot.HealthCollected==1,"health observer exception cannot reopen committed pickup");
            NewRun();Set(loot,"healthProbability",0f);Target().TakeDamage(100);coin=Items().Single();shop.Wallet.Add(int.MaxValue);WalkTo(coin.transform.position);
            Check(shop.Wallet.Balance==int.MaxValue&&coin.GetComponent<Collider2D>().enabled,"wallet capacity failure preserves coin");shop.Wallet.TrySpend(2);Simulate(()=>Physics2D.Simulate(.02f));
            Check(shop.Wallet.Balance==int.MaxValue&&loot.ActiveCount==0,"capacity released during stay allows one pickup");
            NewRun();Target().TakeDamage(100);coin=Items().Single();int notified=0;Action throwing=()=>throw new Exception("Expected007PickupObserver");Action following=()=>notified++;
            shop.Wallet.Changed+=throwing;shop.Wallet.Changed+=following;WalkTo(coin.transform.position);shop.Wallet.Changed-=throwing;shop.Wallet.Changed-=following;
            Check(shop.Wallet.Balance==2&&notified==1&&loot.ActiveCount==0,"safe observer isolation commits pickup once and continues HUD notification");
            NewRun();Target().TakeDamage(100);coin=Items().Single();string oldRun=stage.RunId;
            Action restart=()=>stage.TryStartNewRun(oldRun,out _);shop.Wallet.Changed+=restart;WalkTo(coin.transform.position);shop.Wallet.Changed-=restart;
            Check(stage.RunId!=oldRun&&shop.Wallet.Balance==0&&loot.ActiveCount==0,"pickup notification restart invalidates old batch without duplicate income");
            NewRun();Target().TakeDamage(100);oldItem=Items().Single();hp.TakeDamage(100);oldItem.SendMessage("OnTriggerStay2D",hp.GetComponent<Collider2D>());
            Check(stage.State==RunStageState.Failed&&hp.IsDead&&loot.ActiveCount==0&&shop.Wallet.Balance==0,"death clears drops and cannot collect or revive");
            NewRun();Target().TakeDamage(100);oldItem=Items().Single();NewRun();oldItem.SendMessage("OnTriggerEnter2D",hp.GetComponent<Collider2D>());
            Check(shop.Wallet.Balance==0&&loot.ActiveCount==0,"old run item callbacks are inert");
            // Sensor and ground triggers are both crossed by a genuine projectile before its entity hit.
            NewRun();var behind=Target(position:new Vector2(5,0));Target(position:new Vector2(2,0)).TakeDamage(100);
            var shot=Object.Instantiate(AssetDatabase.LoadAssetAtPath<Projectile>("Assets/Prefabs/Combat/Projectile.prefab"),new Vector3(.7f,0,0),Quaternion.identity);shot.Launch(Vector2.right,hp.transform,1,1);
            Simulate(()=>{for(int i=0;i<22;i++)Physics2D.Simulate(.02f);});
            Check(behind.CurrentHealth==2&&shot.GetComponent<Collider2D>().enabled&&(int)Get(shot,"remainingPenetration")==0,"PHYSICS gold Trigger and damage sensor preserve bullet, entity hit consumes only one penetration");
            NewRun();body.position=new Vector2(-19,11);body.transform.position=body.position;Physics2D.SyncTransforms();
            bool validPositions=true;for(int i=0;i<15;i++){spawn.TrySpawn();foreach(var enemy in spawn.GetComponentsInChildren<EnemyHealth>()){if(enemy.IsDead)continue;var b=enemy.GetComponent<Collider2D>().bounds;validPositions&=b.min.x>=-20&&b.max.x<=20&&b.min.y>=-12&&b.max.y<=12&&Vector2.Distance(enemy.GetComponent<Rigidbody2D>().position,body.position)>=3;}}
            Check(validPositions&&spawn.ActiveCount>0,"near-wall player searches alternate legal directions with safety distance");
            var blocker=new GameObject("TemporaryArenaBlocker");blocker.AddComponent<BoxCollider2D>().size=new Vector2(100,100);Physics2D.SyncTransforms();int aliveBefore=spawn.ActiveCount;
            Check(!spawn.TrySpawn()&&spawn.ActiveCount==aliveBefore,"complete occupancy safely skips spawn");Object.DestroyImmediate(blocker);
            NewRun();hp.GetComponent<PlayerMovement>().enabled=false;
            rows.Add("MOVEMENT real virtual Keyboard + normal movement entry points, script physics");
            string move=Task001MovementVerification.Run();rows.Add(move);
            var follow=Camera.main.GetComponent<ArenaCameraFollow>();float aspect=Camera.main.aspect;
            foreach(float ratio in new[]{4f/3,16f/9,21f/9})
            {
                Camera.main.aspect=ratio;Vector3 p=follow.ClampedPosition(new Vector3(20,12,-10));
                Check(p.x+8.5f*ratio<=20.001f&&p.y+8.5f<=12.001f&&Camera.main.orthographicSize==8.5f,"CAMERA bounds and actor scale at aspect "+ratio);
            }
            Camera.main.ResetAspect();body.position=new Vector2(17,9);body.transform.position=body.position;follow.SnapToPlayer();NewRun();
            Check(Vector2.Distance(Camera.main.transform.position,Vector2.zero)<.01f,"new run camera snaps to player initial position");
            // Actual generator target, real auto shooting and real pickup, followed by normal shop interfaces.
            NewRun();var target=Target();weapon.enabled=true;var timer=System.Diagnostics.Stopwatch.StartNew();
            while(target!=null&&!target.IsDead&&timer.Elapsed.TotalSeconds<4)await Task.Delay(20);
            Check(loot.GoldDropped==2&&shop.Wallet.Balance==0,"CHAIN auto weapon real collisions kill normal into ground gold");
            weapon.enabled=false;WalkTo(Items().First(x=>x.Kind==PickupKind.Gold).transform.position);FinishCombat();FinishLoot();
            Check(shop.Wallet.Balance==2&&stage.State==RunStageState.Shop,"CHAIN collected gold survives safe Loot into shop");
            shop.TryPreviewRefresh(shop.SessionId,ShopKind.Gold,out var quote,out _);Check(shop.TryRefresh(quote.SessionId,quote.Kind,quote.Version,out _),"shop independent free refresh after Loot");
            var affordable=shop.GetOffers(ShopKind.Blood).First(x=>x.Item.Price<hp.CurrentHealth);
            Check(shop.TryPurchase(shop.SessionId,affordable.Id,out _),"CHAIN actual shop payment applies a Buff");Continue();
            Check(stage.StageNumber==2&&stage.State==RunStageState.Combat&&shop.Wallet.Balance==2,"CHAIN continue preserves collected balance");
            spawn.enabled=false;var nextTarget=Target();int nextHP=nextTarget.CurrentHealth;timer.Restart();
            while(nextTarget!=null&&nextTarget.CurrentHealth==nextHP&&timer.Elapsed.TotalSeconds<3)await Task.Delay(20);
            Check(nextTarget==null||nextTarget.CurrentHealth<nextHP,"CHAIN next-stage actual weapon collisions remain effective after purchased Buff");
            // Boss setup uses controlled earlier clocks and interface kills, final Boss uses real automatic collision damage.
            ToStage(15);var boss=stage.CurrentBoss;Set(boss.GetComponent<EnemyChase>(),"moveSpeed",0f);boss.GetComponentInChildren<EnemyContactDamage>().enabled=false;
            boss.GetComponent<Rigidbody2D>().position=new Vector2(3,0);boss.transform.position=new Vector2(3,0);Physics2D.SyncTransforms();
            for(int i=0;i<5;i++)shop.Buffs.TryAddBuff("damage",out _);weapon.enabled=true;timer.Restart();
            while(stage.State==RunStageState.Combat&&timer.Elapsed.TotalSeconds<8)await Task.Delay(20);
            Check(stage.State==RunStageState.Loot&&loot.GoldDropped==30&&shop.Wallet.Balance==0&&Items().Single().Amount==30,"BOSS15 PHYSICS auto shots kill into deferred thirty-gold payload and Loot, no direct credit");
            WalkTo(Items().Single().transform.position);Check(shop.Wallet.Balance==30,"BOSS15 PHYSICS player movement collects thirty");
            timer.Restart();while(stage.State==RunStageState.Loot&&timer.Elapsed.TotalSeconds<6)await Task.Delay(20);
            Check(stage.State==RunStageState.Victory&&!shop.IsOpen&&loot.ActiveCount==0,"BOSS15 real five-second Loot ends in Victory");rows.Add("REAL final Loot seconds="+timer.Elapsed.TotalSeconds.ToString("F3")+" (movement traversal preceded this wait)");
            ToStage(5);Remaining("RemainingSeconds",0);stage.CurrentBoss.TakeDamage(10000);Call("LateUpdate");
            Check(stage.State==RunStageState.Failed&&loot.ActiveCount==0&&shop.Wallet.Balance==0,"Boss deadline-zero kill creates no authorized drop");
            ToStage(5);stage.CurrentBoss.TakeDamage(10000);hp.TakeDamage(100);Call("LateUpdate");
            Check(stage.State==RunStageState.Failed&&loot.ActiveCount==0&&shop.Wallet.Balance==0,"same-frame player death rejects pending Boss payload");
            ToStage(5);var bossReward=stage.CurrentBoss.GetComponent<EnemyKillReward>();var recorder=(Action<EnemyHealth,Action>)Get(bossReward,"deferredDeath");Action oldCredit=null;bossReward.DeferDeath((source,credit)=>{oldCredit=credit;recorder(source,credit);});stage.CurrentBoss.TakeDamage(10000);NewRun();oldCredit();
            Check(loot.ActiveCount==0&&shop.Wallet.Balance==0,"unspent old Boss payload cannot emit drops in new run");
            NewRun();Target().TakeDamage(100);FinishCombat();hp.TakeDamage(100);
            Check(stage.State==RunStageState.Failed&&loot.ActiveCount==0,"death during Loot fails and clears batch");
            NewRun();Target().TakeDamage(100);stage.enabled=false;
            Check(loot.ActiveCount==0&&loot.BatchId==null,"stage disable revokes and cleans run drops");stage.enabled=true;
        }
        catch(Exception exception){rows.Add("FAIL "+exception);}
        finally
        {
            Set(loot,"healthProbability",.05f);if(!stage.enabled)stage.enabled=true;NewRun();stage.enabled=false;stage.enabled=true;Application.runInBackground=background;
            Result=string.Join("\n",rows);Write("Core");
        }
    }

    public static async void Sample()
    {
        if(!Application.isPlaying||Result=="Running")return;
        Result="Running";rows.Clear();Init();bool background=Application.runInBackground;Application.runInBackground=true;
        try
        {
            foreach(int number in new[]{1,6,11,14})
            {
                NewRun(false);
                if(number!=1){stage.CanStartStage(number,out var config,out _);typeof(StageManager).GetMethod("BeginBattle",Flags).Invoke(stage,new object[]{config});}
                hp.GetComponent<PlayerMovement>().enabled=false;
                var clock=System.Diagnostics.Stopwatch.StartNew();float firstVisible=-1,firstFight=-1;int peak=0,peakDrops=0,fast=0,normal=0,damage=0,previousHP=10;
                var seen=new HashSet<int>();var frameMs=new List<float>();var times=new List<double>();RunStageState previous=stage.State;double lootStart=0;
                Action healthChanged=()=>{if(hp.CurrentHealth<previousHP)damage+=previousHP-hp.CurrentHealth;previousHP=hp.CurrentHealth;};hp.Changed+=healthChanged;
                while(stage.State==RunStageState.Combat||stage.State==RunStageState.Loot)
                {
                    double elapsed=clock.Elapsed.TotalSeconds;
                    var enemies=spawn.GetComponentsInChildren<EnemyHealth>();peak=Mathf.Max(peak,spawn.ActiveCount);peakDrops=Mathf.Max(peakDrops,loot.ActiveCount);
                    foreach(var enemy in enemies)
                    {
                        if(enemy.IsDead)continue;
                        if(seen.Add(enemy.GetInstanceID())){times.Add(elapsed);if(enemy.GetComponent<EnemyKillReward>().Coins==4)fast++;else normal++;}
                        Vector3 viewport=Camera.main.WorldToViewportPoint(enemy.GetComponent<Rigidbody2D>().position);
                        if(firstVisible<0&&viewport.x>=0&&viewport.x<=1&&viewport.y>=0&&viewport.y<=1)firstVisible=(float)elapsed;
                        if(firstFight<0&&enemy.CurrentHealth<enemy.MaximumHealth)firstFight=(float)elapsed;
                    }
                    // Controlled physical velocity, default speed 5, no resource/Buff grants or health bypass.
                    GroundPickup nearest=Items().Where(x=>x.Kind==PickupKind.Gold||hp.CurrentHealth<hp.MaxHealth).OrderBy(x=>Vector2.Distance(body.position,x.transform.position)).FirstOrDefault();
                    Vector2 goal=nearest!=null&&Vector2.Distance(body.position,nearest.transform.position)<5?(Vector2)nearest.transform.position:
                        new Vector2(14*Mathf.Cos((float)elapsed*.22f),7*Mathf.Sin((float)elapsed*.22f));
                    body.linearVelocity=Vector2.ClampMagnitude((goal-body.position)*4,5);
                    frameMs.Add(Time.unscaledDeltaTime*1000);
                    if(stage.State==RunStageState.Loot&&previous!=RunStageState.Loot){lootStart=elapsed;rows.Add("LOOT stage="+number+" at="+elapsed.ToString("F3")+" movement="+hp.GetComponent<PlayerMovement>().enabled+" weapon="+weapon.enabled+" spawner="+spawn.enabled);hp.GetComponent<PlayerMovement>().enabled=false;}
                    previous=stage.State;
                    if(clock.Elapsed.TotalSeconds>40)throw new Exception("Sample did not terminate");
                    await Task.Delay(20);
                }
                hp.Changed-=healthChanged;body.linearVelocity=Vector2.zero;frameMs.Sort();
                double averageInterval=times.Count>1?(times.Last()-times.First())/(times.Count-1):0;
                rows.Add("SAMPLE stage="+number+" result="+stage.State+" wallSeconds="+clock.Elapsed.TotalSeconds.ToString("F3")+" visible="+firstVisible.ToString("F3")+" firstFight="+firstFight.ToString("F3")+" normal="+normal+" fast="+fast+" fastFraction="+((float)fast/Math.Max(1,fast+normal)).ToString("F3")+" avgSpawnObserved="+averageInterval.ToString("F3")+" peakAlive="+peak+" peakDrops="+peakDrops+" damage="+damage+" kills="+loot.Kills+" goldDropped="+loot.GoldDropped+" goldPicked="+loot.GoldCollected+" goldDiscarded="+loot.GoldDiscarded+" healthDropped="+loot.HealthDropped+" healthPicked="+loot.HealthCollected+" healed="+loot.HealthRestored+" wallet="+shop.Wallet.Balance+" HP="+hp.CurrentHealth+"/"+hp.MaxHealth+" frameAverageMs="+frameMs.Average().ToString("F3")+" frameP95Ms="+frameMs[(int)((frameMs.Count-1)*.95)].ToString("F3"));
                rows.Add("SPAWN timestamps stage="+number+" "+string.Join(",",times.Select(x=>x.ToString("F3"))));
                if(number==1)Check(stage.State==RunStageState.Shop&&clock.Elapsed.TotalSeconds>=34.5&&lootStart>=29.5,"REAL TIME thirty-second Combat plus five-second safe Loot into shop");
                if(stage.State==RunStageState.Shop)
                {
                    int gold=shop.Wallet.Balance;
                    foreach(var kind in new[]{ShopKind.Gold,ShopKind.Blood}){shop.TryPreviewRefresh(shop.SessionId,kind,out var quote,out _);Check(shop.TryRefresh(quote.SessionId,kind,quote.Version,out _),"sample "+number+" free refresh "+kind);}
                    var offer=shop.GetOffers(ShopKind.Gold).FirstOrDefault(x=>x.Item.Price<=gold);
                    if(offer!=null)Check(shop.TryPurchase(shop.SessionId,offer.Id,out _),"sample "+number+" purchase from real pickup income");
                    int hpValue=hp.CurrentHealth;Continue();Check(stage.StageNumber==number+1&&hp.CurrentHealth==hpValue,"sample "+number+" continue preserves HP");
                }
            }
            rows.Add("POLICY each sample independent clean run, controlled stage entry for 6/11/14, normal 30-second config and five-second Loot, standard weapon/no buffs, 5-unit controlled Rigidbody velocity, real spawning/contact/shooting/Trigger pickups. No time skips inside sample. Frame metrics are editor frame durations with MCP/editor overhead, not standalone GPU/CPU benchmark.");
        }
        catch(Exception exception){rows.Add("FAIL "+exception);}
        finally {NewRun();stage.enabled=false;stage.enabled=true;Application.runInBackground=background;Result=string.Join("\n",rows);Write("Samples");}
    }
}

public static class Task007PressureVerification
{
    public static string Result="Not run";
    public static async System.Threading.Tasks.Task RunAsync()
    {
        var stage=UnityEngine.Object.FindAnyObjectByType<WeaponLab.StageManager>();
        var shop=UnityEngine.Object.FindAnyObjectByType<WeaponLab.ShopManager>();
        var spawn=UnityEngine.Object.FindAnyObjectByType<WeaponLab.EnemySpawner>();
        var loot=UnityEngine.Object.FindAnyObjectByType<WeaponLab.RunLoot>();
        var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        bool background=UnityEngine.Application.runInBackground;UnityEngine.Application.runInBackground=true;
        var rows=new System.Collections.Generic.List<string>();var frames=new System.Collections.Generic.List<float>();int peak=0,drops=0;
        try
        {
            stage.TryStartNewRun(stage.RunId,out _);stage.CanStartStage(14,out var config,out _);
            typeof(WeaponLab.StageManager).GetMethod("BeginBattle",flags).Invoke(stage,new object[]{config});
            shop.Health.GetComponent<WeaponLab.PlayerMovement>().enabled=false;shop.Health.GetComponent<WeaponLab.PlayerAutoWeapon>().enabled=false;
            typeof(WeaponLab.RunLoot).GetField("healthProbability",flags).SetValue(loot,1f);
            var clock=System.Diagnostics.Stopwatch.StartNew();
            while(clock.Elapsed.TotalSeconds<29&&stage.State==WeaponLab.RunStageState.Combat)
            {
                foreach(var sensor in spawn.GetComponentsInChildren<WeaponLab.EnemyContactDamage>())sensor.enabled=false;
                peak=System.Math.Max(peak,spawn.ActiveCount);frames.Add(UnityEngine.Time.unscaledDeltaTime*1000);
                await System.Threading.Tasks.Task.Delay(10);
            }
            var body=shop.Health.GetComponent<UnityEngine.Rigidbody2D>();body.position=new UnityEngine.Vector2(18,10);body.transform.position=body.position;
            foreach(var enemy in spawn.GetComponentsInChildren<WeaponLab.EnemyHealth>())enemy.TakeDamage(10000);
            drops=loot.ActiveCount;
            var dropFrames=new System.Collections.Generic.List<float>();var dropClock=System.Diagnostics.Stopwatch.StartNew();
            while(dropClock.Elapsed.TotalSeconds<1){dropFrames.Add(UnityEngine.Time.unscaledDeltaTime*1000);await System.Threading.Tasks.Task.Delay(10);}
            dropFrames.Sort();
            frames.Sort();
            rows.Add("FIXTURE stage14 actual 30-second curve, shooting and sensor damage isolated, stationary player, no resource/Buff grants. At 29 wall seconds move player away and call lethal damage on registered enemies with health chance 100 percent to stress drop count.");
            rows.Add("MEASUREMENT peakAlive="+peak+" configuredCap="+config.MaximumEnemies+" peakDrops="+drops+" frameAverageMs="+frames.Average().ToString("F3")+" frameP95Ms="+frames[(int)((frames.Count-1)*.95)].ToString("F3")+" goldDropped="+loot.GoldDropped+" goldCollected="+loot.GoldCollected);
            rows.Add("DROP WINDOW frameAverageMs="+dropFrames.Average().ToString("F3")+" frameP95Ms="+dropFrames[(int)((dropFrames.Count-1)*.95)].ToString("F3"));
            rows.Add((peak<=75&&peak>=70&&drops>=140?"PASS ":"FAIL ")+"late-stage active cap and high drop count remain bounded");
        }
        catch(System.Exception e){rows.Add("FAIL "+e);}
        finally
        {
            typeof(WeaponLab.RunLoot).GetField("healthProbability",flags).SetValue(loot,.05f);
            stage.TryStartNewRun(stage.RunId,out _);stage.enabled=false;stage.enabled=true;
            UnityEngine.Application.runInBackground=background;Result=string.Join("\n",rows);System.IO.File.WriteAllText("Reports/Task007A/Pressure.txt",Result);
        }
    }
    public static async void Run(){Result="Running";await RunAsync();}
}
