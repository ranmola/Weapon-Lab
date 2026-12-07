using UnityEngine;
namespace WeaponLab
{
    public sealed class GameplayDecoration:MonoBehaviour
    {
        public StageManager stage;
        private UnityEngine.UI.Graphic graphic;
        private void Awake()=>graphic=GetComponent<UnityEngine.UI.Graphic>();
        private void LateUpdate()
        {
            bool show=stage!=null&&!stage.SettingsOpen&&(stage.State==RunStageState.Combat||stage.State==RunStageState.Loot||stage.State==RunStageState.Shop);
            if(name=="ShieldIcon")show=show&&FindAnyObjectByType<BuffManager>().ShieldAvailable;
            graphic.enabled=show;
        }
    }
}
