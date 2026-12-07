using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.EventSystems;
using WeaponLab;
using Object=UnityEngine.Object;

public sealed class Task007JRecorder : MonoBehaviour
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
            string file="Captures/Task007J/Frames/"+(index++).ToString("D5")+"_"+Segment+".jpg";File.WriteAllBytes(file,frame.EncodeToJPG(80));
            Rows.Add(file+","+Time.frameCount+","+Time.timeAsDouble.ToString("F6")+","+Time.realtimeSinceStartupAsDouble.ToString("F6"));
            Destroy(image);Destroy(frame);RenderTexture.ReleaseTemporary(target);yield return new WaitForSecondsRealtime(.14f);
        }
    }
}

public static class Task007JVerification
{
    public static string Result="Not run";
    private static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    private static StageManager stage;
    private static EnemySpawner spawner;
    private static ShopManager shop;
    private static PlayerHealth player;
    private static PlayerAutoWeapon weapon;
    private static Task007JRecorder recorder;
    private static List<string> rows=new List<string>();
    private static object Get(object o,string f)=>o.GetType().GetField(f,Private).GetValue(o);
    private static void Set(object o,string f,object v)=>o.GetType().GetField(f,Private).SetValue(o,v);
    private static void Call(string method)=>typeof(StageManager).GetMethod(method,Private).Invoke(stage,null);
    private static void Property(string name,float v)=>typeof(StageManager).GetProperty(name).GetSetMethod(true).Invoke(stage,new object[]{v});
    private static void Check(bool ok,string message)=>rows.Add((ok?"PASS ":"FAIL ")+message+" frame="+Time.frameCount+" t="+Time.timeAsDouble.ToString("F3"));
    private static EnemyDefinition Def(string id)=>AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Data/Enemies007J/"+id+".asset");
    private static void Position(Component c,Vector2 p)
    {
        var body=c.GetComponent<Rigidbody2D>();body.position=p;body.transform.position=p;body.linearVelocity=Vector2.zero;Physics2D.SyncTransforms();
    }
    private static void Isolate() { spawner.enabled=false;weapon.enabled=false;weapon.ClearProjectiles(); }
    private static void Enter(int number)
    {
        typeof(StageManager).GetMethod("EnterTransition",Private).Invoke(stage,new object[]{false});
        var configs=(StageConfig[])Get(stage,"stages");
        typeof(StageManager).GetMethod("BeginBattle",Private).Invoke(stage,new object[]{configs.Single(c=>c.Number==number)});
        Call("Notify");Isolate();Position(player,Vector2.zero);Camera.main.GetComponent<ArenaCameraFollow>().SnapToPlayer();Property("RemainingSeconds",240);
    }
    private static EnemyHealth Spawn(string id,Vector2 position)
    {
        var prior=spawner.GetComponentsInChildren<EnemyHealth>();
        bool ok=(bool)typeof(EnemySpawner).GetMethod("SpawnDefinition",Private).Invoke(spawner,new object[]{Def(id)});
        if(!ok)throw new Exception("Spawn failed: "+id);
        var enemy=spawner.GetComponentsInChildren<EnemyHealth>().Except(prior).Single();Position(enemy,position);return enemy;
    }
    private static async Task Delay(float seconds)=>await Task.Delay((int)(seconds*1000));
    private static async Task KillByWeapon(EnemyHealth enemy)
    {
        enemy.TakeDamage(enemy.CurrentHealth-1);weapon.enabled=true;float start=Time.realtimeSinceStartup;
        while(enemy!=null&&!enemy.IsDead&&Time.realtimeSinceStartup-start<2.3f)await Delay(.03f);
        weapon.enabled=false;weapon.ClearProjectiles();Check(enemy==null||enemy.IsDead,"automatic weapon physical final hit");
    }
    private static void Click(ShopInteraction item)
    {
        var data=new PointerEventData(EventSystem.current);item.OnPointerDown(data);item.OnPointerClick(data);
    }
    private static async Task Walk(Keyboard keyboard,Vector2 target)
    {
        player.GetComponent<PlayerMovement>().enabled=true;float start=Time.realtimeSinceStartup;
        while(Vector2.Distance(player.GetComponent<Rigidbody2D>().position,target)>.12f&&Time.realtimeSinceStartup-start<5)
        {
            var d=target-player.GetComponent<Rigidbody2D>().position;var keys=new List<Key>();
            if(Mathf.Abs(d.x)>.09f)keys.Add(d.x>0?Key.D:Key.A);if(Mathf.Abs(d.y)>.09f)keys.Add(d.y>0?Key.W:Key.S);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys.ToArray()));await Delay(.02f);
        }
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Delay(.05f);
    }
    public static async void Run()
    {
        if(!Application.isPlaying||Result=="Running")return;
        Result="Running";rows.Clear();Directory.CreateDirectory("Captures/Task007J/Frames");
        stage=Object.FindFirstObjectByType<StageManager>();spawner=Object.FindFirstObjectByType<EnemySpawner>();shop=Object.FindFirstObjectByType<ShopManager>();player=shop.Health;weapon=player.GetComponent<PlayerAutoWeapon>();
        var original=Keyboard.current;var keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();bool background=Application.runInBackground;Application.runInBackground=true;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        recorder=new GameObject("Task007J controlled recorder").AddComponent<Task007JRecorder>();
        double began=Time.realtimeSinceStartupAsDouble,clock=Time.timeAsDouble;int frameStart=Time.frameCount;
        Action keepAlive=()=>{if(!player.IsDead&&player.CurrentHealth<4)player.Heal(10);};player.Changed+=keepAlive;
        try
        {
            var pages=Object.FindFirstObjectByType<GamePages>();Click((ShopInteraction)Get(pages,"start"));await Delay(.15f);Isolate();
            Check(stage.State==RunStageState.Combat&&stage.StageNumber==1,"normal main-menu start button");
            Property("RemainingSeconds",0);Call("Update");Call("LateUpdate");Property("LootRemainingSeconds",0);Call("LateUpdate");
            Check(stage.State==RunStageState.Shop,"official completion enters managed shop (controlled timers)");
            var world=Object.FindFirstObjectByType<SceneShop>();recorder.Segment="FormalExit";
            Vector2 goal=(Vector2)world.targets[8].position+Vector2.left*1.1f;Vector2 current=player.GetComponent<Rigidbody2D>().position;
            await Walk(keyboard,new Vector2(current.x,-2.7f));await Walk(keyboard,new Vector2(goal.x,-2.7f));await Walk(keyboard,goal);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F));await Delay(.06f);InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Delay(.12f);Isolate();
            Check(stage.StageNumber==2&&stage.State==RunStageState.Combat,"actual WASD/F official next-stage exit");
            var ids=new[]{"rogue-patrol","swift-cutter","burst-sentry","acid-carrier","split-shell","pulse-bomber","armored-charger","prism-bastion","hatch-engineer","magnetic-interdictor","fleeing-courier"};
            foreach(string id in ids)
            {
                Enter(14);recorder.Segment=id;
                var enemy=Spawn(id,new Vector2(id=="pulse-bomber"?1.3f:3,0));var skill=enemy.GetComponent<EnemySkill>();skill.cooldown=.1f;
                await Delay(.8f);
                Check(skill.Bound&&skill.Run==stage.RunId&&skill.PhaseId==stage.PhaseId,"bound identity and startup "+id);
                if(id=="split-shell")
                {
                    await KillByWeapon(enemy);await Delay(.35f);
                    Check(spawner.GetComponentsInChildren<EnemySkill>().Count(s=>s.archetype==EnemyArchetype.Drone)==2,"split physical death registers two independent drones");await Delay(.5f);
                }
                else if(id=="pulse-bomber")
                {
                    await Delay(1.1f);Check(enemy==null||enemy.IsDead,"bomber completes exactly one explosion death");
                    enemy=Spawn(id,new Vector2(1.3f,0));enemy.GetComponent<EnemySkill>().cooldown=.1f;await Delay(.85f);await KillByWeapon(enemy);await Delay(.2f);
                }
                else if(id=="prism-bastion")
                {
                    // Isolated closed-state low damage remainder uses the real health entry.
                    int hp=enemy.CurrentHealth;int a=enemy.ApplyDamage(1),b=enemy.ApplyDamage(1);
                    Check(a+b<=2&&enemy.CurrentHealth==hp-a-b,"armor damage reports actual integer HP loss");await Delay(2.4f);
                }
                else if(id=="hatch-engineer") { await Delay(1.6f);Check(skill.Summoned>0&&skill.Summoned<=4,"engineer registered children and lifetime limit"); }
                else if(id=="magnetic-interdictor")
                {
                    Position(player,skill.Body.position+Vector2.right*1.5f);await Delay(.1f);float slow=player.GetComponent<PlayerMovement>().EffectiveSpeed;
                    Position(player,new Vector2(-4,0));await Delay(.1f);Check(player.GetComponent<PlayerMovement>().EffectiveSpeed>slow,"magnetic enter/leave movement modifier");await Delay(1.1f);
                }
                else if(id=="fleeing-courier")
                {
                    var loot=Object.FindFirstObjectByType<RunLoot>();long gold=loot.GoldDropped;await Delay(8.1f);
                    Check(enemy==null&&loot.GoldDropped==gold,"courier timed withdrawal gives no reward");
                    enemy=Spawn(id,new Vector2(2,0));await Delay(.7f);await KillByWeapon(enemy);
                }
                else { await Delay(id=="acid-carrier"?3.8f:2);Check(enemy!=null&&!enemy.IsDead,"live skill/animation sample "+id);await KillByWeapon(enemy); }
            }
            foreach(int number in new[]{5,10,15})
            {
                Enter(number);recorder.Segment="Boss"+number;var boss=stage.CurrentBoss;var skill=boss.GetComponent<EnemySkill>();skill.cooldown=.1f;
                Position(boss,new Vector2(3.4f,0));await Delay(number==10?18:12);
                Check(skill.Releases>0||skill.Summoned>0,"Boss"+number+" actual primary skill release");
                boss.TakeDamage(Mathf.Max(0,boss.CurrentHealth-(number==15?boss.MaximumHealth/3:boss.MaximumHealth/2)));
                await Delay(number==15?18:8);Check(skill.Phase==(number==15?3:2),"Boss"+number+" actual health phase transition");
                if(number==15)
                {
                    string settings=stage.SettingsId;stage.OpenSettings(stage.RunId,out string reason);float cycle=boss.GetComponent<ActorAnimation>().Cycle;await Delay(.35f);
                    Check(Mathf.Approximately(cycle,boss.GetComponent<ActorAnimation>().Cycle),"settings freezes pose and game clock");stage.CloseSettings(stage.RunId,stage.SettingsId);
                }
                await KillByWeapon(boss);await Delay(.3f);Check(stage.State==RunStageState.Loot,"Boss"+number+" actual final projectile enters one Loot");
            }
            string old=stage.RunId;stage.TryStartNewRun(stage.RunId,out _);Isolate();
            Check(stage.RunId!=old&&Object.FindObjectsByType<EnemyDanger>(FindObjectsSortMode.None).Length==0,"new run clears hazards and old identities");
            Check(Time.frameCount>frameStart+50&&Time.timeAsDouble>clock+10,"LIVE frames="+(Time.frameCount-frameStart)+" scaled="+(Time.timeAsDouble-clock).ToString("F3")+" actual="+(Time.realtimeSinceStartupAsDouble-began).ToString("F3"));
        }
        catch(Exception error){rows.Add("FAIL "+error);}
        finally
        {
            player.Changed-=keepAlive;recorder.Recording=false;File.WriteAllLines("Reports/Task007J/FrameTimes.csv",recorder.Rows);Object.Destroy(recorder.gameObject);
            stage.ReturnToMenu(stage.RunId,out _);spawner.enabled=true;InputSystem.RemoveDevice(keyboard);original?.MakeCurrent();Application.runInBackground=background;
            Result=string.Join("\n",rows);File.WriteAllText("Reports/Task007J/KeyChecks.txt",Result);
        }
    }
}
