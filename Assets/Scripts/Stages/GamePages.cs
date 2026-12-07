using UnityEngine;
using UnityEngine.InputSystem;
namespace WeaponLab
{
    public sealed class GamePages : MonoBehaviour
    {
        [SerializeField] private StageManager stage;
        [SerializeField] private GameObject main, settings, result, bossPanel;
        [SerializeField] private UnityEngine.UI.Text resultText, volumeText, bossText;
        [SerializeField] private UnityEngine.UI.Image bossFill;
        [SerializeField] private UnityEngine.UI.Slider volume;
        [SerializeField] private UnityEngine.UI.Toggle fullscreen;
        [SerializeField] private ShopInteraction start, retry, menu, open, mainSettings, close, defaults, quit, settingsMenu;
        [SerializeField] private UnityEngine.UI.Text bossNameText, bossHealthText;
        [SerializeField] private UnityEngine.UI.Image bossPortrait;
        [SerializeField] private Sprite[] bossPortraits;
        [SerializeField] private ActorAnimation playerAnimation;
        private string run, window;
        [SerializeField] private float defaultVolume = 1;
        [SerializeField] private bool defaultFullscreen;
        [SerializeField] private Font uiFont;
        private Font font;
        private void Awake()
        {
            AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat("WeaponLab.Volume", defaultVolume));
            Screen.fullScreen = PlayerPrefs.GetInt("WeaponLab.Fullscreen", defaultFullscreen ? 1 : 0) != 0;
            volume.SetValueWithoutNotify(AudioListener.volume); fullscreen.SetIsOnWithoutNotify(Screen.fullScreen);
            volume.onValueChanged.AddListener(SetVolume); fullscreen.onValueChanged.AddListener(SetFullscreen);
            if(uiFont!=null)return;
            font = Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","Arial"},20);
            foreach(var text in GetComponentsInChildren<UnityEngine.UI.Text>(true))text.font=font;
        }
        private void OnEnable(){stage.Changed+=Refresh;Refresh();}
        private void OnDisable(){stage.Changed-=Refresh;if(window!=null)stage.CloseSettings(run,window);}
        private void OnDestroy(){if(font!=null)Destroy(font);}
        private void SetVolume(float value){AudioListener.volume=value;PlayerPrefs.SetFloat("WeaponLab.Volume",value);PlayerPrefs.Save();}
        private void SetFullscreen(bool value){Screen.fullScreen=value;PlayerPrefs.SetInt("WeaponLab.Fullscreen",value?1:0);PlayerPrefs.Save();}
        private void Refresh()
        {
            run=stage.RunId;window=stage.SettingsId;
            volume.SetValueWithoutNotify(AudioListener.volume);
            fullscreen.SetIsOnWithoutNotify(Screen.fullScreen);
            main.SetActive(stage.State==RunStageState.Preparing&&!stage.SettingsOpen);
            settings.SetActive(stage.SettingsOpen);if(stage.SettingsOpen)settings.transform.SetAsLastSibling();
            bool terminal=stage.State==RunStageState.Failed||stage.State==RunStageState.Victory;
            result.SetActive(terminal&&!stage.SettingsOpen&&(stage.State!=RunStageState.Failed||playerAnimation==null||!playerAnimation.DeathPlaying));
            resultText.text=(stage.State==RunStageState.Victory?"最终胜利":"本局失败")+"\n到达关卡 "+stage.ResultStage+" / 15\n剩余金币 "+stage.ResultGold+"\n"+(stage.State==RunStageState.Failed?stage.ResultReason:"");
            string identity=run, request=window;
            start.Bind(()=>stage.TryStartNewRun(identity,out _));retry.Bind(()=>stage.TryStartNewRun(identity,out _));
            menu.Bind(()=>stage.ReturnToMenu(identity,out _));settingsMenu.Bind(()=>stage.ReturnToMenu(identity,out _));
            open.Bind(()=>stage.OpenSettings(identity,out _));mainSettings.Bind(()=>stage.OpenSettings(identity,out _));close.Bind(()=>stage.CloseSettings(identity,request));
            defaults.Bind(()=>
            {
                if (stage.RunId != identity || request == null || stage.SettingsId != request) return;
                SetVolume(defaultVolume); SetFullscreen(defaultFullscreen);
                volume.SetValueWithoutNotify(defaultVolume); fullscreen.SetIsOnWithoutNotify(defaultFullscreen);
            });
            quit.Bind(()=>Application.Quit());
        }
        private void Update()
        {
            if(!stage.TutorialInputBlocked&&Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)
            {if(stage.SettingsOpen)stage.CloseSettings(run,window);else stage.OpenSettings(stage.RunId,out _);}
            if(stage.State==RunStageState.Failed&&!stage.SettingsOpen)result.SetActive(playerAnimation==null||!playerAnimation.DeathPlaying);
            volumeText.text="主音量 "+Mathf.RoundToInt(AudioListener.volume*100)+"%";
            var boss=stage.CurrentBoss;
            bool visible=stage.State==RunStageState.Combat&&boss!=null&&!boss.IsDead;
            bossPanel.SetActive(visible);
            if(visible && bossNameText!=null){bossNameText.text=(stage.StageNumber==5?"重锤·破阵试验体":stage.StageNumber==10?"棱镜·蜂巢中枢":"零号·统御核心");bossHealthText.text=boss.CurrentHealth+" / "+boss.MaximumHealth;var attack=boss.GetComponent<BossAttack>();var skill=boss.GetComponent<EnemySkill>();if(stage.StageNumber==15)bossNameText.text+=skill!=null?" · 第"+skill.Phase+"阶段":attack.SecondPhase?" · 第二阶段":" · 第一阶段";if(bossPortrait!=null&&bossPortraits!=null&&bossPortraits.Length==3)bossPortrait.sprite=bossPortraits[stage.StageNumber==5?0:stage.StageNumber==10?1:2];}
            if(visible){bossFill.fillAmount=(float)boss.CurrentHealth/boss.MaximumHealth;var attack=boss.GetComponent<BossAttack>();bossText.text=(stage.StageNumber==5?"冲锋实验体":stage.StageNumber==10?"环击实验体":"终极实验体")+"  "+boss.CurrentHealth+" / "+boss.MaximumHealth+(stage.StageNumber==15?(attack.SecondPhase?"  第二阶段":"  第一阶段"):"");}
        }
    }
}
