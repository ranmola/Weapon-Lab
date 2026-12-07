using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using WeaponLab;
using Object=UnityEngine.Object;

public static class Task007FVerification
{
    public static string Result="Not run";
    static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static readonly List<string> checks=new List<string>();
    static StageManager stage;static ShopManager shop;static EnemySpawner spawner;static PlayerAutoWeapon weapon;static GamePages pages;
    static void Check(bool value,string label)=>checks.Add((value?"PASS ":"FAIL ")+label);
    static void Set(object target,string field,object value)=>target.GetType().GetField(field,Flags).SetValue(target,value);
    static void Call(string method)=>typeof(StageManager).GetMethod(method,Flags).Invoke(stage,null);
    static void Zero(string property)=>typeof(StageManager).GetProperty(property).GetSetMethod(true).Invoke(stage,new object[]{0f});
    static void Click(GameObject go)
    {
        var data=new PointerEventData(EventSystem.current);
        ExecuteEvents.Execute(go,data,ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(go,data,ExecuteEvents.pointerClickHandler);
    }
    static void Finish()
    {
        Zero("RemainingSeconds");Call("Update");Call("LateUpdate");Zero("LootRemainingSeconds");Call("LateUpdate");
    }
    static void Position(Rigidbody2D body,Vector2 point){body.position=point;body.transform.position=point;body.linearVelocity=Vector2.zero;Physics2D.SyncTransforms();}
    static async Task Wait(Func<bool> predicate,float seconds)
    {
        float start=Time.realtimeSinceStartup;
        while(!predicate()&&Time.realtimeSinceStartup-start<seconds)await Task.Delay(15);
    }
    static async Task Capture(string name)
    {
        ScreenCapture.CaptureScreenshot("Captures/Task007F/"+name+".png");
        await Task.Delay(140);
    }
    public static async void Run()
    {
        if(!Application.isPlaying||Result=="Running")return;
        Result="Running";checks.Clear();
        stage=Object.FindAnyObjectByType<StageManager>();shop=Object.FindAnyObjectByType<ShopManager>();spawner=Object.FindAnyObjectByType<EnemySpawner>();pages=Object.FindAnyObjectByType<GamePages>();weapon=shop.Health.GetComponent<PlayerAutoWeapon>();
        var hub=Object.FindAnyObjectByType<CombatPresentation>();var loot=Object.FindAnyObjectByType<RunLoot>();
        bool background=Application.runInBackground;Application.runInBackground=true;
        float originalVolume=AudioListener.volume;bool savedVolume=PlayerPrefs.HasKey("WeaponLab.Volume");float pref=PlayerPrefs.GetFloat("WeaponLab.Volume");
        var oldKeyboard=Keyboard.current;Keyboard keyboard=null;int startFrame=Time.frameCount;double startTime=Time.timeAsDouble;
        try
        {
            var gameView=typeof(UnityEditor.EditorWindow).Assembly.GetType("UnityEditor.GameView");UnityEditor.EditorWindow.GetWindow(gameView).Focus();
            await Task.Delay(200);await Capture("MainMenu");
            Check(stage.State==RunStageState.Preparing&&pages.transform.Find("MainMenu").gameObject.activeInHierarchy,"main menu active and screenshot captured");
            Click(pages.transform.Find("MainMenu/Settings").gameObject);
            var slider=(UnityEngine.UI.Slider)typeof(GamePages).GetField("volume",Flags).GetValue(pages);slider.value=.24f;
            Check(Mathf.Abs(AudioListener.volume-.24f)<.001f,"settings slider controls new audio via AudioListener.volume");
            Click(pages.transform.Find("SettingsPanel/Close").gameObject);
            Click(pages.transform.Find("MainMenu/Start").gameObject);spawner.enabled=false;
            Set(loot,"healthProbability",1f);
            var normal=(EnemyChase)typeof(EnemySpawner).GetField("normalPrefab",Flags).GetValue(spawner);
            typeof(EnemySpawner).GetMethod("SpawnPrefab",Flags).Invoke(spawner,new object[]{normal});
            var enemy=spawner.GetComponentsInChildren<EnemyHealth>().First();Set(enemy.GetComponent<EnemyChase>(),"moveSpeed",0f);enemy.GetComponentInChildren<EnemyContactDamage>().enabled=false;
            Position(shop.Health.GetComponent<Rigidbody2D>(),Vector2.zero);Position(enemy.GetComponent<Rigidbody2D>(),new Vector2(2.5f,0));
            shop.Health.TakeDamage(1);await Wait(()=>enemy==null,3);
            Check(enemy==null&&loot.Kills==1&&hub.Counts[(int)FeedbackCue.Shot]>=3&&hub.Counts[(int)FeedbackCue.Hit]>=3&&hub.Counts[(int)FeedbackCue.Kill]==1,"actual automatic shots and physical collisions drive hit flash, kill effect and one death");
            keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();float moved=Time.realtimeSinceStartup;
            while(Time.realtimeSinceStartup-moved<.6f){InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.D));await Task.Delay(20);}
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Task.Delay(50);
            Check(loot.GoldCollected==2&&loot.HealthCollected==1&&shop.Health.CurrentHealth==10&&hub.Counts[(int)FeedbackCue.Gold]==1&&hub.Counts[(int)FeedbackCue.Health]==1,"WASD movement and actual pickup Triggers commit Gold, healing and feedback once");
            Set(loot,"healthProbability",.05f);
            shop.Buffs.TryAddBuff("shield",out _);
            Set(shop.Buffs,"shieldRun",null);
            typeof(BuffManager).GetMethod("BeginCombat",Flags).Invoke(shop.Buffs,new object[]{stage.RunId,stage.PhaseId});
            await Task.Delay(800);shop.Health.TakeDamage(1);
            Check(hub.Counts[(int)FeedbackCue.Shield]==1&&shop.Health.CurrentHealth==10,"shield feedback distinguished from HP loss interface check");
            await Task.Delay(800);shop.Health.TakeDamage(1);
            Check(hub.Counts[(int)FeedbackCue.Hurt]==2&&shop.Health.CurrentHealth==9,"actual HP loss drives separate actor/HUD feedback");
            Finish();shop.Wallet.Add(100);await Task.Delay(50);
            var offer=shop.GetOffers(ShopKind.Gold).First(x=>shop.CanPurchase(shop.SessionId,x.Id,out _));int slot=shop.GetOffers(ShopKind.Gold).ToList().IndexOf(offer);
            Click(shop.transform.gameObject.scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<Transform>(true)).First(x=>x.name=="ShopCard"+slot).gameObject);
            Check(offer.Sold&&hub.Counts[(int)FeedbackCue.Purchase]==1,"EventSystem purchase commits offer then success sound and UI message");
            await Capture("DualShop");
            while(stage.StageNumber<5)
            {
                stage.TryContinue(stage.RunId,stage.PhaseId,shop.SessionId,out _);
                if(stage.StageNumber<5)Finish();
            }
            spawner.enabled=false;var boss=stage.CurrentBoss;
            foreach(var e in spawner.GetComponentsInChildren<EnemyHealth>()){Set(e.GetComponent<EnemyChase>(),"moveSpeed",0f);e.GetComponentInChildren<EnemyContactDamage>().enabled=false;}
            Position(shop.Health.GetComponent<Rigidbody2D>(),Vector2.zero);Position(boss.GetComponent<Rigidbody2D>(),new Vector2(2.7f,1));
            Set(boss.GetComponent<BossAttack>(),"timer",.01f);weapon.ResetForNewRun();
            await Wait(()=>boss.GetComponent<BossAttack>().State==BossMoveState.Warning,1);await Task.Delay(160);
            await Capture("BossCombat");
            Check(boss.CurrentHealth<boss.MaximumHealth&&pages.transform.Find("BossBar").gameObject.activeInHierarchy&&hub.Counts[(int)FeedbackCue.Warning]>0,"Boss target remains hittable, warning and graph bar visible in actual Game View");
            CombatPresentation.Emit(shop.Health,FeedbackCue.Shot,shop.Health.transform.position);
            stage.TryStartNewRun(stage.RunId,out _);
            Check(hub.ActiveEffects==0&&hub.PlayingVoices==0,"restart clears active effects and sounds");
            CombatPresentation.Emit(shop.Health,FeedbackCue.Shot,shop.Health.transform.position);
            stage.ReturnToMenu(stage.RunId,out _);
            Check(hub.ActiveEffects==0&&hub.PlayingVoices==0&&stage.State==RunStageState.Preparing,"return to main menu clears effects, voices and gameplay");
            Check(Time.frameCount>startFrame&&Time.timeAsDouble>startTime+2,"LIVE frames="+(Time.frameCount-startFrame)+" scaledSeconds="+(Time.timeAsDouble-startTime).ToString("F3"));
            checks.Add("Cue counts "+string.Join(", ",Enum.GetValues(typeof(FeedbackCue)).Cast<FeedbackCue>().Select(c=>c+"="+hub.Counts[(int)c])));
        }
        catch(Exception exception){checks.Add("FAIL "+exception);}
        finally
        {
            if(keyboard!=null){InputSystem.RemoveDevice(keyboard);oldKeyboard?.MakeCurrent();}
            Set(loot,"healthProbability",.05f);stage.ReturnToMenu(stage.RunId,out _);
            AudioListener.volume=originalVolume;if(savedVolume)PlayerPrefs.SetFloat("WeaponLab.Volume",pref);else PlayerPrefs.DeleteKey("WeaponLab.Volume");PlayerPrefs.Save();
            Application.runInBackground=background;
            Result=string.Join("\n",checks);System.IO.File.WriteAllText("Reports/Task007F/KeyChecks.txt",Result);
        }
    }
}
