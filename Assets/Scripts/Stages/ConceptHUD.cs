using System.Collections.Generic;
using UnityEngine;
namespace WeaponLab
{
    public sealed class ConceptHUD : MonoBehaviour
    {
        public StageManager stage;
        public ShopManager shop;
        public UnityEngine.UI.Image healthFill;
        public UnityEngine.UI.Text[] levels, resultLevels;
        public BuffDefinition[] definitions;
        public Vector2 ownedOrigin = new Vector2(380,325), resultOrigin = new Vector2(-5,-125);
        public float ownedSpacing = 51, resultSpacing = 60;
        public int ownedColumns = 4;
        public GameObject ownedPager, resultPager;
        public UnityEngine.UI.Text ownedPageText, resultPageText;
        private const int OwnedCapacity = 4, ResultCapacity = 6;
        private int ownedPage, resultPage;
        private string snapshot;
        private int[] ranks;
        private bool batterySnapshot;
        public void TurnOwned(int step) { ownedPage = Mathf.Max(0, ownedPage + step); }
        public void TurnResult(int step) { resultPage = Mathf.Max(0, resultPage + step); }
        private void LateUpdate()
        {
            healthFill.fillAmount = (float)shop.Health.CurrentHealth / shop.Health.MaxHealth;
            bool visible = (stage.State == RunStageState.Combat || stage.State == RunStageState.Loot || stage.State == RunStageState.Shop) && !stage.SettingsOpen;
            healthFill.gameObject.SetActive(visible);
            transform.Find("MechPortrait").gameObject.SetActive(visible);
            bool terminal = stage.State == RunStageState.Failed || stage.State == RunStageState.Victory;
            if (terminal)
            {
                var title = transform.Find("FullPages/Result/ReportTitle").GetComponent<UnityEngine.UI.Text>();
                title.text = stage.State == RunStageState.Victory ? "实验成功" : "实验终止";
                title.color = stage.State == RunStageState.Victory ? new Color(.08f,.35f,.23f) : new Color(.5f,.06f,.06f);
            }
            var runtime = shop.Health.GetComponent<BuffRuntime>();
            if (terminal && snapshot != stage.RunId)
            {
                snapshot = stage.RunId;
                resultPage = 0;
                ranks = new int[definitions.Length];
                for (int i = 0; i < ranks.Length; i++) ranks[i] = shop.Buffs.Level(definitions[i].Id);
                batterySnapshot = runtime != null && runtime.BatterySpent;
            }
            var owned = new List<int>();
            var results = new List<int>();
            for (int i = 0; i < definitions.Length; i++)
            {
                if (shop.Buffs.Level(definitions[i].Id) > 0) owned.Add(i);
                if (terminal && ranks != null && ranks[i] > 0) results.Add(i);
                levels[i].transform.parent.gameObject.SetActive(false);
                resultLevels[i].transform.parent.gameObject.SetActive(false);
            }
            int ownedPages = Mathf.Max(1, Mathf.CeilToInt(owned.Count / (float)OwnedCapacity));
            int resultPages = Mathf.Max(1, Mathf.CeilToInt(results.Count / (float)ResultCapacity));
            ownedPage = Mathf.Clamp(ownedPage, 0, ownedPages - 1);
            resultPage = Mathf.Clamp(resultPage, 0, resultPages - 1);
            for (int slot = 0; slot < OwnedCapacity; slot++)
            {
                int offset = ownedPage * OwnedCapacity + slot;
                if (offset >= owned.Count) break;
                int i = owned[offset];
                int rank = shop.Buffs.Level(definitions[i].Id);
                var parent = (RectTransform)levels[i].transform.parent;
                parent.gameObject.SetActive(visible);
                parent.anchoredPosition = ownedOrigin + new Vector2(slot % Mathf.Max(1, ownedColumns) * ownedSpacing, -(slot / Mathf.Max(1, ownedColumns)) * 60);
                SetSlot(levels[i], definitions[i], rank, definitions[i].Effect == BuffEffect.BackupBattery && runtime != null && runtime.BatterySpent);
            }
            for (int slot = 0; slot < ResultCapacity; slot++)
            {
                int offset = resultPage * ResultCapacity + slot;
                if (offset >= results.Count) break;
                int i = results[offset];
                var parent = (RectTransform)resultLevels[i].transform.parent;
                parent.gameObject.SetActive(true);
                parent.anchoredPosition = resultOrigin + new Vector2(slot * 80, 0);
                parent.sizeDelta = Vector2.one * 70;
                resultLevels[i].rectTransform.anchoredPosition = new Vector2(0, -44);
                resultLevels[i].fontSize = 14;
                var frame = parent.Find("SlotFrame");
                if (frame != null) ((RectTransform)frame).sizeDelta = Vector2.one * 70;
                var art = parent.Find("ArtIcon");
                if (art != null) ((RectTransform)art).sizeDelta = Vector2.one * 60;
                SetSlot(resultLevels[i], definitions[i], ranks[i], definitions[i].Effect == BuffEffect.BackupBattery && batterySnapshot);
            }
            if (ownedPager != null) ownedPager.SetActive(visible && ownedPages > 1);
            if (resultPager != null) resultPager.SetActive(terminal && resultPages > 1);
            if (ownedPageText != null) ownedPageText.text = (ownedPage + 1) + " / " + ownedPages;
            if (resultPageText != null) resultPageText.text = (resultPage + 1) + " / " + resultPages;
        }
        private static void SetSlot(UnityEngine.UI.Text label, BuffDefinition definition, int rank, bool used)
        {
            label.text = rank + "/" + definition.MaximumLevel + (used ? "×" : "");
            var art = label.transform.parent.Find("ArtIcon");
            if (art != null)
            {
                var image = art.GetComponent<UnityEngine.UI.Image>();
                if (definition.Icon != null) image.sprite = definition.Icon;
                image.color = used ? new Color(.38f,.38f,.38f) : Color.white;
                image.preserveAspect = true;
            }
        }
    }
}
