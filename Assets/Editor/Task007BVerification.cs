using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using WeaponLab;
using Object=UnityEngine.Object;

// One short, explicit Play session. Setup isolates spawning and contact until the shield check.
public static class Task007BVerification
{
    public static string Result="Not run";
    private static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    private static readonly List<string> rows=new List<string>();
    private static StageManager stage;
    private static EnemySpawner spawn;
    private static ShopManager shop;
    private static BuffManager buffs;
    private static PlayerHealth hp;
    private static PlayerAutoWeapon weapon;
    private static void Check(bool ok,string text){rows.Add((ok?"PASS ":"FAIL ")+text);}
    private static void Set(object target,string key,object value)=>target.GetType().GetField(key,Flags).SetValue(target,value);
    private static void Call(string key)=>typeof(StageManager).GetMethod(key,Flags).Invoke(stage,null);
    private static void Remain(string key)=>typeof(StageManager).GetProperty(key).GetSetMethod(true).Invoke(stage,new object[]{0f});
    private static void Isolate(){spawn.enabled=false;weapon.enabled=false;hp.GetComponent<PlayerMovement>().enabled=false;}
    private static EnemyHealth Target(float x,bool contact=false)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Run006/NormalEnemy006.prefab").GetComponent<EnemyChase>();
        if(!(bool)typeof(EnemySpawner).GetMethod("SpawnPrefab",Flags).Invoke(spawn,new object[]{prefab}))throw new Exception("Fixture spawn failed");
        var target=spawn.transform.GetChild(spawn.transform.childCount-1).GetComponent<EnemyHealth>();
        Set(target.GetComponent<EnemyChase>(),"moveSpeed",0f);target.GetComponentInChildren<EnemyContactDamage>().enabled=contact;
        Set(target,"maximumHealth",40);typeof(EnemyHealth).GetProperty("CurrentHealth").GetSetMethod(true).Invoke(target,new object[]{40});
        target.transform.position=new Vector3(x,0,0);target.GetComponent<Rigidbody2D>().position=new Vector2(x,0);Physics2D.SyncTransforms();return target;
    }
    private static void SeedCritical(float chance)
    {
        for(int seed=0;seed<1000;seed++){UnityEngine.Random.InitState(seed);if(UnityEngine.Random.value<chance){UnityEngine.Random.InitState(seed);return;}}
        throw new Exception("Could not find critical seed");
    }
    private static async Task<bool> Fire()
    {
        await Task.Delay(660);SeedCritical(weapon.EffectiveStats.criticalChance);
        if(!weapon.TryFire())throw new Exception("Expected weapon firing");
        var shot=Object.FindObjectsByType<Projectile>().First(x=>x.GetComponent<Collider2D>().enabled);
        bool critical=shot.IsCritical&&shot.ShotDamage==2;await Task.Delay(450);return critical;
    }
    public static async void Run()
    {
        if(!Application.isPlaying||Result=="Running")return;
        Result="Running";rows.Clear();stage=Object.FindAnyObjectByType<StageManager>();spawn=Object.FindAnyObjectByType<EnemySpawner>();shop=Object.FindAnyObjectByType<ShopManager>();
        buffs=shop.Buffs;hp=shop.Health;weapon=hp.GetComponent<PlayerAutoWeapon>();
        bool background=Application.runInBackground;var random=UnityEngine.Random.state;Application.runInBackground=true;
        var catalog=(ShopItemDefinition[])typeof(ShopManager).GetField("items",Flags).GetValue(shop);
        int firstFrame=Time.frameCount;float firstTime=Time.time;
        try
        {
            if(!stage.TryStartNewRun(stage.RunId,out string reason))throw new Exception(reason);Isolate();firstTime=Time.time;
            buffs.TryAddBuff("lifesteal",out _);buffs.TryAddBuff("lifesteal",out _);buffs.TryAddBuff("critical",out _);buffs.TryAddBuff("penetration",out _);
            hp.TrySpendCurrentHealth(5);var first=Target(2.5f);var second=Target(4);
            bool critical=await Fire();
            Check(critical&&first.CurrentHealth==38&&second.CurrentHealth==38,"PHYSICS critical launch damage 2 from base 1, same piercing bullet deals 2 to each target");
            for(int i=0;i<4;i++)await Fire();
            Check(first.CurrentHealth==30&&second.CurrentHealth==30&&hp.CurrentHealth==6&&Math.Abs(buffs.HealingCredit)<.00001,"PHYSICS twenty actual damage at five percent heals one HP, fractional damage accumulated across targets");
            await Fire();hp.Heal(2);double credit=buffs.HealingCredit;
            var items=new[]{"lifesteal","critical","shield"}.Select(id=>AssetDatabase.LoadAssetAtPath<ShopItemDefinition>("Assets/Data/BloodShop/"+id+"-item.asset")).ToArray();Set(shop,"items",items);
            Remain("RemainingSeconds");Call("Update");Call("LateUpdate");Remain("LootRemainingSeconds");Call("LateUpdate");
            var offer=shop.GetOffers(ShopKind.Blood).Single(x=>x.BuffId=="shield");
            Action<string> fail=step=>{if(step=="AfterBuff")throw new Exception("Expected007BCommitFailure");};Set(shop,"commitProbe",fail);
            bool purchased=shop.TryPurchase(shop.SessionId,offer.Id,out reason);Set(shop,"commitProbe",null);
            buffs.TryGetBuff("shield",out _,out int level,out _);
            Check(!purchased&&hp.CurrentHealth==8&&hp.MaxHealth==10&&hp.SacrificedMaxHealth==0&&level==0&&!buffs.ShieldAvailable&&!buffs.EffectiveStats.shield&&Math.Abs(buffs.HealingCredit-credit)<.00001&&!offer.Sold,
                "TRANSACTION AfterBuff failure restores HP/max/sacrifice, rank/stats/shield, fractional healing and offer; prior credit="+credit.ToString("F3"));
            bool shieldBought=shop.TryPurchase(shop.SessionId,offer.Id,out reason);
            var criticalOffer=shop.GetOffers(ShopKind.Blood).Single(x=>x.BuffId=="critical");bool criticalBought=shop.TryPurchase(shop.SessionId,criticalOffer.Id,out reason);
            Check(shieldBought&&criticalBought&&hp.CurrentHealth==6&&hp.MaxHealth==8&&hp.SacrificedMaxHealth==2&&buffs.HealingCredit==0&&!buffs.ShieldAvailable&&Math.Abs(buffs.EffectiveStats.criticalChance-.2f)<.00001,
                "PURCHASE shield costs two max HP, critical costs two current HP, full-health clamp clears credit and shield waits for next Combat");
            if(!stage.TryContinue(stage.RunId,stage.PhaseId,shop.SessionId,out reason))throw new Exception(reason);Isolate();
            bool charged=buffs.ShieldAvailable;buffs.Recalculate(out _);buffs.enabled=false;buffs.enabled=true;
            var attacker=Target(.95f,true);await Task.Delay(140);
            Check(charged&&!buffs.ShieldAvailable&&hp.CurrentHealth==6,"PHYSICS new-stage shield blocks first actual enemy Trigger and grants global invulnerability");
            await Task.Delay(100);Check(hp.CurrentHealth==6,"PHYSICS continuous contact during invulnerability does not damage");
            await Task.Delay(650);Check(hp.CurrentHealth==5&&!buffs.ShieldAvailable,"PHYSICS after 0.75-second window contact damages one HP normally");attacker.RetireWithoutRewards();
            first=Target(2.5f);await Fire();
            double pending=buffs.HealingCredit;string oldRun=stage.RunId;
            if(!stage.TryStartNewRun(oldRun,out reason))throw new Exception(reason);Isolate();
            bool reset=new[]{"lifesteal","critical","shield"}.All(id=>buffs.TryGetBuff(id,out _,out int rank,out _)&&rank==0);
            Check(pending>0&&reset&&buffs.HealingCredit==0&&!buffs.ShieldAvailable&&buffs.EffectiveStats.lifeStealRate==0&&buffs.EffectiveStats.criticalChance==0&&!buffs.EffectiveStats.shield&&hp.CurrentHealth==10&&hp.MaxHealth==10&&stage.StageNumber==1&&stage.RunId!=oldRun,
                "RESTART resets all three ranks/effects, consumed shield and nonzero healing fraction, restores ten HP");
            Check(Time.frameCount>firstFrame&&Time.time>firstTime+1,"LIVE FRAMES advanced "+(Time.frameCount-firstFrame)+" and scaled seconds "+(Time.time-firstTime).ToString("F3"));
        }
        catch(Exception e){rows.Add("FAIL "+e);}
        finally
        {
            Set(shop,"commitProbe",null);Set(shop,"items",catalog);stage.TryStartNewRun(stage.RunId,out _);stage.enabled=false;stage.enabled=true;
            UnityEngine.Random.state=random;Application.runInBackground=background;
            Result=string.Join("\n",rows);System.IO.File.WriteAllText("Reports/Task007B/KeyChecks.txt",Result);
        }
    }
}
