using UnityEngine;

namespace WeaponLab
{
    public enum ActorPartRole { Body, Drive, Arm, Head, Saw, Shell, Coil, Pack, Barrel, Petal, Lamp }

    public enum ActorMotionKind { Player, Normal, Fast, Elite, Boss05, Boss10, Boss15 }

    [DefaultExecutionOrder(600)]
    public sealed partial class ActorAnimation : MonoBehaviour
    {
        public ActorMotionKind kind;
        public SpriteRenderer source;
        public Transform weaponAim;
        public StageManager stage;
        public Material partMaterial;
        public Vector4 cuts = new Vector4(.3f, .33f, .3f, .7f);
        public Vector4 weaponRect = new Vector4(2, 2, 3, 3);
        public Sprite[] articulatedSprites;
        public Vector3[] articulatedPositions;
        public float[] articulatedHeights;
        public ActorPartRole[] articulatedRoles;
        public int[] articulatedOrders;
        public Vector2[] articulatedForwards;
        public Vector2 NativePartForward(int index) => articulatedForwards != null && index < articulatedForwards.Length && articulatedForwards[index].sqrMagnitude > .001f ? articulatedForwards[index].normalized : Vector2.right;
        public Vector2 WorldPartForward(int index)
        {
            var renderer=Parts[index];Vector2 native=NativePartForward(index);
            if(renderer.flipX)native.x=-native.x;if(renderer.flipY)native.y=-native.y;
            return renderer.transform.TransformVector(native).normalized;
        }
        public float stepRate = 7;
        public float stride = .045f;
        public float deathDuration = .3f;

        public SpriteRenderer[] Parts { get; private set; }
        public bool DeathPlaying => dying && stage != null && deathRun == stage.RunId && Time.unscaledTime < deathUntil;
        public int ShotActions { get; private set; }
        public int RingActions { get; private set; }
        public int ContactActions { get; private set; }
        public float Cycle => cycle;

        private Transform rig;
        private Transform[] pivots;
        private Vector3[] joints;
        private Rigidbody2D body;
        private PlayerHealth player;
        private BossAttack boss;
        private MaterialPropertyBlock properties;
        private Vector3 aimRest;
        private float cycle, clock, shot, impact, shield, release, phase;
        private float movement, nextTrail, initialPhase;
        private bool dying;
        private string run, deathRun;
        private float deathUntil;
        private static uint sequence;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            player = GetComponent<PlayerHealth>();
            boss = GetComponent<BossAttack>();
            properties = new MaterialPropertyBlock();
            BuildRig();
            if (weaponAim != null) aimRest = weaponAim.localPosition;
            // Presentation-only phase. Does not consume gameplay Random.
            initialPhase = (++sequence * .6180339f % 1) * Mathf.PI * 2;
            cycle = initialPhase;
        }

