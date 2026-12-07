using System;using System.Linq;using System.Reflection;using System.Threading.Tasks;using UnityEngine;using WeaponLab;using Object=UnityEngine.Object;
public static class Task007GR2DisplayCheck
{
 public static string Result="Not run";
 public static async void Run()
 {
  var stage=Object.FindAnyObjectByType<StageManager>();var shop=Object.FindAnyObjectByType<ShopManager>();var world=Object.FindAnyObjectByType<SceneShop>();var flags=BindingFlags.NonPublic|BindingFlags.Instance;bool bg=Application.runInBackground;Application.runInBackground=true;
  Action<string> call=n=>typeof(StageManager).GetMethod(n,flags).Invoke(stage,null);
  Action<string,float> number=(n,v)=>typeof(StageManager).GetProperty(n).GetSetMethod(true).Invoke(stage,new object[]{v});
  Func<string,Task> capture=async n=>{ScreenCapture.CaptureScreenshot("Captures/Task007G-R2/"+n+".png");await Task.Delay(180);};
  try{
   stage.TryStartNewRun(stage.RunId,out _);Object.FindAnyObjectByType<EnemySpawner>().enabled=false;number("RemainingSeconds",0);call("Update");call("LateUpdate");number("LootRemainingSeconds",0);call("LateUpdate");shop.Wallet.Add(100);
   var body=shop.Health.GetComponent<Rigidbody2D>();body.position=(Vector2)world.targets[0].position+Vector2.down*.95f;body.transform.position=body.position;await Task.Delay(100);await capture("ShopGold");body.position=(Vector2)world.targets[3].position+Vector2.down*.95f;body.transform.position=body.position;await Task.Delay(100);await capture("ShopBlood");
   stage.OpenSettings(stage.RunId,out var window);await Task.Delay(100);await capture("Settings");stage.CloseSettings(stage.RunId,window);
   stage.TryStartNewRun(stage.RunId,out _);Object.FindAnyObjectByType<EnemySpawner>().enabled=false;
   typeof(StageManager).GetMethod("EnterTransition",flags).Invoke(stage,new object[]{false});var config=UnityEditor.AssetDatabase.FindAssets("t:StageConfig").Select(g=>UnityEditor.AssetDatabase.LoadAssetAtPath<StageConfig>(UnityEditor.AssetDatabase.GUIDToAssetPath(g))).First(c=>c.Number==5);typeof(StageManager).GetMethod("BeginBattle",flags).Invoke(stage,new object[]{config});Object.FindAnyObjectByType<EnemySpawner>().enabled=false;stage.CurrentBoss.GetComponent<BossAttack>().enabled=false;stage.CurrentBoss.GetComponentInChildren<EnemyContactDamage>().enabled=false;
   await Task.Delay(100);await capture("CombatHUD");shop.Health.TakeDamage(100);await Task.Delay(850);shop.Health.TakeDamage(100);await Task.Delay(100);await capture("Failure");bool failed=stage.State==RunStageState.Failed;
   typeof(StageManager).GetProperty("StageNumber").GetSetMethod(true).Invoke(stage,new object[]{15});typeof(StageManager).GetProperty("State").GetSetMethod(true).Invoke(stage,new object[]{RunStageState.Victory});call("Notify");await Task.Delay(100);await capture("Victory");Result=(failed?"PASS":"FAIL")+" failure display after shield/invulnerability\n"+(stage.ResultStage==15?"PASS":"FAIL")+" display-only victory stage15 snapshot\nTargeted layout recapture only, no repeat transaction regression.";
  }catch(Exception ex){Result="FAIL "+ex;}
  finally{stage.ReturnToMenu(stage.RunId,out _);Application.runInBackground=bg;System.IO.File.WriteAllText("Reports/Task007G-R2/DisplayCheck.txt",Result);}
 }
}
