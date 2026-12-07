using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WeaponLab
{
    public sealed class FXHandle
    {
        private readonly MonsterFXPlayer player;
        internal readonly int Slot;
        internal readonly ulong Version;
        public string ClipId { get; }
        internal FXHandle(MonsterFXPlayer owner, int slot, ulong version, string clip) { player = owner; Slot = slot; Version = version; ClipId = clip; }
        public bool Active => player != null && player.IsActive(this);
        public int FrameIndex => Active ? player.GetFrame(this) : -1;
        public int SortingOrder { get => Active ? player.GetOrder(this) : 0; set { if (Active) player.SetOrder(this, value); } }
        public void Stop() { if (Active) player.Stop(this); }
        public void Sample01(float progress) { if (Active) player.Sample(this, progress); }
        public void SetPose(Vector3 position, Vector2 direction, Vector2? worldSize = null) { if (Active) player.Pose(this, position, direction, worldSize); }
    }

    public sealed class MonsterFXPlayer : MonoBehaviour
    {
        public MonsterFXLibrary library;
        public StageManager stage;
        [Range(1, 180)] public int budget = 180;
        [field: NonSerialized] public int ActiveCount { get; private set; }
        [field: NonSerialized] public int PeakActive { get; private set; }
        [field: NonSerialized] public int PlayRequests { get; private set; }
        [field: NonSerialized] public int Started { get; private set; }
        [field: NonSerialized] public int Dropped { get; private set; }
        [field: NonSerialized] public int Evicted { get; private set; }
        public int AllocatedCarriers => carriers.Count;
        public readonly Dictionary<string, int> PlayCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        private static readonly Dictionary<Scene, MonsterFXPlayer> scenes = new Dictionary<Scene, MonsterFXPlayer>();
        private readonly List<Carrier> carriers = new List<Carrier>();
        [NonSerialized] private Component requestedOwner;
        [NonSerialized] private ulong sequence;

        private sealed class Carrier
        {
            internal SpriteRenderer renderer;
            internal MonsterFXLibrary.Clip clip;
            internal Component owner;
            internal Transform follow;
            internal Vector3 followOffset;
            internal Vector2? size;
            internal string run, phase;
            internal float elapsed;
            internal ulong version;
            internal bool active, loop, manual, important, detached;
            internal int frame;
            internal int actorOrder, actorLayer;
        }

        public static MonsterFXPlayer For(Component source)
        {
            if (source == null) return null;
            if (!scenes.TryGetValue(source.gameObject.scene, out var player) || player == null || !player.isActiveAndEnabled) return null;
            player.requestedOwner = source;
            return player;
        }
        private void OnEnable() => scenes[gameObject.scene] = this;
        private void Awake()
        {
            if (library == null) library = GetComponent<MonsterFXLibrary>();
            if (stage == null) foreach (var root in gameObject.scene.GetRootGameObjects()) { stage = root.GetComponentInChildren<StageManager>(true); if (stage != null) break; }
        }
        public FXHandle Play(string id, Vector3 position, Vector2 direction, Vector2? worldSize = null, bool loop = false, Transform follow = null, bool important = false, bool deathCarrier = false, Component owner = null)
        {
            PlayRequests++;
            owner = owner != null ? owner : requestedOwner;
            requestedOwner = null;
            if (!isActiveAndEnabled || library == null || stage == null || !library.TryGet(id, out var clip) || !ValidStage(stage.RunId, stage.PhaseId, deathCarrier)) { Dropped++; return null; }
            int limit = Mathf.Clamp(budget, 1, 180);
            int slot = carriers.FindIndex(c => !c.active);
            if (ActiveCount >= limit)
            {
                slot = -1;
                if (important)
                {
                    ulong oldest = ulong.MaxValue;
                    for (int i = 0; i < carriers.Count; i++) if (carriers[i].active && !carriers[i].important && carriers[i].version < oldest) { slot = i; oldest = carriers[i].version; }
                }
                if (slot < 0) { Dropped++; return null; }
                Recycle(carriers[slot]); Evicted++;
            }
            if (slot < 0)
            {
                var node = new GameObject("Pooled monster FX", typeof(SpriteRenderer)); node.transform.SetParent(transform, false);
                var renderer = node.GetComponent<SpriteRenderer>(); renderer.sortingOrder = 25;
                carriers.Add(new Carrier { renderer = renderer }); slot = carriers.Count - 1;
            }
            var carrier = carriers[slot];
            carrier.active = true; carrier.version = ++sequence; carrier.clip = clip; carrier.owner = owner;
            carrier.follow = follow; carrier.followOffset = follow != null ? position - follow.position : Vector3.zero;
            carrier.size = worldSize; carrier.run = stage.RunId; carrier.phase = stage.PhaseId;
            carrier.elapsed = 0; carrier.frame = 0; carrier.manual = false;
            carrier.loop = loop; carrier.important = important; carrier.detached = deathCarrier;
            carrier.renderer.enabled = true; carrier.renderer.color = Color.white; carrier.renderer.sortingOrder = 25; carrier.renderer.sortingLayerID = 0;
            var actor = owner != null ? owner.GetComponent<ActorAnimation>() : null;
            if (actor == null && owner != null)
            {
                var danger = owner.GetComponent<EnemyDanger>();
                if (danger != null && danger.Source != null) actor = danger.Source.GetComponent<ActorAnimation>();
                var projectile = owner.GetComponent<MonsterFXProjectile>();
                if (projectile != null && projectile.Source != null) actor = projectile.Source.GetComponent<ActorAnimation>();
            }
            carrier.actorOrder = actor != null && actor.source != null ? actor.source.sortingOrder : 5;
            carrier.actorLayer = actor != null && actor.source != null ? actor.source.sortingLayerID : 0;
            carrier.renderer.sortingLayerID = carrier.actorLayer;
            carrier.renderer.sortingOrder = carrier.actorOrder + RelativeOrder(id);
            carrier.renderer.transform.position = position;
            carrier.renderer.transform.rotation = Rotation(direction);
            ApplyFrame(carrier, 0);
            ActiveCount++; PeakActive = Mathf.Max(PeakActive, ActiveCount); Started++;
            if (!PlayCounts.ContainsKey(id)) PlayCounts[id] = 0;
            PlayCounts[id]++;
            return new FXHandle(this, slot, carrier.version, id);
        }

        private bool ValidStage(string run, string phase, bool detached) => stage != null && stage.isActiveAndEnabled && stage.HasControl && stage.RunId == run &&
            (detached ? stage.State == RunStageState.Combat || stage.State == RunStageState.Loot : stage.State == RunStageState.Combat && stage.PhaseId == phase);
        private void Update()
        {
            foreach (var carrier in carriers)
            {
                if (!carrier.active) continue;
                if (!ValidStage(carrier.run, carrier.phase, carrier.detached) || (!carrier.detached && (carrier.owner == null || !carrier.owner.gameObject.activeInHierarchy || (carrier.owner is Behaviour behaviour && !behaviour.isActiveAndEnabled)))) { Recycle(carrier); continue; }
                if (Time.timeScale <= 0) continue;
                if (carrier.follow != null) carrier.renderer.transform.position = carrier.follow.position + carrier.followOffset;
                if (carrier.manual) continue;
                carrier.elapsed += Time.deltaTime;
                if (carrier.elapsed >= carrier.clip.Duration)
                {
                    if (!carrier.loop) { Recycle(carrier); continue; }
                    carrier.elapsed %= carrier.clip.Duration;
                }
                ApplyFrame(carrier, carrier.clip.FrameAt(carrier.elapsed));
            }
        }
        internal bool IsActive(FXHandle handle) => handle.Slot >= 0 && handle.Slot < carriers.Count && carriers[handle.Slot].active && carriers[handle.Slot].renderer != null && carriers[handle.Slot].version == handle.Version;
        internal int GetFrame(FXHandle handle) => carriers[handle.Slot].frame;
        internal int GetOrder(FXHandle handle) => carriers[handle.Slot].renderer.sortingOrder;
        internal void SetOrder(FXHandle handle, int order)
        {
            var carrier = carriers[handle.Slot];
            carrier.renderer.sortingOrder = carrier.actorOrder + RelativeOrder(carrier.clip.Id);
        }
        private static int RelativeOrder(string id)
        {
            switch (id)
            {
                case "acid-pool": case "acid-splash": case "magnetic-field":
                case "heavy-trail": case "heavy-brake": case "courier-speed":
                case "summon-confirm": case "hive-pod-land": case "drone-birth":
                case "mechanical-death": case "breacher-slam": case "bombardment-impact": case "amber-pulse": return -10;
                case "breacher-thruster": case "shell-release": case "courier-recall":
                case "phase-shift": case "breacher-overheat": case "exposed-core-steam": return -4;
                default: return 8;
            }
        }
        internal void Stop(FXHandle handle) => Recycle(carriers[handle.Slot]);
        internal void Sample(FXHandle handle, float progress)
        {
            if (float.IsNaN(progress) || float.IsInfinity(progress)) return;
            var carrier = carriers[handle.Slot]; carrier.manual = true;
            carrier.elapsed = Mathf.Clamp01(progress) * carrier.clip.Duration;
            ApplyFrame(carrier, carrier.clip.FrameAt(carrier.elapsed));
        }
        internal void Pose(FXHandle handle, Vector3 position, Vector2 direction, Vector2? size)
        {
            var carrier = carriers[handle.Slot]; carrier.renderer.transform.position = position;
            carrier.renderer.transform.rotation = Rotation(direction);
            if (carrier.follow != null) carrier.followOffset = position - carrier.follow.position;
            if (size.HasValue) carrier.size = size;
            ApplyScale(carrier);
        }
        private static Quaternion Rotation(Vector2 direction) => direction.sqrMagnitude > .000001f ? Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg) : Quaternion.identity;
        private static void ApplyFrame(Carrier carrier, int frame)
        {
            carrier.frame = frame; carrier.renderer.sprite = carrier.clip.Frames[frame]; ApplyScale(carrier);
        }
        private static void ApplyScale(Carrier carrier)
        {
            if (!carrier.size.HasValue) { carrier.renderer.transform.localScale = Vector3.one; return; }
            var size = carrier.size.Value; var native = carrier.renderer.sprite.bounds.size;
            carrier.renderer.transform.localScale = new Vector3(Mathf.Max(0, size.x) / native.x, Mathf.Max(0, size.y) / native.y, 1);
        }
        private void Recycle(Carrier carrier)
        {
            if (!carrier.active) return;
            carrier.active = false;
            if (carrier.renderer != null) { carrier.renderer.enabled = false; carrier.renderer.sprite = null; }
            carrier.clip = null; carrier.owner = null; carrier.follow = null; carrier.size = null; ActiveCount--;
        }
        public void StopAll()
        {
            foreach (var carrier in carriers) Recycle(carrier);
            requestedOwner = null;
        }
        private void OnDisable() { StopAll(); if (scenes.TryGetValue(gameObject.scene, out var player) && player == this) scenes.Remove(gameObject.scene); }
        private void OnDestroy() => StopAll();
    }
}
