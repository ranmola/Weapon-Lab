using UnityEngine;
using UnityEngine.UI;

namespace WeaponLab
{
    public sealed class ShopUI : MonoBehaviour
    {
        [SerializeField] private ShopManager shop;
        [SerializeField] private bool scenePresentation;
        [SerializeField] private GameObject panel;
        [SerializeField] private Text resources;
        [SerializeField] private Text[] itemLabels;
        [SerializeField] private Text[] emptyLabels;
        [SerializeField] private Button[] purchaseButtons;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button[] refreshButtons;
        [SerializeField] private Text[] refreshLabels;
        [SerializeField] private Sprite[] buffIcons;
        private ShopInteraction[] itemInteractions;
        private ShopInteraction[] refreshInteractions;
        private ShopInteraction continueInteraction;
        private bool wasBusy;
        [SerializeField] private Font uiFont;
        private Font runtimeFont;
        private static string StatusText(string reason)
        {
            switch (reason)
            {
                case "Sold.": return "已售出";
                case "Buff is already at maximum level.": return "已满级";
                case "Insufficient Gold.": return "金币不足";
                case "Insufficient HP or maximum HP floor.": return "生命不足 / 达到支付下限";
                case "One-time item already purchased.": return "本局已购买";
                default: return reason;
            }
        }

        private void Awake()
        {
            if(uiFont==null){runtimeFont = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "Arial" }, 20);
            foreach (var text in panel.GetComponentsInChildren<Text>(true)) text.font = runtimeFont;}
            itemInteractions = new ShopInteraction[purchaseButtons.Length];
            for (int i = 0; i < purchaseButtons.Length; i++)
            {
                itemInteractions[i] = purchaseButtons[i].GetComponent<ShopInteraction>();
            }
            refreshInteractions = new ShopInteraction[refreshButtons.Length];
            for (int i = 0; i < refreshButtons.Length; i++) refreshInteractions[i] = refreshButtons[i].GetComponent<ShopInteraction>();
            continueInteraction = continueButton.GetComponent<ShopInteraction>();
            if (continueInteraction == null) continueButton.onClick.AddListener(shop.EndSession);
        }
        private void OnEnable()
        {
            shop.Changed += Refresh; shop.Wallet.Changed += Refresh;
            shop.Health.Changed += Refresh; shop.Buffs.Changed += Refresh;
            Refresh();
        }
        private void OnDisable()
        {
            if (shop == null) return;
            shop.Changed -= Refresh; shop.Wallet.Changed -= Refresh;
            shop.Health.Changed -= Refresh; shop.Buffs.Changed -= Refresh;
            if (scenePresentation) return;
            if (shop.StageOwner != null) shop.StageOwner.ShopUnavailable();
            else shop.EndSession();
        }
        private void OnDestroy()
        {
            if (runtimeFont != null) Destroy(runtimeFont);
        }
        private void LateUpdate()
        {
            if (wasBusy != shop.IsBusy) Refresh();
        }
        private void Refresh()
        {
            if (scenePresentation) { panel.SetActive(false); return; }
            wasBusy = shop.IsBusy;
            panel.SetActive(shop.IsOpen && shop.IsVisible);
            if (continueInteraction != null)
            {
                string session = shop.SessionId;
                continueInteraction.Bind(() => shop.TryEndSession(session, out _));
            }
            resources.text = "过渡商品标注[测试]    Gold " + shop.Wallet.Balance + "    HP " + shop.Health.CurrentHealth + " / " + shop.Health.MaxHealth;
            for (int column = 0; column < 2; column++)
            {
                var offers = shop.GetOffers(column == 0 ? ShopKind.Gold : ShopKind.Blood);
                var kind = column == 0 ? ShopKind.Gold : ShopKind.Blood;
                bool hasCost = shop.TryGetNextRefreshCost(kind, out int cost, out string costReason);
                shop.TryGetRefreshState(kind, out int count, out _, out _);
                bool canRefresh = shop.TryPreviewRefresh(shop.SessionId, kind, out var quote, out string refreshReason);
                string fee = !hasCost ? costReason : cost == 0 ? "免费" : cost + (kind == ShopKind.Gold ? " 金币" : " 当前HP");
                refreshLabels[column].text = "刷新 " + fee + " / 成功" + count + "次 / 展示" + offers.Count + "/3";
                if (!canRefresh && shop.IsOpen && !shop.IsBusy) refreshLabels[column].text += "\n" + refreshReason;
                refreshButtons[column].interactable = canRefresh;
                if (canRefresh)
                {
                    var request = quote;
                    refreshInteractions[column].Bind(() =>
                    {
                        shop.TryRefresh(request.SessionId, request.Kind, request.Version, out _);
                        Refresh();
                    });
                }
                else refreshInteractions[column].Bind(null);
                emptyLabels[column].gameObject.SetActive(offers.Count == 0);
                emptyLabels[column].text = "暂无可用商品\n" + refreshReason;
                for (int slot = 0; slot < 3; slot++)
                {
                    int index = column * 3 + slot;
                    purchaseButtons[index].gameObject.SetActive(slot < offers.Count);
                    if (slot >= offers.Count) continue;
                    var offer = offers[slot]; var item = offer.Item;
                    if (item == null || item.Buff == null)
                    {
                        itemLabels[index].text = "商品配置无效";
                        purchaseButtons[index].interactable = false;
                        continue;
                    }
                    var icon = purchaseButtons[index].transform.Find("BuffIcon");
                    if (icon != null && buffIcons != null && (int)item.Buff.Effect < buffIcons.Length)
                        icon.GetComponent<UnityEngine.UI.Image>().sprite = buffIcons[(int)item.Buff.Effect];
                    shop.Buffs.TryGetBuff(offer.BuffId, out var definition, out int level, out _);
                    bool available = shop.CanPurchase(shop.SessionId, offer.Id, out string reason);
                    string session = shop.SessionId;
                    string offerId = offer.Id;
                    itemInteractions[index].Bind(() => { bool success = shop.TryPurchase(session, offerId, out _); if (!success) CombatPresentation.Emit(this, FeedbackCue.Denied, Vector3.zero); Refresh(); });
                    string payment = item.Payment == ShopPayment.Gold ? "金币" : item.Payment == ShopPayment.CurrentHealth ? "当前HP" : "最大HP";
                    string prefix = item.Id.StartsWith("test-", System.StringComparison.Ordinal) ? "[测试] " : "";
                    itemLabels[index].text = prefix + item.Buff.DisplayName + "  " + level + "/" + (definition == null ? "?" : definition.MaximumLevel.ToString()) +
                        "\n" + item.Buff.Description + "\n" + payment + " " + item.Price + "  /  " + (available ? "可购买" : StatusText(reason));
                    purchaseButtons[index].interactable = available;
                }
            }
        }
    }
}
