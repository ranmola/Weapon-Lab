using UnityEngine;using UnityEngine.UI;using UnityEditor;using UnityEditor.SceneManagement;using WeaponLab;
public static class Task007GR3Polish
{
 public static string Apply()
 {
  var world=Object.FindAnyObjectByType<SceneShop>();
  foreach(var name in new[]{"GoldVendor","BloodVendor"}){var t=world.scenery.transform.Find(name);t.localPosition=new Vector3(t.localPosition.x,.55f,0);t.GetComponent<ShopDepth>().footOffset=.3f;}
  var view=world.GetComponent<ShopProductView>();view.status.rectTransform.anchoredPosition=new Vector2(120,-55);view.status.rectTransform.sizeDelta=new Vector2(52,30);view.status.fontSize=17;
  view.keycap.GetComponent<RectTransform>().anchoredPosition=new Vector2(61,-55);world.tooltipPanel.transform.Find("ShortNotch").GetComponent<RectTransform>().anchoredPosition=new Vector2(-70,81);
  var env=GameObject.Find("Arena").transform.Find("LaboratoryArt");var tile=Task007GR3Setup.Sprite("FloorTile");
  for(int y=0;y<12;y++)for(int x=0;x<20;x++){
   string name="Tile_"+x+"_"+y;var t=env.Find(name);if(t==null){t=new GameObject(name,typeof(SpriteRenderer)).transform;t.SetParent(env,false);}var r=t.GetComponent<SpriteRenderer>();r.sprite=tile;r.sortingOrder=-30;t.localPosition=new Vector3(-19+x*2,-11+y*2,0);t.localScale=new Vector3(2/tile.bounds.size.x,2/tile.bounds.size.y,1);
  }
  var tank=Task007GR3Setup.Sprite("Tank");var alpha=Task007GR3Setup.Alpha(tank);for(int i=0;i<2;i++){string name="SouthTank"+i;var t=env.Find(name);if(t==null){t=new GameObject(name,typeof(SpriteRenderer)).transform;t.SetParent(env,false);}t.localPosition=new Vector3(i==0?-7:7,-12.2f,0);t.localScale=Vector3.one*(2.7f/(alpha.height/tank.pixelsPerUnit));var r=t.GetComponent<SpriteRenderer>();r.sprite=tank;r.sortingOrder=30;}
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return "hand contact, keyboard spacing and floor module refinement saved";
 }
}
