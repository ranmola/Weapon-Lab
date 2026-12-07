using System;using System.Linq;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using WeaponLab;
public static class Task007GRSetup
{
 const string A="Assets/Art/Task007GR/";
 static T Add<T>(GameObject g) where T:Component{var c=g.GetComponent<T>();return c!=null?c:g.AddComponent<T>();}
 static void Rect(Transform t,Vector2 p,Vector2 s){var r=(RectTransform)t;r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=p;r.sizeDelta=s;}
 static GameObject Node(Transform p,string n,bool ui=false){var t=p.Find(n);if(t!=null)return t.gameObject;var g=ui?new GameObject(n,typeof(RectTransform)):new GameObject(n);g.transform.SetParent(p,false);return g;}
 static Sprite Single(string n){var p=A+n+".png";AssetDatabase.ImportAsset(p);var i=(TextureImporter)AssetImporter.GetAtPath(p);i.textureType=TextureImporterType.Sprite;i.spriteImportMode=SpriteImportMode.Single;i.mipmapEnabled=false;i.alphaIsTransparency=true;i.maxTextureSize=4096;i.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Sprite>(p);}
 static Sprite[] Atlas(string name)
 {
  string p=A+name+".png";AssetDatabase.ImportAsset(p);var i=(TextureImporter)AssetImporter.GetAtPath(p);i.textureType=TextureImporterType.Sprite;i.spriteImportMode=SpriteImportMode.Single;i.npotScale=TextureImporterNPOTScale.None;i.isReadable=true;i.textureCompression=TextureImporterCompression.Uncompressed;i.maxTextureSize=4096;i.SaveAndReimport();var t=AssetDatabase.LoadAssetAtPath<Texture2D>(p);var px=t.GetPixels32();var defs=new SpriteMetaData[9];int cw=t.width/3,ch=t.height/3;
  for(int k=0;k<9;k++){int sx=k%3*cw,sy=(2-k/3)*ch,minx=sx+cw,maxx=sx,miny=sy+ch,maxy=sy;for(int y=sy+12;y<sy+ch-12;y++)for(int x=sx+12;x<sx+cw-12;x++)if(px[y*t.width+x].a>32){minx=Math.Min(minx,x);maxx=Math.Max(maxx,x);miny=Math.Min(miny,y);maxy=Math.Max(maxy,y);}defs[k]=new SpriteMetaData{name=name+k,rect=new Rect(minx,miny,maxx-minx+1,maxy-miny+1),pivot=new Vector2(.5f,.5f),alignment=0};}
  i.textureType=TextureImporterType.Sprite;i.spriteImportMode=SpriteImportMode.Multiple;i.spritesheet=defs;i.mipmapEnabled=false;i.alphaIsTransparency=true;i.SaveAndReimport();return AssetDatabase.LoadAllAssetsAtPath(p).OfType<Sprite>().OrderBy(x=>x.name).ToArray();
 }
 static UnityEngine.UI.Image Image(Transform p,string n,Vector2 pos,Vector2 size,Sprite sprite,Color? color=null){var g=Node(p,n,true);Rect(g.transform,pos,size);var i=Add<UnityEngine.UI.Image>(g);i.sprite=sprite;i.color=color??Color.white;i.raycastTarget=false;return i;}
 static UnityEngine.UI.Text Text(Transform p,string n,string value,Vector2 pos,Vector2 size,int fs,Color color){var g=Node(p,n,true);Rect(g.transform,pos,size);var t=Add<UnityEngine.UI.Text>(g);t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.text=value;t.fontSize=fs;t.fontStyle=FontStyle.Bold;t.color=color;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;return t;}
 static void World(Transform root,string n,Sprite sprite,Vector2 foot,float width,float height,StageManager stage,bool collision=false,bool idle=false)
 {
  var g=Node(root,n);g.transform.localPosition=foot;var visual=Node(g.transform,"Art");visual.transform.localPosition=new Vector3(0,height*.5f,0);visual.transform.localScale=new Vector3(width/sprite.bounds.size.x,height/sprite.bounds.size.y,1);Add<SpriteRenderer>(visual).sprite=sprite;
  if(collision){var c=Add<BoxCollider2D>(g);c.size=new Vector2(width*.9f,Mathf.Min(.7f,height*.4f));c.offset=new Vector2(0,.3f);}
  var depth=Add<ShopDepth>(g);depth.stage=stage;depth.idle=idle;depth.footOffset=idle?-.8f:n.Contains("Counter")?-.7f:0;
 }
 public static string Configure()
 {
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(Application.isPlaying||scene.isDirty)throw new Exception("saved edit scene required");
  var stage=UnityEngine.Object.FindAnyObjectByType<StageManager>();var walk=UnityEngine.Object.FindAnyObjectByType<SceneShop>();var canvas=UnityEngine.Object.FindAnyObjectByType<Canvas>();var pages=UnityEngine.Object.FindAnyObjectByType<GamePages>();var hud=UnityEngine.Object.FindAnyObjectByType<ConceptHUD>();var kit=Atlas("UIKit");var shop=Atlas("ShopAtlas");var icons=Atlas("BuffAtlas");var labels=Atlas("Labels");var logo=Single("Logo");var floor=Single("Floor");
  var sc=walk.scenery.transform;sc.Find("Backdrop").GetComponent<SpriteRenderer>().sprite=floor;var bg=sc.Find("Backdrop");bg.localScale=new Vector3(20/floor.bounds.size.x,11.25f/floor.bounds.size.y,1);bg.GetComponent<SpriteRenderer>().sortingOrder=-5;
  walk.buffIcons=icons;
  World(sc,"GoldKiosk",shop[0],new Vector2(-4.2f,1.2f),6.4f,3.1f,stage,true);
  World(sc,"BloodKiosk",shop[1],new Vector2(4.2f,1.2f),6.4f,3.1f,stage,true);
  World(sc,"GoldVendor",shop[2],new Vector2(-4.2f,1.4f),1.65f,1.4f,stage,false,true);
  World(sc,"BloodVendor",shop[3],new Vector2(4.2f,1.4f),1.65f,1.4f,stage,false,true);
  World(sc,"GoldCounter",shop[7],new Vector2(-4.2f,1.1f),6.1f,.6f,stage);
  World(sc,"BloodCounter",shop[7],new Vector2(4.2f,1.1f),6.1f,.6f,stage);
  World(sc,"ForegroundLeft",shop[8],new Vector2(-9.1f,-5.5f),2,3,stage,true);
  World(sc,"ForegroundRight",shop[8],new Vector2(9.1f,-5.5f),2,3,stage,true);
  for(int edge=0;edge<4;edge++){var wall=Node(sc,"ShopWall"+edge);wall.transform.localPosition=edge<2?new Vector3(edge==0?-10:10,0,0):new Vector3(0,edge==2?-5.8f:5.8f,0);var collider=Add<BoxCollider2D>(wall);collider.size=edge<2?new Vector2(.3f,12):new Vector2(20,.3f);}
  var font=Font.CreateDynamicFontFromOSFont("Microsoft YaHei",64);
  for(int k=0;k<2;k++){var title=sc.Find("StoreTitle"+k);title.localPosition=new Vector3(k==0?-4.2f:4.2f,3.65f,0);var tm=title.GetComponent<TextMesh>();tm.characterSize=.07f;tm.fontSize=64;tm.font=font;tm.GetComponent<MeshRenderer>().sharedMaterial=font.material;tm.GetComponent<MeshRenderer>().sortingOrder=1600;}
  for(int k=0;k<9;k++)
  {
   var target=walk.targets[k];target.localPosition=k<6?new Vector3((k<3?-5.8f:2.6f)+(k%3)*1.6f,-1.1f,0):k==6?new Vector3(-8.4f,.4f,0):k==7?new Vector3(8.4f,.4f,0):new Vector3(7,-4.4f,0);
   var renderer=target.GetComponent<SpriteRenderer>();renderer.enabled=false;
   World(target,"Display",shop[k<6?4:k<8?5:6],Vector2.zero,k<6?1.55f:k<8?1.7f:3.2f,k<6?1.2f:k<8?2.7f:1.5f,stage,k<8);
   // SceneShop retains its highlight target renderer; the new art receives its tint separately.
   var highlight=target.GetComponent<SpriteRenderer>();highlight.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Task007F/Spark.png");highlight.enabled=true;highlight.color=Color.clear;highlight.sortingOrder=1040;target.localScale=Vector3.one;
   var sign=walk.signs[k];sign.transform.localPosition=new Vector3(0,k<6?.32f:.5f,0);sign.characterSize=k<6?.035f:.05f;sign.fontSize=64;sign.font=font;sign.GetComponent<MeshRenderer>().sharedMaterial=font.material;sign.GetComponent<MeshRenderer>().sortingOrder=1500;
   if(k>=6&&k<8)sign.GetComponent<MeshRenderer>().enabled=false;
   if(k<6){walk.icons[k].transform.localPosition=new Vector3(0,1.45f,0);walk.icons[k].transform.localScale=Vector3.one*(.95f/icons[0].bounds.size.x);walk.icons[k].color=Color.white;walk.icons[k].sortingOrder=1400;}
  }
  Add<ShopDepth>(walk.shop.Health.gameObject).stage=stage;
  // Independent shadow geometry stays on the floor and follows the same warm overhead lighting.
  for(int k=0;k<6;k++){var g=Node(walk.targets[k],"GroundShadow");var r=Add<SpriteRenderer>(g);r.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Task007F/Coin.png");r.color=new Color(0,0,0,.28f);r.sortingOrder=0;g.transform.localPosition=new Vector3(.12f,-.03f,0);g.transform.localScale=new Vector3(1.3f,.28f,1);}
  walk.tooltipPanel.sprite=kit[5];walk.tooltipPanel.color=Color.white;walk.tooltipPanel.rectTransform.sizeDelta=new Vector2(360,160);Rect(walk.tooltip.transform,new Vector2(30,5),new Vector2(260,112));walk.tooltip.fontSize=16;
  walk.tooltipIcon=Image(walk.tooltipPanel.transform,"SelectedIcon",new Vector2(-128,20),new Vector2(55,55),icons[3]);
  var key=Image(walk.tooltipPanel.transform,"Keycap",new Vector2(85,-47),new Vector2(30,29),kit[2]);Text(key.transform,"F","F",Vector2.zero,new Vector2(28,28),19,Color.white);Text(key.transform,"Buy","购买",new Vector2(50,0),new Vector2(65,30),19,Color.white);
  // Pointer vertices are computed from the selected world object.
  var pointerGo=Node(walk.tooltipPanel.transform,"Pointer",true);var oldPointer=pointerGo.GetComponent<UnityEngine.UI.Image>();if(oldPointer!=null)UnityEngine.Object.DestroyImmediate(oldPointer);walk.tooltipPointer=Add<TooltipPointerGraphic>(pointerGo);walk.tooltipPointer.color=new Color(1,.75f,.25f);walk.tooltipPointer.raycastTarget=false;Rect(pointerGo.transform,Vector2.zero,new Vector2(360,160));pointerGo.transform.SetAsFirstSibling();
  for(int k=0;k<2;k++){var b=walk.refreshButtons[k];Rect(b.transform,new Vector2(k==0?-550:550,65),new Vector2(105,65));b.GetComponent<UnityEngine.UI.Image>().color=Color.clear;b.GetComponentInChildren<UnityEngine.UI.Text>().fontSize=18;}
  var main=pages.transform.Find("MainMenu");main.Find("Title").gameObject.SetActive(false);Image(main,"ArtLogo",new Vector2(0,145),new Vector2(790,265),logo);
  for(int k=0;k<3;k++){var b=main.Find(new[]{"Start","Settings","Quit"}[k]);Rect(b,new Vector2(0,-35-k*83),new Vector2(380,65));var label=b.GetComponentInChildren<UnityEngine.UI.Text>();label.fontSize=36;label.enabled=false;Image(b,"ArtLabel",Vector2.zero,new Vector2(k==0?245:k==1?110:200,55),labels[k]);var arrow=Image(b,"ArtArrow",new Vector2(-165,0),new Vector2(45,30),labels[3]);arrow.gameObject.SetActive(false);var line=Image(b,"BrushUnderline",new Vector2(0,-27),new Vector2(230,9),labels[4]);line.gameObject.SetActive(false);}
  // Replace inherited wireframe buttons throughout every page.
  foreach(var b in canvas.GetComponentsInChildren<UnityEngine.UI.Button>(true)){
   if(b.transform.IsChildOf(main)||b.transform.name.StartsWith("SceneRefresh"))continue;
   var im=b.GetComponent<UnityEngine.UI.Image>();im.sprite=b.name=="Retry"?kit[3]:kit[4];im.color=Color.white;var o=b.GetComponent<UnityEngine.UI.Outline>();if(o!=null)o.enabled=false;
  }
  var settings=pages.transform.Find("SettingsPanel");settings.GetComponent<UnityEngine.UI.Image>().color=new Color(.04f,.045f,.07f,.98f);
  var result=pages.transform.Find("Result");result.Find("Summary").GetComponent<UnityEngine.UI.Text>().enabled=false;Rect(result.Find("ReportTitle"),new Vector2(150,255),new Vector2(600,80));result.Find("ReportTitle").GetComponent<UnityEngine.UI.Text>().fontSize=60;
  var cards=Add<ResultCards>(result.gameObject);cards.stage=stage;cards.failureSeal=kit[6];cards.successSeal=kit[7];cards.seal=Image(result,"Seal",new Vector2(500,-80),new Vector2(170,170),kit[6]);cards.badge=Text(result,"ResultBadge","本局失败",new Vector2(465,220),new Vector2(200,50),26,new Color(.5f,.08f,.08f));
  string[] headings={"到达关卡","剩余金币","失败原因"};UnityEngine.UI.Text[] values=new UnityEngine.UI.Text[3];
  for(int k=0;k<3;k++){var card=Image(result,"InfoCard"+k,new Vector2(-10+k*215,80),new Vector2(210,150),kit[4]);Text(card.transform,"Heading",headings[k],new Vector2(0,40),new Vector2(190,35),23,new Color(1,.75f,.3f));values[k]=Text(card.transform,"Value","",new Vector2(0,-5),new Vector2(185,90),k==2?24:37,new Color(1,.92f,.74f));}
  cards.artTitle=Image(result,"ResultArtTitle",new Vector2(115,255),new Vector2(520,95),labels[5]);cards.artBadge=Image(result,"ResultArtBadge",new Vector2(465,220),new Vector2(160,50),labels[7]);cards.failureTitle=labels[5];cards.successTitle=labels[6];cards.failureBadge=labels[7];cards.successBadge=labels[8];result.Find("ReportTitle").GetComponent<UnityEngine.UI.Text>().enabled=false;cards.badge.enabled=false;
  var badgePlate=Image(result,"BadgePlate",new Vector2(465,220),new Vector2(190,60),kit[4]);badgePlate.transform.SetSiblingIndex(cards.artBadge.transform.GetSiblingIndex());
  for(int k=0;k<3;k++){var card=result.Find("InfoCard"+k);Image(card,"HeadingIcon",new Vector2(-72,40),new Vector2(25,25),k==0?kit[1]:k==1?AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Task007F/Coin.png"):icons[6]);Rect(card.Find("Heading"),new Vector2(15,40),new Vector2(150,35));}
  cards.stageText=values[0];cards.goldText=values[1];cards.reasonText=values[2];Text(result,"OwnedHeading","本局强化",new Vector2(-15,-65),new Vector2(220,40),27,new Color(.2f,.15f,.1f));
  Rect(result.Find("Retry"),new Vector2(125,-230),new Vector2(300,85));Rect(result.Find("Menu"),new Vector2(430,-230),new Vector2(300,85));result.Find("Retry").GetComponentInChildren<UnityEngine.UI.Text>().color=new Color(.15f,.09f,.03f);
  // Art frames and live labels remain independent layers.
  var avatar=canvas.transform.Find("MechPortrait");Rect(avatar,new Vector2(-575,303),new Vector2(68,86));var hpFrame=Image(canvas.transform,"HealthArtFrame",new Vector2(-484,305),new Vector2(265,80),kit[0]);hpFrame.transform.SetSiblingIndex(0);
  Rect(hud.healthFill.transform,new Vector2(-452,305),new Vector2(167,29));var healthText=canvas.transform.Find("HUD/HealthText");Rect(healthText,new Vector2(-452,305),new Vector2(170,32));healthText.GetComponent<UnityEngine.UI.Text>().fontSize=25;
  Rect(canvas.transform.Find("HUD/GoldText"),new Vector2(-520,254),new Vector2(130,40));Image(canvas.transform,"GoldIcon",new Vector2(-598,254),new Vector2(35,35),AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Task007F/Coin.png"));Image(canvas.transform,"ShieldIcon",new Vector2(-600,208),new Vector2(42,45),icons[7]);
  var badge=Image(canvas.transform,"StageArtBadge",new Vector2(0,305),new Vector2(260,85),kit[1]);badge.transform.SetSiblingIndex(0);Rect(canvas.transform.Find("StageStatus"),new Vector2(0,305),new Vector2(235,70));canvas.transform.Find("StageStatus").GetComponent<UnityEngine.UI.Text>().fontSize=23;
  Rect(pages.transform.Find("BossBar"),new Vector2(0,235),new Vector2(510,55));pages.transform.Find("BossBar").GetComponent<UnityEngine.UI.Image>().sprite=kit[4];pages.transform.Find("BossBar").GetComponent<UnityEngine.UI.Image>().color=Color.white;pages.transform.Find("BossBar").GetComponent<UnityEngine.UI.Image>().raycastTarget=false;Rect(pages.transform.Find("BossBar/Fill"),new Vector2(0,-3),new Vector2(445,18));Rect(pages.transform.Find("BossBar/Value"),new Vector2(0,15),new Vector2(480,25));pages.transform.Find("BossBar/Value").GetComponent<UnityEngine.UI.Text>().fontSize=18;
  Rect(pages.transform.Find("OpenSettings"),new Vector2(602,310),new Vector2(55,66));pages.transform.Find("OpenSettings").GetComponent<UnityEngine.UI.Image>().sprite=kit[8];pages.transform.Find("OpenSettings").GetComponentInChildren<UnityEngine.UI.Text>().text="ESC";Rect(pages.transform.Find("OpenSettings").GetChild(0),new Vector2(0,-27),new Vector2(55,22));
  for(int k=0;k<hud.definitions.Length;k++){
   var slot=hud.levels[k].transform.parent;Rect(slot,new Vector2(410+(k%4)*45,325-(k/4)*54),new Vector2(40,40));slot.GetComponent<UnityEngine.UI.Image>().sprite=kit[2];slot.GetComponent<UnityEngine.UI.Image>().color=Color.white;Image(slot,"ArtIcon",Vector2.zero,new Vector2(30,30),icons[(int)hud.definitions[k].Effect]);hud.levels[k].transform.SetAsLastSibling();
   var rs=hud.resultLevels[k].transform.parent;Rect(rs,new Vector2(-25+k*46,-125),new Vector2(42,42));rs.GetComponent<UnityEngine.UI.Image>().sprite=kit[2];rs.GetComponent<UnityEngine.UI.Image>().color=Color.white;Image(rs,"ArtIcon",Vector2.zero,new Vector2(32,32),icons[(int)hud.definitions[k].Effect]);hud.resultLevels[k].transform.SetAsLastSibling();
  }
  // Replace low-contrast grid with illustrated plates while preserving arena dimensions.
  var floorRenderer=GameObject.Find("Floor").GetComponent<SpriteRenderer>();floorRenderer.sprite=floor;floorRenderer.drawMode=SpriteDrawMode.Simple;floorRenderer.transform.localScale=new Vector3(40/floor.bounds.size.x,24/floor.bounds.size.y,1);
  foreach(var n in new[]{"GoldIcon","ShieldIcon","HealthArtFrame","StageArtBadge"})Add<GameplayDecoration>(canvas.transform.Find(n).gameObject).stage=stage;
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return "Layered art, camera, collisions, HUD and cards saved";
 }
}
