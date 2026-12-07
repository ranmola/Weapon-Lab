using UnityEngine;

namespace WeaponLab
{
    // Renderers only. This carrier cannot deal damage, award resources or occupy physics space.
    public sealed class ActorDeathVisual : MonoBehaviour
    {
        public bool PlayerDeath { get; private set; }
        public bool Departure => departure;
        public int SourceId { get; private set; }
        private StageManager stage;
        private string run;
        private SpriteRenderer[] renderers, sparks;
        private Vector3[] positions;
        private Quaternion[] rotations;
        private Color[] colors;
        private float duration, age, size;
        private bool trail;
        private bool departure;
        private ActorMotionKind kind;
        private EnemyArchetype archetype;
        private ActorPartRole[] roles;

        public void Initialize(ActorAnimation actor, StageManager owner, bool playerDeath, bool afterimage, Sprite spark, bool escaping = false)
        {
            kind = actor.kind;
            var skill = actor.GetComponent<EnemySkill>();
            archetype = skill != null ? skill.archetype : EnemyArchetype.Patrol;
            roles = actor.articulatedRoles;
            SourceId = actor.GetInstanceID();
            stage = owner;
            run = owner.RunId;
            PlayerDeath = playerDeath;
            trail = afterimage;
            departure = escaping;
            duration = afterimage ? .16f : playerDeath ? .44f : actor.deathDuration;
            if (departure) duration = .65f;
            var source = actor.Parts;
            renderers = new SpriteRenderer[source.Length];
            positions = new Vector3[source.Length];
            rotations = new Quaternion[source.Length];
            colors = new Color[source.Length];
            transform.position = actor.GetComponent<Rigidbody2D>().position;
            Vector3 physicsOffset = transform.position - actor.transform.position;
            size = actor.source.bounds.size.y;
            for (int i = 0; i < source.Length; i++)
            {
                var original = source[i];
                var copy = new GameObject(original.name, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                copy.transform.SetParent(transform, false);
                copy.transform.SetPositionAndRotation(original.transform.position + physicsOffset, original.transform.rotation);
                copy.transform.localScale = original.transform.lossyScale;
                copy.sprite = original.sprite;
                copy.sharedMaterial = original.sharedMaterial;
                copy.color = original.color;
                copy.flipX = original.flipX;
                copy.sortingLayerID = original.sortingLayerID;
                copy.sortingOrder = original.sortingOrder - (afterimage ? 1 : 0);
                var block = new MaterialPropertyBlock();
                original.GetPropertyBlock(block);
                copy.SetPropertyBlock(block);
                renderers[i] = copy;
                positions[i] = copy.transform.localPosition;
                rotations[i] = copy.transform.localRotation;
                colors[i] = copy.color;
            }
            CreateSparks(spark);
        }

        private void CreateSparks(Sprite sprite)
        {
            if (sprite == null || trail) return;
            sparks = new SpriteRenderer[3];
            for (int i = 0; i < sparks.Length; i++)
            {
                var particle = new GameObject("Power-down spark", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                particle.transform.SetParent(transform, false);
                particle.sprite = sprite;
                particle.sortingLayerID = renderers[0].sortingLayerID;
                particle.sortingOrder = renderers[0].sortingOrder + 1;
                particle.transform.localScale = Vector3.one * size * .05f / sprite.bounds.size.y;
                sparks[i] = particle;
            }
        }

        private void Update()
        {
            if (stage == null || !stage.isActiveAndEnabled || stage.RunId != run ||
                stage.State == RunStageState.Preparing ||
                (!PlayerDeath && (stage.State == RunStageState.Failed || stage.State == RunStageState.Victory)))
            {
                Destroy(gameObject);
                return;
            }
            age += PlayerDeath ? Time.unscaledDeltaTime : Time.deltaTime;
            float progress = Mathf.Clamp01(age / duration);
            for (int i = 0; i < renderers.Length; i++)
            {
                float side = i % 2 == 0 ? -1 : 1;
                if (!trail)
                {
                    float fall = kind == ActorMotionKind.Elite ? Mathf.SmoothStep(0, 1, progress) : progress;
                    float spin = kind == ActorMotionKind.Fast ? 65 : PlayerDeath ? 12 : 28;
                    renderers[i].transform.localPosition = positions[i] + new Vector3(side * fall * fall * size * .09f, -fall * size * .16f, 0);
                    renderers[i].transform.localRotation = rotations[i] * Quaternion.Euler(0, 0, side * fall * fall * spin);
                    if (!PlayerDeath) ApplyIdentityDeath(i, progress, side);
                }
                var color = Color.Lerp(colors[i], new Color(.09f, .1f, .13f), progress * .85f);
                color.a = trail ? (1 - progress) * .18f : 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.55f, 1, progress));
                renderers[i].color = color;
                if (departure)
                {
                    renderers[i].transform.localPosition = positions[i] + Vector3.up * progress * progress * size * .5f;
                    renderers[i].transform.localRotation = rotations[i];
                    var fading = colors[i]; fading.a *= 1 - progress; renderers[i].color = fading;
                }
                else if (roles != null && i < roles.Length && (roles[i] == ActorPartRole.Head || roles[i] == ActorPartRole.Lamp))
                {
                    color = Color.Lerp(color, new Color(.07f, .07f, .08f, color.a), Mathf.Clamp01(progress * 6));
                    renderers[i].color = color;
                }
            }
            if (sparks != null)
            {
                for (int i = 0; i < sparks.Length; i++)
                {
                    float angle = (45 + i * 65) * Mathf.Deg2Rad;
                    sparks[i].transform.localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * size * progress * .45f;
                    sparks[i].color = new Color(1, .75f, .2f, 1 - progress);
                }
            }
            if (progress >= 1) Destroy(gameObject);
        }
        private void ApplyIdentityDeath(int index, float progress, float side)
        {
            var role = roles != null && index < roles.Length ? roles[index] : ActorPartRole.Body;
            float loose = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.18f, .85f, progress));
            float sink = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .55f, progress));
            Vector3 offset = Vector3.down * sink * size * .12f;
            float turn = 0;
            if (role == ActorPartRole.Shell)
            {
                offset.x += side * loose * size * .12f;
                turn = side * loose * 38;
            }
            if (role == ActorPartRole.Drive)
            {
                offset.x += side * loose * size * .07f;
                offset.y -= loose * size * .05f;
                turn = side * loose * 25;
            }
            switch (archetype)
            {
                case EnemyArchetype.Cutter:
                    turn = -sink * 65;
                    if (role == ActorPartRole.Saw) { offset.x += loose * side * size * .28f; turn += (1 - progress) * progress * 320; }
                    break;
                case EnemyArchetype.Sentry: if (role == ActorPartRole.Barrel || role == ActorPartRole.Arm) turn = loose * side * 80; break;
                case EnemyArchetype.SplitShell:
                    if (role == ActorPartRole.Shell) { offset.x += side * loose * size * .27f; offset.y += Mathf.Sin(progress * Mathf.PI) * size * .08f; turn = side * loose * 65; }
                    break;
                case EnemyArchetype.Interdictor:
                    if (role == ActorPartRole.Coil) { offset.y -= loose * size * .15f; turn = side * loose * 70; }
                    if (role == ActorPartRole.Body) turn = -loose * 20;
                    break;
                case EnemyArchetype.Courier:
                case EnemyArchetype.Pod:
                    if (role == ActorPartRole.Shell || role == ActorPartRole.Pack) { offset.y += Mathf.Sin(progress * Mathf.PI) * size * .15f; turn = side * loose * 45; }
                    break;
                case EnemyArchetype.Hive:
                    if (role == ActorPartRole.Petal) { offset += positions[index].normalized * size * loose * .22f; turn = side * loose * 60; }
                    break;
                case EnemyArchetype.Breacher:
                case EnemyArchetype.Overseer:
                case EnemyArchetype.Charger:
                    offset.y -= sink * size * .07f;
                    if (role == ActorPartRole.Arm || role == ActorPartRole.Shell) { offset.x += side * loose * size * .1f; turn = side * loose * 35; }
                    break;
                case EnemyArchetype.Drone:
                    if (role == ActorPartRole.Drive) { offset.x += side * loose * size * .2f; turn = side * loose * 100; }
                    break;
                default:
                    if (role == ActorPartRole.Arm || role == ActorPartRole.Pack || role == ActorPartRole.Head) { offset.x += side * loose * size * .1f; turn = side * loose * 38; }
                    break;
            }
            renderers[index].transform.localPosition = positions[index] + offset;
            renderers[index].transform.localRotation = rotations[index] * Quaternion.Euler(0, 0, turn);
            if (role == ActorPartRole.Head || role == ActorPartRole.Lamp)
                renderers[index].color = Color.Lerp(colors[index], new Color(.08f, .08f, .09f), Mathf.Clamp01(progress * 6));
        }
    }
}
