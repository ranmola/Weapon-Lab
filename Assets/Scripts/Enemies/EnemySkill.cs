using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WeaponLab
{
    public enum EnemyVisualAction { None, Dash, Slam, Fan, Ring, Beam, Summon, Bombardment, Pulse, Acid, Hatch, Escape, PhaseShift }

    public enum EnemySkillState { Starting, Moving, Warning, Executing, Recovery, Cooling, Retired }

    [RequireComponent(typeof(EnemyChase), typeof(EnemyHealth))]
    public sealed class EnemySkill : MonoBehaviour
    {
        public EnemyArchetype archetype;
        public EnemyProjectile projectile;
        public EnemyDefinition drone, pod;
        public float cooldown = 4, windup = .8f, recovery = 1, dashSpeed = 6, dashSeconds = .45f;
        public float shotSpeed = 4, shotLifetime = 3, range = 6;
        public EnemySkillState State { get; private set; }
        public EnemyVisualAction VisualAction { get; private set; }
        public float VisualProgress { get; private set; }
        public int Phase { get; private set; } = 1;
        public int Releases { get; private set; }
        public int Summoned { get; private set; }
        public bool IsBoss => archetype >= EnemyArchetype.Breacher && archetype <= EnemyArchetype.Overseer;
        public bool IsRing { get; private set; }
        public bool Bound { get; private set; }
        public PlayerHealth Player { get; private set; }
        public StageManager Stage { get; private set; }
        public EnemySpawner Spawner { get; private set; }
        public string Run { get; private set; }
        public string PhaseId { get; private set; }
        public EnemyHealth Health { get; private set; }
        public Rigidbody2D Body { get; private set; }
        public bool IdentityValid => Bound && isActiveAndEnabled && Health != null && !Health.IsDead && Stage != null &&
            Stage.RunId == Run && Stage.PhaseId == PhaseId && Stage.State == RunStageState.Combat && Stage.HasControl;
        public bool Authorized => IdentityValid && Stage.CanReceiveContactDamage(Player, Run, PhaseId) && State != EnemySkillState.Starting && State != EnemySkillState.Retired;
        private EnemyChase chase;
        private LineRenderer telegraph, aura;
        public float BirthProgress => Mathf.Clamp01(age/.6f);
        public float LifeAge => age;
        private readonly List<EnemyProjectile> shots = new List<EnemyProjectile>();
        private readonly List<EnemyDanger> hazards = new List<EnemyDanger>();
        private readonly List<EnemyHealth> children = new List<EnemyHealth>();
        private float age, remaining;
        private bool deathHandled, rangedLease;
        private int moveNumber;
        private Vector2 locked;
        public Vector2 AimDirection => locked.sqrMagnitude > .001f ? locked.normalized : Vector2.right;
        public bool DirectionalAim => archetype == EnemyArchetype.Sentry || archetype == EnemyArchetype.Bastion || archetype == EnemyArchetype.Interdictor || IsBoss;
        private bool overheatActive;
        public bool OverheatActive => overheatActive;
        public float WarningProgress { get; private set; }
        private float warningDashDistance;
        public void Initialize(PlayerHealth player, StageManager stage, EnemySpawner spawner, string run, string phase)
        {
            if (Bound) throw new InvalidOperationException("Enemy skill life cannot be rebound.");
            Player = player; Stage = stage; Spawner = spawner; Run = run; PhaseId = phase;
            Health = GetComponent<EnemyHealth>(); Body = GetComponent<Rigidbody2D>(); chase = GetComponent<EnemyChase>();
            Bound = true; State = EnemySkillState.Starting; remaining = .6f;
            chase.OverrideMotion(this, Vector2.zero);
            Health.Died += OnDeath;
            var line = new GameObject("Skill warning", typeof(LineRenderer)); line.transform.SetParent(transform, false);
            telegraph = line.GetComponent<LineRenderer>(); telegraph.useWorldSpace = true; telegraph.widthMultiplier = .055f;
            telegraph.material = new Material(Shader.Find("Sprites/Default")); telegraph.startColor = telegraph.endColor = new Color(1,.55f,.12f,.9f);
            telegraph.sortingOrder = 35; telegraph.enabled = false;
            if(archetype == EnemyArchetype.Interdictor)
            {
                aura = new GameObject("Magnetic aura",typeof(LineRenderer)).GetComponent<LineRenderer>();aura.transform.SetParent(transform,false);
                aura.material=telegraph.sharedMaterial;aura.useWorldSpace=true;aura.widthMultiplier=.045f;aura.sortingOrder=20;
                aura.startColor=aura.endColor=new Color(1,.3f,.15f,.5f);aura.positionCount=65;
            }
        }
        private void Update()
        {
            if (!Bound) return;
            if (!IdentityValid) { Retire(); return; }
            if (Time.timeScale <= 0 || !Stage.CanReceiveContactDamage(Player, Run, PhaseId)) return;
            age += Time.deltaTime;
            if (archetype == EnemyArchetype.Sentry && State == EnemySkillState.Cooling)
            {
                Vector2 delta=Player.GetComponent<Rigidbody2D>().position-Body.position;
                if(delta.magnitude>=4 && delta.magnitude<=6) chase.OverrideMotion(this,Vector2.zero);
                else if(delta.magnitude<4) chase.OverrideMotion(this,-delta.normalized*chase.MoveSpeed);
                else chase.ReleaseMotion(this);
            }
            if (State == EnemySkillState.Starting)
            {
                remaining -= Time.deltaTime;
                if (remaining <= 0) { State = EnemySkillState.Moving; chase.ReleaseMotion(this); StartCoroutine(Life()); }
            }
            if (archetype == EnemyArchetype.Interdictor)
            {
                float fraction = Vector2.Distance(Body.position, Player.GetComponent<Rigidbody2D>().position) <= 2.2f ? .2f : 0;
                Player.GetComponent<PlayerMovement>().SetAreaSlow(this, fraction);
                if(aura!=null)for(int i=0;i<65;i++)aura.SetPosition(i,Body.position+new Vector2(Mathf.Cos(i*Mathf.PI/32),Mathf.Sin(i*Mathf.PI/32))*2.2f);
            }
        }
        private IEnumerator Life()
        {
            if (archetype == EnemyArchetype.Pod)
            {
                VisualAction = EnemyVisualAction.Hatch;
                yield return Wait(2, EnemySkillState.Warning);
                while (IdentityValid && !Spawner.ReplaceWithDrone(this, drone)) yield return Wait(1, EnemySkillState.Warning);
                yield break;
            }
            if (archetype == EnemyArchetype.Courier)
            {
                VisualAction = EnemyVisualAction.Escape;
                while (IdentityValid && age < 8.6f)
                {
                    if (!Authorized) { yield return null; continue; }
                    var away = (Body.position - Player.GetComponent<Rigidbody2D>().position).normalized;
                    Vector2 next = chase.LimitPosition(Body.position + away * 2);
                    if (Vector2.Distance(next, Body.position) < 1) away = new Vector2(-away.y, away.x);
                    chase.OverrideMotion(this, away * 3.6f); yield return null;
                }
                if (Authorized) { MonsterFXActor.Safe(this, fx => fx.Escaped()); Health.RetireWithoutRewards(); }
                yield break;
            }
            while (IdentityValid)
            {
                if (!Authorized) { yield return null; continue; }
                if (archetype == EnemyArchetype.Patrol || archetype == EnemyArchetype.Cutter || archetype == EnemyArchetype.SplitShell || archetype == EnemyArchetype.Drone) { yield return null; continue; }
                yield return Wait(cooldown, EnemySkillState.Cooling);
                if (!Authorized) yield break;
                if (IsBoss) { yield return BossMove(); continue; }
                float distance = Vector2.Distance(Body.position, Player.GetComponent<Rigidbody2D>().position);
                if (archetype == EnemyArchetype.Bomber && distance > 1.5f) continue;
                if ((archetype == EnemyArchetype.Sentry || archetype == EnemyArchetype.AcidCarrier || archetype == EnemyArchetype.Bastion || archetype == EnemyArchetype.Interdictor) &&
                    (distance > range || !Spawner.IsVisible(Body.position) || !Spawner.TryAcquireRanged(this))) continue;
                rangedLease = true;
                if (archetype == EnemyArchetype.Charger) yield return Dash(windup, dashSeconds, dashSpeed);
                else if (archetype == EnemyArchetype.Engineer)
                {
                    VisualAction = EnemyVisualAction.Summon;
                    yield return Warn(windup, false, 1);
                    if (Authorized) Released();
                    children.RemoveAll(c => c == null || c.IsDead);
                    for (int i = 0; Authorized && i < 2 && Summoned < 4 && children.Count < 4; i++)
                    {
                        var child = Spawner.Summon(this, drone, Body.position + Vector2.right * (i == 0 ? -1 : 1));
                        if (child != null) { Summoned++; children.Add(child); MonsterFXActor.Safe(this, fx => fx.Summoned(child)); }
                    }
                }
                else if (archetype == EnemyArchetype.Bomber)
                {
                    VisualAction = EnemyVisualAction.Pulse;
                    locked = Body.position;
                    yield return Warn(.8f, true, 1.25f);
                    if (Authorized) { Released(); MonsterFXActor.Safe(this, fx => fx.Exploded()); foreach(var hit in Physics2D.OverlapCircleAll(locked,1.25f))
                        if(hit.GetComponentInParent<PlayerHealth>() == Player) { Player.TakeDamage(1); break; }
                        if(IdentityValid) Health.TakeDamage(int.MaxValue); }
                    yield break;
                }
                else if (archetype == EnemyArchetype.AcidCarrier)
                {
                    VisualAction = EnemyVisualAction.Acid;
                    locked = Player.GetComponent<Rigidbody2D>().position;
                    yield return Warn(.8f, true, .75f);
                    if (Authorized) { Released(); CreateDanger(locked, .75f, .35f, 2.5f, true); }
                }
                else
                {
                    VisualAction = EnemyVisualAction.Fan;
                    yield return Warn(windup, false, 0);
                    if (Authorized) FireFan(archetype == EnemyArchetype.Bastion ? 3 : 1, 40, shotSpeed, shotLifetime);
                }
                yield return Wait(recovery, EnemySkillState.Recovery);
                Spawner.ReleaseRanged(this); rangedLease = false; chase.ReleaseMotion(this);
            }
        }
        private IEnumerator BossMove()
        {
            yield return ApplyPhase();
            int turn = moveNumber++;
            if (archetype == EnemyArchetype.Breacher)
            {
                if (Vector2.Distance(Body.position, Player.GetComponent<Rigidbody2D>().position) <= 2.5f)
                {
                    VisualAction = EnemyVisualAction.Slam;
                    locked = Body.position; yield return Warn(.9f, true, 2.2f);
                    if (Authorized) { Released(); Area(locked, 2.2f, 0, .06f); }
                    yield return Wait(1.1f, EnemySkillState.Recovery);
                }
                else
                {
                    int count = Phase == 2 ? 2 : 1;
                    for (int i = 0; Authorized && i < count; i++) yield return Dash(Phase == 2 ? .65f : .8f, Phase == 2 ? .45f : .55f, 8);
                    yield return Wait(Phase == 2 ? 1.3f : 1, EnemySkillState.Recovery);
                }
            }
            else if (archetype == EnemyArchetype.Hive)
            {
                int choice = turn % 3;
                if (choice == 0)
                {
                    VisualAction = EnemyVisualAction.Ring;
                    IsRing = true; yield return Warn(.9f, true, 1.8f);
                    float safeAngle = Mathf.Atan2(-Body.position.y, -Body.position.x) * Mathf.Rad2Deg;
                    for (int ring = 0; Authorized && ring < (Phase == 2 ? 3 : 2); ring++)
                    {
                        for (int i = 0; i < 10; i++) FireDirection(Quaternion.Euler(0,0,safeAngle + 30 + i * (300f / 9)) * Vector2.right, 3.5f, 3.5f);
                        Released(); MonsterFXActor.Safe(this, fx => fx.RingReleased()); if (ring < (Phase == 2 ? 2 : 1)) yield return Wait(.65f, EnemySkillState.Executing);
                    }
                }
                else if (choice == 1)
                {
                    yield return WarnBeam(1, 60, false);
                    if (Authorized) CreateBeam(1.2f, 60);
                    yield return Wait(1.2f, EnemySkillState.Executing);
                }
                else
                {
                    VisualAction = EnemyVisualAction.Summon;
                    yield return Warn(1, true, 1.2f);
                    if (Authorized) Released();
                    for (int i = 0; Authorized && i < 2 && Summoned < 6; i++)
                    {
                        var child = Spawner.Summon(this, pod, Body.position + Vector2.right * (i == 0 ? -1.2f : 1.2f));
                        if (child != null) { Summoned++; MonsterFXActor.Safe(this, fx => fx.Summoned(child)); }
                    }
                }
                yield return Wait(Phase == 2 ? 1.5f : 1, EnemySkillState.Recovery);
            }
            else
            {
                if (Phase == 1 && turn % 2 == 0) yield return Dash(1, .5f, 7.5f);
                else if (Phase == 1)
                {
                    yield return Warn(1, false, 0); if (Authorized) FireFan(5, 60, 3.8f, 3);
                }
                else if (Phase == 2 && turn % 2 == 0)
                {
                    yield return WarnBeam(1.1f, 0, true);
                    if (Authorized) { CreateBeam(.8f, 0); CreateBeam(.8f, 0, 90); }
                    yield return Wait(.8f, EnemySkillState.Executing);
                }
                else if (Phase == 2)
                {
                    VisualAction = EnemyVisualAction.Bombardment;
                    for (int i = 0; Authorized && i < 3; i++)
                    { Area(Player.GetComponent<Rigidbody2D>().position, 1, .9f, .06f); yield return Wait(.3f, EnemySkillState.Warning); }
                    yield return Wait(.9f, EnemySkillState.Executing);
                }
                else if (turn % 2 == 0)
                {
                    yield return Dash(.8f, .4f, 8); if (Authorized) yield return Dash(.8f, .4f, 8);
                }
                else
                {
                    yield return Warn(.8f, false, 0);
                    for (int i = 0; Authorized && i < 2; i++) { FireFan(8, 120, 3.8f, 3); yield return Wait(.4f, EnemySkillState.Executing); }
                }
                overheatActive = Phase == 3;
                yield return Wait(overheatActive ? 1.8f : 1, EnemySkillState.Recovery);
                overheatActive = false;
            }
            IsRing = false; chase.ReleaseMotion(this);
            if (Authorized) yield return ApplyPhase();
        }
        private IEnumerator ApplyPhase()
        {
            float ratio=(float)Health.CurrentHealth/Health.MaximumHealth;
            int target=archetype==EnemyArchetype.Overseer ? (ratio<=.35f?3:ratio<=.7f?2:1) : ratio<=.5f?2:1;
            while(Authorized && Phase<target)
            {
                Phase++; VisualAction = EnemyVisualAction.PhaseShift; ClearHazards(); CombatPresentation.Emit(this,FeedbackCue.Phase,Body.position);
                yield return Wait(1,EnemySkillState.Recovery);
            }
        }
        private IEnumerator Wait(float seconds, EnemySkillState state)
        {
            State = state; float left = seconds; VisualProgress = 0;
            if (state == EnemySkillState.Cooling) VisualAction = EnemyVisualAction.None;
            if (state == EnemySkillState.Warning) WarningProgress = 0;
            while (IdentityValid && left > 0)
            {
                if (Authorized)
                {
                    if (IsBoss && state == EnemySkillState.Cooling)
                    {
                        float ratio = (float)Health.CurrentHealth / Health.MaximumHealth;
                        int target = archetype == EnemyArchetype.Overseer ? (ratio <= .35f ? 3 : ratio <= .7f ? 2 : 1) : ratio <= .5f ? 2 : 1;
                        if (target > Phase) break;
                    }
                    left -= Time.deltaTime;
                    VisualProgress = Mathf.Clamp01(1 - left / Mathf.Max(.001f, seconds));
                    if (state == EnemySkillState.Warning) WarningProgress = Mathf.Clamp01(1 - left / Mathf.Max(.001f, seconds));
                }
                yield return null;
            }
        }
        private IEnumerator Warn(float seconds, bool circle, float radius)
        {
            if (!Authorized) yield break;
            chase.OverrideMotion(this, Vector2.zero);
            if (!circle) locked = (Player.GetComponent<Rigidbody2D>().position - Body.position).normalized;
            telegraph.enabled = true;
            if (circle)
            {
                telegraph.positionCount = 49;
                Vector2 center = archetype == EnemyArchetype.AcidCarrier || archetype == EnemyArchetype.Bomber ? locked : Body.position;
                for (int i = 0; i < 49; i++) telegraph.SetPosition(i, center + new Vector2(Mathf.Cos(i*Mathf.PI/24),Mathf.Sin(i*Mathf.PI/24))*radius);
            }
            else
            {
                if (warningDashDistance > 0)
                {
                    Vector2 end = chase.LimitPosition(Body.position + locked * warningDashDistance);
                    Vector2 normal = new Vector2(-locked.y, locked.x);
                    var sensor = GetComponentInChildren<EnemyContactDamage>();
                    Vector3 extents = sensor != null ? sensor.GetComponent<Collider2D>().bounds.extents : GetComponent<Collider2D>().bounds.extents;
                    float half = Mathf.Abs(normal.x) * extents.x + Mathf.Abs(normal.y) * extents.y;
                    Vector2 side = normal * half;
                    telegraph.positionCount = 5;
                    telegraph.SetPositions(new[] { (Vector3)(Body.position-side), (Vector3)(end-side), (Vector3)(end+side), (Vector3)(Body.position+side), (Vector3)(Body.position-side) });
                }
                else
                {
                    telegraph.positionCount = 2; telegraph.SetPosition(0, Body.position); telegraph.SetPosition(1, chase.LimitPosition(Body.position + locked * 6));
                }
            }
            CombatPresentation.Emit(this, FeedbackCue.Warning, Body.position);
            yield return Wait(seconds, EnemySkillState.Warning);
            telegraph.enabled = false;
        }
        private IEnumerator Dash(float warningTime, float duration, float speed)
        {
            VisualAction = EnemyVisualAction.Dash;
            warningDashDistance = speed * duration;
            yield return Warn(warningTime, false, 0);
            warningDashDistance = 0;
            if (!Authorized) yield break;
            Released(); State = EnemySkillState.Executing; float left = duration;
            MonsterFXActor.Safe(this, fx => fx.DashStarted());
            while (Authorized && left > 0)
            {
                Vector2 next = chase.LimitPosition(Body.position + locked * speed * Time.fixedDeltaTime);
                Vector2 expected = Body.position + locked * speed * Time.fixedDeltaTime;
                chase.OverrideMotion(this, (next - Body.position) / Time.fixedDeltaTime);
                left -= Time.fixedDeltaTime; VisualProgress = Mathf.Clamp01(1 - left / duration); yield return new WaitForFixedUpdate();
                if ((next - expected).sqrMagnitude > .000001f) break;
            }
            chase.OverrideMotion(this, Vector2.zero);
            MonsterFXActor.Safe(this, fx => fx.DashStopped());
        }
        private IEnumerator WarnBeam(float seconds, float sweep, bool cross)
        {
            VisualAction = EnemyVisualAction.Beam;
            if (!Authorized) yield break;
            chase.OverrideMotion(this, Vector2.zero);
            locked = (Player.GetComponent<Rigidbody2D>().position - Body.position).normalized;
            if (locked == Vector2.zero) locked = Vector2.right;
            var preview = new GameObject("Beam scan warning").AddComponent<EnemyDanger>();
            preview.InitializeBeam(this, locked, seconds, sweep, 0, true);
            hazards.Add(preview);
            if (cross)
            {
                var other = new GameObject("Cross beam warning").AddComponent<EnemyDanger>();
                other.InitializeBeam(this, locked, seconds, 0, 90, true); hazards.Add(other);
            }
            CombatPresentation.Emit(this, FeedbackCue.Warning, Body.position);
            yield return Wait(seconds, EnemySkillState.Warning);
            if (preview != null) preview.Retire();
        }
        private void Released() { State = EnemySkillState.Executing; Releases++; GetComponent<ActorAnimation>()?.ContactAttack(); }
        private void FireFan(int count, float degrees, float speed, float lifetime)
        {
            VisualAction = EnemyVisualAction.Fan;
            for (int i = 0; i < count; i++) FireDirection(Quaternion.Euler(0,0,count == 1 ? 0 : -degrees*.5f + degrees*i/(count-1))*locked, speed, lifetime);
            Released();
        }
        private void FireDirection(Vector2 direction, float speed, float lifetime)
        {
            if (!Authorized || projectile == null) return;
            var shot = Instantiate(projectile, Body.position + direction.normalized * .65f, Quaternion.identity);
            shot.Initialize(this, direction, speed, lifetime); shots.Add(shot); shots.RemoveAll(s => s == null);
            MonsterFXActor.Safe(this, fx => fx.ProjectileReleased(direction));
        }
        private void Area(Vector2 position, float radius, float delay, float duration) => CreateDanger(position, radius, delay, duration, false);
        private void CreateDanger(Vector2 position, float radius, float delay, float duration, bool acid)
        {
            if (!Authorized || (acid && !Spawner.CanAddAcid)) return;
            var danger = new GameObject(acid ? "Acid pool" : "Impact zone").AddComponent<EnemyDanger>();
            danger.Initialize(this, position, radius, delay, duration, acid); hazards.Add(danger);
            Released();
        }
        private void CreateBeam(float seconds, float sweep, float offset = 0)
        {
            var beam = new GameObject("Sweep beam").AddComponent<EnemyDanger>();
            beam.InitializeBeam(this, locked, seconds, sweep, offset); hazards.Add(beam);
            Released();
        }
        private void OnDeath(EnemyHealth source)
        {
            if (deathHandled) return; deathHandled = true;
            if (archetype == EnemyArchetype.SplitShell && Stage != null && Stage.CanReceiveContactDamage(Player, Run, PhaseId))
                for (int i = 0; i < 2; i++) Spawner.Summon(this, drone, Body.position + Vector2.right * (i == 0 ? -.65f : .65f), true);
            Retire();
        }
        private void ClearHazards()
        {
            foreach (var shot in shots) if (shot != null) shot.Retire(); shots.Clear();
            foreach (var danger in hazards) if (danger != null) danger.Retire(); hazards.Clear();
        }
        public void Retire()
        {
            if (State == EnemySkillState.Retired) return;
            StopAllCoroutines(); State = EnemySkillState.Retired; overheatActive = false;
            MonsterFXActor.Safe(this, fx => fx.StopLoops());
            if (telegraph != null) telegraph.enabled = false;
            if (aura != null) aura.enabled = false;
            ClearHazards(); if (chase != null) chase.ReleaseMotion(this);
            if (Player != null) Player.GetComponent<PlayerMovement>()?.SetAreaSlow(this, 0);
            if (Spawner != null && rangedLease) Spawner.ReleaseRanged(this);
        }
        private void OnDisable() => Retire();
        private void OnDestroy()
        {
            Retire(); if (Health != null) Health.Died -= OnDeath;
            if (telegraph != null && telegraph.sharedMaterial != null) Destroy(telegraph.sharedMaterial);
        }
        public float DamageMultiplier => archetype == EnemyArchetype.Bastion && (State == EnemySkillState.Starting || State == EnemySkillState.Cooling || State == EnemySkillState.Moving) ? .5f :
            archetype == EnemyArchetype.Overseer && overheatActive ? 1.2f : 1;
    }
}
