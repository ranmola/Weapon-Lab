using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.LowLevel;
using WeaponLab;
using Object=UnityEngine.Object;

public static class Task007DCooldownProbe
{
    public static string Result="Not run";
    private static BossAttack attack;
    private static StageManager stage;
    private static PlayerLoopSystem originalLoop;
    private static double start=-1, warning=-1, end=-1;
    private static float adjusted, before;
    private static int frame;
    private static void ObserveUpdate()
    {
        if(attack!=null&&attack.SecondPhase&&start<0)
        {
            start=Time.timeAsDouble;
            adjusted=(float)typeof(BossAttack).GetField("timer",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(attack);
        }
    }
    private static void ObserveFixed()
    {
        if(attack==null||start<0)return;
        if(warning<0&&attack.State==BossMoveState.Warning)warning=Time.timeAsDouble;
        if(warning>=0&&end<0&&attack.State!=BossMoveState.Warning)end=Time.timeAsDouble;
    }
    private static bool Insert(ref PlayerLoopSystem root,Type after,PlayerLoopSystem.UpdateFunction callback)
    {
        if(root.subSystemList==null)return false;
        var children=new List<PlayerLoopSystem>(root.subSystemList);
        for(int i=0;i<children.Count;i++)
        {
            if(children[i].type==after)
            {
                children.Insert(i+1,new PlayerLoopSystem{type=typeof(Task007DCooldownProbe),updateDelegate=callback});
                root.subSystemList=children.ToArray();return true;
            }
            var child=children[i];
            if(Insert(ref child,after,callback)){children[i]=child;root.subSystemList=children.ToArray();return true;}
        }
        return false;
    }
    public static async void Run()
    {
        if(!Application.isPlaying||Result=="Running")return;
        Result="Running";start=warning=end=-1;
        bool background=Application.runInBackground;Application.runInBackground=true;
        originalLoop=PlayerLoop.GetCurrentPlayerLoop();
        var rows=new List<string>();
        try
        {
            stage=Object.FindAnyObjectByType<StageManager>();
            if(!stage.TryStartNewRun(stage.RunId,out string reason))throw new Exception(reason);
            stage.CanStartStage(15,out var config,out reason);
            typeof(StageManager).GetMethod("BeginBattle",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(stage,new object[]{config});
            Object.FindAnyObjectByType<EnemySpawner>().enabled=false;
            var hp=Object.FindAnyObjectByType<PlayerHealth>();hp.GetComponent<PlayerMovement>().enabled=false;hp.GetComponent<PlayerAutoWeapon>().enabled=false;
            var boss=stage.CurrentBoss;boss.GetComponentInChildren<EnemyContactDamage>().enabled=false;
            typeof(EnemyChase).GetField("moveSpeed",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(boss.GetComponent<EnemyChase>(),0f);
            attack=boss.GetComponent<BossAttack>();
            before=(float)typeof(BossAttack).GetField("timer",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(attack);
            if(attack.State!=BossMoveState.Cooling||before<=3.2f)throw new Exception("Expected initial Cooling with more than 3.2 seconds");
            var loop=originalLoop;
            if(!Insert(ref loop,typeof(UnityEngine.PlayerLoop.Update.ScriptRunBehaviourUpdate),ObserveUpdate)||
                !Insert(ref loop,typeof(UnityEngine.PlayerLoop.FixedUpdate.ScriptRunBehaviourFixedUpdate),ObserveFixed))throw new Exception("PlayerLoop insertion points unavailable");
            PlayerLoop.SetPlayerLoop(loop);frame=Time.frameCount;
            boss.TakeDamage(boss.MaximumHealth/2);
            var clock=System.Diagnostics.Stopwatch.StartNew();
            while(end<0&&clock.Elapsed.TotalSeconds<8)await Task.Delay(15);
            double cooling=warning-start,windup=end-warning;
            bool pass=start>=0&&warning>start&&end>warning&&Math.Abs(cooling-3.2)<=Time.fixedDeltaTime+.005&&Math.Abs(windup-.8)<=Time.fixedDeltaTime+.005;
            rows.Add((pass?"PASS ":"FAIL ")+"complete second-phase cooldown and following warning");
            rows.Add("clock=Time.timeAsDouble, after Update phase transition and after FixedUpdate state transitions");
            rows.Add("initialCoolingRemaining="+before.ToString("F6")+" adjustedRemaining="+adjusted.ToString("F6"));
            rows.Add("phaseApplied="+start.ToString("F9")+" warningEntered="+warning.ToString("F9")+" warningEnded="+end.ToString("F9"));
            rows.Add("cooldownInterval="+cooling.ToString("F9")+" warningInterval="+windup.ToString("F9")+" fixedDeltaTime="+Time.fixedDeltaTime.ToString("F6"));
            rows.Add("cooldownError="+(cooling-3.2).ToString("F9")+" warningError="+(windup-.8).ToString("F9")+" tolerance=fixedDeltaTime+0.005 seconds; Update-to-fixed boundary quantization at most one fixed step");
            rows.Add("framesAdvanced="+(Time.frameCount-frame)+" scaledElapsed="+(Time.timeAsDouble-start).ToString("F6"));
            rows.Add("FIXTURE direct entry to stage15, no time acceleration, shooting/spawning/body contact isolated, original Boss timing parameters unchanged.");
        }
        catch(Exception exception){rows.Add("FAIL "+exception);}
        finally
        {
            PlayerLoop.SetPlayerLoop(originalLoop);
            if(stage!=null)stage.ReturnToMenu(stage.RunId,out _);
            Application.runInBackground=background;
            Result=string.Join("\n",rows);System.IO.File.WriteAllText("Reports/Task007D/Cooldown007DR.txt",Result);
        }
    }
}