        private void BuildRig()
        {
            if (source == null || partMaterial == null) return;
            if (articulatedSprites != null && articulatedSprites.Length > 0) { BuildArticulatedRig(); return; }
            rig = new GameObject("AnimationRig").transform;
            rig.SetParent(source.transform, false);
            Parts = new SpriteRenderer[6];
            pivots = new Transform[6];
            joints = new Vector3[6];
            string[] names = { "Body", "LeftDrive", "RightDrive", "LeftArm", "RightArm", "Barrel" };
            Vector2[] uv =
            {
                new Vector2(.5f, .5f), new Vector2(.4f, cuts.x), new Vector2(.6f, cuts.x),
                new Vector2(cuts.y, cuts.w), new Vector2(1 - cuts.y, cuts.w), new Vector2(.5f, weaponRect.y)
            };
            if (kind == ActorMotionKind.Boss10)
            {
                uv[1] = new Vector2(.5f, .34f);
                uv[2] = new Vector2(.5f, .5f);
                uv[3] = new Vector2(.34f, .5f);
                uv[4] = new Vector2(.66f, .5f);
                uv[5] = new Vector2(.5f, .66f);
            }
            var sprite = source.sprite;
            for (int i = 0; i < Parts.Length; i++)
            {
                var pivot = new GameObject(names[i] + "Joint").transform;
                pivot.SetParent(rig, false);
                joints[i] = new Vector3(
                    (uv[i].x * sprite.texture.width - sprite.pivot.x) / sprite.pixelsPerUnit,
                    (uv[i].y * sprite.texture.height - sprite.pivot.y) / sprite.pixelsPerUnit, 0);
                if (i == 0) joints[i] = Vector3.zero;
                pivot.localPosition = joints[i];
                pivots[i] = pivot;
                var part = new GameObject(names[i], typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                part.transform.SetParent(pivot, false);
                part.transform.localPosition = -joints[i];
                part.sprite = sprite;
                part.sharedMaterial = partMaterial;
                Parts[i] = part;
                properties.Clear();
                properties.SetFloat("_Part", i);
                properties.SetVector("_Cuts", cuts);
                properties.SetVector("_WeaponRect", weaponRect);
                properties.SetFloat("_Radial", kind == ActorMotionKind.Boss10 ? 1 : 0);
                part.SetPropertyBlock(properties);
            }
        }

        private bool DirectParts => articulatedSprites != null && articulatedSprites.Length > 0;
        private void BuildArticulatedRig()
        {
            rig = new GameObject("ArticulatedRig").transform;
            rig.SetParent(source.transform,false);
            int count=articulatedSprites.Length;
            Parts=new SpriteRenderer[count]; pivots=new Transform[count]; joints=new Vector3[count];
            float unit=source.sprite.bounds.size.y;
            for(int i=0;i<count;i++)
            {
                var joint=new GameObject("PartJoint"+i).transform; joint.SetParent(rig,false);
                joints[i]=articulatedPositions[i]*unit; joint.localPosition=joints[i];pivots[i]=joint;
                var renderer=new GameObject("ArtPart"+i,typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                renderer.transform.SetParent(joint,false);renderer.sprite=articulatedSprites[i];
                renderer.transform.localScale=Vector3.one*articulatedHeights[i]*unit/renderer.sprite.bounds.size.y;
                Parts[i]=renderer;
            }
        }

        private void OnEnable()
        {
            if (player != null) player.Changed += HealthChanged;
            if (boss != null) boss.RingFired += RingReleased;
            if (stage != null)
            {
                run = stage.RunId;
                stage.Changed += StageChanged;
            }
            ResetPose();
            if (source != null) source.forceRenderingOff = true;
        }

        private void OnDisable()
        {
            if (player != null) player.Changed -= HealthChanged;
            if (boss != null) boss.RingFired -= RingReleased;
            if (stage != null) stage.Changed -= StageChanged;
            // A killed enemy's render-only carrier must outlive its original object.
            if (player != null || !dying) CombatPresentation.ClearActorVisuals(this);
            ResetPose();
            if (rig != null) rig.gameObject.SetActive(false);
            if (source != null) source.forceRenderingOff = false;
        }

        public void BindStage(StageManager owner)
        {
            if (stage == owner) return;
            if (stage != null) stage.Changed -= StageChanged;
            stage = owner;
            if (stage != null && isActiveAndEnabled)
            {
                run = stage.RunId;
                stage.Changed += StageChanged;
            }
        }

        private void StageChanged()
        {
            if (run != stage.RunId || stage.State == RunStageState.Preparing)
            {
                run = stage.RunId;
                ResetPose();
            }
        }

        private void HealthChanged()
        {
            if (player.IsDead && !dying)
            {
                dying = true;
                deathRun = stage != null ? stage.RunId : null;
                deathUntil = Time.unscaledTime + .44f;
                CombatPresentation.CreateDeath(this, true);
                if (rig != null) rig.gameObject.SetActive(false);
            }
            else if (!player.IsDead && dying) ResetPose();
        }

        public void Feedback(FeedbackCue cue)
        {
            if (dying) return;
            if (cue == FeedbackCue.Shot) { shot = .14f; ShotActions++; }
            if (cue == FeedbackCue.Hit || cue == FeedbackCue.Hurt) impact = .18f;
            if (cue == FeedbackCue.Shield) shield = .3f;
            if (cue == FeedbackCue.Phase) phase = .6f;
            if (cue == FeedbackCue.Kill)
            {
                dying = true;
                CombatPresentation.CreateDeath(this, false);
                if (rig != null) rig.gameObject.SetActive(false);
            }
        }

        public void ContactAttack()
        {
            if (dying || !isActiveAndEnabled) return;
            release = .22f;
            ContactActions++;
        }

        private void RingReleased() { release = .35f; RingActions++; }

        public void ResetPose()
        {
            if (properties == null) properties = new MaterialPropertyBlock();
            dying = false;
            shot = impact = shield = release = phase = movement = 0;
            clock = nextTrail = 0;
            cycle = initialPhase;
            GetComponent<ActorVisual>()?.ResetFlash();
            if (rig != null)
            {
                rig.gameObject.SetActive(true);
                rig.localPosition = Vector3.zero;
                rig.localScale = Vector3.one;
                rig.localRotation = Quaternion.identity;
            }
            if (pivots != null)
            {
                for (int i = 0; i < pivots.Length; i++)
                {
                    pivots[i].localPosition = joints[i];
                    pivots[i].GetChild(0).localPosition = DirectParts ? Vector3.zero : -joints[i];
                    pivots[i].localRotation = Quaternion.identity;
                    pivots[i].localScale = Vector3.one;
                    Parts[i].color = source.color;
                    Parts[i].GetPropertyBlock(properties);
                    properties.SetFloat("_Glow", 0);
                    Parts[i].SetPropertyBlock(properties);
                }
            }
            if (weaponAim != null) weaponAim.localPosition = aimRest;
        }

        private void LateUpdate()
        {
            if (rig == null || dying || Time.timeScale <= 0) return;
            source.forceRenderingOff = true;
            float delta = Time.deltaTime;
            clock += delta;
            shot = Mathf.Max(0, shot - delta);
            impact = Mathf.Max(0, impact - delta);
            shield = Mathf.Max(0, shield - delta);
            release = Mathf.Max(0, release - delta);
            phase = Mathf.Max(0, phase - delta);
            float speed = body != null ? body.linearVelocity.magnitude : 0;
            movement = Mathf.MoveTowards(movement, Mathf.Clamp01(speed / .7f), delta * 9);
            cycle += delta * stepRate * Mathf.Lerp(.4f, Mathf.Clamp(speed, .5f, 4), movement);
            ApplyPose();
        }

#if UNITY_EDITOR
        public void PreviewPose(float time, float moving)
        {
            if (rig == null) Awake();
            source.forceRenderingOff = true;
            clock = time;
            cycle = initialPhase + time * stepRate * 2;
            movement = moving;
            ApplyPose();
        }
#endif

        private void ApplyPose()
        {
            if (properties == null) properties = new MaterialPropertyBlock();
            float unit = source.sprite.bounds.size.y;
            float step = Mathf.Sin(cycle) * movement;
            float idle = Mathf.Sin(clock * 2.6f) * .006f;
            float hit = impact / .18f;
            float recoil = shot / .14f;
            float charge = 0, dash = 0, recovery = 0;
            bool ring = false;
            if (boss != null)
            {
                ring = boss.IsRingMove;
                charge = boss.State == BossMoveState.Warning ? 1 : 0;
                dash = boss.State == BossMoveState.Dashing ? 1 : 0;
                recovery = boss.State == BossMoveState.Recovery ? 1 : 0;
            }
            var skill=GetComponent<EnemySkill>();
            if(skill != null)
            {
                ring=skill.IsRing;
                charge=skill.State==EnemySkillState.Warning ? 1 : 0;
                dash=skill.State==EnemySkillState.Executing && !ring && body != null && body.linearVelocity.sqrMagnitude > 12 ? 1 : 0;
                recovery=skill.State==EnemySkillState.Recovery ? 1 : 0;
            }
            if (skill != null && skill.State == EnemySkillState.Starting)
                rig.localScale = Vector3.one * Mathf.Lerp(.7f,1,skill.BirthProgress);
            float expansion = (ring ? charge * .045f : 0) + release * .13f;
            rig.localPosition = new Vector3(Mathf.Sin(clock * 74) * hit * .025f,
                idle + Mathf.Abs(step) * stride * .22f - charge * .025f - recoil * .018f, 0) * unit;
            rig.localRotation = Quaternion.Euler(0, 0, step * (kind == ActorMotionKind.Fast ? 3 : 1.4f) + Mathf.Sin(clock * 45) * recovery * .6f);
            rig.localScale = (skill != null && skill.State == EnemySkillState.Starting ? Mathf.Lerp(.7f,1,skill.BirthProgress) : 1) * new Vector3(1 + charge * .025f + phase * .025f, 1 - charge * .045f - dash * .06f + idle, 1);
            ApplyIdentityPose(skill, unit, charge, dash, recovery, step);
            for (int i = 0; i < Parts.Length; i++)
            {
                float side = DirectParts ? (joints[i].x < 0 ? -1 : 1) : i == 1 || i == 3 ? -1 : 1;
                ActorPartRole role = DirectParts && articulatedRoles != null && i < articulatedRoles.Length ? articulatedRoles[i] :
                    i == 1 || i == 2 ? ActorPartRole.Drive : i == 3 || i == 4 ? ActorPartRole.Arm : ActorPartRole.Body;
                Vector3 offset = Vector3.zero;
                float angle = 0;
                if (DirectParts ? role == ActorPartRole.Drive : i == 1 || i == 2)
                {
                    offset.y = step * side * stride;
                    angle = step * side * (kind == ActorMotionKind.Fast ? 11 : 7);
                }
                if (DirectParts ? role == ActorPartRole.Arm : i == 3 || i == 4)
                {
                    angle = -step * side * 4 + side * (charge * 5 + release * 25);
                    offset.x = side * expansion;
                    offset.y = -hit * .025f;
                }
                if (i == 5 && !DirectParts) { offset.y = -recoil * .08f + expansion; angle = release * 8; }
                if (DirectParts)
                {
                    bool floating = skill != null && (skill.archetype == EnemyArchetype.Hive || skill.archetype == EnemyArchetype.Interdictor);
                    if (floating) offset.y += Mathf.Sin(clock * 3.8f) * .018f;
                    if (role == ActorPartRole.Saw) angle = clock * 600;
                    if (role == ActorPartRole.Coil) angle = side * Mathf.Sin(clock * 1.4f) * 9;
                    if (role == ActorPartRole.Pack) angle = -step * 3;
                    if (role == ActorPartRole.Barrel) { offset.x -= recoil * .05f + release * .05f; angle += charge * 8; }
                    if (role == ActorPartRole.Shell || role == ActorPartRole.Petal)
                    {
                        float open = charge + release;
                        if (skill != null && skill.archetype == EnemyArchetype.Bastion && skill.DamageMultiplier >= 1) open = 1;
                        if (skill != null && skill.archetype == EnemyArchetype.Overseer && skill.Phase == 3 && recovery > 0) open = 1;
                        offset.x += side * open * .09f;
                        angle += side * open * 18;
                    }
                    if (role == ActorPartRole.Head) offset.y -= charge * .018f;
                }
                if (kind == ActorMotionKind.Boss10)
                {
                    offset += (Vector3)((Vector2)joints[i]).normalized * (expansion + .01f * Mathf.Sin(clock * 3));
                    angle += side * charge * 5;
                }
                ApplyIdentityPart(skill, role, side, i, step, charge, dash, recovery, ref offset, ref angle);
                bool aiming = DirectParts && skill != null && skill.DirectionalAim &&
                    (role == ActorPartRole.Barrel || (role == ActorPartRole.Arm && skill.archetype == EnemyArchetype.Sentry));
                if (aiming)
                {
                    Vector2 aim=skill.AimDirection;
                    Vector2 desired=rig.InverseTransformVector(aim).normalized;
                    Vector2 native=NativePartForward(i);
                    if(source.flipX)native.x=-native.x;
                    Vector3 actualLocal=Parts[i].transform.localRotation * Vector3.Scale(native,Parts[i].transform.localScale);
                    angle=(Mathf.Atan2(desired.y,desired.x)-Mathf.Atan2(actualLocal.y,actualLocal.x))*Mathf.Rad2Deg;
                    offset=-rig.InverseTransformVector((Vector3)aim).normalized*(recoil*.05f+release*.08f);
                }
                float facing = source.flipX ? -1 : 1;
                var joint = joints[i];
                joint.x *= facing;
                if (!aiming) offset.x *= facing;
                pivots[i].localPosition = joint + offset * unit;
                pivots[i].GetChild(0).localPosition = DirectParts ? Vector3.zero : -joint;
                pivots[i].localRotation = Quaternion.Euler(0, 0, aiming ? angle : angle * facing);
                Parts[i].flipX = source.flipX ^ (DirectParts && role == ActorPartRole.Petal && joints[i].x > 0);
                Parts[i].color = source.color;
                if (DirectParts && role == ActorPartRole.Lamp)
                    Parts[i].color = Color.Lerp(source.color, new Color(1.6f,1.15f,.5f,1), .25f + .2f * Mathf.Sin(clock * (charge > 0 ? 20 : 4)));
                if (skill != null && skill.archetype == EnemyArchetype.Courier && skill.LifeAge >= 7.6f && (role == ActorPartRole.Head || role == ActorPartRole.Lamp))
                    Parts[i].color = Color.Lerp(source.color, new Color(1.6f, 1.25f, .5f, 1), .45f + .4f * Mathf.Sin(clock * 24));
                if (DirectParts && skill != null && skill.Phase > 1 && (role == ActorPartRole.Body || role == ActorPartRole.Coil))
                    Parts[i].color = Color.Lerp(Parts[i].color, new Color(1.2f,.65f,.55f,1), .16f);
                Parts[i].sortingLayerID = source.sortingLayerID;
                Parts[i].sortingOrder = source.sortingOrder + (DirectParts && articulatedOrders != null && i < articulatedOrders.Length ? articulatedOrders[i] : 0);
                Parts[i].GetPropertyBlock(properties);
                float glow = .08f + Mathf.Sin(clock * (boss != null && boss.SecondPhase ? 8 : 3)) * .06f + charge * .7f + shield + phase;
                properties.SetFloat("_Glow", glow);
                Parts[i].SetPropertyBlock(properties);
            }
            if (dash > 0 && clock >= nextTrail)
            {
                nextTrail = clock + .07f;
                CombatPresentation.CreateDeath(this, false, true);
            }
            if (weaponAim != null) weaponAim.localPosition = aimRest - (weaponAim.localRotation * Vector3.up) * recoil * .08f;
        }
    }
}
