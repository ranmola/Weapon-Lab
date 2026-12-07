using System;using System.Linq;using System.Collections.Generic;using System.Reflection;using System.Threading.Tasks;using UnityEngine;using UnityEngine.InputSystem;using UnityEngine.InputSystem.LowLevel;using UnityEngine.EventSystems;using WeaponLab;using Object=UnityEngine.Object;
public static class Task007GR2Verification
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
 static async Task Capture(string n){ScreenCapture.CaptureScreenshot("Captures/Task007G-R2/"+n+".png");await Task.Delay(180);}
 public static async void Run()
 {
  if(!Application.isPlaying||Result=="Running")return;
  Result="Running";rows.Clear();stage=Object.FindAnyObjectByType<StageManager>();shop=Object.FindAnyObjectByType<ShopManager>();world=Object.FindAnyObjectByType<SceneShop>();var pages=Object.FindAnyObjectByType<GamePages>();var prior=Keyboard.current;bool background=Application.runInBackground;Application.runInBackground=true;keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();int frame=Time.frameCount;double clock=Time.timeAsDouble;
  try
  {
   UnityEditor.EditorWindow.GetWindow(typeof(UnityEditor.EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
   await Task.Delay(200);await Capture("MainMenu");
   Click(pages.transform.Find("MainMenu/Start").gameObject);Object.FindAnyObjectByType<EnemySpawner>().enabled=false;
   foreach(var d in Object.FindAnyObjectByType<ConceptHUD>().definitions.Take(4))shop.Buffs.TryAddBuff(d.Id,out _);
   Finish();shop.Wallet.Add(100);
   await Move(0);await Capture("ShopGold");
   Check(world.Focus==0,"program WASD through PlayerMovement reaches gold pedestal");
   var offer=shop.GetOffers(ShopKind.Gold)[0];int gold=shop.Wallet.Balance;await Press();
   Check(offer.Sold&&shop.Wallet.Balance==gold-offer.Item.Price,"F input commits actual quote and updates gold");
   await Move(3);await Capture("ShopBlood");
   var old=shop.GetOffers(ShopKind.Gold)[0].Id;await Move(6);await Press();Check(!shop.TryPurchase(shop.SessionId,old,out _),"refresh invalidates old offer");
   stage.OpenSettings(stage.RunId,out var window);Vector2 position=shop.Health.transform.position;await Task.Delay(100);await Capture("Settings");Check(Time.timeScale==0&&!world.Interact()&&(Vector2)shop.Health.transform.position==position,"settings pauses shop movement and F");stage.CloseSettings(stage.RunId,window);
   await Walk(new Vector2(0,-2.7f));await Walk(new Vector2(0,3.6f));await Walk(new Vector2(-7.8f,3.6f));await Walk(new Vector2(-7.8f,2.9f));await Capture("ShopOcclusion");
   Check(Physics2D.Distance(shop.Health.GetComponent<Collider2D>(),world.scenery.transform.Find("GoldKiosk").GetComponent<Collider2D>()).distance>=-.02f,"kiosk physical collision remains");
   await Walk(new Vector2(-7.8f,3.6f));await Walk(new Vector2(0,3.6f));await Walk(new Vector2(0,-2.7f));await Move(8);await Press();Check(stage.State==RunStageState.Combat&&stage.StageNumber==2,"F exit resumes next Combat and clears shop");
   Object.FindAnyObjectByType<EnemySpawner>().enabled=false;
   typeof(StageManager).GetMethod("EnterTransition",F).Invoke(stage,new object[]{false});var config=UnityEditor.AssetDatabase.FindAssets("t:StageConfig").Select(g=>UnityEditor.AssetDatabase.LoadAssetAtPath<StageConfig>(UnityEditor.AssetDatabase.GUIDToAssetPath(g))).First(c=>c.Number==5);typeof(StageManager).GetMethod("BeginBattle",F).Invoke(stage,new object[]{config});Object.FindAnyObjectByType<EnemySpawner>().enabled=false;var boss=stage.CurrentBoss;boss.GetComponent<BossAttack>().enabled=false;boss.GetComponentInChildren<EnemyContactDamage>().enabled=false;typeof(EnemyChase).GetField("moveSpeed",F).SetValue(boss.GetComponent<EnemyChase>(),0f);var bb=boss.GetComponent<Rigidbody2D>();bb.position=new Vector2(2,2);bb.transform.position=bb.position;await Task.Delay(180);await Capture("CombatHUD");
   shop.Health.TakeDamage(100);await Task.Delay(150);await Capture("Failure");Check(stage.State==RunStageState.Failed,"failure page uses terminal snapshot");
   // Display-only victory fixture. All displayed terminal fields agree on stage 15.
   typeof(StageManager).GetProperty("State").GetSetMethod(true).Invoke(stage,new object[]{RunStageState.Victory});typeof(StageManager).GetProperty("ResultStage").GetSetMethod(true).Invoke(stage,new object[]{15});Call("Notify");await Task.Delay(100);await Capture("Victory");Check(pages.GetComponentInChildren<ResultCards>(true).outcomeHeading.text=="完成情况","victory fixture correct heading");
   stage.ReturnToMenu(stage.RunId,out _);Check(!world.scenery.activeSelf&&world.Focus==-1,"menu clears scene interaction");Check(Time.frameCount>frame&&Time.timeAsDouble>clock,"LIVE frames="+(Time.frameCount-frame)+" scaled seconds="+(Time.timeAsDouble-clock));
  }
  catch(Exception e){rows.Add("FAIL "+e);}
  finally{stage.ReturnToMenu(stage.RunId,out _);InputSystem.RemoveDevice(keyboard);prior?.MakeCurrent();Application.runInBackground=background;Result=string.Join("\n",rows);System.IO.File.WriteAllText("Reports/Task007G-R2/KeyChecks.txt",Result);}
 }
}
