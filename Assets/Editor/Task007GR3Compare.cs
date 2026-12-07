using UnityEngine;using System.IO;
public static class Task007GR3Compare
{
 const string Out="Captures/Task007G-R3/";
 public static string Build()
 {
  string root="C:/Users/ranmola/.codex/generated_images/01a1b58e-6d73-77a0-98e0-17daa2a6e363/";
  var shop=Read(root+"exec-6c46e98e-d79b-4bf9-b989-6ac2838a7091.png");var combat=Read(root+"exec-6574998d-bff4-44ce-990d-7f9fc4ac5e6e.png");var main=Read(root+"exec-f4594e4e-7cc3-4bed-9466-e0c58463fade.png");var result=Read(root+"exec-1afdd0c5-a350-40ec-a719-9bda3f275a1e.png");var actualShop=Read(Out+"ShopGold.png");var actualCombat=Read(Out+"CombatHUD.png");var actualMain=Read(Out+"MainMenu.png");var actualResult=Read(Out+"Failure.png");
  Rect all=new Rect(0,0,1,1);Save(shop,actualShop,all,all,"Compare_Shop",1024,576);Save(combat,actualCombat,all,all,"Compare_Combat",1024,576);Save(main,actualMain,all,all,"Compare_Main",1024,576);Save(result,actualResult,all,all,"Compare_Result",1024,576);
  Save(combat,actualCombat,new Rect(.01f,.85f,.24f,.14f),new Rect(.01f,.85f,.24f,.14f),"Detail_Health",960,400);
  Save(combat,actualCombat,new Rect(.30f,.79f,.40f,.10f),new Rect(.31f,.78f,.35f,.11f),"Detail_Boss",960,400);
  Save(shop,actualShop,new Rect(.12f,.50f,.36f,.27f),new Rect(.12f,.50f,.33f,.27f),"Detail_Counter",960,600);
  Save(shop,actualShop,new Rect(.13f,.10f,.27f,.25f),new Rect(.18f,.09f,.28f,.25f),"Detail_Bubble",960,600);
  foreach(var texture in new[]{shop,combat,main,result,actualShop,actualCombat,actualMain,actualResult})Object.DestroyImmediate(texture);return "4 page and 4 aspect-preserved local comparisons";
 }
 static Texture2D Read(string path){var t=new Texture2D(2,2);t.LoadImage(File.ReadAllBytes(path));return t;}
 static void Save(Texture2D a,Texture2D b,Rect ca,Rect cb,string name,int width,int height)
 {
  var output=new Texture2D(width*2,height,TextureFormat.RGB24,false);var colors=new Color[width*2*height];for(int i=0;i<colors.Length;i++)colors[i]=new Color(.035f,.035f,.04f);
  Fit(a,ca,colors,0,width,height);Fit(b,cb,colors,width,width,height);output.SetPixels(colors);output.Apply();File.WriteAllBytes(Out+name+".png",output.EncodeToPNG());Object.DestroyImmediate(output);
 }
 static void Fit(Texture2D source,Rect uv,Color[] colors,int panelX,int width,int height)
 {
  float scale=Mathf.Min(width/(source.width*uv.width),height/(source.height*uv.height));int w=Mathf.RoundToInt(source.width*uv.width*scale),h=Mathf.RoundToInt(source.height*uv.height*scale);int left=panelX+(width-w)/2,bottom=(height-h)/2;
  for(int y=0;y<h;y++)for(int x=0;x<w;x++)colors[(bottom+y)*width*2+left+x]=source.GetPixelBilinear(uv.x+(x+.5f)/w*uv.width,uv.y+(y+.5f)/h*uv.height);
 }
}
