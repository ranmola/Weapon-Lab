using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace WeaponLab
{
    public sealed class ProgressionUI : MonoBehaviour
    {
        [SerializeField] private PlayerExperience experience;
        [SerializeField] private WeaponUpgradeManager upgrades;
        [SerializeField] private Text status, title;
        [SerializeField] private Image experienceFill;
        [SerializeField] private GameObject choicePanel;
        [SerializeField] private Button[] buttons;
        [SerializeField] private Text[] descriptions;
        private void Awake()
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                buttons[i].onClick.AddListener(() => upgrades.Choose(index));
            }
        }
        private void OnEnable()
        {
            experience.Changed += Refresh; upgrades.Changed += Refresh;
            Refresh();
        }
        private void OnDisable() { experience.Changed -= Refresh; upgrades.Changed -= Refresh; }
        private void Refresh()
        {
            status.text = "WEAPON LAB    /    LV " + experience.Level + "    /    XP " + experience.XP + " / " + experience.RequiredXP + (upgrades.AllMaxed ? "    ALL UPGRADES MAXED" : "");
            experienceFill.fillAmount = (float)experience.XP / experience.RequiredXP;
            choicePanel.SetActive(upgrades.IsChoosing);
            title.text = "CHOOSE AN UPGRADE    /    " + upgrades.PendingChoices + " REMAINING";
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i].gameObject.SetActive(i < upgrades.Options.Count);
                if (i < upgrades.Options.Count) descriptions[i].text = upgrades.Describe(upgrades.Options[i]);
            }
            if (upgrades.IsChoosing && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(buttons[0].gameObject);
        }
    }
}
