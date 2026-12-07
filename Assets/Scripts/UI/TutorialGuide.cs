using UnityEngine;
using UnityEngine.EventSystems;

namespace WeaponLab
{
    public sealed class TutorialGuide : MonoBehaviour
    {
        public const string CombatKey = "WeaponLab.Tutorial.Combat.v1";
        public const string ShopKey = "WeaponLab.Tutorial.Shop.v1";
        [SerializeField] private StageManager stage;
        [SerializeField] private GameObject overlay;
        [SerializeField] private UnityEngine.UI.Text title, body, dots, progress;
        [SerializeField] private UnityEngine.UI.RawImage illustration;
        [SerializeField] private Texture[] illustrations;
        [SerializeField] private GameObject[] annotations;
        [SerializeField] private UnityEngine.UI.Button previous, next;
        [SerializeField] private UnityEngine.UI.Text nextLabel;
        private string token;
        private GameObject previousSelection;
        public int Page { get; private set; }
        public bool Visible => token != null && overlay.activeSelf;

        private void OnEnable() { stage.Changed += CheckOwnership; }
        private void OnDisable()
        {
            stage.Changed -= CheckOwnership;
            if (token != null) stage.CloseTutorial(token);
            Invalidate();
        }
        public void TryOpenCombat()
        {
            if (isActiveAndEnabled && PlayerPrefs.GetInt(CombatKey, 0) != 1) Open(false);
        }
        public void TryOpenShop()
        {
            if (isActiveAndEnabled && PlayerPrefs.GetInt(ShopKey, 0) != 1) Open(true);
        }
        private void Open(bool shop)
        {
            if (token != null || !stage.OpenTutorial(shop, out string identity)) return;
            token = identity; Page = shop ? 1 : 0;
            previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            overlay.SetActive(true); overlay.transform.SetAsLastSibling();
            Draw();
        }
        private void CheckOwnership()
        {
            if (token != null && !stage.TutorialValid(token)) Invalidate();
        }
        public void Invalidate()
        {
            token = null;
            if (overlay != null) overlay.SetActive(false);
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null &&
                EventSystem.current.currentSelectedGameObject.transform.IsChildOf(overlay.transform))
                EventSystem.current.SetSelectedGameObject(null);
        }
        private void Draw()
        {
            title.text = Page == 0 ? "移动与躲避" : Page == 1 ? "购买强化" : "刷新商品";
            body.text = Page == 0 ? "武器会自动攻击。使用 WASD 移动，注意躲避敌人的攻击。" : Page == 1 ?
                "金币商店使用金币购买强化。\n血量商店消耗商品标注的当前生命或生命上限。\n靠近商品，按 F 购买。" :
                "每次进入商店，金币店和血量店各有一次免费刷新。\n靠近刷新装置，按 F 刷新。后续刷新费用以界面标价为准。";
            illustration.texture = illustrations[Page];
            illustration.GetComponent<UnityEngine.UI.AspectRatioFitter>().aspectRatio = (float)illustration.texture.width / illustration.texture.height;
            for (int i = 0; i < annotations.Length; i++) annotations[i].SetActive(i == Page);
            dots.text = Page == 0 ? "" : Page == 1 ? "●  ○" : "○  ●";
            progress.text = Page == 0 ? "首次出击  /  1" : "首次补给  /  " + Page + " · 2";
            previous.gameObject.SetActive(Page == 2);
            nextLabel.text = Page == 1 ? "下一页" : "知道了";
            string identity = token; int displayedPage = Page;
            previous.GetComponent<TutorialNavigation>().Bind(() => Navigate(identity, displayedPage, false));
            next.GetComponent<TutorialNavigation>().Bind(() => Navigate(identity, displayedPage, true));
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(next.gameObject);
        }
        private void Navigate(string identity, int displayedPage, bool forward)
        {
            if (!isActiveAndEnabled || identity != token || displayedPage != Page || !stage.TutorialValid(identity)) return;
            if (!forward || Page == 1) { Page = forward ? 2 : 1; Draw(); return; }
            string key = Page == 0 ? CombatKey : ShopKey;
            if (!stage.CloseTutorial(identity)) return;
            PlayerPrefs.SetInt(key, 1); PlayerPrefs.Save();
            Invalidate();
            if (previousSelection != null && previousSelection.activeInHierarchy && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(previousSelection);
        }
    }
}
