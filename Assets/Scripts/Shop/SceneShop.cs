using UnityEngine;
using UnityEngine.InputSystem;
namespace WeaponLab
{
    [DefaultExecutionOrder(350)]
    public sealed class SceneShop : MonoBehaviour
    {
        public StageManager stage;
        public ShopManager shop;
        public GameObject scenery;
        public Transform[] targets;
        public SpriteRenderer[] icons;
        public SpriteRenderer[] selectionHalos;
        public bool compactPriceLabels;
        public bool structuredTooltip;
        public float shopPlayerScale = 1.6f;
        public TextMesh[] signs;
        public Sprite[] buffIcons;
        public UnityEngine.UI.Text tooltip;
        public UnityEngine.UI.Image tooltipPanel;
        public UnityEngine.UI.Button[] refreshButtons;
        public UnityEngine.UI.Image tooltipIcon;
        public TooltipPointerGraphic tooltipPointer;
        public float shopCameraSize = 5.5f;
        [SerializeField] private float tooltipHorizontalOffset = 270;
        private float combatCameraSize;
        private Vector3 combatScale;
        private Vector2 savedPosition;
        private bool entered;
        public int Focus { get; private set; } = -1;
        private string session,offer;
        private int version;
        [SerializeField] private Font uiFont;
        private Font font;
        private void Awake()
        {
            if(uiFont!=null)return;
            font=Font.CreateDynamicFontFromOSFont("Microsoft YaHei",32);
            tooltip.font=font;foreach(var label in tooltipPanel.GetComponentsInChildren<UnityEngine.UI.Text>(true))label.font=font;
            foreach(var sign in scenery.GetComponentsInChildren<TextMesh>(true)){sign.font=font;sign.GetComponent<MeshRenderer>().sharedMaterial=font.material;}
            foreach(var button in refreshButtons)button.GetComponentInChildren<UnityEngine.UI.Text>().font=font;
        }
        private void OnDestroy(){if(font!=null)Destroy(font);}
        public Sprite IconFor(BuffDefinition definition)
        {
            if (definition.Icon != null) return definition.Icon;
            int index = (int)definition.Effect;
            return index >= 0 && index < buffIcons.Length ? buffIcons[index] : null;
        }
        public void Enter()
        {
            if(entered)return;
            savedPosition=shop.Health.GetComponent<Rigidbody2D>().position;
            combatCameraSize=Camera.main.orthographicSize;combatScale=shop.Health.transform.localScale;
            Camera.main.orthographicSize=shopCameraSize;shop.Health.transform.localScale=combatScale*shopPlayerScale;entered=true;
            Position(new Vector2(-7,-1.8f));scenery.SetActive(true);RefreshFocus();
        }
        void Position(Vector2 position)
        {
            if(shop==null||shop.Health==null)return;
            var body=shop.Health.GetComponent<Rigidbody2D>();if(body==null)return;
            body.position=position;body.transform.position=position;body.linearVelocity=Vector2.zero;
            if(Camera.main!=null)Camera.main.GetComponent<ArenaCameraFollow>()?.SnapToPlayer();
        }
        public void Leave()
        {
            if(entered){shop.Health.transform.localScale=combatScale;if(Camera.main!=null)Camera.main.orthographicSize=combatCameraSize;Position(savedPosition);}
            entered=false;Focus=-1;session=offer=null;
            if(scenery!=null)scenery.SetActive(false);
            if(tooltipPanel!=null)tooltipPanel.gameObject.SetActive(false);
        }
        private void OnDisable()
        {
            bool active=entered;Leave();
            if(active&&stage!=null&&stage.State==RunStageState.Shop)stage.ShopUnavailable();
        }
        private void LateUpdate()
        {
            if(refreshButtons!=null)foreach(var button in refreshButtons)button.gameObject.SetActive(entered&&!stage.SettingsOpen);
            if(!entered)return;
            Camera.main.transform.position=new Vector3(0,0,Camera.main.transform.position.z);
            RefreshFocus();
            for(int i=0;i<refreshButtons.Length;i++)
            {
                var kind=i==0?ShopKind.Gold:ShopKind.Blood;
                bool allowed=shop.TryPreviewRefresh(shop.SessionId,kind,out var quote,out _);
                var button=refreshButtons[i];button.interactable=allowed;
                shop.TryGetNextRefreshCost(kind,out int cost,out _);
                button.GetComponentInChildren<UnityEngine.UI.Text>().text="刷新\n"+(cost==0?"免费":cost+(i==0?"金币":"当前HP"));
                var request=quote;
                button.GetComponent<ShopInteraction>().Bind(()=>shop.TryRefresh(request.SessionId,request.Kind,request.Version,out _));
            }
            if(Keyboard.current!=null&&Keyboard.current.fKey.wasPressedThisFrame)Interact();
        }
        void RefreshFocus()
        {
            Focus=-1;
            if(!stage.CanInteractWithShop||!shop.IsVisible||shop.IsBusy){tooltipPanel.gameObject.SetActive(false);return;}
            float nearest=1.65f*1.65f;Vector2 position=shop.Health.GetComponent<Rigidbody2D>().position;
            for(int i=0;i<targets.Length;i++)
            {
                float distance=((Vector2)targets[i].position-position).sqrMagnitude;
                if(distance<nearest){nearest=distance;Focus=i;}
            }
            for(int i=0;i<6;i++)
            {
                var offers=shop.GetOffers(i<3?ShopKind.Gold:ShopKind.Blood);int slot=i%3;
                icons[i].enabled=slot<offers.Count;
                var halo=selectionHalos!=null&&selectionHalos.Length==6?selectionHalos[i]:targets[i].GetComponent<SpriteRenderer>();halo.color=i==Focus?(i<3?new Color(1,.75f,.2f,.7f):new Color(1,.2f,.3f,.7f)):Color.clear;
                if(slot>=offers.Count){signs[i].text="暂无商品";continue;}
                var item=offers[slot].Item;icons[i].sprite=IconFor(item.Buff);
                signs[i].text=offers[slot].Sold?"已售出":(compactPriceLabels?(item.Payment==ShopPayment.Gold?item.Price.ToString():(item.Payment==ShopPayment.CurrentHealth?"当前生命 ":"最大生命 ")+item.Price):item.Price+" "+Payment(item.Payment));
            }
            tooltipPanel.gameObject.SetActive(Focus>=0);
            if(Focus<0)return;
            session=shop.SessionId;offer=null;
            if(tooltipIcon!=null)tooltipIcon.gameObject.SetActive(Focus<6);var keycap=tooltipPanel.transform.Find("Keycap");if(keycap!=null)keycap.gameObject.SetActive(false);
            var screen=Camera.main.WorldToViewportPoint(targets[Focus].position);
            if(!structuredTooltip)tooltipPanel.rectTransform.anchoredPosition=new Vector2(Mathf.Clamp(screen.x*1280-640+(screen.x<.5f?tooltipHorizontalOffset:-tooltipHorizontalOffset),-380,380),Mathf.Clamp(screen.y*720-360-130,-240,150));
            if(tooltipPointer!=null&&!structuredTooltip){tooltipPointer.gameObject.SetActive(true);tooltipPointer.rectTransform.anchoredPosition=Vector2.zero;Vector2 point;RectTransformUtility.ScreenPointToLocalPointInRectangle(tooltipPanel.rectTransform,Camera.main.WorldToScreenPoint(targets[Focus].position+Vector3.up*.4f),null,out point);tooltipPointer.SetTip(point); }
            if(Focus<6)
            {
                var offers=shop.GetOffers(Focus<3?ShopKind.Gold:ShopKind.Blood);if(Focus%3>=offers.Count){tooltip.text="暂无商品";return;}
                var selected=offers[Focus%3];offer=selected.Id;var item=selected.Item;
                if(tooltipIcon!=null)tooltipIcon.sprite=IconFor(item.Buff);
                shop.Buffs.TryGetBuff(item.Buff.Id,out var definition,out int level,out _);
                bool allowed=shop.CanPurchase(session,offer,out string reason);if(keycap!=null)keycap.gameObject.SetActive(allowed);
                tooltip.text=item.Buff.DisplayName+"   "+level+" / "+definition.MaximumLevel+"\n"+item.Buff.Description+"\n"+item.Price+" "+Payment(item.Payment)+"     "+(allowed?"":Reason(reason));
            }
            else if(Focus<8)
            {
                var kind=Focus==6?ShopKind.Gold:ShopKind.Blood;
                bool allowed=shop.TryPreviewRefresh(session,kind,out var quote,out string reason);version=quote.Version;
                shop.TryGetNextRefreshCost(kind,out int cost,out _);
                tooltip.text=(kind==ShopKind.Gold?"金币商店":"血量商店")+"刷新\n"+(cost==0?"免费":cost+" "+(kind==ShopKind.Gold?"金币":"当前HP"))+"\n"+(allowed?"[ F ] 刷新":Reason(reason));
                signs[Focus].text=cost==0?"刷新 免费":"刷新 "+cost;
            }
            else tooltip.text="结束补给\n[ F ] 进入下一关";
        }
        public bool Interact()
        {
            int focus=Focus;string expectedSession=session,expectedOffer=offer;int expectedVersion=version;
            if(!entered||!stage.CanInteractWithShop||shop.IsBusy||focus<0||expectedSession!=shop.SessionId||
                ((Vector2)targets[focus].position-shop.Health.GetComponent<Rigidbody2D>().position).sqrMagnitude>1.65f*1.65f)return false;
            bool success;
            if(focus<6)success=shop.TryPurchase(expectedSession,expectedOffer,out _);
            else if(focus<8)success=shop.TryRefresh(expectedSession,focus==6?ShopKind.Gold:ShopKind.Blood,expectedVersion,out _);
            else success=stage.TryContinue(stage.RunId,stage.PhaseId,expectedSession,out _);
            if(!success)CombatPresentation.Emit(this,FeedbackCue.Denied,Vector3.zero);
            RefreshFocus();return success;
        }
        static string Payment(ShopPayment payment)=>payment==ShopPayment.Gold?"金币":payment==ShopPayment.CurrentHealth?"当前HP":"最大HP";
        static string Reason(string reason)
        {
            if(reason=="Sold.")return "已售出";
            if(reason!=null&&reason.Contains("maximum level"))return "已满级";
            if(reason!=null&&reason.Contains("Insufficient"))return "资源不足或达到生命支付下限";
            return "当前不可交互";
        }
    }
}

