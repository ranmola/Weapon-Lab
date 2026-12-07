using UnityEngine;
using UnityEngine.UI;
namespace WeaponLab
{
 [DefaultExecutionOrder(440)]
 public sealed class ShopProductView:MonoBehaviour
 {
  public SceneShop world;
  public Text title,rank,effect,cost,status;
  public Image icon;
  public Image paymentIcon;
  public Sprite coinIcon, healthIcon;
  public GameObject purchaseButton, keycap;
  public TooltipPointerGraphic shortPointer;
  public RectTransform content;
  private int statusFont;
  private Vector2 statusSize;
  void Awake(){statusFont=status.fontSize;statusSize=status.rectTransform.sizeDelta;}
  void LateUpdate()
  {
   if(!world.tooltipPanel.gameObject.activeInHierarchy)return;
   world.tooltipIcon.gameObject.SetActive(false);world.tooltipPanel.transform.Find("Keycap").gameObject.SetActive(false);
   int focus=world.Focus;bool product=focus>=0&&focus<6;
   content.gameObject.SetActive(product);world.tooltip.enabled=!product;
   if(world.tooltipPointer!=null)world.tooltipPointer.gameObject.SetActive(false);
   if(!product)return;
   var offers=world.shop.GetOffers(focus<3?ShopKind.Gold:ShopKind.Blood);
   if(focus%3>=offers.Count){content.gameObject.SetActive(false);world.tooltip.enabled=true;return;}
   var offer=offers[focus%3];var item=offer.Item;
   world.shop.Buffs.TryGetBuff(item.Buff.Id,out var definition,out int level,out _);
   title.text=definition.DisplayName;rank.text="等级 "+level+" / "+definition.MaximumLevel;
   effect.text=definition.Description;icon.sprite=world.IconFor(definition);
   if(paymentIcon!=null)paymentIcon.sprite=item.Payment==ShopPayment.Gold?coinIcon:healthIcon;
   cost.text=item.Price+" "+(item.Payment==ShopPayment.Gold?"金币":item.Payment==ShopPayment.CurrentHealth?"当前生命":"最大生命");
   bool allowed=world.shop.CanPurchase(world.shop.SessionId,offer.Id,out var reason);
   if(purchaseButton!=null)purchaseButton.SetActive(allowed);if(keycap!=null)keycap.SetActive(allowed);
   string unavailable=reason=="需要先获得暴击核心"?"需暴击核心":reason=="已超过商品出现关卡"?"关卡限制":item.Payment==ShopPayment.Gold?"金币不足":"生命不足";
   status.text=allowed?"购买":offer.Sold?"已售出":level>=definition.MaximumLevel?"已满级":unavailable;
   status.fontSize=allowed?statusFont:14;
   status.rectTransform.sizeDelta=allowed?statusSize:new Vector2(74,statusSize.y);
   status.horizontalOverflow=HorizontalWrapMode.Overflow;
   status.verticalOverflow=VerticalWrapMode.Truncate;
   status.color=allowed?new Color(.16f,.09f,.02f):new Color(.9f,.5f,.45f);
   var screen=Camera.main.WorldToViewportPoint(world.targets[focus].position+Vector3.zero);
   // This component owns product bubble layout. SceneShop owns focus and transaction identities.
   world.tooltipPanel.rectTransform.anchoredPosition=new Vector2(Mathf.Clamp(screen.x*1280-640+(focus<3?155:-155),-445,445),Mathf.Clamp(screen.y*720-360-140,-230,90));
   var panel=world.tooltipPanel.rectTransform;
   var playerPoint=Camera.main.WorldToViewportPoint(world.shop.Health.transform.position);
   float playerX=playerPoint.x*1280-640;
   if(Mathf.Abs(playerX-panel.anchoredPosition.x)<215){float bottom=playerPoint.y*720-360-55;panel.anchoredPosition=new Vector2(panel.anchoredPosition.x,Mathf.Max(-265,Mathf.Min(panel.anchoredPosition.y,bottom-91)));}
   if(shortPointer!=null){float x=Mathf.Clamp(screen.x*1280-640-world.tooltipPanel.rectTransform.anchoredPosition.x,-145,145);shortPointer.SetTip(new Vector2(x,94));}
  }
 }
}
