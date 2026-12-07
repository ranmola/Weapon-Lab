using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using WeaponLab;
using Object = UnityEngine.Object;

public sealed class Task008ACapture : MonoBehaviour
{
    public bool Done;
    public string Path;
    public bool Crop;
    public Texture2D Captured;
    private IEnumerator Start()
    {
        yield return new WaitForEndOfFrame();
        var image=ScreenCapture.CaptureScreenshotAsTexture();
        if(Crop)
        {
            Captured=new Texture2D(image.width, image.height-230,TextureFormat.RGB24,false);
            Captured.SetPixels(image.GetPixels(0,100,image.width,image.height-230));Captured.Apply();
            File.WriteAllBytes(Path,Captured.EncodeToPNG());Destroy(image);
        }
        else { File.WriteAllBytes(Path,image.EncodeToPNG());Destroy(image); }
        Done=true;
    }
}

public static class Task008AVerification
{
    public static string Result="Not run";
    private const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    private static readonly List<string> rows=new List<string>();
    private static StageManager stage;
    private static TutorialGuide guide;
    private static ShopManager shop;
    private static object Field(object obj,string name)=>obj.GetType().GetField(name,Private).GetValue(obj);
    private static void Set(object obj,string name,object value)=>obj.GetType().GetField(name,Private).SetValue(obj,value);
    private static void Check(bool value,string name)=>rows.Add((value?"PASS ":"FAIL ")+name+" frame="+Time.frameCount+" scaled="+Time.timeAsDouble.ToString("F4")+" real="+Time.realtimeSinceStartupAsDouble.ToString("F4"));
    private static async Task Wait(float seconds)=>await Task.Delay((int)(seconds*1000));
    private static void Click(Component component)
    {
        var data=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
        ExecuteEvents.Execute(component.gameObject,data,ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(component.gameObject,data,ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(component.gameObject,data,ExecuteEvents.pointerClickHandler);
    }
    private static void Next()=>Click((UnityEngine.UI.Button)Field(guide,"next"));
    private static void Prev()=>Click((UnityEngine.UI.Button)Field(guide,"previous"));
    private static void CallStage(string name)=>typeof(StageManager).GetMethod(name,Private).Invoke(stage,null);
    private static void EnterShop()
    {
        // Existing authoritative settlement and Loot exit, accelerated by a fixture.
        CallStage("CompleteNormalStage");
        typeof(StageManager).GetProperty("LootRemainingSeconds").GetSetMethod(true).Invoke(stage,new object[]{0f});
    }
    private static async Task<Task008ACapture> Capture(string path,bool crop=false)
    {
        var recorder=new GameObject("008A temporary capture").AddComponent<Task008ACapture>();recorder.Path=path;recorder.Crop=crop;
        double timeout=Time.realtimeSinceStartupAsDouble+5;
        while(!recorder.Done&&Time.realtimeSinceStartupAsDouble<timeout)await Task.Delay(25);
        if(!recorder.Done)throw new Exception("Game View did not reach end of frame.");
        Object.Destroy(recorder.gameObject);return recorder;
    }
    public static void RepairConfiguration()
    {
        var scene=UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
        var host=GameObject.Find("Tutorial008A");
        if(host.GetComponent<RectTransform>()==null)host.AddComponent<RectTransform>();
        var rect=host.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.sizeDelta=Vector2.zero;
        foreach(var button in host.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            if(button.GetComponent<TutorialNavigation>()==null)button.gameObject.AddComponent<TutorialNavigation>();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
    }
    public static async void Run()
    {
        if(!Application.isPlaying||Result=="Running")return;
        Result="Running"; rows.Clear();Directory.CreateDirectory("Reports/Task008A");Directory.CreateDirectory("Captures/Task008A");
        string[] keys={TutorialGuide.CombatKey,TutorialGuide.ShopKey};
        bool[] existed=keys.Select(PlayerPrefs.HasKey).ToArray();int[] values=keys.Select(k=>PlayerPrefs.GetInt(k,0)).ToArray();
        File.WriteAllLines("Reports/Task008A/PrefsBefore.txt",keys.Select((k,i)=>k+" existed="+existed[i]+" value="+values[i]));
        bool background=Application.runInBackground;Application.runInBackground=true;
        var view=EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"));view.Focus();
        var keyboard=InputSystem.AddDevice<Keyboard>();Texture2D fresh=null;
        double realStart=Time.realtimeSinceStartupAsDouble;int frameStart=Time.frameCount;
        stage=Object.FindFirstObjectByType<StageManager>();guide=Object.FindFirstObjectByType<TutorialGuide>();shop=Object.FindFirstObjectByType<ShopManager>();
        var pages=Object.FindFirstObjectByType<GamePages>();string reason;
        try
        {
            foreach(string key in keys)PlayerPrefs.DeleteKey(key);PlayerPrefs.Save();
            await Wait(.3f);Click((ShopInteraction)Field(pages,"start"));
            Check(guide.Visible&&guide.Page==0&&stage.State==RunStageState.Combat&&stage.RemainingSeconds==30&&Time.timeScale==0,"start button opens combat tutorial before first clock advance");
            Check(!PlayerPrefs.HasKey(keys[0])&&!PlayerPrefs.HasKey(keys[1]),"display alone writes neither completion record");
            await Wait(.2f);double clock=Time.timeAsDouble;float remaining=stage.RemainingSeconds;int frame=Time.frameCount;
            Vector3 position=shop.Health.transform.position;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.F,Key.Escape));
            Click((ShopInteraction)Field(pages,"open"));
            await Wait(3);
            Check(Time.frameCount>frame+10&&Time.timeAsDouble==clock&&stage.RemainingSeconds==remaining&&shop.Health.transform.position==position,"real frames advance while game time, movement and first combat clock freeze");
            Check(!stage.SettingsOpen&&stage.TutorialOpen&& !stage.OpenSettings(stage.RunId,out _),"ESC, background settings button and direct settings request blocked");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            var ray=new PointerEventData(EventSystem.current){position=new Vector2(80,80)};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(ray,hits);
            Check(hits.Count>0&&hits[0].gameObject.name=="Modal","full-screen modal is first raycast outside card");
            await Capture("Captures/Task008A/01_Combat.png");
            var navigation=((UnityEngine.UI.Button)Field(guide,"next")).GetComponent<TutorialNavigation>();
            Action stale=(Action)Field(navigation,"displayed");Next();
            Check(!guide.Visible&&stage.TutorialInputBlocked&&Time.timeScale==1&&PlayerPrefs.GetInt(keys[0])==1&&!PlayerPrefs.HasKey(keys[1]),"combat confirm persists only combat record; close frame still blocks input");
            await Wait(.25f);float resumed=stage.RemainingSeconds;await Wait(.35f);
            Check(stage.RemainingSeconds<resumed&&resumed>29,"combat resumes without charging paused wall time");
            Check(stage.TryStartNewRun(stage.RunId,out reason)&&!guide.Visible,"confirmed combat tutorial skipped on next new run");
            await Wait(.15f);EnterShop();await Wait(.3f);
            Check(guide.Visible&&guide.Page==1&&stage.State==RunStageState.Shop&&shop.IsOpen&&Time.timeScale==0,"first authoritative shop settlement opens independent shop tutorial");
            string session=shop.SessionId;var gold=shop.GetOffers(ShopKind.Gold).Select(o=>o.Id).ToArray();
            int balance=shop.Wallet.Balance;int hp=shop.Health.CurrentHealth;
            Check(!shop.TryPreviewRefresh(session,ShopKind.Gold,out _,out reason)&&!stage.TryContinue(stage.RunId,stage.PhaseId,session,out reason),"refresh and continuation business entry points reject tutorial modal");
            // Interrupt without confirmation to produce a fresh, current-version controlled shop photograph.
            guide.enabled=false;await Wait(.15f);
            Check(!PlayerPrefs.HasKey(keys[1])&&!stage.TutorialOpen&&Time.timeScale==1,"guide disable releases owned pause without marking shop complete");
            var world=Object.FindFirstObjectByType<SceneShop>();var body=shop.Health.GetComponent<Rigidbody2D>();
            body.position=(Vector2)world.targets[0].position+Vector2.down*.9f;shop.Health.transform.position=body.position;body.linearVelocity=Vector2.zero;
            shop.Health.GetComponent<PlayerMovement>().enabled=false;Physics2D.SyncTransforms();await Wait(.3f);
            var picture=await Capture("Assets/Art/Task008A/Shop.png",true);fresh=picture.Captured;
            Set(guide,"illustrations",new Texture[]{((Texture[])Field(guide,"illustrations"))[0],fresh,fresh});
            guide.enabled=true;guide.TryOpenShop();await Wait(.2f);
            Check(shop.SessionId==session&&shop.GetOffers(ShopKind.Gold).Select(o=>o.Id).SequenceEqual(gold)&&shop.Wallet.Balance==balance&&shop.Health.CurrentHealth==hp,"interrupted/reopened tutorial preserves session, offers, resources and free refresh eligibility");
            stale();Check(guide.Visible&&guide.Page==1,"obsolete combat navigation callback cannot complete shop guide");
            await Capture("Captures/Task008A/02_ShopPurchase.png");Next();
            Check(guide.Page==2&&!PlayerPrefs.HasKey(keys[1]),"Next changes page without marking shop complete");
            Prev();Check(guide.Page==1,"Previous returns to purchase page");Next();
            clock=Time.timeAsDouble;frame=Time.frameCount;InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F,Key.Escape,Key.W));await Wait(3);
            Check(Time.frameCount>frame+10&&Time.timeAsDouble==clock&&!stage.SettingsOpen&&shop.SessionId==session,"shop pages freeze gameplay; F/W/ESC cannot buy, refresh or leave");
            Check(shop.Wallet.Balance==balance&&shop.Health.CurrentHealth==hp,"tutorial has no demonstration payment or healing side effects");
            await Capture("Captures/Task008A/03_ShopRefresh.png");InputSystem.QueueStateEvent(keyboard,new KeyboardState());Next();await Wait(.2f);
            Check(PlayerPrefs.GetInt(keys[1])==1&&!guide.Visible&&stage.CanInteractWithShop&&Time.timeScale==1,"last shop confirm persists independent record and restores shop authorization");
            PlayerPrefs.Save();Check(PlayerPrefs.GetInt(keys[0],0)==1&&PlayerPrefs.GetInt(keys[1],0)==1,"both stable completion keys read back after PlayerPrefs.Save");
            stage.ReturnToMenu(stage.RunId,out reason);await Wait(.2f);stage.TryStartNewRun(stage.RunId,out reason);await Wait(.2f);EnterShop();await Wait(.3f);
            Check(!guide.Visible&&!stage.TutorialOpen&&stage.State==RunStageState.Shop,"both completed groups remain skipped after menu and new run");
            // Missing combat key must not reset completed shop key, and stale page callbacks remain harmless.
            PlayerPrefs.DeleteKey(keys[0]);stage.ReturnToMenu(stage.RunId,out reason);await Wait(.2f);stage.TryStartNewRun(stage.RunId,out reason);await Wait(.2f);
            Check(guide.Visible&&guide.Page==0&&PlayerPrefs.GetInt(keys[1])==1,"first records are independent in reverse combination");
            string oldRun=stage.RunId;stage.ReturnToMenu(oldRun,out reason);stale();
            Check(stage.State==RunStageState.Preparing&&!guide.Visible&&Time.timeScale==0&&!PlayerPrefs.HasKey(keys[0]),"menu transition cancels incomplete modal; stale callback cannot mark or restore time");
            stage.TryStartNewRun(stage.RunId,out reason);await Wait(.1f);shop.Health.TakeDamage(1000);await Wait(.2f);
            Check(stage.State==RunStageState.Failed&&!guide.Visible&&!stage.TutorialOpen&&Time.timeScale==0,"death invalidates tutorial without stale pause restoration");
            Check(!PlayerPrefs.HasKey(keys[0]),"aborted/dead tutorial stays incomplete");
            Check(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length==1,"existing single EventSystem retained");
            stage.ReturnToMenu(stage.RunId,out reason);
            Check(stage.State==RunStageState.Preparing&&shop.Wallet.Balance==0&&shop.Health.CurrentHealth==10&&!shop.IsOpen,"cleanup returns clean main menu Gold0 HP10/10 shop closed");
        }
        catch(Exception exception){rows.Add("FAIL exception "+exception);}
        finally
        {
            foreach(var pair in keys.Select((k,i)=>new {Key=k,Index=i}))
                if(existed[pair.Index])PlayerPrefs.SetInt(pair.Key,values[pair.Index]);else PlayerPrefs.DeleteKey(pair.Key);
            PlayerPrefs.Save();
            Check(keys.Select((k,i)=>PlayerPrefs.HasKey(k)==existed[i]&&(!existed[i]||PlayerPrefs.GetInt(k)==values[i])).All(v=>v),"original presence and values of tutorial preferences restored");
            if(Application.isPlaying&&stage!=null)stage.ReturnToMenu(stage.RunId,out _);
            InputSystem.RemoveDevice(keyboard);Application.runInBackground=background;
            if(fresh!=null)Object.Destroy(fresh);
            rows.Add("SESSION frames="+(Time.frameCount-frameStart)+" realSeconds="+(Time.realtimeSinceStartupAsDouble-realStart).ToString("F3"));
            File.WriteAllLines("Reports/Task008A/KeyChecks.txt",rows);
            Result=rows.Count(r=>r.StartsWith("PASS"))+" PASS / "+rows.Count(r=>r.StartsWith("FAIL"))+" FAIL";
        }
    }
}
