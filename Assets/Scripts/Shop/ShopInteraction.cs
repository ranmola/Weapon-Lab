using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WeaponLab
{
    [RequireComponent(typeof(Button))]
    public sealed class ShopInteraction : MonoBehaviour, IPointerDownHandler, IPointerClickHandler, ISubmitHandler
    {
        private Action displayedAction;
        private Action pressedAction;
        private bool hasPointerPress;
        private Button button;
        private StageManager stage;
        private bool Blocked
        {
            get
            {
                if (stage == null) stage = GetComponentInParent<Canvas>()?.GetComponentInChildren<StageManager>();
                if (stage == null)
                    foreach (var candidate in FindObjectsByType<StageManager>(FindObjectsSortMode.None))
                        if (candidate.gameObject.scene == gameObject.scene) { stage = candidate; break; }
                return stage != null && stage.TutorialInputBlocked;
            }
        }
        private void Awake() => button = GetComponent<Button>();

        public void Bind(Action action) => displayedAction = action;
        public void OnPointerDown(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left || Blocked) { hasPointerPress = false; pressedAction = null; return; }
            hasPointerPress = true;
            pressedAction = displayedAction;
        }
        public void OnPointerClick(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left) return;
            var action = hasPointerPress ? pressedAction : displayedAction;
            hasPointerPress = false; pressedAction = null;
            if (Blocked) return;
            if (isActiveAndEnabled && button.IsInteractable()) { CombatPresentation.Emit(this, FeedbackCue.Click, transform.position); action?.Invoke(); }
        }
        public void OnSubmit(BaseEventData data)
        {
            if (Blocked) return;
            if (isActiveAndEnabled && button.IsInteractable()) { CombatPresentation.Emit(this, FeedbackCue.Click, transform.position); displayedAction?.Invoke(); }
        }
    }
}
