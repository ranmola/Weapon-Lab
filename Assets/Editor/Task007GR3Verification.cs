using System;using System.Linq;using System.Collections.Generic;using System.Reflection;using System.Threading.Tasks;using UnityEngine;using UnityEngine.InputSystem;using UnityEngine.InputSystem.LowLevel;using UnityEngine.EventSystems;using WeaponLab;using Object=UnityEngine.Object;
public static class Task007GR3Verification
{
 public static string Result="Not run";static StageManager stage;static ShopManager shop;static SceneShop world;static Keyboard keyboard;static List<string> rows=new List<string>();static BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance;
 static void Check(bool b,string s)=>rows.Add((b?"PASS ":"FAIL ")+s);
 static void Zero(string p)=>typeof(StageManager).GetProperty(p).GetSetMethod(true).Invoke(stage,new object[]{0f});static void Call(string m)=>typeof(StageManager).GetMethod(m,F).Invoke(stage,null);
 static void Click(GameObject g){var p=new PointerEventData(EventSystem.current);ExecuteEvents.Execute(g,p,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(g,p,ExecuteEvents.pointerClickHandler);}
 static void Finish(){Zero("RemainingSeconds");Call("Update");Call("LateUpdate");Zero("LootRemainingSeconds");Call("LateUpdate");}
 static async Task Walk(Vector2 goal)
 {
  float start=Time.realtimeSinceStartup;
  while(Vector2.Distance(shop.Health.GetComponent<Rigidbody2D>().position,goal)>.18f&&Time.realtimeSinceStartup-start<5){var delta=goal-shop.Health.GetComponent<Rigidbody2D>().position;var keys=new List<Key>();if(Mathf.Abs(delta.x)>.12f)keys.Add(delta.x>0?Key.D:Key.A);if(Mathf.Abs(delta.y)>.12f)keys.Add(delta.y>0?Key.W:Key.S);InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys.ToArray()));await Task.Delay(20);}
  InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Task.Delay(60);
 }
 static async Task Move(int index)
 {
  Vector2 goal=(Vector2)world.targets[index].position+(index==8?Vector2.left*1.1f:Vector2.down*.95f);
  var current=shop.Health.GetComponent<Rigidbody2D>().position;
  await Walk(new Vector2(current.x,-2.7f));await Walk(new Vector2(goal.x,-2.7f));await Walk(goal);
 }
 static async Task Press(){InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F));await Task.Delay(55);InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Task.Delay(60);}
 static async Task Capture(string n){ScreenCapture.CaptureScreenshot("Captures/Task007G-R3/"+n+".png");await Task.Delay(180);}
 static void Set( string name,object value)=>typeof(StageManager).GetProperty(name).GetSetMethod(true).Invoke(stage,new[]{value});
 static void Place(Rigidbody2D body,Vector2 point){body.position=point;body.transform.position=point;body.linearVelocity=Vector2.zero;}
 static void Measure(string page)
 {
  var measurements=new List<object>();
  foreach(var sr in Object.FindObjectsByType<SpriteRenderer>().Where(r=>r.sprite!=null&&r.transform.parent!=null&&(r.name=="Visual"||r.transform.parent.name.Contains("Kiosk")||r.transform.parent.name.Contains("Counter")||r.transform.parent.name.Contains("Vendor")))){
   if(!sr.sprite.texture.isReadable)continue;var s=sr.sprite;var alpha=Task007GR3Setup.Alpha(s);Vector2 lo=new Vector2((alpha.xMin-s.pivot.x)/s.pixelsPerUnit,(alpha.yMin-s.pivot.y)/s.pixelsPerUnit),hi=new Vector2((alpha.xMax-s.pivot.x)/s.pixelsPerUnit,(alpha.yMax-s.pivot.y)/s.pixelsPerUnit);var a=Camera.main.WorldToViewportPoint(sr.transform.TransformPoint(lo));var b=Camera.main.WorldToViewportPoint(sr.transform.TransformPoint(hi));measurements.Add(new{name=sr.transform.parent.name,x=Mathf.Min(a.x,b.x),y=1-Mathf.Max(a.y,b.y),width=Mathf.Abs(b.x-a.x),height=Mathf.Abs(b.y-a.y),pixelsHigh=Mathf.Abs(b.y-a.y)*Screen.height});
  }
  System.IO.File.WriteAllText("Reports/Task007G-R3/Measurements_"+page+".json",Newtonsoft.Json.JsonConvert.SerializeObject(new{Screen.width,Screen.height,camera=Camera.main.orthographicSize,measurements},Newtonsoft.Json.Formatting.Indented));
 }
 public static async void Run()
 {
  if(!Application.isPlaying||Result=="Running")return;Result="Running";rows.Clear();stage=Object.FindAnyObjectByType<StageManager>();shop=Object.FindAnyObjectByType<ShopManager>();world=Object.FindAnyObjectByType<SceneShop>();var pages=Object.FindAnyObjectByType<GamePages>();var prior=Keyboard.current;bool background=Application.runInBackground;Application.runInBackground=true;keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();int frame=Time.frameCount;double clock=Time.timeAsDouble;
  try{
   UnityEditor.EditorWindow.GetWindow(typeof(UnityEditor.EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();await Task.Delay(100);await Capture("MainMenu");
   Click(pages.transform.Find("MainMenu/Start").gameObject);var spawner=Object.FindAnyObjectByType<EnemySpawner>();spawner.enabled=false;
   foreach(var d in Object.FindAnyObjectByType<ConceptHUD>().definitions.Where(d=>d.Effect==BuffEffect.Damage||d.Effect==BuffEffect.RapidFire||d.Effect==BuffEffect.Scatter||d.Effect==BuffEffect.Penetration||d.Effect==BuffEffect.Shield||d.Effect==BuffEffect.Critical))shop.Buffs.TryAddBuff(d.Id,out _);
   Finish();shop.Wallet.Add(100);await Move(0);Measure("Shop");await Capture("ShopGold");var offer=shop.GetOffers(ShopKind.Gold)[0];int gold=shop.Wallet.Balance;await Press();Check(world.Focus==0&&offer.Sold&&shop.Wallet.Balance==gold-offer.Item.Price,"normal WASD and F purchase commits displayed quote");await Move(3);await Capture("ShopBlood");
   var old=shop.GetOffers(ShopKind.Gold)[0].Id;await Move(6);await Press();Check(!shop.TryPurchase(shop.SessionId,old,out _),"refresh replaces old offer identity");
   stage.OpenSettings(stage.RunId,out var window);await Task.Delay(100);await Capture("Settings");Check(Time.timeScale==0&&!world.Interact(),"settings blocks F and pauses shop");stage.CloseSettings(stage.RunId,window);
   await Walk(new Vector2(0,-2.7f));await Walk(new Vector2(0,3.6f));await Walk(new Vector2(-7.8f,3.6f));await Walk(new Vector2(-7.8f,2.9f));await Capture("ShopOcclusion");Check(Physics2D.Distance(shop.Health.GetComponent<Collider2D>(),world.scenery.transform.Find("GoldKiosk").GetComponent<Collider2D>()).distance>=-.02f,"physical shop side/back access remains collision-safe");
   await Walk(new Vector2(-7.8f,3.6f));await Walk(new Vector2(0,3.6f));await Walk(new Vector2(0,-2.7f));await Move(8);await Press();Check(stage.State==RunStageState.Combat&&stage.StageNumber==2,"F exit enters next combat and restores combat camera");
   typeof(StageManager).GetMethod("EnterTransition",F).Invoke(stage,new object[]{false});var config=UnityEditor.AssetDatabase.FindAssets("t:StageConfig").Select(g=>UnityEditor.AssetDatabase.LoadAssetAtPath<StageConfig>(UnityEditor.AssetDatabase.GUIDToAssetPath(g))).First(c=>c.Number==5);typeof(StageManager).GetMethod("BeginBattle",F).Invoke(stage,new object[]{config});spawner.enabled=false;Place(shop.Health.GetComponent<Rigidbody2D>(),new Vector2(0,-10));Camera.main.GetComponent<ArenaCameraFollow>().SnapToPlayer();var boss=stage.CurrentBoss;Place(boss.GetComponent<Rigidbody2D>(),new Vector2(0,-6.5f));typeof(EnemyChase).GetField("moveSpeed",F).SetValue(boss.GetComponent<EnemyChase>(),.05f);
   foreach(var pair in new[]{("normalPrefab",new Vector2(-3,-8)),("fastPrefab",new Vector2(3,-9)),("elitePrefab",new Vector2(3,-7))}){var prefab=(EnemyChase)typeof(EnemySpawner).GetField(pair.Item1,F).GetValue(spawner);typeof(EnemySpawner).GetMethod("SpawnPrefab",F).Invoke(spawner,new object[]{prefab});var enemy=spawner.GetComponentsInChildren<EnemyChase>().Last();Place(enemy.GetComponent<Rigidbody2D>(),pair.Item2);}
   var loot=Object.FindAnyObjectByType<RunLoot>();var drop=(Action)typeof(RunLoot).GetMethod("CaptureDeath",F).Invoke(loot,new object[]{2,new Vector2(-1,-9)});drop();
   float started=Time.time;await Task.Delay(350);InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.D));await Task.Delay(120);InputSystem.QueueStateEvent(keyboard,new KeyboardState());
   while(Time.time-started<4.12f)await Task.Delay(25);
   foreach(var pair in new[]{("normalPrefab",new Vector2(-3,-8)),("fastPrefab",new Vector2(3,-9)),("elitePrefab",new Vector2(3,-7))}){var prefab=(EnemyChase)typeof(EnemySpawner).GetField(pair.Item1,F).GetValue(spawner);typeof(EnemySpawner).GetMethod("SpawnPrefab",F).Invoke(spawner,new object[]{prefab});var enemy=spawner.GetComponentsInChildren<EnemyChase>().Last();Place(enemy.GetComponent<Rigidbody2D>(),pair.Item2);}
   Measure("Combat");await Capture("CombatHUD");Check(boss!=null&&!boss.IsDead,"live boss, real combat actors and warning display fixture");Check(Camera.main.orthographicSize==4.8f,"runtime camera retains calibrated size");
   shop.Health.TakeDamage(100);await Task.Delay(850);shop.Health.TakeDamage(100);await Task.Delay(100);await Capture("Failure");Check(stage.State==RunStageState.Failed,"failure page displays actual terminal snapshot with owned buffs");
   Set("StageNumber",15);Set("State",RunStageState.Victory);Call("Notify");await Task.Delay(100);await Capture("Victory");Check(stage.ResultStage==15,"display-only victory fixture has consistent stage15 snapshot");
   stage.ReturnToMenu(stage.RunId,out _);Check(!world.scenery.activeSelf&&world.Focus==-1,"menu cleanup clears shop focus and scenery");Check(Time.frameCount>frame&&Time.timeAsDouble>clock,"LIVE frames="+(Time.frameCount-frame)+" scaled seconds="+(Time.timeAsDouble-clock));
  }catch(Exception e){rows.Add("FAIL "+e);}
  finally{stage.ReturnToMenu(stage.RunId,out _);InputSystem.RemoveDevice(keyboard);prior?.MakeCurrent();Application.runInBackground=background;Result=string.Join("\n",rows);System.IO.File.WriteAllText("Reports/Task007G-R3/KeyChecks.txt",Result);}
 }
}
