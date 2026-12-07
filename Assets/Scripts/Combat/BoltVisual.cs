using UnityEngine;
namespace WeaponLab
{
    public sealed class BoltVisual : MonoBehaviour
    {
        private Rigidbody2D body;
        private Transform visual;
        private void Awake() { body = GetComponent<Rigidbody2D>(); visual = transform.Find("Visual"); }
        private void LateUpdate()
        {
            if (visual != null && body != null && body.linearVelocity.sqrMagnitude > .001f)
                visual.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(body.linearVelocity.y, body.linearVelocity.x) * Mathf.Rad2Deg - 90);
        }
    }
}
