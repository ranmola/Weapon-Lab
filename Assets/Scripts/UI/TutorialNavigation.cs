using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace WeaponLab
{
    // Keep the identity captured on press even if the page or run changes before release.
    [RequireComponent(typeof(UnityEngine.UI.Button))]
    public sealed class TutorialNavigation : MonoBehaviour, IPointerDownHandler, IPointerClickHandler, ISubmitHandler
    {
        private Action displayed, pressed;
        private bool hasPress;
        public void Bind(Action action) => displayed = action;
        public void OnPointerDown(PointerEventData data)
        { if (data.button == PointerEventData.InputButton.Left) { hasPress = true; pressed = displayed; } }
        public void OnPointerClick(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left) return;
            var action = hasPress ? pressed : displayed; hasPress = false; pressed = null;
            if (isActiveAndEnabled && GetComponent<UnityEngine.UI.Button>().IsInteractable()) action?.Invoke();
        }
        public void OnSubmit(BaseEventData data)
        { if (isActiveAndEnabled && GetComponent<UnityEngine.UI.Button>().IsInteractable()) displayed?.Invoke(); }
        private void OnDisable() { hasPress = false; pressed = null; }
    }
}
