using UnityEngine;using System.IO;
public static class Task007GR2Compare
{
 public static string Build()
 {
  string root="C:/Users/ranmola/.codex/generated_images/01a1b58e-6d73-77a0-98e0-17daa2a6e363/";
  string[] refs={"exec-6c46e98e-d79b-4bf9-b989-6ac2838a7091.png","exec-6574998d-bff4-44ce-990d-7f9fc4ac5e6e.png","exec-f4594e4e-7cc3-4bed-9466-e0c58463fade.png","exec-1afdd0c5-a350-40ec-a719-9bda3f275a1e.png"};string[] names={"ShopGold","CombatHUD","MainMenu","Failure"};
  for(int i=0;i<4;i++){var a=Read(root+refs[i]);var b=Read("Captures/Task007G-R2/"+names[i]+".png");Save(a,b,new Rect(0,0,1,1),"Compare_"+names[i]);if(i==0){Save(a,b,new Rect(.12f,.39f,.36f,.38f),"Detail_Counter");Save(a,b,new Rect(.12f,.03f,.4f,.35f),"Detail_Tooltip");}if(i==1)Save(a,b,new Rect(.25f,.75f,.5f,.17f),"Detail_BossBar");if(i==3){Save(a,b,new Rect(.4f,.46f,.57f,.23f),"Detail_Cards");Save(a,b,new Rect(.8f,.2f,.19f,.31f),"Detail_Stamp");}Object.DestroyImmediate(a);Object.DestroyImmediate(b);}return "4 page and 5 detail reference-left comparisons";
 }
 static Texture2D Read(string p){var t=new Texture2D(2,2);t.LoadImage(File.ReadAllBytes(p));return t;}
 static void Save(Texture2D a,Texture2D b,Rect uv,string name){int w=960,h=540;var output=new Texture2D(w*2,h,TextureFormat.RGB24,false);var pixels=new Color[w*2*h];for(int y=0;y<h;y++)for(int x=0;x<w;x++){float u=uv.x+uv.width*x/w,v=uv.y+uv.height*y/h;pixels[y*w*2+x]=a.GetPixelBilinear(u,v);pixels[y*w*2+x+w]=b.GetPixelBilinear(u,v);}output.SetPixels(pixels);output.Apply();File.WriteAllBytes("Captures/Task007G-R2/"+name+".png",output.EncodeToPNG());Object.DestroyImmediate(output);}
}
