using UnityEngine;using UnityEditor;using WeaponLab;
public static class Task007GR2Preview
{
 public static string Capture(string page)
 {
  var canvas=Object.FindAnyObjectByType<Canvas>();var pages=Object.FindAnyObjectByType<GamePages>();var shop=Object.FindAnyObjectByType<SceneShop>();var camera=Camera.main;var states=new System.Collections.Generic.Dictionary<GameObject,bool>();
  foreach(var name in new[]{"MainMenu","SettingsPanel","Result"}){var g=pages.transform.Find(name).gameObject;states[g]=g.activeSelf;g.SetActive(name==page);}
  states[shop.scenery]=shop.scenery.activeSelf;shop.scenery.SetActive(page=="Shop");var oldMode=canvas.renderMode;var oldCamera=canvas.worldCamera;var oldSize=camera.orthographicSize;var oldPos=camera.transform.position;var oldTarget=camera.targetTexture;
  try{canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;camera.orthographicSize=page=="Shop"?5.5f:8.5f;camera.transform.position=new Vector3(0,0,-10);Canvas.ForceUpdateCanvases();var rt=RenderTexture.GetTemporary(1920,1080,24);camera.targetTexture=rt;camera.Render();var old=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(1920,1080,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1920,1080),0,0);tex.Apply();System.IO.File.WriteAllBytes("Captures/Task007G-R2/Preview_"+page+".png",tex.EncodeToPNG());Object.DestroyImmediate(tex);RenderTexture.active=old;camera.targetTexture=oldTarget;RenderTexture.ReleaseTemporary(rt);}
  finally{canvas.renderMode=oldMode;canvas.worldCamera=oldCamera;camera.orthographicSize=oldSize;camera.transform.position=oldPos;foreach(var s in states)s.Key.SetActive(s.Value);}
  return page;
 }
}
