using UnityEngine;
using UnityEngine.EventSystems;
namespace WeaponLab
{
 public sealed class MenuOptionStyle:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,ISelectHandler,IDeselectHandler
 {
  private UnityEngine.UI.Text label;private string value;
  void Awake(){label=GetComponentInChildren<UnityEngine.UI.Text>();value=label.text;}
  void Set(bool selected){if(label==null)return;label.text=(selected?"▶  ":"")+value;label.color=selected?new Color(1,.77f,.3f):new Color(1,.92f,.75f);label.fontStyle=selected?FontStyle.Bold:FontStyle.Normal;foreach(string n in new[]{"BrushUnderline","ArtArrow"}){var t=transform.Find(n);if(t!=null)t.gameObject.SetActive(selected);}var art=transform.Find("ArtLabel");if(art!=null)art.GetComponent<UnityEngine.UI.Image>().color=selected?Color.white:new Color(.8f,.77f,.7f);}
  private void OnEnable(){if(name=="Start"&&label!=null){if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(gameObject);Set(true);}}
  public void OnPointerEnter(PointerEventData e){if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(gameObject);Set(true);}public void OnPointerExit(PointerEventData e){if(EventSystem.current==null||EventSystem.current.currentSelectedGameObject!=gameObject)Set(false);}
  public void OnSelect(BaseEventData e)=>Set(true);public void OnDeselect(BaseEventData e)=>Set(false);
 }
}
