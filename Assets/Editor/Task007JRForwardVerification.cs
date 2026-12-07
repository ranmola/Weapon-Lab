using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using WeaponLab;
using Object=UnityEngine.Object;
public static class Task007JRForwardVerification
{
 public static string Result="Not run";
 public static async void Run(bool sentryOnly=false)
 {
  Result="Running";var rows=new List<string>();var stage=Object.FindFirstObjectByType<StageManager>();var shop=Object.FindFirstObjectByType<ShopManager>();var player=shop.Health;var spawner=Object.FindFirstObjectByType<EnemySpawner>();var weapon=player.GetComponent<PlayerAutoWeapon>();
  var p=BindingFlags.NonPublic|BindingFlags.Instance;var s=BindingFlags.NonPublic|BindingFlags.Static;
  foreach(var pair in new Dictionary<string,object>{{"stage",stage},{"shop",shop},{"player",player},{"spawner",spawner},{"weapon",weapon}})typeof(Task007JVerification).GetField(pair.Key,s).SetValue(null,pair.Value);
  Application.runInBackground=true;EditorApplication.isPaused=false;EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
  var rec=new GameObject("Native forward recorder").AddComponent<Task007JRRecorder>();int frame=Time.frameCount;double clock=Time.timeAsDouble;
  Action alive=()=>{if(!player.IsDead&&player.CurrentHealth<4)player.Heal(10);};player.Changed+=alive;
  try{
   stage.TryStartNewRun(stage.RunId,out _);
   foreach(var id in sentryOnly?new[]{"burst-sentry"}:new[]{"burst-sentry","prism-bastion","magnetic-interdictor","boss-zero-overseer"})
   for(int test=0;test<4;test++){
    typeof(Task007JVerification).GetMethod("Enter",s).Invoke(null,new object[]{id=="boss-zero-overseer"?15:14});
    var enemy=id=="boss-zero-overseer"?stage.CurrentBoss:(EnemyHealth)typeof(Task007JVerification).GetMethod("Spawn",s).Invoke(null,new object[]{id,new Vector2(3,0)});
    var skill=enemy.GetComponent<EnemySkill>();skill.cooldown=.05f;typeof(EnemyChase).GetField("moveSpeed",p).SetValue(enemy.GetComponent<EnemyChase>(),0f);
    if(id=="boss-zero-overseer")typeof(EnemySkill).GetField("moveNumber",p).SetValue(skill,1);
    var body=enemy.GetComponent<Rigidbody2D>();body.position=Vector2.zero;body.transform.position=body.position;
    Vector2 direction=new[]{Vector2.right,Vector2.left,Vector2.up,Vector2.down}[test];var target=player.GetComponent<Rigidbody2D>();target.position=direction*(id=="burst-sentry"?5:3);target.transform.position=target.position;Physics2D.SyncTransforms();
    var a=enemy.GetComponent<ActorAnimation>();a.source.flipX=test%2==1;rec.Segment="Forward_"+id+"_"+test;
    Camera.main.GetComponent<ArenaCameraFollow>().SnapToPlayer();
    if(sentryOnly){Camera.main.GetComponent<ArenaCameraFollow>().enabled=false;Camera.main.transform.position=new Vector3(target.position.x*.5f,target.position.y*.5f,Camera.main.transform.position.z);}
    await Task.Delay(1780);
    float dot=1;for(int i=0;i<a.Parts.Length;i++)if(a.articulatedRoles[i]==ActorPartRole.Barrel)dot=Mathf.Min(dot,Vector2.Dot(a.WorldPartForward(i),skill.AimDirection));
    var shots=Object.FindObjectsByType<EnemyProjectile>(FindObjectsSortMode.None).Where(x=>typeof(EnemyProjectile).GetField("skill",p).GetValue(x)==skill).ToArray();
    float shotDot=shots.Length==0?-1:shots.Max(x=>Vector2.Dot(x.GetComponent<Rigidbody2D>().linearVelocity.normalized,skill.AimDirection));
    rows.Add((dot>.999f&&shotDot>.99f?"PASS ":"FAIL ")+id+" dir="+test+" flip="+a.source.flipX+" actualWorldDot="+dot.ToString("F6")+" shotDot="+shotDot.ToString("F6")+" frame="+Time.frameCount);
   }
   rows.Add("LIVE frames="+(Time.frameCount-frame)+" scaledSeconds="+(Time.timeAsDouble-clock));
  }catch(Exception ex){rows.Add("FAIL "+ex);}
  finally{player.Changed-=alive;stage.ReturnToMenu(stage.RunId,out _);rec.Recording=false;File.WriteAllLines("Reports/Task007J-R/ForwardFrames.csv",rec.Rows);Object.Destroy(rec.gameObject);Result=string.Join("\n",rows);File.WriteAllText(sentryOnly?"Reports/Task007J-R/SentryVisibleChecks.txt":"Reports/Task007J-R/ForwardChecks.txt",Result);Camera.main.GetComponent<ArenaCameraFollow>().enabled=true;}
 }
}
