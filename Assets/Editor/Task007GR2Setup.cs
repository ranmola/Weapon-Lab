using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using WeaponLab;
public static class Task007GR2Setup
{
 const string Art="Assets/Art/Task007GR2/";
 static Font font;
 static T Add<T>(GameObject go) where T:Component {var component=go.GetComponent<T>();return component!=null?component:go.AddComponent<T>();}
 static Transform Node(Transform p,string name){var t=p.Find(name);if(t!=null)return t;var g=new GameObject(name,typeof(RectTransform));g.transform.SetParent(p,false);return g.transform;}
 static void Rect(Transform t,float x,float y,float w,float h){var r=(RectTransform)t;r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);}
 static Sprite Load(string name){string path=Art+name+".png";var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;imp.alphaIsTransparency=true;imp.mipmapEnabled=false;imp.npotScale=TextureImporterNPOTScale.None;imp.isReadable=true;imp.maxTextureSize=4096;imp.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Sprite>(path);}
 static Image Image(Transform p,string name,float x,float y,float w,float h,Sprite s,Color? c=null){var t=Node(p,name);Rect(t,x,y,w,h);var im=Add<Image>(t.gameObject);im.sprite=s;im.color=c??Color.white;im.raycastTarget=false;im.preserveAspect=s!=null;return im;}
 static Text Text(Transform p,string name,string value,float x,float y,float w,float h,int size,Color? color=null){var t=Node(p,name);Rect(t,x,y,w,h);var txt=Add<Text>(t.gameObject);txt.font=font;txt.text=value;txt.fontSize=size;txt.color=color??new Color(1,.94f,.83f);txt.alignment=TextAnchor.MiddleLeft;txt.raycastTarget=false;return txt;}
 static void Field(Component c,string n,UnityEngine.Object value){var s=new SerializedObject(c);s.FindProperty(n).objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
 static void Bool(Component c,string n,bool v){var s=new SerializedObject(c);s.FindProperty(n).boolValue=v;s.ApplyModifiedPropertiesWithoutUndo();}
 static void World(Transform t,Sprite s,float opaqueWidth){var r=t.GetComponent<SpriteRenderer>();r.sprite=s;r.color=Color.white;var px=s.texture.GetPixels32();int min=s.texture.width,max=0;for(int y=0;y<s.texture.height;y++)for(int x=0;x<s.texture.width;x++)if(px[y*s.texture.width+x].a>32){min=Math.Min(x,min);max=Math.Max(x,max);}float fraction=(max-min+1f)/s.texture.width;float scale=opaqueWidth/(s.bounds.size.x*fraction);t.localScale=Vector3.one*scale;}
 public static string Configure()
 {
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(Application.isPlaying||scene.isDirty||!scene.path.EndsWith("WeaponLab_006.unity"))throw new Exception("Saved 006 edit scene required");
  font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/NotoSansSC/NotoSansCJKsc-Bold.otf");if(font==null)throw new Exception("Font import pending");
  var canvas=UnityEngine.Object.FindAnyObjectByType<Canvas>();var walk=UnityEngine.Object.FindAnyObjectByType<SceneShop>();var stage=UnityEngine.Object.FindAnyObjectByType<StageManager>();var pages=UnityEngine.Object.FindAnyObjectByType<GamePages>();
  foreach(var txt in canvas.GetComponentsInChildren<Text>(true)){txt.font=font;txt.fontStyle=FontStyle.Normal;}
  foreach(var c in new Component[]{pages,walk,UnityEngine.Object.FindAnyObjectByType<StageHUD>(),UnityEngine.Object.FindAnyObjectByType<ShopUI>(FindObjectsInactive.Include)})if(c!=null)Field(c,"uiFont",font);
  foreach(var txt in walk.scenery.GetComponentsInChildren<TextMesh>(true)){txt.font=font;txt.GetComponent<MeshRenderer>().sharedMaterial=font.material;}
  var sc=walk.scenery.transform;
  World(sc.Find("GoldCounter/Art"),Load("GoldCounter"),6.1f);World(sc.Find("BloodCounter/Art"),Load("BloodCounter"),6.1f);
  foreach(var name in new[]{"GoldCounter","BloodCounter"}){var t=sc.Find(name);t.localPosition=new Vector3(t.localPosition.x,.65f,0);t.Find("Art").localPosition=new Vector3(0,.35f,0);}
  walk.selectionHalos=new SpriteRenderer[6];walk.compactPriceLabels=true;
  for(int i=0;i<6;i++){
   var t=walk.targets[i];t.GetComponent<SpriteRenderer>().enabled=false;
   if(i>=3)World(t.Find("Display/Art"),Load("BloodPedestal"),1.55f);
   var halo=Node(t,"SelectionHalo");var r=Add<SpriteRenderer>(halo.gameObject);r.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Task007F/Spark.png");r.sortingOrder=1020;r.color=Color.clear;halo.localPosition=new Vector3(0,.05f,0);halo.localScale=new Vector3(1.35f,.24f,1);walk.selectionHalos[i]=r;
   walk.signs[i].fontSize=48;walk.signs[i].characterSize=.035f;walk.signs[i].anchor=TextAnchor.MiddleCenter;walk.signs[i].transform.localPosition=new Vector3(.05f,.31f,0);
  }
  sc.Find("StoreTitle0").GetComponent<TextMesh>().text="● 金币商店";sc.Find("StoreTitle1").GetComponent<TextMesh>().text="♥ 血量商店";
  walk.signs[8].text="下一关";walk.signs[8].transform.localPosition=new Vector3(0,.42f,0);walk.signs[8].characterSize=.038f;
  for(int i=0;i<2;i++){Rect(walk.refreshButtons[i].transform,i==0?-550:550,66,91,47);walk.refreshButtons[i].GetComponentInChildren<Text>().fontSize=14;}
  walk.tooltipPanel.sprite=Load("TooltipPlain");walk.tooltipPanel.preserveAspect=false;walk.tooltipPanel.rectTransform.sizeDelta=new Vector2(350,170);walk.tooltipIcon.gameObject.SetActive(false);walk.tooltipPanel.transform.Find("Keycap").gameObject.SetActive(false);
  var view=Add<ShopProductView>(walk.gameObject);view.world=walk;view.content=(RectTransform)Node(walk.tooltipPanel.transform,"ProductLayout");Rect(view.content,0,0,350,170);
  view.icon=Image(view.content,"Icon",-125,28,55,55,null);view.title=Text(view.content,"Title","",-35,51,200,30,23);view.rank=Text(view.content,"Rank","",-35,25,200,24,15,new Color(.85f,.75f,.5f));view.effect=Text(view.content,"Effect","",25,-6,260,45,15);
  Image(view.content,"Divider",0,-32,305,1,null,new Color(.7f,.52f,.2f));view.cost=Text(view.content,"Cost","",-70,-55,150,25,17);view.status=Text(view.content,"Action","",80,-55,155,25,16);
  var avatar=canvas.transform.Find("MechPortrait").GetComponent<Image>();avatar.sprite=Load("Portrait");avatar.preserveAspect=true;Rect(avatar.transform,-574,303,83,83);
  Bool(UnityEngine.Object.FindAnyObjectByType<CurrencyHUD>(),"compact",true);Bool(UnityEngine.Object.FindAnyObjectByType<PlayerHealthHUD>(),"compact",true);
  var hp=canvas.transform.Find("HUD/HealthText").GetComponent<Text>();hp.alignment=TextAnchor.MiddleCenter;Add<Outline>(hp.gameObject).effectColor=new Color(0,0,0,.8f);
  canvas.transform.Find("StageFeedback").gameObject.SetActive(false);
  var boss=pages.transform.Find("BossBar");boss.GetComponent<Image>().sprite=Load("BossBar");boss.GetComponent<Image>().preserveAspect=true;Rect(boss,0,237,490,63);Rect(boss.Find("Fill"),18,-10,365,12);Rect(boss.Find("Value"),32,12,390,25);boss.Find("Value").GetComponent<Text>().fontSize=15;
  Image(boss,"Portrait",-205,0,45,45,Load("Boss05"));
  foreach(var slot in canvas.GetComponentsInChildren<Image>(true).Where(x=>x.name.StartsWith("Owned")&&!x.name.Contains("Heading"))){slot.sprite=null;slot.color=new Color(.08f,.065f,.11f,.85f);Add<Outline>(slot.gameObject).effectColor=new Color(.45f,.35f,.5f);}
  var result=pages.transform.Find("Result");var cards=result.GetComponent<ResultCards>();cards.failureSeal=Load("InkStamp");cards.successSeal=Load("SuccessStamp");cards.failureTitle=Load("DefeatTitle");cards.successTitle=Load("SuccessTitle");cards.seal.preserveAspect=true;Rect(cards.seal.transform,495,-115,150,150);cards.artTitle.preserveAspect=true;Rect(cards.artTitle.transform,120,250,490,95);
  result.Find("BadgePlate").gameObject.SetActive(false);cards.artBadge.gameObject.SetActive(false);cards.artBadge=null;cards.badge.enabled=true;Rect(cards.badge.transform,440,207,150,32);cards.badge.alignment=TextAnchor.MiddleCenter;cards.badge.color=new Color(.55f,.06f,.06f);
  for(int i=0;i<3;i++){var card=result.Find("InfoCard"+i);card.GetComponent<Image>().sprite=Load("ResultCard");card.GetComponent<Image>().preserveAspect=true;Rect(card,-5+i*205,70,195,141);card.Find("Heading").GetComponent<Text>().fontSize=20;card.Find("Value").GetComponent<Text>().fontSize=i==2?20:34;}
  cards.outcomeHeading=result.Find("InfoCard2/Heading").GetComponent<Text>();
  var tag=Image(result,"OwnedTag",-40,-47,160,34,null,new Color(.84f,.61f,.2f));tag.transform.SetSiblingIndex(result.Find("OwnedHeading").GetSiblingIndex());Rect(result.Find("OwnedHeading"),-40,-47,150,33);result.Find("OwnedHeading").GetComponent<Text>().fontSize=22;Image(result,"OwnedRule",275,-47,425,2,null,new Color(.55f,.39f,.2f));
  foreach(var name in new[]{"Retry","Menu"}){var b=result.Find(name);b.GetComponent<Image>().sprite=Load(name=="Retry"?"PrimaryButton":"SecondaryButton");b.GetComponent<Image>().preserveAspect=true;b.GetComponentInChildren<Text>().fontSize=25;}
  var settings=pages.transform.Find("SettingsPanel");var panel=Image(settings,"Panel",0,0,680,520,Load("ResultCard"));panel.preserveAspect=false;panel.transform.SetAsFirstSibling();panel.color=new Color(.8f,.8f,.8f,1);
  var slider=settings.Find("Volume").GetComponent<Slider>();slider.GetComponent<Image>().color=new Color(.035f,.03f,.05f);var fill=Image(slider.transform,"Fill",0,0,0,0,null,new Color(.9f,.64f,.22f));fill.rectTransform.anchorMin=Vector2.zero;fill.rectTransform.anchorMax=Vector2.one;fill.rectTransform.offsetMin=new Vector2(4,4);fill.rectTransform.offsetMax=new Vector2(-4,-4);slider.fillRect=fill.rectTransform;slider.handleRect.GetComponent<Image>().color=new Color(1,.85f,.4f);slider.handleRect.sizeDelta=new Vector2(18,32);
  settings.Find("Fullscreen").GetComponent<Image>().color=new Color(.08f,.065f,.1f);settings.Find("Fullscreen/Check").GetComponent<Image>().color=new Color(.98f,.78f,.32f);
  foreach(var b in settings.GetComponentsInChildren<Button>(true)){b.GetComponent<Image>().sprite=Load(b.name=="Close"?"PrimaryButton":"SecondaryButton");b.GetComponent<Image>().preserveAspect=true;}
  var floor=GameObject.Find("Floor").GetComponent<SpriteRenderer>();var fs=Load("CombatFloor");floor.sprite=fs;floor.transform.localScale=new Vector3(40/fs.bounds.size.x,24/fs.bounds.size.y,1);
  var player=walk.shop.Health.transform.Find("Visual");World(player,Load("Player"),.85f);
  foreach(var guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Prefabs"})){
   var path=AssetDatabase.GUIDToAssetPath(guid);if(!path.Contains("Run006"))continue;string name=path.Contains("Boss05")?"Boss05":path.Contains("Boss10")?"Boss10":path.Contains("Boss15")?"Boss15":path.Contains("Fast")?"Fast":path.Contains("Elite")?"Elite":path.Contains("Normal")?"Normal":null;if(name==null)continue;
   var root=PrefabUtility.LoadPrefabContents(path);var visual=root.transform.Find("Visual");if(visual!=null){var bounds=visual.GetComponent<SpriteRenderer>().bounds;World(visual,Load(name),bounds.size.x);PrefabUtility.SaveAsPrefabAsset(root,path);}PrefabUtility.UnloadPrefabContents(root);
  }
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();return "R2 individual assets and structured UI saved";
 }
}
