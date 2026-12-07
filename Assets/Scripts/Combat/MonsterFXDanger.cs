using System;
using UnityEngine;

namespace WeaponLab
{
    [DefaultExecutionOrder(720)]
    public sealed class MonsterFXDanger : MonoBehaviour
    {
        private EnemyDanger danger;
        private FXHandle charge, active, glob;
        private bool activated;
        public static void Attach(EnemyDanger source)
        {
            try { if (MonsterFXPlayer.For(source) != null) source.gameObject.AddComponent<MonsterFXDanger>().danger = source; }
            catch (Exception ex) { Debug.LogWarning("Danger FX binding: " + ex.Message, source); }
        }
        public static void Stop(EnemyDanger source)
        {
            try { source.GetComponent<MonsterFXDanger>()?.Clear(); }
            catch (Exception ex) { Debug.LogWarning("Danger FX cancel: " + ex.Message, source); }
        }
        public static void Activate(EnemyDanger source)
        {
            try { source.GetComponent<MonsterFXDanger>()?.Impact(); }
            catch (Exception ex) { Debug.LogWarning("Danger FX release: " + ex.Message, source); }
        }
        private void Impact()
        {
            if (activated || danger == null || danger.IsBeam || !danger.ActiveArea) return;
            activated = true;
            string id = danger.IsAcid ? "acid-splash" : danger.Source.archetype == EnemyArchetype.Breacher ? "breacher-slam" : "bombardment-impact";
            var pool = MonsterFXPlayer.For(this);
            var effect = pool != null ? pool.Play(id, danger.Center, Vector2.right, Vector2.one * danger.Radius * 2, false, null, true, false, danger.Source) : null;
            if (effect != null) effect.SortingOrder = 30;
        }
        private FXHandle Play(string id, Vector2 point, Vector2 direction, Vector2 size, bool loop, int order)
        {
            var pool = MonsterFXPlayer.For(this);
            if (pool == null) return null;
            var handle = pool.Play(id, point, direction, size, loop, null, true, false, this);
            if (handle != null) handle.SortingOrder = order;
            return handle;
        }
        private void LateUpdate()
        {
            try { Tick(); }
            catch (Exception ex) { Debug.LogWarning("Danger FX update: " + ex.Message, this); Clear(); }
        }
        private void Tick()
        {
            if (danger == null || danger.Retired || danger.Source == null || !danger.Source.IdentityValid) { Clear(); return; }
            if (!danger.Source.Authorized || Time.timeScale <= 0) return;
            if (danger.IsBeam)
            {
                bool hive = danger.Source.archetype == EnemyArchetype.Hive;
                if (danger.IsPreview)
                {
                    // Orthogonal preview objects describe one cross charge, not two overlapping core flashes.
                    if (!hive && Mathf.Abs(danger.BeamOffset) > .01f) return;
                    var actor = danger.Source.GetComponent<ActorAnimation>();
                    float unit = actor.source.transform.TransformVector(Vector3.up * actor.source.sprite.bounds.size.y).magnitude;
                    Vector2 lens = danger.Source.Body.position + Vector2.up * unit * .12f + danger.LockedBeamDirection * unit * .12f;
                    if (charge == null || !charge.Active) charge = Play(hive ? "hive-laser-charge" : "overseer-laser-charge", danger.Source.Body.position,
                        danger.LockedBeamDirection, new Vector2(unit * .28f, unit * .15f), true, 47);
                    charge?.SetPose(lens, danger.LockedBeamDirection);
                    charge?.Sample01(danger.WarningProgress);
                }
                else
                {
                    Vector2 delta = danger.BeamEnd - danger.BeamStart;
                    if (delta.sqrMagnitude < .0001f) return;
                    if (active == null || !active.Active) active = Play(hive ? "hive-laser-active" : "overseer-laser-active",
                        (danger.BeamStart + danger.BeamEnd) * .5f, delta.normalized, new Vector2(delta.magnitude, .7f), true, 42);
                    active?.SetPose((danger.BeamStart + danger.BeamEnd) * .5f, delta.normalized, new Vector2(delta.magnitude, .7f));
                    danger.SetFXVisuals(false, active != null && active.Active);
                }
            }
            else if (danger.IsAcid && !danger.ActiveArea)
            {
                if (glob == null || !glob.Active)
                {
                    var natural = MonsterFXPlayer.For(this).library.WorldSize("acid-glob");
                    var actor = danger.Source.GetComponent<ActorAnimation>();
                    float unit = actor.source.transform.TransformVector(Vector3.up * actor.source.sprite.bounds.size.y).magnitude;
                    glob = Play("acid-glob", danger.VisualGlobPosition, danger.VisualGlobDirection, natural * unit * MonsterFXReference.Scale(danger.Source.archetype, "acid-glob"), true, 48);
                }
                glob?.SetPose(danger.VisualGlobPosition, danger.VisualGlobDirection);
                danger.SetFXVisuals(glob != null && glob.Active, false);
            }
            else if (danger.ActiveArea)
            {
                glob?.Stop(); glob = null;
                Vector2 footprint = Vector2.one * danger.Radius * 2;
                Impact();
                if (danger.IsAcid)
                {
                    if (active == null || !active.Active) active = Play("acid-pool", danger.Center, Vector2.right, footprint, true, 15);
                    active?.SetPose(danger.Center, Vector2.right, footprint);
                }
            }
        }
        private void Clear() { charge?.Stop(); active?.Stop(); glob?.Stop(); charge = active = glob = null; }
        private void OnDisable() => Clear();
    }
}
