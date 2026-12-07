using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.EventSystems;
using WeaponLab;
using Object=UnityEngine.Object;

public static class Task007EPlaythrough
{
 public static string Status="Not run";
 public sealed class Round
 {
  public int stage,eliteSpawned,normalSpawned,fastSpawned,peakAlive,eliteHits,damageTaken;
  public float combatSeconds,lootSeconds;public string result;
  public long goldDropped,goldPicked,goldCleared;public int healthDropped,healthPicked,healed,kills,entryGold,entryHP,entryMax,exitGold,exitHP;
  public List<string> shopping=new List<string>();public Dictionary<string,int> buffs=new Dictionary<string,int>();
  public int bossLastHP,bossMax,warningCount,dashCount,ringCount;public float bossMinimumDistance=999;
 }
 private static readonly List<Round> rounds=new List<Round>();
 private static StageManager stage;private static ShopManager shop;private static EnemySpawner spawn;private static RunLoot loot;private static PlayerHealth hp;private static Rigidbody2D body;
 private static Keyboard keyboard;private static Round row;private static float began,lootStart;private static bool shopped;
 private static readonly HashSet<int> seen=new HashSet<int>();private static readonly Dictionary<int,int> previousHP=new Dictionary<int,int>();
 private static BossMoveState? lastBossState;
 private static readonly Vector2[] directions={Vector2.up,new Vector2(1,1).normalized,Vector2.right,new Vector2(1,-1).normalized,Vector2.down,new Vector2(-1,-1).normalized,Vector2.left,new Vector2(-1,1).normalized,Vector2.zero};
 private static readonly Key[][] keys={new[]{Key.W},new[]{Key.W,Key.D},new[]{Key.D},new[]{Key.S,Key.D},new[]{Key.S},new[]{Key.S,Key.A},new[]{Key.A},new[]{Key.W,Key.A},new Key[0]};
 private static void Save()=>System.IO.File.WriteAllText("Reports/Task007E/Run.json",Newtonsoft.Json.JsonConvert.SerializeObject(rounds,Newtonsoft.Json.Formatting.Indented));
 private static void Click(GameObject go){var data=new PointerEventData(EventSystem.current);ExecuteEvents.Execute(go,data,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(go,data,ExecuteEvents.pointerClickHandler);}
 private static void Stats()
 {
  if(row==null)return;row.goldDropped=loot.GoldDropped;row.goldPicked=loot.GoldCollected;row.goldCleared=loot.GoldDiscarded;row.healthDropped=loot.HealthDropped;row.healthPicked=loot.HealthCollected;row.healed=loot.HealthRestored;row.kills=loot.Kills;
 }
 private static void Changed()
 {
  if(stage.State==RunStageState.Combat&&(row==null||row.stage!=stage.StageNumber))
  {
   row=new Round{stage=stage.StageNumber};rounds.Add(row);began=Time.time;shopped=false;seen.Clear();previousHP.Clear();lastBossState=null;
  }
  if(row==null)return;
  if(stage.State==RunStageState.Loot){row.combatSeconds=Time.time-began;row.result="Combat survived";lootStart=Time.time;Stats();Save();}
  if(stage.State==RunStageState.Shop){row.lootSeconds=Time.time-lootStart;row.entryGold=shop.Wallet.Balance;row.entryHP=hp.CurrentHealth;row.entryMax=hp.MaxHealth;Stats();Save();}
  if(stage.State==RunStageState.Failed){row.combatSeconds=Time.time-began;row.result="Failed";row.exitGold=shop.Wallet.Balance;row.exitHP=hp.CurrentHealth;Stats();Save();}
 }
 private static void Observe()
 {
  var enemies=spawn.GetComponentsInChildren<EnemyHealth>().Where(e=>!e.IsDead).ToArray();row.peakAlive=Mathf.Max(row.peakAlive,enemies.Length);
  foreach(var e in enemies)
  {
   int id=e.GetInstanceID(),coins=e.GetComponent<EnemyKillReward>().Coins;
   if(seen.Add(id)){if(coins==8)row.eliteSpawned++;else if(coins==4)row.fastSpawned++;else if(coins==2)row.normalSpawned++;}
   if(coins==8&&previousHP.TryGetValue(id,out int old)&&e.CurrentHealth<old)row.eliteHits++;
   previousHP[id]=e.CurrentHealth;
  }
  var boss=stage.CurrentBoss;if(boss==null)return;row.bossLastHP=boss.CurrentHealth;row.bossMax=boss.MaximumHealth;row.bossMinimumDistance=Mathf.Min(row.bossMinimumDistance,Vector2.Distance(body.position,boss.GetComponent<Rigidbody2D>().position));
  var attack=boss.GetComponent<BossAttack>();if(attack.State!=lastBossState){if(attack.State==BossMoveState.Warning)row.warningCount++;if(attack.State==BossMoveState.Dashing)row.dashCount++;if(attack.LastRingCount>0&&attack.State==BossMoveState.Cooling)row.ringCount++;lastBossState=attack.State;}
 }
 private static void Move()
 {
  Vector2 p=body.position;
  var enemies=spawn.GetComponentsInChildren<EnemyHealth>().Where(e=>!e.IsDead).Select(e=>e.GetComponent<Rigidbody2D>()).ToArray();
  var bullets=Object.FindObjectsByType<EnemyProjectile>().Where(e=>e.GetComponent<Collider2D>().enabled).Select(e=>e.GetComponent<Rigidbody2D>()).ToArray();
  var pickups=Object.FindObjectsByType<GroundPickup>().Where(x=>x.GetComponent<Collider2D>().enabled&&(x.Kind==PickupKind.Gold||hp.CurrentHealth<hp.MaxHealth)).ToArray();
  var nearest=pickups.OrderBy(x=>Vector2.Distance(p,x.transform.position)-(x.Kind==PickupKind.Health&&hp.CurrentHealth<=4?2:0)).FirstOrDefault();
  float angle=(Time.time-began)*.18f;Vector2 goal=nearest!=null?(Vector2)nearest.transform.position:new Vector2(12*Mathf.Cos(angle),6*Mathf.Sin(angle));
  float best=float.NegativeInfinity;int selected=8;Rect arena=spawn.ArenaBounds;
  for(int i=0;i<directions.Length;i++)
  {
   Vector2 v=directions[i]*5,q=p+v*.4f;
   if(q.x<arena.xMin+.7f||q.x>arena.xMax-.7f||q.y<arena.yMin+.7f||q.y>arena.yMax-.7f)continue;
   float score=(Vector2.Distance(p,goal)-Vector2.Distance(q,goal))*1.8f;
   float gap=4;
   foreach(var enemy in enemies)
   {
    Vector2 ep=enemy.position+(p-enemy.position).normalized*enemy.GetComponent<EnemyChase>().MoveSpeed*.4f;
    float d=Vector2.Distance(q,ep);gap=Mathf.Min(gap,d);if(d<2)score-=(2-d)*9;
   }
   score+=Mathf.Min(3,gap)*.8f;
   foreach(var bullet in bullets){float d=Vector2.Distance(q,bullet.position+bullet.linearVelocity*.4f);if(d<1.4f)score-=(1.4f-d)*15;}
   var boss=stage.CurrentBoss;
   if(boss!=null&&boss.GetComponent<BossAttack>().State==BossMoveState.Warning)
   {
    var line=boss.GetComponentInChildren<LineRenderer>();if(line.positionCount==5){Vector2 a=line.GetPosition(0),b=line.GetPosition(1),delta=b-a;float t=Mathf.Clamp01(Vector2.Dot(q-a,delta)/Mathf.Max(.001f,delta.sqrMagnitude));float d=Vector2.Distance(q,a+delta*t);if(d<1.6f)score-=(1.6f-d)*12;}
   }
   if(score>best){best=score;selected=i;}
  }
  InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys[selected]));
 }
 private static int Priority(ShopOffer offer)
 {
  string id=offer.BuffId;return id=="damage"?0:id=="rapid-fire"?1:id=="scatter"?2:id=="penetration"?3:id=="max-health"?4:id=="range"?5:20;
 }
 private static async Task Shopping()
 {
  InputSystem.QueueStateEvent(keyboard,new KeyboardState());
  for(int pass=0;pass<2;pass++)
  {
   foreach(var offer in shop.GetOffers(ShopKind.Gold).OrderBy(Priority).ToArray())
    if(Priority(offer)<20&&shop.CanPurchase(shop.SessionId,offer.Id,out _)&&shop.TryPurchase(shop.SessionId,offer.Id,out _))row.shopping.Add("BUY "+offer.Item.Id+" "+offer.Item.Price+" Gold");
   foreach(var offer in shop.GetOffers(ShopKind.Blood).OrderBy(Priority).ToArray())
   {
    bool worthwhile=offer.BuffId=="shield"||offer.BuffId=="lifesteal"||offer.BuffId=="critical"||Priority(offer)<=3;
    bool safe=offer.Item.Payment==ShopPayment.CurrentHealth?hp.CurrentHealth-offer.Item.Price>=5:hp.MaxHealth-offer.Item.Price>=8;
    if(worthwhile&&safe&&shop.CanPurchase(shop.SessionId,offer.Id,out _)&&shop.TryPurchase(shop.SessionId,offer.Id,out _))row.shopping.Add("BUY "+offer.Item.Id+" "+offer.Item.Price+" "+offer.Item.Payment);
   }
   if(pass==0)foreach(var kind in new[]{ShopKind.Gold,ShopKind.Blood})
    if(shop.TryPreviewRefresh(shop.SessionId,kind,out var quote,out _)&&quote.Cost==0&&shop.TryRefresh(quote.SessionId,kind,quote.Version,out _))row.shopping.Add("REFRESH "+kind+" free");
  }
  foreach(string id in new[]{"damage","rapid-fire","scatter","penetration","max-health","range","lifesteal","critical","shield"}){shop.Buffs.TryGetBuff(id,out _,out int rank,out _);row.buffs[id]=rank;}
  row.exitGold=shop.Wallet.Balance;row.exitHP=hp.CurrentHealth;Save();await Task.Delay(100);
 }
 public static async void Run()
 {
  if(!Application.isPlaying||Status=="Running")return;
  Status="Running";rounds.Clear();row=null;stage=Object.FindAnyObjectByType<StageManager>();shop=Object.FindAnyObjectByType<ShopManager>();spawn=Object.FindAnyObjectByType<EnemySpawner>();loot=Object.FindAnyObjectByType<RunLoot>();hp=shop.Health;body=hp.GetComponent<Rigidbody2D>();
  var original=Keyboard.current;keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();bool background=Application.runInBackground;Application.runInBackground=true;int previousHP=hp.CurrentHealth;
  Action healthChanged=()=>{if(row!=null&&hp.CurrentHealth<previousHP&&stage.State==RunStageState.Combat)row.damageTaken+=previousHP-hp.CurrentHealth;previousHP=hp.CurrentHealth;};
  stage.Changed+=Changed;hp.Changed+=healthChanged;int frame=Time.frameCount;var clock=System.Diagnostics.Stopwatch.StartNew();
  try
  {
   if(stage.State!=RunStageState.Preparing)throw new Exception("Requires main menu");
   Click(GameObject.Find("ProgressionCanvas/FullPages/MainMenu/Start"));
   while(true)
   {
    if(stage.State==RunStageState.Failed){Status="Failed at "+stage.StageNumber;break;}
    if(stage.State==RunStageState.Shop)
    {
     if(!shopped){shopped=true;await Shopping();}
     if(stage.StageNumber==5){Status="Completed stage five";break;}
     var ui=Object.FindAnyObjectByType<ShopUI>();var button=(UnityEngine.UI.Button)typeof(ShopUI).GetField("continueButton",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(ui);Click(button.gameObject);
    }
    if(stage.State==RunStageState.Combat||stage.State==RunStageState.Loot){Observe();Move();}
    if(clock.Elapsed.TotalSeconds>600)throw new Exception("Safety timeout");
    await Task.Delay(65);
   }
   System.IO.File.WriteAllText("Reports/Task007E/Outcome.txt",Status+" wallSeconds="+clock.Elapsed.TotalSeconds.ToString("F3")+" frames="+(Time.frameCount-frame));
  }
  catch(Exception e){Status="ERROR "+e;System.IO.File.WriteAllText("Reports/Task007E/Outcome.txt",Status);}
  finally
  {
   Stats();Save();stage.Changed-=Changed;hp.Changed-=healthChanged;
   InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.RemoveDevice(keyboard);if(original!=null)original.MakeCurrent();
   stage.ReturnToMenu(stage.RunId,out _);Application.runInBackground=background;
  }
 }
}
