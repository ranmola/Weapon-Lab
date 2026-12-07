using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WeaponLab;
public static class Task007GSetup
{
 const string Art="Assets/Art/Task007G/";
 static T Add<T>(GameObject go) where T:Component {var c=go.GetComponent<T>();if(c==null)c=go.AddComponent<T>();return c;}
 static void Ref(UnityEngine.Object o,string n,UnityEngine.Object v){var d=new SerializedObject(o);d.FindProperty(n).objectReferenceValue=v;d.ApplyModifiedPropertiesWithoutUndo();}
 static Sprite Import(string n){string p=Art+n+".png";AssetDatabase.ImportAsset(p);var t=(TextureImporter)AssetImporter.GetAtPath(p);t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;t.mipmapEnabled=false;t.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Sprite>(p);}
 static GameObject Node(Transform p,string n){var t=p.Find(n);if(t!=null)return t.gameObject;var go=new GameObject(n,typeof(RectTransform));go.transform.SetParent(p,false);return go;}
 static void Rect(Transform t,Vector2 pos,Vector2 size){var r=(RectTransform)t;r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;}
 static UnityEngine.UI.Image Image(Transform p,string n,Vector2 pos,Vector2 size,Color color,Sprite sprite=null){var g=Node(p,n);Rect(g.transform,pos,size);var i=Add<UnityEngine.UI.Image>(g);i.color=color;i.sprite=sprite;i.raycastTarget=false;return i;}
 static UnityEngine.UI.Text Text(Transform p,string n,string value,Vector2 pos,Vector2 size,int fs,Color color){var g=Node(p,n);Rect(g.transform,pos,size);var t=Add<UnityEngine.UI.Text>(g);t.text=value;t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.fontSize=fs;t.color=color;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;return t;}
 static Sprite Icon(int i)=>AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Task007F/Buff"+i+".png");
 public static string Configure()
 {
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(Application.isPlaying||scene.isDirty||!scene.path.EndsWith("WeaponLab_006.unity"))throw new Exception("saved006 required");
  var stage=UnityEngine.Object.FindAnyObjectByType<StageManager>();var shop=UnityEngine.Object.FindAnyObjectByType<ShopManager>();var canvas=UnityEngine.Object.FindAnyObjectByType<Canvas>();var pages=UnityEngine.Object.FindAnyObjectByType<GamePages>();
  var world=GameObject.Find("SceneShop");if(world==null)world=new GameObject("SceneShop");var walk=Add<SceneShop>(world);walk.stage=stage;walk.shop=shop;
  var scenery=world.transform.Find("Scenery");if(scenery==null){var g=new GameObject("Scenery");g.transform.SetParent(world.transform);scenery=g.transform;}walk.scenery=scenery.gameObject;
  var backdrop=scenery.Find("Backdrop");if(backdrop==null){var g=new GameObject("Backdrop");g.transform.SetParent(scenery);backdrop=g.transform;}
  var sr=Add<SpriteRenderer>(backdrop.gameObject);sr.sprite=Import("Shop");sr.sortingOrder=30;backdrop.localScale=new Vector3(31/sr.sprite.bounds.size.x,17.5f/sr.sprite.bounds.size.y,1);
  
  string pedestalPath=Art+"Pedestal.png";
  if(!System.IO.File.Exists(pedestalPath)){
   var texture=new Texture2D(128,128,TextureFormat.RGBA32,false);var pixels=new Color[128*128];
   for(int y=0;y<128;y++)for(int x=0;x<128;x++){
    float dx=(x-64)/57f,dy=(y-79)/23f;bool top=dx*dx+dy*dy<1;bool body=x>7&&x<121&&y>19&&y<78;
    Color c=Color.clear;if(body)c=y<25||x<12||x>116?new Color(.15f,.15f,.18f):new Color(.52f,.49f,.5f);if(top)c=dx*dx+dy*dy>.74f?new Color(1,.82f,.38f):new Color(.3f,.3f,.34f);
    if(y>28&&y<50&&x>20&&x<108)c=new Color(.11f,.13f,.17f);pixels[y*128+x]=c;
   }texture.SetPixels(pixels);texture.Apply();System.IO.File.WriteAllBytes(pedestalPath,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);
  }
  var plinth=Import("Pedestal");
  for(int k=0;k<2;k++){
   var stallTitle=scenery.Find("StoreTitle"+k);if(stallTitle==null){var g=new GameObject("StoreTitle"+k);g.transform.SetParent(scenery);stallTitle=g.transform;}
   stallTitle.localPosition=new Vector3(k==0?-6:6,4.5f,0);var tm=Add<TextMesh>(stallTitle.gameObject);tm.font=Font.CreateDynamicFontFromOSFont("Microsoft YaHei",48);tm.fontSize=48;tm.characterSize=.15f;tm.anchor=TextAnchor.MiddleCenter;tm.text=k==0?"金币商店":"血量商店";tm.color=k==0?new Color(1,.8f,.35f):new Color(1,.55f,.6f);tm.GetComponent<MeshRenderer>().sharedMaterial=tm.font.material;tm.GetComponent<MeshRenderer>().sortingOrder=35;
  }
  walk.targets=new Transform[9];walk.icons=new SpriteRenderer[6];walk.signs=new TextMesh[9];walk.buffIcons=Enumerable.Range(0,9).Select(Icon).ToArray();
  var square=GameObject.Find("Floor").GetComponent<SpriteRenderer>().sprite;var font=Font.CreateDynamicFontFromOSFont("Microsoft YaHei",30);
  for(int i=0;i<9;i++)
  {
   string n="Target"+i;var target=scenery.Find(n);if(target==null){var g=new GameObject(n);g.transform.SetParent(scenery);target=g.transform;}
   target.localPosition=i<6?new Vector3((i<3?-7:3)+(i%3)*2,0,0):i==6?new Vector3(-10,2,0):i==7?new Vector3(10,2,0):new Vector3(9,-4,0);
   walk.targets[i]=target;var pedestal=Add<SpriteRenderer>(target.gameObject);pedestal.sprite=plinth;pedestal.sortingOrder=32;target.localScale=Vector3.one;
   var label=target.Find("Price");if(label==null){var g=new GameObject("Price");g.transform.SetParent(target);label=g.transform;}label.localPosition=new Vector3(0,-.65f,0);var mesh=Add<TextMesh>(label.gameObject);mesh.font=font;mesh.fontSize=32;mesh.characterSize=.08f;mesh.anchor=TextAnchor.MiddleCenter;mesh.GetComponent<MeshRenderer>().sharedMaterial=font.material;mesh.GetComponent<MeshRenderer>().sortingOrder=35;walk.signs[i]=mesh;mesh.text=i==8?"下一关  F":i>=6?"刷新 免费":"";
   if(i<6){var icon=target.Find("Icon");if(icon==null){var g=new GameObject("Icon");g.transform.SetParent(target);icon=g.transform;}icon.localPosition=new Vector3(0,.35f,0);icon.localScale=Vector3.one*.6f;walk.icons[i]=Add<SpriteRenderer>(icon.gameObject);walk.icons[i].sprite=Icon(i);walk.icons[i].color=i<3?new Color(1,.7f,.2f):new Color(1,.35f,.4f);walk.icons[i].sortingOrder=34;}
  }
  // Keep player in front of the independent room plate.
  GameObject.Find("Player").transform.Find("Visual").GetComponent<SpriteRenderer>().sortingOrder=40;
  var tooltip=Image(canvas.transform,"WalkShopTooltip",new Vector2(-240,-210),new Vector2(550,140),new Color(.07f,.07f,.1f,.96f));walk.tooltipPanel=tooltip;walk.tooltip=Text(tooltip.transform,"Text","",Vector2.zero,new Vector2(525,130),19,new Color(1,.92f,.72f));
  Ref(stage,"sceneShop",walk);var old=UnityEngine.Object.FindAnyObjectByType<ShopUI>();var d=new SerializedObject(old);d.FindProperty("scenePresentation").boolValue=true;d.ApplyModifiedPropertiesWithoutUndo();canvas.transform.Find("DualShopPanel").gameObject.SetActive(false);
  foreach(string name in new[]{"MainMenu","Result"})
  {
   var root=pages.transform.Find(name);var image=root.GetComponent<UnityEngine.UI.Image>();image.sprite=Import(name=="MainMenu"?"Menu":"Result");image.color=Color.white;
  }
  var main=pages.transform.Find("MainMenu");foreach(string n in new[]{"Hero","HeroRing","Specimen","Brand","Build","Accent"})if(main.Find(n)!=null)main.Find(n).gameObject.SetActive(false);
  var title=main.Find("Title").GetComponent<UnityEngine.UI.Text>();title.text="WEAPON LAB\n武器实验室";title.fontSize=54;title.alignment=TextAnchor.MiddleCenter;title.color=new Color(1,.61f,.25f);Rect(title.transform,new Vector2(0,180),new Vector2(850,180));
  for(int i=0;i<3;i++){var b=main.Find(new[]{"Start","Settings","Quit"}[i]);Rect(b,new Vector2(0,-15-i*85),new Vector2(360,65));b.GetComponent<UnityEngine.UI.Image>().color=new Color(.1f,.1f,.12f,.1f);b.GetComponentInChildren<UnityEngine.UI.Text>().fontSize=32;b.GetComponent<UnityEngine.UI.Outline>().enabled=false;Add<MenuOptionStyle>(b.gameObject);}
  var result=pages.transform.Find("Result");Text(result,"ReportTitle","实验报告",new Vector2(245,250),new Vector2(650,70),48,new Color(.5f,.06f,.06f));Rect(result.Find("Summary"),new Vector2(245,100),new Vector2(650,260));result.Find("Summary").GetComponent<UnityEngine.UI.Text>().color=new Color(.25f,.07f,.06f);Rect(result.Find("Retry"),new Vector2(100,-220),new Vector2(300,70));Rect(result.Find("Menu"),new Vector2(425,-220),new Vector2(300,70));
  var hud=Add<ConceptHUD>(canvas.gameObject);hud.stage=stage;hud.shop=shop;hud.definitions=AssetDatabase.FindAssets("t:BuffDefinition").Select(g=>AssetDatabase.LoadAssetAtPath<BuffDefinition>(AssetDatabase.GUIDToAssetPath(g))).GroupBy(x=>x.Id).Select(x=>x.First()).ToArray();
  var portrait=Image(canvas.transform,"MechPortrait",new Vector2(-565,290),new Vector2(80,80),Color.white,AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Task007F/Player.png"));
  var fill=Image(canvas.transform,"HPFill",new Vector2(-415,300),new Vector2(210,28),new Color(.8f,.12f,.22f),Icon(8));fill.sprite=pages.transform.Find("BossBar/Fill").GetComponent<UnityEngine.UI.Image>().sprite;fill.type=UnityEngine.UI.Image.Type.Filled;fill.fillMethod=UnityEngine.UI.Image.FillMethod.Horizontal;hud.healthFill=fill;
  var h=canvas.transform.Find("HUD");h.GetComponent<UnityEngine.UI.Image>().color=Color.clear;Rect(h.Find("HealthText"),new Vector2(-415,300),new Vector2(210,30));Rect(h.Find("GoldText"),new Vector2(-450,260),new Vector2(220,30));
  // HUD children are positioned relative to the screen center rather than the old full-width strip.
  Rect(h,Vector2.zero,new Vector2(1280,720));fill.transform.SetSiblingIndex(h.GetSiblingIndex());
  Rect(canvas.transform.Find("StageStatus"),new Vector2(0,320),new Vector2(350,45));Rect(canvas.transform.Find("StageFeedback"),new Vector2(-440,227),new Vector2(300,28));
  Rect(pages.transform.Find("BossBar"),new Vector2(0,245),new Vector2(480,45));Rect(pages.transform.Find("BossBar/Fill"),Vector2.zero,new Vector2(470,34));Rect(pages.transform.Find("BossBar/Value"),Vector2.zero,new Vector2(470,40));
  Rect(pages.transform.Find("OpenSettings"),new Vector2(590,315),new Vector2(85,55));pages.transform.Find("OpenSettings").GetComponentInChildren<UnityEngine.UI.Text>().text="⚙ ESC";pages.transform.Find("OpenSettings").GetComponentInChildren<UnityEngine.UI.Text>().fontSize=17;
  hud.levels=new UnityEngine.UI.Text[hud.definitions.Length];hud.resultLevels=new UnityEngine.UI.Text[hud.definitions.Length];
  for(int i=0;i<hud.definitions.Length;i++){var def=hud.definitions[i];var icon=Image(canvas.transform,"Owned"+i,new Vector2(350+(i%4)*50,320-(i/4)*57),new Vector2(34,34),new Color(1,.8f,.4f),Icon((int)def.Effect));hud.levels[i]=Text(icon.transform,"Rank","",new Vector2(0,-25),new Vector2(50,18),12,Color.white);var ri=Image(result,"Owned"+i,new Vector2(0+i*55,-95),new Vector2(38,38),new Color(.2f,.15f,.1f),Icon((int)def.Effect));hud.resultLevels[i]=Text(ri.transform,"Rank","",new Vector2(0,-27),new Vector2(50,22),14,Color.black);}
  // Tooltip text uses the same runtime Chinese font initialization as the existing UI.
  walk.tooltip.font=font;
  walk.refreshButtons=new UnityEngine.UI.Button[2];for(int i=0;i<2;i++){var image=Image(canvas.transform,"SceneRefresh"+i,new Vector2(i==0?-500:500,110),new Vector2(115,75),new Color(.14f,.1f,.12f));image.raycastTarget=true;var button=Add<UnityEngine.UI.Button>(image.gameObject);button.targetGraphic=image;Add<ShopInteraction>(image.gameObject);Text(image.transform,"Label","刷新",Vector2.zero,new Vector2(110,70),18,new Color(1,.8f,.5f));walk.refreshButtons[i]=button;}
  scenery.gameObject.SetActive(false);tooltip.gameObject.SetActive(false);
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return "Configured scene shop and concept layouts";
 }
}
