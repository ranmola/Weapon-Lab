using UnityEngine;
using UnityEngine.UI;

namespace WeaponLab
{
    [DefaultExecutionOrder(200)]
    public sealed class StageHUD : MonoBehaviour
    {
        [SerializeField] private StageManager stage;
        [SerializeField] private Text status;
        [SerializeField] private Text feedback;
        [SerializeField] private GameObject actionPanel;
        [SerializeField] private Text heading;
        [SerializeField] private Text actionLabel;
        [SerializeField] private ShopInteraction action;
        [SerializeField] private BuffManager buffs;
        [SerializeField] private Font uiFont;
        private Font font;
        [SerializeField] private bool useFullPages;

        private void Awake()
        {
            if(uiFont!=null)return;
            font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "Arial" }, 20);
            status.font = feedback.font = heading.font = actionLabel.font = font;
        }
        private void OnEnable() { stage.Changed += Refresh; Refresh(); }
        private void OnDisable() => stage.Changed -= Refresh;
        private void OnDestroy() { if (font != null) Destroy(font); }
        private void Update() => UpdateText();

        private void UpdateText()
        {
            string phase = stage.State == RunStageState.Loot ? "安全拾取" : stage.State == RunStageState.Combat ? "战斗" : stage.State == RunStageState.Shop ? "商店" :
                stage.State == RunStageState.Victory ? "胜利" : stage.State == RunStageState.Failed ? "失败" : stage.State == RunStageState.Transition ? "转换中" : "准备";
            float remaining = stage.State == RunStageState.Loot ? stage.LootRemainingSeconds : stage.RemainingSeconds;
            int seconds=Mathf.CeilToInt(remaining);
            status.text = "第 " + Mathf.Max(1, stage.StageNumber) + " / 15 关\n" + (stage.State == RunStageState.Shop ? "补给时间" : (stage.State == RunStageState.Loot ? "拾取 " : "") + (seconds/60).ToString("00") + ":" + (seconds%60).ToString("00"));
            feedback.text = stage.LastError ?? "";

            if (buffs != null && buffs.EffectiveStats.shield) feedback.text += "  护盾 " + (buffs.ShieldAvailable ? "就绪" : "已消耗");
        }

        private void Refresh()
        {
            UpdateText();
            bool failed = stage.State == RunStageState.Failed;
            bool victory = stage.State == RunStageState.Victory;
            actionPanel.SetActive(!useFullPages && (victory || failed || stage.State == RunStageState.Preparing));
            heading.text = victory ? "最终胜利" : failed ? "本局失败" : "Weapon Lab — 普通关卡验证";
            actionLabel.text = victory ? "再来一局" : failed ? "重新开始" : "开始第 1 关";
            string run = stage.RunId;
            action.Bind(() => stage.TryStartNewRun(run, out _));
        }
    }
}
