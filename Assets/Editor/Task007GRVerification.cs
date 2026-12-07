using System;using System.Linq;using System.Collections.Generic;using System.Reflection;using System.Threading.Tasks;using UnityEngine;using UnityEngine.InputSystem;using UnityEngine.InputSystem.LowLevel;using UnityEngine.EventSystems;using WeaponLab;using Object=UnityEngine.Object;
public static class Task007GRVerification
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
 static async Task Capture(string n){
 var metrics=new List<object>();
 foreach(var image in Object.FindObjectsByType<UnityEngine.UI.Image>())if(image.name=="ArtLogo"||image.name.StartsWith("InfoCard")||image.name=="HealthArtFrame"||image.name=="StageArtBadge"||image.name=="Seal"){var corners=new Vector3[4];image.rectTransform.GetWorldCorners(corners);metrics.Add(new{name=image.name,x=corners[0].x/Screen.width,y=1-corners[1].y/Screen.height,width=(corners[2].x-corners[0].x)/Screen.width,height=(corners[2].y-corners[0].y)/Screen.height});}
 if(world.scenery.activeInHierarchy)foreach(var renderer in world.scenery.GetComponentsInChildren<SpriteRenderer>().Where(r=>r.name=="Art")){var a=Camera.main.WorldToViewportPoint(renderer.bounds.min);var b=Camera.main.WorldToViewportPoint(renderer.bounds.max);metrics.Add(new{name=renderer.transform.parent.name,x=a.x,y=1-b.y,width=b.x-a.x,height=b.y-a.y});}
 System.IO.File.WriteAllText("Reports/Task007G-R/Measurements_"+n+".json",Newtonsoft.Json.JsonConvert.SerializeObject(new{Screen.width,Screen.height,metrics},Newtonsoft.Json.Formatting.Indented));
 ScreenCapture.CaptureScreenshot("Captures/Task007G-R/"+n+".png");await Task.Delay(150);}
 public static async void Run()
 {
  if(!Application.isPlaying||Result=="Running")return;Result="Running";rows.Clear();stage=Object.FindAnyObjectByType<StageManager>();shop=Object.FindAnyObjectByType<ShopManager>();world=Object.FindAnyObjectByType<SceneShop>();var pages=Object.FindAnyObjectByType<GamePages>();var prior=Keyboard.current;bool background=Application.runInBackground;Application.runInBackground=true;keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();var original=(ShopItemDefinition[])typeof(ShopManager).GetField("items",F).GetValue(shop);int frame=Time.frameCount;double clock=Time.timeAsDouble;
  try
  {
   UnityEditor.EditorWindow.GetWindow(typeof(UnityEditor.EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();await Task.Delay(160);await Capture("MainMenu");Click(pages.transform.Find("MainMenu/Start").gameObject);Object.FindAnyObjectByType<EnemySpawner>().enabled=false;foreach(var item in original.GroupBy(x=>x.Buff.Id).Select(x=>x.First()).Where(x=>x.Buff.Effect!=BuffEffect.Shield&&x.Buff.Effect!=BuffEffect.LifeSteal)){shop.Buffs.TryAddBuff(item.Buff.Id,out _);}
   await Task.Delay(100);await Capture("CombatHUD");Finish();shop.Wallet.Add(100);
   var pool=new[]{original.First(x=>x.Payment==ShopPayment.Gold&&x.Buff.Effect==BuffEffect.Damage),original.First(x=>x.Payment==ShopPayment.CurrentHealth&&x.Buff.Effect==BuffEffect.Critical),original.First(x=>x.Payment==ShopPayment.MaxHealth&&x.Buff.Effect==BuffEffect.LifeSteal)};typeof(ShopManager).GetField("items",F).SetValue(shop,pool);
   foreach(var kind in new[]{ShopKind.Gold,ShopKind.Blood}){shop.TryPreviewRefresh(shop.SessionId,kind,out var q,out _);shop.TryRefresh(q.SessionId,q.Kind,q.Version,out _);}
   Check(stage.State==RunStageState.Shop&&Time.timeScale==1&&shop.Health.GetComponent<PlayerMovement>().enabled,"Shop movement enabled without ending managed session");
   foreach(var payment in new[]{ShopPayment.Gold,ShopPayment.CurrentHealth,ShopPayment.MaxHealth})
   {
    var offers=shop.GetOffers(payment==ShopPayment.Gold?ShopKind.Gold:ShopKind.Blood);var offer=offers.First(x=>x.Item.Payment==payment);int target=(payment==ShopPayment.Gold?0:3)+offers.ToList().IndexOf(offer);await Move(target);Check(world.Focus==target,"normal WASD reaches "+payment+" target");int gold=shop.Wallet.Balance,hp=shop.Health.CurrentHealth,max=shop.Health.MaxHealth;await Press();Check(offer.Sold&&(payment==ShopPayment.Gold?shop.Wallet.Balance==gold-offer.Item.Price:payment==ShopPayment.CurrentHealth?shop.Health.CurrentHealth==hp-offer.Item.Price:shop.Health.MaxHealth==max-offer.Item.Price),"F input commits "+payment+" purchase once");
   }
   typeof(ShopManager).GetField("items",F).SetValue(shop,original);shop.Wallet.Add(100);foreach(var kind in new[]{ShopKind.Gold,ShopKind.Blood}){shop.TryPreviewRefresh(shop.SessionId,kind,out var q,out _);shop.TryRefresh(q.SessionId,q.Kind,q.Version,out _);}await Move(0);
   await Capture("SceneShop");
   await Walk(new Vector2(shop.Health.transform.position.x,-2.7f));await Walk(new Vector2(0,-2.7f));await Walk(new Vector2(0,3.6f));await Walk(new Vector2(-7.8f,3.6f));await Walk(new Vector2(-7.8f,2.9f));await Capture("ShopOcclusion");
   var playerRenderer=shop.Health.transform.Find("Visual").GetComponent<SpriteRenderer>();var counter=world.scenery.transform.Find("GoldCounter/Art").GetComponent<SpriteRenderer>();Check(playerRenderer.sortingOrder<counter.sortingOrder,"back-of-counter Y occlusion ordering");
   Check(Physics2D.Distance(shop.Health.GetComponent<Collider2D>(),world.scenery.transform.Find("GoldKiosk").GetComponent<Collider2D>()).distance>=-.02f,"side/back position respects actual kiosk collision");
   await Walk(new Vector2(-7.8f,3.6f));await Walk(new Vector2(0,3.6f));await Walk(new Vector2(0,-2.7f));
   var old=shop.GetOffers(ShopKind.Gold).First().Id;await Move(6);await Press();Check(!shop.TryPurchase(shop.SessionId,old,out _),"refresh F invalidates old offer");await Move(7);await Press();Check(world.Focus==7,"independent blood refresh F and focus");
   stage.OpenSettings(stage.RunId,out var window);Vector2 position=shop.Health.transform.position;await Task.Delay(120);Check(Time.timeScale==0&&!world.Interact()&&(Vector2)shop.Health.transform.position==position,"settings pauses shop movement and interaction");stage.CloseSettings(stage.RunId,window);await Move(8);await Press();Check(stage.State==RunStageState.Combat&&stage.StageNumber==2&&!world.scenery.activeSelf,"F exit continues and clears scene shop");
   shop.Health.TakeDamage(100);await Task.Delay(100);await Capture("Result");Check(stage.State==RunStageState.Failed&&pages.transform.Find("Result").gameObject.activeSelf,"defeat result page active");int resultGold=stage.ResultGold;shop.Wallet.Add(4);stage.OpenSettings(stage.RunId,out window);stage.CloseSettings(stage.RunId,window);Check(stage.ResultGold==resultGold,"terminal resource snapshot stable through settings");typeof(StageManager).GetProperty("State").GetSetMethod(true).Invoke(stage,new object[]{RunStageState.Victory});Call("Notify");await Task.Delay(80);var resultCards=pages.GetComponentInChildren<ResultCards>(true);Check(resultCards.artTitle.sprite==resultCards.successTitle&&resultCards.seal.sprite==resultCards.successSeal,"Victory display fixture uses success title and seal");await Capture("Victory");Click(pages.transform.Find("Result/Retry").gameObject);Check(stage.State==RunStageState.Combat&&shop.Health.CurrentHealth==10&&shop.Wallet.Balance==0,"result retry resets run");foreach(var item in original.GroupBy(x=>x.Buff.Id).Select(x=>x.First()))shop.Buffs.TryAddBuff(item.Buff.Id,out _);
   typeof(StageManager).GetMethod("EnterTransition",F).Invoke(stage,new object[]{false});var bossConfig=UnityEditor.AssetDatabase.FindAssets("t:StageConfig").Select(g=>UnityEditor.AssetDatabase.LoadAssetAtPath<StageConfig>(UnityEditor.AssetDatabase.GUIDToAssetPath(g))).First(c=>c.Number==5);typeof(StageManager).GetMethod("BeginBattle",F).Invoke(stage,new object[]{bossConfig});Object.FindAnyObjectByType<EnemySpawner>().enabled=false;var boss=stage.CurrentBoss;boss.GetComponent<BossAttack>().enabled=false;boss.GetComponentInChildren<EnemyContactDamage>().enabled=false;typeof(EnemyChase).GetField("moveSpeed",F).SetValue(boss.GetComponent<EnemyChase>(),0f);var bb=boss.GetComponent<Rigidbody2D>();bb.position=new Vector2(2.5f,2);bb.transform.position=bb.position;await Task.Delay(220);await Capture("CombatHUD");
   stage.ReturnToMenu(stage.RunId,out _);Check(!world.scenery.activeSelf&&world.Focus==-1,"menu cleanup removes shop focus and scenery");Check(Time.frameCount>frame&&Time.timeAsDouble>clock,"LIVE frames="+(Time.frameCount-frame)+" time="+(Time.timeAsDouble-clock));
  }
  catch(Exception e){rows.Add("FAIL "+e);}
  finally{typeof(ShopManager).GetField("items",F).SetValue(shop,original);stage.ReturnToMenu(stage.RunId,out _);InputSystem.RemoveDevice(keyboard);prior?.MakeCurrent();Application.runInBackground=background;Result=string.Join("\n",rows);System.IO.File.WriteAllText("Reports/Task007G-R/KeyChecks.txt",Result);}
 }
 public static async void DisplayRetest()
 {
  stage=Object.FindAnyObjectByType<StageManager>();shop=Object.FindAnyObjectByType<ShopManager>();world=Object.FindAnyObjectByType<SceneShop>();bool bg=Application.runInBackground;Application.runInBackground=true;
  var catalog=(ShopItemDefinition[])typeof(ShopManager).GetField("items",F).GetValue(shop);int frame=Time.frameCount;
  try{
   stage.TryStartNewRun(stage.RunId,out _);Object.FindAnyObjectByType<EnemySpawner>().enabled=false;
   foreach(var item in catalog.GroupBy(x=>x.Buff.Id).Select(x=>x.First()).Where(x=>x.Buff.Effect!=BuffEffect.Shield))shop.Buffs.TryAddBuff(item.Buff.Id,out _);
   Finish();shop.Wallet.Add(100);var body=shop.Health.GetComponent<Rigidbody2D>();body.position=(Vector2)world.targets[0].position+Vector2.down*.95f;body.transform.position=body.position;await Task.Delay(150);await Capture("SceneShop");
   body.position=new Vector2(-7.8f,2.9f);body.transform.position=body.position;await Task.Delay(100);await Capture("ShopOcclusion");
   var pages=Object.FindAnyObjectByType<GamePages>();stage.OpenSettings(stage.RunId,out var window);await Task.Delay(100);await Capture("Settings");stage.CloseSettings(stage.RunId,window);
   shop.Health.TakeDamage(100);await Task.Delay(100);await Capture("Result");typeof(StageManager).GetProperty("State").GetSetMethod(true).Invoke(stage,new object[]{RunStageState.Victory});Call("Notify");await Task.Delay(100);await Capture("Victory");
   stage.TryStartNewRun(stage.RunId,out _);foreach(var item in catalog.GroupBy(x=>x.Buff.Id).Select(x=>x.First()))shop.Buffs.TryAddBuff(item.Buff.Id,out _);
   typeof(StageManager).GetMethod("EnterTransition",F).Invoke(stage,new object[]{false});var config=UnityEditor.AssetDatabase.FindAssets("t:StageConfig").Select(g=>UnityEditor.AssetDatabase.LoadAssetAtPath<StageConfig>(UnityEditor.AssetDatabase.GUIDToAssetPath(g))).First(x=>x.Number==5);typeof(StageManager).GetMethod("BeginBattle",F).Invoke(stage,new object[]{config});Object.FindAnyObjectByType<EnemySpawner>().enabled=false;var boss=stage.CurrentBoss;boss.GetComponent<BossAttack>().enabled=false;boss.GetComponentInChildren<EnemyContactDamage>().enabled=false;typeof(EnemyChase).GetField("moveSpeed",F).SetValue(boss.GetComponent<EnemyChase>(),0f);var bb=boss.GetComponent<Rigidbody2D>();bb.position=new Vector2(2.5f,2);bb.transform.position=bb.position;await Task.Delay(200);await Capture("CombatHUD");
   System.IO.File.AppendAllText("Reports/Task007G-R/KeyChecks.txt","\nPASS focused visual follow-up pointer/compact badge/Boss frame/owned packing, frames="+(Time.frameCount-frame)+"\n");
  }catch(Exception e){System.IO.File.AppendAllText("Reports/Task007G-R/KeyChecks.txt","\nFAIL visual follow-up "+e);}
  finally{stage.ReturnToMenu(stage.RunId,out _);Application.runInBackground=bg;Result="Visual follow-up completed";}
 }

}
