using System;using System.Linq;using System.Reflection;using System.Threading.Tasks;using UnityEngine;using WeaponLab;using Object=UnityEngine.Object;
public static class Task007GR3Display
{
 public static string Result="Not run";
 static BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance;
 static async Task Capture(string name){ScreenCapture.CaptureScreenshot("Captures/Task007G-R3/"+name+".png");await Task.Delay(180);}
 static void Place(Rigidbody2D body,Vector2 p){body.position=p;body.transform.position=p;body.linearVelocity=Vector2.zero;}
 public static async void Run()
 {
  var stage=Object.FindAnyObjectByType<StageManager>();var shop=Object.FindAnyObjectByType<ShopManager>();var world=Object.FindAnyObjectByType<SceneShop>();var spawner=Object.FindAnyObjectByType<EnemySpawner>();bool bg=Application.runInBackground;Application.runInBackground=true;
  Action<string,object> set=(n,v)=>typeof(StageManager).GetProperty(n).GetSetMethod(true).Invoke(stage,new[]{v});Action<string> call=n=>typeof(StageManager).GetMethod(n,F).Invoke(stage,null);
  try{
   stage.TryStartNewRun(stage.RunId,out _);spawner.enabled=false;foreach(var d in Object.FindAnyObjectByType<ConceptHUD>().definitions.Where(d=>d.Effect==BuffEffect.Damage||d.Effect==BuffEffect.RapidFire||d.Effect==BuffEffect.Scatter||d.Effect==BuffEffect.Penetration||d.Effect==BuffEffect.Shield||d.Effect==BuffEffect.Critical))shop.Buffs.TryAddBuff(d.Id,out _);
   set("RemainingSeconds",0f);call("Update");call("LateUpdate");set("LootRemainingSeconds",0f);call("LateUpdate");shop.Wallet.Add(74);var body=shop.Health.GetComponent<Rigidbody2D>();Place(body,(Vector2)world.targets[0].position+new Vector2(-1,-.6f));await Task.Delay(80);await Capture("ShopGold");Place(body,(Vector2)world.targets[3].position+new Vector2(1,-.6f));await Task.Delay(80);await Capture("ShopBlood");stage.OpenSettings(stage.RunId,out var window);await Task.Delay(80);await Capture("Settings");stage.CloseSettings(stage.RunId,window);
   stage.TryStartNewRun(stage.RunId,out _);foreach(var d in Object.FindAnyObjectByType<ConceptHUD>().definitions.Where(d=>d.Effect==BuffEffect.Damage||d.Effect==BuffEffect.RapidFire||d.Effect==BuffEffect.Scatter||d.Effect==BuffEffect.Penetration||d.Effect==BuffEffect.Shield||d.Effect==BuffEffect.Critical))shop.Buffs.TryAddBuff(d.Id,out _);shop.Wallet.Add(74);
   typeof(StageManager).GetMethod("EnterTransition",F).Invoke(stage,new object[]{false});var cfg=UnityEditor.AssetDatabase.FindAssets("t:StageConfig").Select(g=>UnityEditor.AssetDatabase.LoadAssetAtPath<StageConfig>(UnityEditor.AssetDatabase.GUIDToAssetPath(g))).First(c=>c.Number==5);typeof(StageManager).GetMethod("BeginBattle",F).Invoke(stage,new object[]{cfg});Place(body,new Vector2(0,-10));Camera.main.GetComponent<ArenaCameraFollow>().SnapToPlayer();var boss=stage.CurrentBoss;Place(boss.GetComponent<Rigidbody2D>(),new Vector2(0,-6.5f));typeof(EnemyChase).GetField("moveSpeed",F).SetValue(boss.GetComponent<EnemyChase>(),.05f);spawner.enabled=true;
   var loot=Object.FindAnyObjectByType<RunLoot>();((Action)typeof(RunLoot).GetMethod("CaptureDeath",F).Invoke(loot,new object[]{2,new Vector2(-1,-9)}))();float start=Time.time;while(Time.time-start<4.1f)await Task.Delay(25);
   foreach(var pair in new[]{("normalPrefab",new Vector2(-4,-8)),("fastPrefab",new Vector2(4,-9)),("elitePrefab",new Vector2(3,-7))}){var prefab=(EnemyChase)typeof(EnemySpawner).GetField(pair.Item1,F).GetValue(spawner);bool spawned=(bool)typeof(EnemySpawner).GetMethod("SpawnPrefab",F).Invoke(spawner,new object[]{prefab});if(spawned){var list=(System.Collections.Generic.List<EnemyChase>)typeof(EnemySpawner).GetField("enemies",F).GetValue(spawner);Place(list.Last().GetComponent<Rigidbody2D>(),pair.Item2);}}
   await Task.Delay(50);typeof(Task007GR3Verification).GetMethod("Measure",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{"Combat"});await Capture("CombatHUD");shop.Health.TrySpendCurrentHealth(shop.Health.CurrentHealth-1);boss.TakeDamage(boss.CurrentHealth-5);await Task.Delay(50);await Capture("LowHealthHUD");Result="PASS targeted display recapture, real actor components/physical time. Boss HP="+boss.CurrentHealth+" frames="+Time.frameCount;
   shop.Health.TakeDamage(100);await Task.Delay(850);shop.Health.TakeDamage(100);await Task.Delay(80);await Capture("Failure");set("StageNumber",15);set("State",RunStageState.Victory);call("Notify");await Task.Delay(80);await Capture("Victory");
  }catch(Exception ex){Result="FAIL "+ex;}
  finally{stage.ReturnToMenu(stage.RunId,out _);Application.runInBackground=bg;System.IO.File.WriteAllText("Reports/Task007G-R3/DisplayCheck.txt",Result);}
 }
}
