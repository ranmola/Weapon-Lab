using UnityEngine;
using UnityEngine.EventSystems;
namespace WeaponLab
{
    public sealed class UIButtonFeedback : MonoBehaviour, IPointerDownHandler
    {
        private UnityEngine.UI.Button button;
        private void Awake() => button = GetComponent<UnityEngine.UI.Button>();
        public void OnPointerDown(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left && button != null && !button.IsInteractable())
                CombatPresentation.Emit(this, FeedbackCue.Denied, Vector3.zero);
        }
    }
}
