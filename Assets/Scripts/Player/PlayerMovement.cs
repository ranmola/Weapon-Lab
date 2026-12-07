using UnityEngine;
using UnityEngine.InputSystem;

namespace WeaponLab
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class PlayerMovement : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float moveSpeed = 5f;
        private Rigidbody2D body;
        private Vector2 movement;
        private float speedMultiplier = 1;
        private readonly System.Collections.Generic.Dictionary<EnemySkill,float> areaSlows = new System.Collections.Generic.Dictionary<EnemySkill,float>();
        public void SetAreaSlow(EnemySkill source, float fraction)
        {
            if (source == null) return;
            if (fraction <= 0) areaSlows.Remove(source); else areaSlows[source] = Mathf.Clamp01(fraction);
        }
        public float EffectiveSpeed
        {
            get
            {
                float slow=0;
                foreach(var pair in areaSlows) if(pair.Key != null && pair.Key.IdentityValid) slow=Mathf.Max(slow,pair.Value);
                return moveSpeed*speedMultiplier*(1-slow);
            }
        }
        internal void SetSpeedMultiplier(float multiplier) => speedMultiplier = Mathf.Max(1, multiplier);

        private void Awake() => body = GetComponent<Rigidbody2D>();

        private void Update()
        {
            var buffs = GetComponent<BuffManager>();
            if (buffs != null && buffs.Stage != null && buffs.Stage.TutorialInputBlocked)
            { movement = Vector2.zero; body.linearVelocity = Vector2.zero; return; }
            var keyboard = Keyboard.current;
            movement = keyboard == null ? Vector2.zero : new Vector2(
                (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f),
                (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f));
            movement = Vector2.ClampMagnitude(movement, 1f);
        }

        private void FixedUpdate() => body.linearVelocity = movement * EffectiveSpeed;

        private void OnDisable()
        {
            movement = Vector2.zero;
            if (body != null) body.linearVelocity = Vector2.zero;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) OnDisable();
        }
    }
}
