using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using WeaponLab;
using Object=UnityEngine.Object;
public sealed class Task007JRRecorder : MonoBehaviour
{
    public string Segment="Menu";
    public bool Recording=true;
    public readonly List<string> Rows=new List<string>();
    private IEnumerator Start()
    {
        int index=0;
        while(Recording)
        {
            yield return new WaitForEndOfFrame();
            var image=ScreenCapture.CaptureScreenshotAsTexture();var target=RenderTexture.GetTemporary(960,540);
            Graphics.Blit(image,target);var before=RenderTexture.active;RenderTexture.active=target;
            var frame=new Texture2D(960,540,TextureFormat.RGB24,false);frame.ReadPixels(new Rect(0,0,960,540),0,0);frame.Apply();RenderTexture.active=before;
            string file="Captures/Task007J-R/Frames/"+(index++).ToString("D5")+"_"+Segment+".jpg";File.WriteAllBytes(file,frame.EncodeToJPG(80));
            Rows.Add(file+","+Time.frameCount+","+Time.timeAsDouble.ToString("F6")+","+Time.realtimeSinceStartupAsDouble.ToString("F6"));
            Destroy(image);Destroy(frame);RenderTexture.ReleaseTemporary(target);yield return new WaitForSecondsRealtime(.14f);
        }
    }
}

