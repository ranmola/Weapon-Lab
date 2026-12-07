using System;using System.Reflection;using System.Threading.Tasks;using UnityEngine;using UnityEngine.UI;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.EventSystems;using WeaponLab;using Object=UnityEngine.Object;
public static class Task007GR3LayoutFix
{
 static void Rect(Transform t,float x,float y,float w,float h){var r=(RectTransform)t;r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);}
 static void Fit(Text text,int size){var r=text.rectTransform;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=new Vector2(8,4);r.offsetMax=new Vector2(-8,-4);text.alignment=TextAnchor.MiddleCenter;text.fontSize=size;text.resizeTextForBestFit=true;text.resizeTextMinSize=size-3;text.resizeTextMaxSize=size;text.verticalOverflow=VerticalWrapMode.Truncate;}
 public static string Configure()
 {
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(Application.isPlaying||scene.isDirty)throw new Exception("Saved edit scene required");var canvas=GameObject.Find("ProgressionCanvas").transform;var pages=Object.FindAnyObjectByType<GamePages>();var world=Object.FindAnyObjectByType<SceneShop>();
  // Gold is independent of the HP trough. Leave all health transforms and typography unchanged.
  var gold=canvas.Find("HUD/GoldText").GetComponent<Text>();Rect(gold.transform,-510,257,120,40);gold.alignment=TextAnchor.MiddleLeft;gold.fontSize=24;
  var settings=pages.transform.Find("SettingsPanel");Rect(settings.Find("Panel"),0,0,760,620);Rect(settings.Find("Title"),0,175,600,50);settings.Find("Title").GetComponent<Text>().fontSize=32;Rect(settings.Find("VolumeLabel"),0,110,500,45);var slider=(RectTransform)settings.Find("Volume");slider.anchoredPosition=new Vector2(0,60);var toggle=(RectTransform)settings.Find("Fullscreen");toggle.anchoredPosition=new Vector2(-160,-10);Rect(settings.Find("FullscreenLabel"),25,-10,290,40);
  string[] buttons={"Defaults","Close","Menu"};for(int i=0;i<3;i++){var button=settings.Find(buttons[i]);Rect(button,-190+i*190,-125,175,58);Fit(button.GetComponentInChildren<Text>(),20);}
  for(int i=0;i<2;i++){Rect(world.refreshButtons[i].transform,i==0?-532:558,77,72,46);Fit(world.refreshButtons[i].GetComponentInChildren<Text>(),15);}
  for(int i=0;i<6;i++){world.signs[i].anchor=TextAnchor.MiddleCenter;world.signs[i].alignment=TextAlignment.Center;world.signs[i].fontSize=48;world.signs[i].characterSize=i<3?.045f:.033f;world.signs[i].transform.localPosition=new Vector3(.12f,.4f,0);var symbol=world.targets[i].Find("PriceSymbol");if(symbol!=null)symbol.localPosition=new Vector3(-.39f,.4f,0);}
  world.signs[8].anchor=TextAnchor.MiddleCenter;world.signs[8].alignment=TextAlignment.Center;world.signs[8].characterSize=.045f;world.signs[8].transform.localPosition=new Vector3(.55f,.75f,0);
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return "gold spacing, contained settings controls and world lettering saved";
 }
 static void Click(GameObject target){var e=new PointerEventData(EventSystem.current);ExecuteEvents.Execute(target,e,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(target,e,ExecuteEvents.pointerClickHandler);}
 static async Task Capture(string name){ScreenCapture.CaptureScreenshot("Captures/Task007G-R3/LayoutFix/"+name+".png");await Task.Delay(180);}
 public static async void Check()
 {
  var stage=Object.FindAnyObjectByType<StageManager>();var shop=Object.FindAnyObjectByType<ShopManager>();var pages=Object.FindAnyObjectByType<GamePages>();var flags=BindingFlags.Instance|BindingFlags.NonPublic;bool bg=Application.runInBackground;Application.runInBackground=true;int frame=Time.frameCount;
  try{
   stage.TryStartNewRun(stage.RunId,out _);Object.FindAnyObjectByType<EnemySpawner>().enabled=false;shop.Wallet.Add(44);shop.Health.TrySpendCurrentHealth(4);typeof(StageManager).GetProperty("RemainingSeconds").GetSetMethod(true).Invoke(stage,new object[]{0f});typeof(StageManager).GetMethod("Update",flags).Invoke(stage,null);typeof(StageManager).GetMethod("LateUpdate",flags).Invoke(stage,null);typeof(StageManager).GetProperty("LootRemainingSeconds").GetSetMethod(true).Invoke(stage,new object[]{0f});typeof(StageManager).GetMethod("LateUpdate",flags).Invoke(stage,null);await Task.Delay(100);await Capture("ShopAndGold");stage.OpenSettings(stage.RunId,out _);await Task.Delay(80);await Capture("Settings");Click(pages.transform.Find("SettingsPanel/Close").gameObject);await Task.Delay(80);bool closed=!stage.SettingsOpen;stage.OpenSettings(stage.RunId,out _);await Task.Delay(50);Click(pages.transform.Find("SettingsPanel/Menu").gameObject);await Task.Delay(80);System.IO.File.WriteAllText("Reports/Task007G-R3/LayoutFix.txt","Close EventSystem="+closed+"\nMenu EventSystem="+(stage.State==RunStageState.Preparing)+"\nLive frames="+(Time.frameCount-frame)+"\nOnly typography and containment checked. No combat regression rerun.");
  }catch(Exception ex){System.IO.File.WriteAllText("Reports/Task007G-R3/LayoutFix.txt",ex.ToString());}
  finally{stage.ReturnToMenu(stage.RunId,out _);Application.runInBackground=bg;}
 }
}
