using UnityEngine;
namespace WeaponLab
{
    public sealed class ResultCards : MonoBehaviour
    {
        public StageManager stage;
        public UnityEngine.UI.Text outcomeHeading;
        public UnityEngine.UI.Text stageText,goldText,reasonText,badge;
        public UnityEngine.UI.Image seal;
        public Sprite failureSeal,successSeal;
        public UnityEngine.UI.Image artTitle,artBadge;
        public Sprite failureTitle,successTitle,failureBadge,successBadge;
        private void LateUpdate()
        {
            if(stage.State!=RunStageState.Failed&&stage.State!=RunStageState.Victory)return;
            if(outcomeHeading!=null)outcomeHeading.text=stage.State==RunStageState.Victory?"完成情况":"失败原因";
            stageText.text=stage.ResultStage.ToString("00")+" / 15";
            goldText.text=stage.ResultGold.ToString();reasonText.text=stage.State==RunStageState.Victory?"最终实验完成":stage.ResultReason;
            badge.text=stage.State==RunStageState.Victory?"本局成功":"本局失败";
            seal.sprite=stage.State==RunStageState.Victory?successSeal:failureSeal;
            if(artTitle!=null)artTitle.sprite=stage.State==RunStageState.Victory?successTitle:failureTitle;
            if(artBadge!=null)artBadge.sprite=stage.State==RunStageState.Victory?successBadge:failureBadge;
        }
    }
}
