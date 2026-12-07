using UnityEngine;

namespace WeaponLab
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class EnemyChase : MonoBehaviour
    {
        [SerializeField, Min(0)] private float moveSpeed = 1.6f;
        [SerializeField, Min(0)] private float stopDistance = 0.95f;
        private Rigidbody2D body;
        private Transform target;
        private Rigidbody2D targetBody;
        private Rect movementBounds;
        public float MoveSpeed => moveSpeed;
        internal void ConfigureSpeed(float value) => moveSpeed = Mathf.Max(0, value);
        private MonoBehaviour motionOwner;
        private Vector2 motion;
        public Vector2 LimitPosition(Vector2 p) => new Vector2(Mathf.Clamp(p.x, movementBounds.xMin, movementBounds.xMax), Mathf.Clamp(p.y, movementBounds.yMin, movementBounds.yMax));
        public void OverrideMotion(MonoBehaviour owner, Vector2 velocity)
        {
            if (motionOwner != null && motionOwner != owner) return;
            motionOwner = owner; motion = velocity;
        }
        public void ReleaseMotion(MonoBehaviour owner)
        {
            if (motionOwner != owner) return;
            motionOwner = null; motion = Vector2.zero;
            if (body != null) body.linearVelocity = Vector2.zero;
        }

        public void Initialize(Transform player, Rect arena)
        {
            body = GetComponent<Rigidbody2D>();
            target = player;
            targetBody = player.GetComponent<Rigidbody2D>();
            var collider = GetComponent<BoxCollider2D>();
            var half = Vector2.Scale(collider.size, transform.lossyScale) * 0.5f;
            movementBounds = Rect.MinMaxRect(arena.xMin + half.x, arena.yMin + half.y,
                arena.xMax - half.x, arena.yMax - half.y);
            foreach (var playerCollider in player.GetComponents<Collider2D>())
                Physics2D.IgnoreCollision(collider, playerCollider);
        }

        private void FixedUpdate()
        {
            if (body == null) return;
            if (motionOwner != null)
            {
                WriteVelocity(motion);
                return;
            }
            if (target == null) { body.linearVelocity = Vector2.zero; return; }
            // Use the physics position; interpolated Transform can lag behind a physics step.
            var targetPosition = targetBody != null ? targetBody.position : (Vector2)target.position;
            var delta = targetPosition - body.position;
            float travel = Mathf.Min(moveSpeed * Time.fixedDeltaTime, Mathf.Max(0, delta.magnitude - stopDistance));
            var next = body.position + delta.normalized * travel;
            next.x = Mathf.Clamp(next.x, movementBounds.xMin, movementBounds.xMax);
            next.y = Mathf.Clamp(next.y, movementBounds.yMin, movementBounds.yMax);
            WriteVelocity((next - body.position) / Time.fixedDeltaTime);
        }

        private readonly RaycastHit2D[] movementHits = new RaycastHit2D[12];
        private void WriteVelocity(Vector2 velocity)
        {
            var status = GetComponent<EnemyBuffStatus>();
            if (status != null) velocity = status.ModifyVelocity(velocity);
            Vector2 travel = LimitPosition(body.position + velocity * Time.fixedDeltaTime) - body.position;
            if (status != null && travel.sqrMagnitude > 0)
            {
                var filter = new ContactFilter2D();
                filter.NoFilter(); filter.useTriggers = false;
                int count = body.Cast(travel.normalized, filter, movementHits, travel.magnitude);
                float distance = travel.magnitude;
                for (int i = 0; i < count; i++)
                {
                    var hit = movementHits[i];
                    if (hit.collider.GetComponentInParent<EnemyChase>() != null || hit.collider.GetComponentInParent<PlayerMovement>() != null) continue;
                    distance = Mathf.Min(distance, Mathf.Max(0, hit.distance - .005f));
                }
                travel = travel.normalized * distance;
            }
            body.linearVelocity = travel / Time.fixedDeltaTime;
        }
        private void OnDisable()
        {
            if (body != null) body.linearVelocity = Vector2.zero;
        }
    }
}
