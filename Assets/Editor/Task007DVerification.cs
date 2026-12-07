using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using WeaponLab;
using Object=UnityEngine.Object;
public static class Task007DVerification
{
 public static string Result="Not run";
 static StageManager stage;static ShopManager shop;static EnemySpawner spawn;static GamePages pages;static PlayerHealth hp;static PlayerAutoWeapon weapon;
 static BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance;
 static readonly List<string> rows=new List<string>();
 static void Check(bool ok,string label)=>rows.Add((ok?"PASS ":"FAIL ")+label);
 static object Field(object o,string name)=>o.GetType().GetField(name,F).GetValue(o);
 static void Set(object o,string name,object v)=>o.GetType().GetField(name,F).SetValue(o,v);
 static void Call(string name)=>typeof(StageManager).GetMethod(name,F).Invoke(stage,null);
 static void Zero(string name)=>typeof(StageManager).GetProperty(name).GetSetMethod(true).Invoke(stage,new object[]{0f});
 static void Click(string path){var go=pages.transform.Find(path).gameObject;var data=new PointerEventData(EventSystem.current);ExecuteEvents.Execute(go,data,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(go,data,ExecuteEvents.pointerClickHandler);}
 static void Isolate(){spawn.enabled=false;weapon.enabled=false;hp.GetComponent<PlayerMovement>().enabled=false;}
 static void Finish(){Zero("RemainingSeconds");Call("Update");Call("LateUpdate");Zero("LootRemainingSeconds");Call("LateUpdate");}
 static void To(int n){stage.TryStartNewRun(stage.RunId,out _);while(stage.StageNumber<n){if(stage.CurrentBoss!=null){stage.CurrentBoss.TakeDamage(100000);Call("LateUpdate");Zero("LootRemainingSeconds");Call("LateUpdate");}else Finish();if(!stage.TryContinue(stage.RunId,stage.PhaseId,shop.SessionId,out string reason))throw new Exception(reason);}Isolate();}
 static void Position(Rigidbody2D b,Vector2 p){b.transform.position=p;b.position=p;b.linearVelocity=Vector2.zero;Physics2D.SyncTransforms();}
 static async Task Wait(Func<bool> predicate,float timeout){float start=Time.realtimeSinceStartup;while(!predicate()&&Time.realtimeSinceStartup-start<timeout)await Task.Delay(15);}
 public static async void Run()
 {
  if(!Application.isPlaying||Result=="Running")return;Result="Running";rows.Clear();stage=Object.FindAnyObjectByType<StageManager>();shop=Object.FindAnyObjectByType<ShopManager>();spawn=Object.FindAnyObjectByType<EnemySpawner>();pages=Object.FindAnyObjectByType<GamePages>();hp=shop.Health;weapon=hp.GetComponent<PlayerAutoWeapon>();
  var original=(ShopItemDefinition[])Field(shop,"items");bool background=Application.runInBackground;Application.runInBackground=true;float originalVolume=AudioListener.volume;bool originalFullscreen=Screen.fullScreen;bool hadVolume=PlayerPrefs.HasKey("WeaponLab.Volume"),hadFullscreen=PlayerPrefs.HasKey("WeaponLab.Fullscreen");float savedVolume=PlayerPrefs.GetFloat("WeaponLab.Volume");int savedFullscreen=PlayerPrefs.GetInt("WeaponLab.Fullscreen");int frame=Time.frameCount;float began=Time.time;
  try
  {
   Check(stage.State==RunStageState.Preparing&&pages.transform.Find("MainMenu").gameObject.activeSelf&&Object.FindObjectsByType<EventSystem>().Length==1,"main menu default and single EventSystem");
   Click("MainMenu/Settings");Check(stage.SettingsOpen,"main menu opens settings through UI event");var slider=(UnityEngine.UI.Slider)Field(pages,"volume");slider.value=.37f;Check(Mathf.Abs(AudioListener.volume-.37f)<.001f&&Mathf.Abs(PlayerPrefs.GetFloat("WeaponLab.Volume")-.37f)<.001f,"volume slider applies AudioListener and saves preference");Click("SettingsPanel/Close");Click("MainMenu/Start");Isolate();
   float remain=stage.RemainingSeconds;Click("OpenSettings");string window=stage.SettingsId,run=stage.RunId;await Task.Delay(160);Check(stage.RemainingSeconds==remain&&Time.timeScale==0,"Combat settings freezes countdown");Click("SettingsPanel/Close");await Task.Delay(120);Check(!stage.SettingsOpen&&stage.RemainingSeconds<remain&&stage.RemainingSeconds>remain-.6f&&!stage.CloseSettings(run,window),"resume rebases clock and rejects stale settings window");
   Zero("RemainingSeconds");Call("Update");Call("LateUpdate");float loot=stage.LootRemainingSeconds;Click("OpenSettings");await Task.Delay(100);Check(stage.LootRemainingSeconds==loot&&stage.State==RunStageState.Loot,"Loot settings freezes independent timer");Click("SettingsPanel/Close");Zero("LootRemainingSeconds");Call("LateUpdate");
   var life=original.Single(x=>x.Buff.Id=="max-health");Check(original.Where(x=>x.Payment==ShopPayment.Gold).Select(x=>x.Price).OrderBy(x=>x).SequenceEqual(new[]{10,16,18,20,22,30}),"all six Gold prices wired in runtime catalog");
   Set(shop,"items",new[]{life});shop.TryPreviewRefresh(shop.SessionId,ShopKind.Gold,out var quote,out _);shop.TryRefresh(quote.SessionId,quote.Kind,quote.Version,out _);
   hp.TryReduceMaxHealth(2);hp.TrySpendCurrentHealth(3);shop.Wallet.Add(36);var offer=shop.GetOffers(ShopKind.Gold).Single();Check(offer.Item.Price==18&&shop.TryPurchase(shop.SessionId,offer.Id,out _)&&hp.CurrentHealth==5&&hp.MaxHealth==10&&hp.BonusMaxHealth==2&&hp.SacrificedMaxHealth==2,"real 18-Gold capacity purchase after sacrifice gives 5/10 without healing");shop.Buffs.Recalculate(out _);shop.Buffs.Recalculate(out _);Check(hp.MaxHealth==10&&hp.CurrentHealth==5&&GameObject.Find("HealthText").GetComponent<UnityEngine.UI.Text>().text=="HP 5 / 10","recalculation idempotent and HP HUD synchronized");
   shop.TryPreviewRefresh(shop.SessionId,ShopKind.Gold,out quote,out _);shop.TryRefresh(quote.SessionId,quote.Kind,quote.Version,out _);offer=shop.GetOffers(ShopKind.Gold).Single();int gold=shop.Wallet.Balance;
   shop.Wallet.Add(18);gold=shop.Wallet.Balance;int injected=0;
   Set(shop,"commitProbe",(Action<string>)(step=>{if(step=="AfterBuff"){injected++;throw new Exception("Expected007DCapacityRollback");}}));bool bought=shop.TryPurchase(shop.SessionId,offer.Id,out _);Set(shop,"commitProbe",null);shop.Buffs.TryGetBuff("max-health",out _,out int rank,out _);
   Check(injected==1&&!bought&&gold==shop.Wallet.Balance&&rank==1&&hp.MaxHealth==10&&hp.CurrentHealth==5&&hp.BonusMaxHealth==2&&hp.SacrificedMaxHealth==2&&!offer.Sold,"capacity transaction rollback restores Gold/rank/bonus/current/sacrifice/offer");
   string session=shop.SessionId;string oldOffer=offer.Id;shop.TryGetRefreshState(ShopKind.Gold,out int count,out _,out _);Click("OpenSettings");Check(!shop.TryPurchase(session,offer.Id,out _),"settings blocks underlying shop transaction");Click("SettingsPanel/Close");shop.TryGetRefreshState(ShopKind.Gold,out int afterCount,out _,out _);Check(shop.SessionId==session&&afterCount==count,"Shop settings preserves session and refresh count");Set(shop,"items",original);stage.TryContinue(stage.RunId,stage.PhaseId,session,out _);Isolate();Check(hp.MaxHealth==10&&hp.BonusMaxHealth==2&&hp.SacrificedMaxHealth==2&&hp.CurrentHealth==5,"capacity and sacrifice preserved across stages");
   hp.TakeDamage(1000);Check(stage.State==RunStageState.Failed&&pages.transform.Find("Result").gameObject.activeSelf&&stage.ResultReason=="生命值耗尽","failure page and understandable death reason");int frozen=stage.ResultGold;shop.Wallet.Add(2);Click("OpenSettings");Click("SettingsPanel/Close");Check(stage.ResultGold==frozen,"terminal resource snapshot stays frozen through settings");run=stage.RunId;Click("Result/Retry");Isolate();Check(hp.CurrentHealth==10&&hp.MaxHealth==10&&hp.BonusMaxHealth==0&&hp.SacrificedMaxHealth==0&&shop.Wallet.Balance==0&&!stage.TryStartNewRun(run,out _),"result restart restores all run resources and rejects old identity");
   Click("OpenSettings");window=stage.SettingsId;run=stage.RunId;Click("SettingsPanel/Menu");Check(stage.State==RunStageState.Preparing&&!stage.SettingsOpen&&stage.RunId!=run&&!stage.CloseSettings(run,window)&&!shop.TryPurchase(session,oldOffer,out _),"menu cleanup invalidates windows, shop requests and run");
   To(3);Set(spawn,"eliteCountdown",.01f);spawn.enabled=true;await Wait(()=>spawn.EliteCount==1,1);spawn.enabled=false;var elite=spawn.GetComponentsInChildren<EnemyHealth>().Single(x=>!x.IsDead&&x.GetComponent<EnemyKillReward>().Coins==8);Check(elite.MaximumHealth==24&&spawn.EliteCount==1,"stage three actual Elite006 spawn with 24 HP and eight-coin reward");elite.GetComponentInChildren<EnemyContactDamage>().enabled=false;Set(elite.GetComponent<EnemyChase>(),"moveSpeed",0f);Position(elite.GetComponent<Rigidbody2D>(),new Vector2(2.5f,0));weapon.TryFire();await Wait(()=>elite.CurrentHealth<24,1);Check(elite.CurrentHealth==23,"real player projectile damages elite");elite.TakeDamage(10000);Check(Object.FindAnyObjectByType<RunLoot>().GoldDropped==8,"elite death creates actual eight-Gold ground reward");
   foreach(int n in new[]{5,10,15})
   {
    To(n);var boss=stage.CurrentBoss;int expected=n==5?200:n==10?450:800;Set(spawn,"eliteCountdown",.01f);Set(spawn,"countdown",.01f);spawn.enabled=true;await Wait(()=>spawn.EliteCount>0&&spawn.ReinforcementCount>=2,1);spawn.enabled=false;
    Check(boss.MaximumHealth==expected&&spawn.EliteCount>0&&spawn.ReinforcementCount>=2&&spawn.SpawnBoss()==null,"Boss "+n+" unique with actual regular and elite reinforcements, configured HP "+expected);
    foreach(var e in spawn.GetComponentsInChildren<EnemyHealth>()){Set(e.GetComponent<EnemyChase>(),"moveSpeed",0f);e.GetComponentInChildren<EnemyContactDamage>().enabled=false;}
    Position(boss.GetComponent<Rigidbody2D>(),new Vector2(2.5f,0));Position(hp.GetComponent<Rigidbody2D>(),Vector2.zero);weapon.ResetForNewRun();weapon.TryFire();await Wait(()=>boss.CurrentHealth<expected,1);await Task.Delay(30);var fill=(UnityEngine.UI.Image)Field(pages,"bossFill");Check(Mathf.Abs(fill.fillAmount-(float)boss.CurrentHealth/expected)<.0001f&&pages.transform.Find("BossBar").gameObject.activeSelf,"Boss "+n+" graphic fill follows real projectile damage");
    if(n==5){Position(boss.GetComponent<Rigidbody2D>(),Vector2.zero);Position(hp.GetComponent<Rigidbody2D>(),new Vector2(3,0));boss.GetComponentInChildren<EnemyContactDamage>().enabled=true;Set(boss.GetComponent<BossAttack>(),"timer",.01f);await Wait(()=>hp.CurrentHealth<10,2);Check(hp.CurrentHealth==9,"Boss05 real dash Trigger contact damages player");}
    if(n==15){boss.TakeDamage(boss.CurrentHealth-400);await Task.Delay(40);var attack=boss.GetComponent<BossAttack>();float timer=(float)Field(attack,"timer");await Task.Delay(100);Check(attack.SecondPhase&&timer<=3.2f&&(float)Field(attack,"timer")<timer,"Boss15 crosses half health during Cooling and uses decreasing 3.2-second cooldown");}
    boss.TakeDamage(10000);await Task.Delay(50);Check(stage.State==RunStageState.Loot&&!spawn.IsStageRunning&&spawn.ActiveCount==0&&!pages.transform.Find("BossBar").gameObject.activeSelf,"Boss "+n+" death clears reinforcements, stops spawning, hides bar and retains Loot");
    if(n==15){Zero("LootRemainingSeconds");Call("LateUpdate");Check(stage.State==RunStageState.Victory&&pages.transform.Find("Result").gameObject.activeSelf,"final Loot ends in Victory page");Click("Result/Menu");Check(stage.State==RunStageState.Preparing,"Victory returns to main menu");}
   }
   Check(Time.frameCount>frame&&Time.time>began+1,"LIVE frames="+(Time.frameCount-frame)+" seconds="+(Time.time-began).ToString("F3"));
  }
  catch(Exception e){rows.Add("FAIL "+e);}
  finally
  {
   Set(shop,"commitProbe",null);Set(shop,"items",original);stage.ReturnToMenu(stage.RunId,out _);AudioListener.volume=originalVolume;Screen.fullScreen=originalFullscreen;
   if(hadVolume)PlayerPrefs.SetFloat("WeaponLab.Volume",savedVolume);else PlayerPrefs.DeleteKey("WeaponLab.Volume");if(hadFullscreen)PlayerPrefs.SetInt("WeaponLab.Fullscreen",savedFullscreen);else PlayerPrefs.DeleteKey("WeaponLab.Fullscreen");PlayerPrefs.Save();Application.runInBackground=background;
   Result=string.Join("\n",rows);System.IO.File.WriteAllText("Reports/Task007D/KeyChecks.txt",Result);
  }
 }
}
