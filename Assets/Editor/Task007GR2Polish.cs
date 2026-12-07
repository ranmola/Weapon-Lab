using UnityEngine;using UnityEngine.UI;using UnityEditor;using UnityEditor.SceneManagement;using WeaponLab;
public static class Task007GR2Polish
{
 static void Rect(Transform t,float x,float y,float w,float h){var r=(RectTransform)t;r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);}
 static void Fit(Image image,float width){var t=image.sprite.texture;var pixels=t.GetPixels32();int min=t.width,max=0;for(int y=0;y<t.height;y++)for(int x=0;x<t.width;x++)if(pixels[y*t.width+x].a>32){min=Mathf.Min(min,x);max=Mathf.Max(max,x);}float full=width*t.width/(max-min+1f);image.rectTransform.sizeDelta=new Vector2(full,full*t.height/t.width);image.preserveAspect=true;}
 public static string Apply()
 {
  var canvas=GameObject.Find("ProgressionCanvas").transform;var pages=Object.FindAnyObjectByType<GamePages>();var world=Object.FindAnyObjectByType<SceneShop>();
  foreach(var text in canvas.GetComponentsInChildren<Text>(true))text.verticalOverflow=VerticalWrapMode.Overflow;
  var view=world.GetComponent<ShopProductView>();Rect(view.title.transform,38,49,215,34);Rect(view.rank.transform,38,22,215,25);Rect(view.effect.transform,0,-16,302,40);view.effect.fontSize=14;view.effect.resizeTextForBestFit=true;view.effect.resizeTextMinSize=12;view.effect.resizeTextMaxSize=14;Rect(view.cost.transform,-78,-58,140,27);Rect(view.status.transform,77,-58,155,27);
  view.content.Find("Divider").GetComponent<RectTransform>().anchoredPosition=new Vector2(0,-40);
  var tip=world.tooltipPanel.transform.Find("ShortNotch");if(tip==null){var g=new GameObject("ShortNotch",typeof(RectTransform),typeof(Image));tip=g.transform;tip.SetParent(world.tooltipPanel.transform,false);tip.GetComponent<Image>().color=new Color(.95f,.72f,.2f);tip.GetComponent<Image>().raycastTarget=false;}Rect(tip,0,82,13,13);tip.localRotation=Quaternion.Euler(0,0,45);tip.SetAsFirstSibling();
  for(int i=0;i<6;i++){world.signs[i].transform.localPosition=new Vector3(.04f,.48f,0);world.signs[i].characterSize=.038f;world.signs[i].text="";}
  for(int i=0;i<2;i++){var r=(RectTransform)world.refreshButtons[i].transform;r.anchoredPosition=new Vector2(i==0?-535:548,76);}
  var cards=Object.FindAnyObjectByType<ResultCards>(FindObjectsInactive.Include);Fit(cards.artTitle,430);Fit(cards.seal,145);cards.badge.enabled=true;cards.badge.GetComponent<RectTransform>().anchoredPosition=new Vector2(460,210);
  for(int i=0;i<3;i++){var card=cards.transform.Find("InfoCard"+i);Rect(card.Find("Heading"),18,24,148,30);Rect(card.Find("HeadingIcon"),-72,24,26,26);Rect(card.Find("Value"),0,-15,182,60);card.Find("Value").GetComponent<Text>().alignment=TextAnchor.MiddleCenter;}
  var boss=pages.transform.Find("BossBar");var source=boss.GetComponent<Image>();var frame=boss.Find("NarrowFrame");if(frame==null){var g=new GameObject("NarrowFrame",typeof(RectTransform),typeof(Image));frame=g.transform;frame.SetParent(boss,false);}frame.GetComponent<Image>().sprite=source.sprite;frame.GetComponent<Image>().color=Color.white;frame.GetComponent<Image>().raycastTarget=false;frame.SetAsFirstSibling();Rect(frame,0,0,490,160);Fit(frame.GetComponent<Image>(),490);source.color=Color.clear;Rect(boss.Find("Fill"),20,-3,365,12);Rect(boss.Find("Value"),36,25,420,28);Rect(boss.Find("Portrait"),-205,0,40,40);
  var settings=pages.transform.Find("SettingsPanel");var toggle=settings.Find("Fullscreen").GetComponent<Toggle>();var outline=toggle.GetComponent<Outline>()??toggle.gameObject.AddComponent<Outline>();outline.effectColor=new Color(.65f,.48f,.2f);outline.effectDistance=new Vector2(2,2);var check=toggle.graphic;check.color=new Color(.95f,.76f,.3f);((RectTransform)check.transform).sizeDelta=new Vector2(24,24);
  var slider=settings.Find("Volume").GetComponent<Slider>();((RectTransform)slider.transform).sizeDelta=new Vector2(440,15);slider.handleRect.sizeDelta=new Vector2(14,25);settings.Find("Menu").GetComponent<RectTransform>().anchoredPosition=new Vector2(0,-240);
  var hp=canvas.Find("HUD/HealthText").GetComponent<Text>();hp.color=new Color(1,.96f,.83f);hp.fontSize=25;Rect(hp.transform,-452,305,170,45);
  // Preserve all physics roots, gameplay values and transaction bindings.
  EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());return "targeted layout fixes saved";
 }
}
