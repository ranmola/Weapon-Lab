using UnityEngine;

namespace WeaponLab
{
    [RequireComponent(typeof(Camera))]
    public sealed class ArenaCameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private StageManager stage;
        [SerializeField] private EnemySpawner arena;
        [SerializeField, Min(0.01f)] private float smoothTime = 0.18f;
        private Camera view;
        private Rect originalViewport;
        private Vector3 velocity;
        private string run;
        private void Awake() { view = GetComponent<Camera>(); originalViewport = view.rect; }
        private void OnEnable() { stage.Changed += OnStageChanged; OnStageChanged(); }
        private void OnDisable()
        {
            stage.Changed -= OnStageChanged; velocity = Vector3.zero;
            view.rect = originalViewport; view.ResetAspect();
        }
        private void OnStageChanged()
        {
            if (run == stage.RunId) return;
            run = stage.RunId;
            SnapToPlayer();
        }
        public Vector3 ClampedPosition(Vector3 position)
        {
            Rect bounds = arena.ArenaBounds;
            float y = view.orthographicSize, x = y * view.aspect;
            position.x = bounds.width <= x * 2 ? bounds.center.x : Mathf.Clamp(position.x, bounds.xMin + x, bounds.xMax - x);
            position.y = bounds.height <= y * 2 ? bounds.center.y : Mathf.Clamp(position.y, bounds.yMin + y, bounds.yMax - y);
            position.z = transform.position.z;
            return position;
        }
        public void SnapToPlayer()
        {
            velocity = Vector3.zero;
            transform.position = ClampedPosition(player.position);
        }
        private void LateUpdate()
        {
            // Pillarbox exceptionally wide windows so fixed actor scale and arena visibility both hold.
            float screenAspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            float width = Mathf.Min(1, arena.ArenaBounds.width / (2 * view.orthographicSize * screenAspect));
            var viewport = new Rect((1 - width) * 0.5f, 0, width, 1);
            if (view.rect != viewport) { view.rect = viewport; view.ResetAspect(); }
            if (stage.State != RunStageState.Combat && stage.State != RunStageState.Loot)
            { transform.position = ClampedPosition(transform.position); return; }
            transform.position = ClampedPosition(Vector3.SmoothDamp(transform.position, ClampedPosition(player.position), ref velocity, smoothTime));
        }
    }
}
