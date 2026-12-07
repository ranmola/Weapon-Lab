using System;using System.Linq;using System.Collections.Generic;using System.Reflection;using System.Threading.Tasks;using UnityEngine;using UnityEngine.InputSystem;using UnityEngine.InputSystem.LowLevel;using UnityEngine.EventSystems;using WeaponLab;using Object=UnityEngine.Object;
public static class Task007GVerification
{
 public static string Result="Not run";static StageManager stage;static ShopManager shop;static SceneShop world;static Keyboard keyboard;static List<string> rows=new List<string>();static BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance;
 static void Check(bool b,string s)=>rows.Add((b?"PASS ":"FAIL ")+s);
 static void Zero(string p)=>typeof(StageManager).GetProperty(p).GetSetMethod(true).Invoke(stage,new object[]{0f});static void Call(string m)=>typeof(StageManager).GetMethod(m,F).Invoke(stage,null);
 static void Click(GameObject g){var p=new PointerEventData(EventSystem.current);ExecuteEvents.Execute(g,p,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(g,p,ExecuteEvents.pointerClickHandler);}
 static void Finish(){Zero("RemainingSeconds");Call("Update");Call("LateUpdate");Zero("LootRemainingSeconds");Call("LateUpdate");}
 static async Task Move(int index)
 {
  Vector2 goal=(Vector2)world.targets[index].position+Vector2.down*.85f;float start=Time.realtimeSinceStartup;
  while(Vector2.Distance(shop.Health.GetComponent<Rigidbody2D>().position,goal)>.25f&&Time.realtimeSinceStartup-start<7)
  {var delta=goal-shop.Health.GetComponent<Rigidbody2D>().position;var keys=new List<Key>();if(Mathf.Abs(delta.x)>.15f)keys.Add(delta.x>0?Key.D:Key.A);if(Mathf.Abs(delta.y)>.15f)keys.Add(delta.y>0?Key.W:Key.S);InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys.ToArray()));await Task.Delay(20);}
  InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Task.Delay(60);
 }
 static async Task Press(){InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F));await Task.Delay(55);InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Task.Delay(60);}
 static async Task Capture(string n){ScreenCapture.CaptureScreenshot("Captures/Task007G/"+n+".png");await Task.Delay(150);}
 public static async void Run()
 {
  if(!Application.isPlaying||Result=="Running")return;Result="Running";rows.Clear();stage=Object.FindAnyObjectByType<StageManager>();shop=Object.FindAnyObjectByType<ShopManager>();world=Object.FindAnyObjectByType<SceneShop>();var pages=Object.FindAnyObjectByType<GamePages>();var prior=Keyboard.current;bool background=Application.runInBackground;Application.runInBackground=true;keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();var original=(ShopItemDefinition[])typeof(ShopManager).GetField("items",F).GetValue(shop);int frame=Time.frameCount;double clock=Time.timeAsDouble;
  try
  {
   UnityEditor.EditorWindow.GetWindow(typeof(UnityEditor.EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();await Task.Delay(160);await Capture("MainMenu");Click(pages.transform.Find("MainMenu/Start").gameObject);Object.FindAnyObjectByType<EnemySpawner>().enabled=false;await Task.Delay(100);await Capture("CombatHUD");Finish();shop.Wallet.Add(100);
   var pool=new[]{original.First(x=>x.Payment==ShopPayment.Gold&&x.Buff.Effect==BuffEffect.Damage),original.First(x=>x.Payment==ShopPayment.CurrentHealth&&x.Buff.Effect==BuffEffect.Critical),original.First(x=>x.Payment==ShopPayment.MaxHealth&&x.Buff.Effect==BuffEffect.LifeSteal)};typeof(ShopManager).GetField("items",F).SetValue(shop,pool);
   foreach(var kind in new[]{ShopKind.Gold,ShopKind.Blood}){shop.TryPreviewRefresh(shop.SessionId,kind,out var q,out _);shop.TryRefresh(q.SessionId,q.Kind,q.Version,out _);}
   Check(stage.State==RunStageState.Shop&&Time.timeScale==1&&shop.Health.GetComponent<PlayerMovement>().enabled,"Shop movement enabled without ending managed session");
   foreach(var payment in new[]{ShopPayment.Gold,ShopPayment.CurrentHealth,ShopPayment.MaxHealth})
   {
    var offers=shop.GetOffers(payment==ShopPayment.Gold?ShopKind.Gold:ShopKind.Blood);var offer=offers.First(x=>x.Item.Payment==payment);int target=(payment==ShopPayment.Gold?0:3)+offers.ToList().IndexOf(offer);await Move(target);Check(world.Focus==target,"normal WASD reaches "+payment+" target");int gold=shop.Wallet.Balance,hp=shop.Health.CurrentHealth,max=shop.Health.MaxHealth;await Press();Check(offer.Sold&&(payment==ShopPayment.Gold?shop.Wallet.Balance==gold-offer.Item.Price:payment==ShopPayment.CurrentHealth?shop.Health.CurrentHealth==hp-offer.Item.Price:shop.Health.MaxHealth==max-offer.Item.Price),"F input commits "+payment+" purchase once");
   }
   await Capture("SceneShop");var old=shop.GetOffers(ShopKind.Gold).First().Id;await Move(6);await Press();Check(!shop.TryPurchase(shop.SessionId,old,out _),"refresh F invalidates old offer");await Move(7);await Press();Check(world.Focus==7,"independent blood refresh F and focus");
   stage.OpenSettings(stage.RunId,out var window);Vector2 position=shop.Health.transform.position;await Task.Delay(120);Check(Time.timeScale==0&&!world.Interact()&&(Vector2)shop.Health.transform.position==position,"settings pauses shop movement and interaction");stage.CloseSettings(stage.RunId,window);await Move(8);await Press();Check(stage.State==RunStageState.Combat&&stage.StageNumber==2&&!world.scenery.activeSelf,"F exit continues and clears scene shop");
   shop.Health.TakeDamage(100);await Task.Delay(100);await Capture("Result");Check(stage.State==RunStageState.Failed&&pages.transform.Find("Result").gameObject.activeSelf,"defeat result page active");int resultGold=stage.ResultGold;shop.Wallet.Add(4);stage.OpenSettings(stage.RunId,out window);stage.CloseSettings(stage.RunId,window);Check(stage.ResultGold==resultGold,"terminal resource snapshot stable through settings");Click(pages.transform.Find("Result/Retry").gameObject);Check(stage.State==RunStageState.Combat&&shop.Health.CurrentHealth==10&&shop.Wallet.Balance==0,"result retry resets run");stage.ReturnToMenu(stage.RunId,out _);Check(!world.scenery.activeSelf&&world.Focus==-1,"menu cleanup removes shop focus and scenery");Check(Time.frameCount>frame&&Time.timeAsDouble>clock,"LIVE frames="+(Time.frameCount-frame)+" time="+(Time.timeAsDouble-clock));
  }
  catch(Exception e){rows.Add("FAIL "+e);}
  finally{typeof(ShopManager).GetField("items",F).SetValue(shop,original);stage.ReturnToMenu(stage.RunId,out _);InputSystem.RemoveDevice(keyboard);prior?.MakeCurrent();Application.runInBackground=background;Result=string.Join("\n",rows);System.IO.File.WriteAllText("Reports/Task007G/KeyChecks.txt",Result);}
 }
}
