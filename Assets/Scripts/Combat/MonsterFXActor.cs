using System;
using System.Collections.Generic;
using UnityEngine;

namespace WeaponLab
{
    // Presentation only. All entry points isolate failures from committed combat operations.
    [DefaultExecutionOrder(710)]
    public sealed class MonsterFXActor : MonoBehaviour
    {
        private EnemySkill skill;
        private ActorAnimation actor;
        private FXHandle stateFX, auraFX, steamFX, secondVentFX, treadFX;
        private int worldDusts;
        private readonly List<Action> pending = new List<Action>();
        private bool born, dead, dashing;
        private float nextDust;
        private string stateClip;
        private int hitFrame = -1;
        private Vector2 hitPoint;
        public void HitAt(Vector2 point) { hitFrame = Time.frameCount; hitPoint = point; }
        public int MuzzleSamples { get; private set; }
        public float LastMuzzleDot { get; private set; }
        public Vector2 LastMuzzlePosition { get; private set; }
        private Vector2 Position => skill != null && skill.Body != null ? skill.Body.position : (Vector2)transform.position;
        private float Size => actor != null && actor.source != null ? actor.source.transform.TransformVector(Vector3.up * actor.source.sprite.bounds.size.y).magnitude : 1;
        private Vector2 Foot => Position + Vector2.down * Size * .38f;
        public static void Safe(Component source, Action<MonsterFXActor> action)
        {
            if (source == null) return;
            try { var fx = source.GetComponent<MonsterFXActor>(); if (fx != null && fx.isActiveAndEnabled) action(fx); }
            catch (Exception ex) { Debug.LogWarning("Monster presentation: " + ex.Message, source); }
        }
        private void Awake() { skill = GetComponent<EnemySkill>(); actor = GetComponent<ActorAnimation>(); }
        private FXHandle Play(string id, Vector2 point, Vector2 direction, Vector2? size = null, bool loop = false, bool important = false, bool detached = false, int order = 44)
        {
            var player = MonsterFXPlayer.For(this);
            if (player == null) return null;
            if (size.HasValue && id != "magnetic-field" && id != "amber-pulse")
            {
                var natural = player.library.WorldSize(id);
                if (natural.x > 0 && natural.y > 0)
                    size = id == "breacher-thruster" ? natural * (Size * .85f / natural.x) : natural * Size * (id == "exposed-core-steam" && skill.archetype == EnemyArchetype.Breacher ? .065f : MonsterFXReference.Scale(skill.archetype, id));
            }
            var handle = player.Play(id, point, direction, size, loop, null, important, detached, this);
            if (handle != null) handle.SortingOrder = order;
            return handle;
        }
        private FXHandle BodyClip(string id, bool detached = false, float scale = 1) =>
            Play(id, Position + (id == "mechanical-death" || id == "drone-birth" || id == "hive-pod-land" ? Vector2.down * Size * .167f : Vector2.zero), Vector2.right, Vector2.one * Size * scale, false, false, detached);
        public void Registered()
        {
            if (born) return;
            born = true;
            if (skill.archetype == EnemyArchetype.Drone) BodyClip("drone-birth");
            if (skill.archetype == EnemyArchetype.Pod) BodyClip("hive-pod-land");
        }
        public bool ReceiveCue(FeedbackCue cue, Vector3 point)
        {
            if (!born || skill == null) return false;
            if (cue == FeedbackCue.Hit)
                return Play("visor-hit", hitFrame == Time.frameCount ? hitPoint : Position, (skill.Player != null ? (Vector2)skill.Player.transform.position - Position : Vector2.right).normalized, Vector2.one * Size * .65f) != null;
            if (cue == FeedbackCue.Kill && !dead)
            {
                dead = true;
                StopLoops();
                if (skill.archetype == EnemyArchetype.SplitShell) BodyClip("shell-release", true, 1.4f);
                if (skill.archetype == EnemyArchetype.AcidCarrier) BodyClip("acid-splash", true, .8f);
                return BodyClip("mechanical-death", true, 1.5f) != null;
            }
            if (cue == FeedbackCue.Phase)
            {
                StopLoops();
                if (skill.archetype == EnemyArchetype.Breacher) return BodyClip("breacher-overheat", false, .7f) != null;
                return BodyClip("phase-shift", false, 1.5f) != null;
            }
            // Existing geometric warning remains the authoritative fallback, no generic star over it.
            return cue == FeedbackCue.Warning && MonsterFXPlayer.For(this) != null;
        }
        public void Contact(Vector2 point)
        {
            if (dead || skill == null || !skill.IdentityValid) return;
            string id = skill.archetype == EnemyArchetype.Cutter ? "saw-swipe" : "armor-impact";
            Play(id, point, (point - Position).normalized, Vector2.one * Size * (id == "saw-swipe" ? 1.1f : .65f));
        }
        public void DashStarted() { dashing = true; nextDust = 0; worldDusts = 0; }
        public void DashStopped()
        {
            if (!dashing) return;
            dashing = false;
            treadFX?.Stop(); treadFX = null;
            stateFX?.Stop(); stateFX = null; stateClip = null;
            Play("heavy-brake", Foot + skill.AimDirection * Size * .15f, Vector2.right, new Vector2(Size * .7f, Size * .24f), false, false, false, 12);
            Play("heavy-brake", Foot - skill.AimDirection * Size * .1f, Vector2.right, new Vector2(Size * .6f, Size * .2f), false, false, false, 12);
        }
        public void Escaped()
        {
            BodyClip("courier-recall", true, 1.4f);
            if (actor != null) CombatPresentation.CreateDeath(actor, false, false, true);
        }
        public void Hatched() => BodyClip("pod-hatch", true, 1.2f);
        public void Summoned(EnemyHealth child)
        {
            if (child != null)
            {
                var visual = child.GetComponent<ActorAnimation>();
                float unit = visual.source.transform.TransformVector(Vector3.up * visual.source.sprite.bounds.size.y).magnitude;
                Play("summon-confirm", child.GetComponent<Rigidbody2D>().position - Vector2.up * unit * .3f, Vector2.right, new Vector2(unit * .9f, unit * .3f), false, false, false, 14);
            }
        }
        public void Exploded() => Play("amber-pulse", Position, Vector2.right, Vector2.one * 2.5f, false, true, true, 30);
        public void RingReleased() => BodyClip("hive-ring-ignition", false, 1.05f);
        // Defer until ActorAnimation has applied the current frame's flip, joint aim and recoil.
        public void ProjectileReleased(Vector2 direction)
        {
            // A fan is one weapon release, with independent flight carriers for every real projectile.
            if (pending.Count == 0) pending.Add(() => Muzzle(direction));
        }
        private void Muzzle(Vector2 shotDirection)
        {
            if (dead || skill == null || !skill.IdentityValid) return;
            if (skill.archetype == EnemyArchetype.Hive) return; // Radial petals have their own ring ignition.
            if (skill.archetype == EnemyArchetype.Overseer && actor.Parts != null)
            {
                for (int i = 0; i < actor.Parts.Length && i < actor.articulatedRoles.Length; i++)
                {
                    if (actor.articulatedRoles[i] != ActorPartRole.Barrel) continue;
                    Vector2 axis = actor.WorldPartForward(i);
                    Vector2 mouth = (Vector2)actor.Parts[i].bounds.center + axis * actor.Parts[i].bounds.extents.magnitude * .55f;
                    Play("overseer-muzzle", mouth, axis, Vector2.one * Size * .3f, false, true);
                    LastMuzzleDot = Vector2.Dot(axis, skill.AimDirection); LastMuzzlePosition = mouth; MuzzleSamples++;
                }
                return;
            }
            Vector2 point = Position, forward = skill.AimDirection;
            if (actor != null && actor.Parts != null && actor.articulatedRoles != null)
            {
                int best = -1; float score = float.NegativeInfinity;
                for (int i = 0; i < actor.Parts.Length && i < actor.articulatedRoles.Length; i++)
                    if (actor.articulatedRoles[i] == ActorPartRole.Barrel)
                    {
                        float dot = Vector2.Dot(actor.WorldPartForward(i), skill.AimDirection);
                        if (dot > score) { score = dot; best = i; }
                    }
                if (best >= 0)
                {
                    var renderer = actor.Parts[best]; forward = actor.WorldPartForward(best);
                    var bounds = renderer.bounds;
                    point = (Vector2)bounds.center + forward * (Mathf.Abs(forward.x) * bounds.extents.x + Mathf.Abs(forward.y) * bounds.extents.y) * .85f;
                }
            }
            LastMuzzleDot = Vector2.Dot(forward, skill.AimDirection); LastMuzzlePosition = point; MuzzleSamples++;
            string id = skill.archetype == EnemyArchetype.Interdictor || skill.archetype == EnemyArchetype.Overseer ? "overseer-muzzle" : "coral-muzzle";
            Play(id, point, forward, new Vector2(Size * .65f, Size * .35f), false, true);
        }
        private void LateUpdate()
        {
            try { Tick(); }
            catch (Exception ex) { Debug.LogWarning("Monster FX update: " + ex.Message, this); StopLoops(); }
        }
        private void Tick()
        {
            if (!born || dead || skill == null || !skill.IdentityValid) { StopLoops(); pending.Clear(); return; }
            if (Time.timeScale <= 0 || !skill.Authorized) return;
            foreach (var action in pending) action(); pending.Clear();
            bool charging = skill.State == EnemySkillState.Warning;
            bool ignition = skill.archetype == EnemyArchetype.Breacher && charging && skill.VisualAction == EnemyVisualAction.Dash && skill.WarningProgress > .65f;
            string clip = (dashing || ignition) && skill.archetype == EnemyArchetype.Breacher ? "breacher-thruster" :
                skill.archetype == EnemyArchetype.Courier && skill.Body.linearVelocity.sqrMagnitude > .1f ? "courier-speed" :
                charging && skill.archetype == EnemyArchetype.Bastion ? "prism-charge" :
                charging && skill.archetype == EnemyArchetype.Engineer ? "weld-sparks" : null;
            if (clip != stateClip || (clip != null && (stateFX == null || !stateFX.Active)))
            {
                stateFX?.Stop(); stateClip = clip;
                stateFX = clip != null ? Play(clip, Position, Vector2.right,
                    StateSize(clip), true, clip == "prism-charge", false) : null;
            }
            if (stateFX != null)
            {
                Vector2 dir = skill.archetype == EnemyArchetype.Courier ? skill.Body.linearVelocity.normalized : skill.AimDirection;
                Vector2 point = clip == "breacher-thruster" ? Position - dir * Size * .47f + Vector2.up * Size * .10f :
                    clip == "courier-speed" ? Foot - dir * Size * .20f :
                    clip == "weld-sparks" ? PartPoint(ActorPartRole.Arm, .3f, -.12f) : PartPoint(ActorPartRole.Barrel, .15f, .08f);
                stateFX.SetPose(point, clip == "breacher-thruster" ? dir : Vector2.right);
                if (clip == "prism-charge") stateFX.Sample01(skill.WarningProgress);
            }
            if (skill.archetype == EnemyArchetype.Interdictor)
            {
                if (auraFX == null || !auraFX.Active) auraFX = Play("magnetic-field", Position, Vector2.right, Vector2.one * 4.4f, true, true, false, 16);
                auraFX?.SetPose(Position, Vector2.right);
            }
            bool breacherVents = skill.archetype == EnemyArchetype.Breacher && (dashing || ignition);
            bool steam = breacherVents || skill.OverheatActive || skill.archetype == EnemyArchetype.Sentry && skill.State == EnemySkillState.Recovery;
            if (steam)
            {
                Vector2 vent = skill.archetype == EnemyArchetype.Sentry ? PartPoint(ActorPartRole.Barrel, .17f, .2f) : PartPoint(ActorPartRole.Pack, -.12f, .4f);
                if (steamFX == null || !steamFX.Active) steamFX = Play("exposed-core-steam", vent, Vector2.up, new Vector2(Size * .3f, Size * .13f), true);
                steamFX?.SetPose(vent, Vector2.up);
                if (breacherVents)
                {
                    Vector2 other = Position + new Vector2(.126f, .474f) * Size;
                    int packs = 0;
                    for (int i = 0; i < actor.Parts.Length && i < actor.articulatedRoles.Length; i++)
                        if (actor.articulatedRoles[i] == ActorPartRole.Pack && packs++ == 1) other = actor.Parts[i].bounds.center;
                    if (secondVentFX == null || !secondVentFX.Active) secondVentFX = Play("exposed-core-steam", other, Vector2.up, new Vector2(Size * .24f, Size * .104f), true);
                    secondVentFX?.SetPose(other, Vector2.up);
                }
            }
            else { steamFX?.Stop(); steamFX = null; secondVentFX?.Stop(); secondVentFX = null; }
            if (dashing)
            {
                if (treadFX == null || !treadFX.Active) treadFX = Play("heavy-trail", Foot, Vector2.right, new Vector2(Size * .98f, Size * .326f), true);
                treadFX?.SetPose(Foot - skill.AimDirection * Size * .24f, Vector2.right);
            }
            if (dashing && worldDusts < 3 && Time.time >= nextDust)
            {
                worldDusts++;
                nextDust = Time.time + .17f;
                // World dust is detached from moving body, but remains owned by this phase.
                Play("heavy-trail", Foot - skill.AimDirection * Size * .24f, Vector2.right, new Vector2(Size * .8f, Size * .27f), false, false, false, 12);
            }
        }
        public void StopLoops()
        {
            stateFX?.Stop(); auraFX?.Stop(); steamFX?.Stop(); secondVentFX?.Stop(); treadFX?.Stop(); treadFX = null; secondVentFX = null;
            stateFX = auraFX = steamFX = null; stateClip = null; dashing = false;
        }
        private Vector2 StateSize(string clip)
        {
            switch (clip)
            {
                case "breacher-thruster": return new Vector2(Size * .85f, Size * .43f);
                case "courier-speed": return new Vector2(Size * .7f, Size * .23f);
                case "weld-sparks": return new Vector2(Size * .34f, Size * .20f);
                default: return new Vector2(Size * .35f, Size * .22f);
            }
        }
        private Vector2 PartPoint(ActorPartRole role, float fallbackX, float fallbackY)
        {
            if (actor != null && actor.Parts != null)
                for (int i = 0; i < actor.Parts.Length; i++)
                {
                    int part = role == ActorPartRole.Arm ? actor.Parts.Length - 1 - i : i;
                    if (part < actor.articulatedRoles.Length && actor.articulatedRoles[part] == role)
                        return role == ActorPartRole.Arm ? actor.Parts[part].bounds.center - Vector3.up * actor.Parts[part].bounds.extents.y * .75f : actor.Parts[part].bounds.center;
                }
            return Position + new Vector2(fallbackX * (actor.source.flipX ? -1 : 1), fallbackY) * Size;
        }
        private void OnDisable() { StopLoops(); pending.Clear(); }
    }
}
