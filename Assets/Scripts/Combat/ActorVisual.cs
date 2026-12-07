using UnityEngine;
namespace WeaponLab
{
    public sealed class ActorVisual : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private bool uprightArtwork;
        [SerializeField] private Transform aimPivot;
        private SpriteRenderer original;
        private Rigidbody2D body;
        private Color initialColor;
        private float flashUntil;
        private void Awake()
        {
            original = GetComponent<SpriteRenderer>(); body = GetComponent<Rigidbody2D>();
            if (original != null) { initialColor = original.color; original.forceRenderingOff = true; }
        }
        public void ResetFlash()
        {
            flashUntil = 0;
            if (visual != null) visual.color = original != null && original.color != initialColor ? original.color : Color.white;
        }
        public void Flash() => flashUntil = Time.time + .085f;
        public void Face(Vector2 direction)
        {
            if (direction.sqrMagnitude <= .001f || visual == null) return;
            var rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90);
            if (aimPivot != null) aimPivot.rotation = rotation;
            if (uprightArtwork) { visual.transform.localRotation = Quaternion.identity; visual.flipX = direction.x < -.1f; }
            else visual.transform.rotation = rotation;
        }
        private void LateUpdate()
        {
            if (visual == null) return;
            if (Time.timeScale > 0 && aimPivot == null && body != null && body.linearVelocity.sqrMagnitude > .01f) Face(body.linearVelocity);
            // BossAttack retains ownership of its phase color on the original renderer.
            Color normal = original != null && original.color != initialColor ? original.color : Color.white;
            visual.color = Time.time < flashUntil ? Color.white * 2 : normal;
        }
        private void OnDisable() { if (original != null) original.forceRenderingOff = false; }
        private void OnEnable() { if (original != null) original.forceRenderingOff = true; }
    }
}