public static class Task007JRVerification
{
 public static string Result="Not run";
 static readonly BindingFlags P=BindingFlags.Instance|BindingFlags.NonPublic,S=BindingFlags.Static|BindingFlags.NonPublic;
 static StageManager stage;static ShopManager shop;static EnemySpawner spawner;static PlayerHealth player;static PlayerAutoWeapon weapon;
 static List<string> rows=new List<string>();
 static void Set(object o,string name,object value)=>o.GetType().GetField(name,P).SetValue(o,value);
 static void Prop(object o,string name,object value)=>o.GetType().GetProperty(name).GetSetMethod(true).Invoke(o,new[]{value});
 static void Check(bool ok,string text)=>rows.Add((ok?"PASS ":"FAIL ")+text+" frame="+Time.frameCount+" t="+Time.timeAsDouble.ToString("F3"));
 static void Enter(int n){typeof(Task007JVerification).GetMethod("Enter",S).Invoke(null,new object[]{n});}
 static EnemyHealth Spawn(string id,Vector2 pos)=>(EnemyHealth)typeof(Task007JVerification).GetMethod("Spawn",S).Invoke(null,new object[]{id,pos});
 static void Position(Component obj,Vector2 pos){var b=obj.GetComponent<Rigidbody2D>();b.position=pos;b.transform.position=pos;b.linearVelocity=Vector2.zero;Physics2D.SyncTransforms();}
 public static async void Run()
 {
  if(Result=="Running")return;Result="Running";rows.Clear();Directory.CreateDirectory("Captures/Task007J-R/Frames");
  stage=Object.FindFirstObjectByType<StageManager>();shop=Object.FindFirstObjectByType<ShopManager>();spawner=Object.FindFirstObjectByType<EnemySpawner>();player=shop.Health;weapon=player.GetComponent<PlayerAutoWeapon>();
  foreach(var pair in new Dictionary<string,object>{{"stage",stage},{"shop",shop},{"spawner",spawner},{"player",player},{"weapon",weapon}})typeof(Task007JVerification).GetField(pair.Key,S).SetValue(null,pair.Value);
  Application.runInBackground=true;EditorApplication.isPaused=false;EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
  var recorder=new GameObject("007JR Recorder").AddComponent<Task007JRRecorder>();StageConfig config=null;int capacity=0;Action observed=null;int first=Time.frameCount;double clock=Time.timeAsDouble;
  try{
   stage.TryStartNewRun(stage.RunId,out _);Enter(14);recorder.Segment="Damage";
   var e=Spawn("prism-bastion",new Vector2(3,0));var skill=e.GetComponent<EnemySkill>();skill.cooldown=100;await Task.Delay(700);
   int hp=e.CurrentHealth;int actual=e.ApplyDamage(10);Check(actual==5&&hp-e.CurrentHealth==5,"closed 10 input deducts/returns5");
   Prop(skill,"State",EnemySkillState.Warning);hp=e.CurrentHealth;actual=e.ApplyDamage(10);Check(actual==10&&hp-e.CurrentHealth==10,"open 10 deducts/returns10");
   skill.archetype=EnemyArchetype.Overseer;Prop(skill,"Phase",3);Set(skill,"overheatActive",true);hp=e.CurrentHealth;actual=e.ApplyDamage(10);Check(actual==12&&hp-e.CurrentHealth==12,"overheat 10 deducts/returns12");
   skill.archetype=EnemyArchetype.Bastion;Prop(skill,"State",EnemySkillState.Cooling);Set(e,"damageRemainder",0d);hp=e.CurrentHealth;int a=e.ApplyDamage(1),b=e.ApplyDamage(1);Check(a==0&&b==1&&hp-e.CurrentHealth==1,"consecutive unit inputs preserve half-damage remainder");
   Prop(e,"CurrentHealth",3);int deaths=0;e.Died+=dead=>deaths++;actual=e.ApplyDamage(10);int again=e.ApplyDamage(10);Check(actual==3&&e.CurrentHealth==0&&deaths==1&&again==0,"lethal return matches actual3 and death once");
   Enter(14);recorder.Segment="Capacity";config=(StageConfig)typeof(EnemySpawner).GetField("stageConfig",P).GetValue(spawner);capacity=config.MaximumEnemies;Set(config,"maximumEnemies",1);
   e=Spawn("rogue-patrol",new Vector2(4,0));var courier=AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Data/Enemies007J/fleeing-courier.asset");
   Func<bool> courierTry=()=>(bool)typeof(EnemySpawner).GetMethod("SpawnDefinition",P).Invoke(spawner,new object[]{courier});
   Check(!courierTry()&&spawner.ReinforcementCount==1,"full shared capacity rejects courier");Set(spawner,"courierPending",true);Set(spawner,"courierNext",0f);Set(spawner,"courierAttempts",0);typeof(EnemySpawner).GetMethod("Update",P).Invoke(spawner,null);
   Check(!(bool)typeof(EnemySpawner).GetField("courierSpawned",P).GetValue(spawner),"capacity failure does not consume unique success");e.RetireWithoutRewards();Set(spawner,"courierNext",0f);typeof(EnemySpawner).GetMethod("Update",P).Invoke(spawner,null);
   Check(spawner.GetComponentsInChildren<EnemySkill>().Any(x=>x.archetype==EnemyArchetype.Courier&&!x.Health.IsDead)&&spawner.ReinforcementCount==1,"available slot enables finite retry");Check(!courierTry(),"one successful courier per stage");
   foreach(var old in spawner.GetComponentsInChildren<EnemyHealth>())if(!old.IsDead)old.RetireWithoutRewards();
   var pod=Spawn("pod",new Vector2(4,0));await Task.Delay(700);var podSkill=pod.GetComponent<EnemySkill>();
   var invalid=ScriptableObject.CreateInstance<EnemyDefinition>();Check(!spawner.ReplaceWithDrone(podSkill,invalid)&&!pod.IsDead,"invalid hatch replacement preserves living pod");Object.Destroy(invalid);
   var drone=AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Data/Enemies007J/drone.asset");
   Check(spawner.ReplaceWithDrone(podSkill,drone)&&pod.IsDead&&spawner.ReinforcementCount==1,"full-capacity pod exchange registers one drone without reward");
   Set(config,"maximumEnemies",capacity);config=null;
   foreach(var id in new[]{"burst-sentry","prism-bastion","magnetic-interdictor"}){
    Enter(14);recorder.Segment=id+"Aim";e=Spawn(id,new Vector2(3,0));skill=e.GetComponent<EnemySkill>();skill.cooldown=.1f;Set(e.GetComponent<EnemyChase>(),"moveSpeed",0f);
    Position(player,Vector2.zero);await Task.Delay(1900);Vector2 firstAim=skill.AimDirection;Position(player,new Vector2(3,-3));await Task.Delay(2500);Check(Vector2.Dot(firstAim,skill.AimDirection)<.8f,id+" locks different aim directions with upright body");
   }
   Enter(10);recorder.Segment="HiveLayers";await Task.Delay(3000);
   Enter(15);recorder.Segment="Boss15P2";e=stage.CurrentBoss;skill=e.GetComponent<EnemySkill>();skill.cooldown=.1f;Set(e.GetComponent<EnemyChase>(),"moveSpeed",0f);foreach(var c in e.GetComponentsInChildren<EnemyContactDamage>())c.enabled=false;Position(e,new Vector2(3,0));e.TakeDamage(e.CurrentHealth-e.MaximumHealth*6/10);
   bool warning=false,laser=false,bomb=false;int laserHits=0,bombHits=0,lastHp=player.CurrentHealth;
   observed=()=>{if(player.CurrentHealth<lastHp){var zones=Object.FindObjectsByType<EnemyDanger>(FindObjectsSortMode.None);if(zones.Any(z=>(bool)typeof(EnemyDanger).GetField("beam",P).GetValue(z)))laserHits++;else bombHits++;}lastHp=player.CurrentHealth;if(!player.IsDead&&player.CurrentHealth<5)player.Heal(10);lastHp=player.CurrentHealth;};player.Changed+=observed;
   for(int i=0;i<600;i++){foreach(var zone in Object.FindObjectsByType<EnemyDanger>(FindObjectsSortMode.None)){bool beam=(bool)typeof(EnemyDanger).GetField("beam",P).GetValue(zone);bool preview=(bool)typeof(EnemyDanger).GetField("warningOnly",P).GetValue(zone);warning|=preview;laser|=beam&&!preview;bomb|=!beam;}await Task.Delay(20);}
   Check(warning&&laser&&laserHits>0,"P2 cross laser actual preview, release and player hit");Check(bomb&&bombHits>0,"P2 three-point bombardment actual zones and player hit");Check(skill.Phase==2,"P2 identity stable during physical samples");
   Check(Time.frameCount>first+100&&Time.timeAsDouble>clock+10,"LIVE frames="+(Time.frameCount-first)+" scaled="+(Time.timeAsDouble-clock));
  }catch(Exception ex){rows.Add("FAIL "+ex);}
  finally{if(config!=null)Set(config,"maximumEnemies",capacity);if(observed!=null)player.Changed-=observed;stage.ReturnToMenu(stage.RunId,out _);recorder.Recording=false;File.WriteAllLines("Reports/Task007J-R/Frames.csv",recorder.Rows);Object.Destroy(recorder.gameObject);Result=string.Join("\n",rows);File.WriteAllText("Reports/Task007J-R/KeyChecks.txt",Result);}
 }
}
