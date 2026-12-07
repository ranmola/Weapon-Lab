using System;
using System.Collections.Generic;
using UnityEngine;

namespace WeaponLab
{
    public enum FeedbackCue { Click, Shot, Hit, Kill, Hurt, Shield, Gold, Health, Purchase, Warning, Denied, Phase }

    // Scene-local presentation only. Failure here must never interrupt a committed gameplay operation.
    public sealed class CombatPresentation : MonoBehaviour
    {
        [SerializeField] private StageManager stage;
        [SerializeField] private Sprite spark;
        [SerializeField] private AudioClip[] clips;
        [SerializeField] private UnityEngine.UI.Image hudFlash;
        [SerializeField] private UnityEngine.UI.Text shopFeedback;
        private static readonly Dictionary<UnityEngine.SceneManagement.Scene, CombatPresentation> scenes = new Dictionary<UnityEngine.SceneManagement.Scene, CombatPresentation>();
        private readonly List<ActorDeathVisual> deaths=new List<ActorDeathVisual>();
        public int ActiveDeathVisuals => deaths.Count;
        private readonly List<PresentationPulse> pulses = new List<PresentationPulse>();
        private readonly float[] deadlines = new float[12];
        private AudioSource[] voices;
        private string run;
        private float hudUntil;
        private float messageUntil;
        public int[] Counts { get; } = new int[12];
        public int ActiveEffects => pulses.Count;
        public int PlayingVoices
        {
            get { int count = 0; if (voices != null) foreach (var voice in voices) if (voice.isPlaying) count++; return count; }
        }

        private void Awake()
        {
            voices = new AudioSource[8];
            for (int i = 0; i < voices.Length; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
                voices[i].spatialBlend = 0;
                voices[i].volume = .18f;
            }
        }
        private void OnEnable()
        {
            scenes[gameObject.scene] = this;
            if (stage != null) { run = stage.RunId; stage.Changed += StageChanged; }
        }
        private void OnDisable()
        {
            if (stage != null) stage.Changed -= StageChanged;
            scenes.Remove(gameObject.scene);
            Clear();
        }
        private void StageChanged()
        {
            if (run != stage.RunId || stage.State == RunStageState.Preparing || stage.State == RunStageState.Failed || stage.State == RunStageState.Victory)
            {
                ClearFeedback();ClearDeaths(run==stage.RunId&&stage.State==RunStageState.Failed);
            }
            run = stage.RunId;
        }
        public void Clear(){ClearFeedback();ClearDeaths(false);}
        private void ClearDeaths(bool keepPlayer)
        {
            foreach(var death in deaths)if(death!=null&&(!keepPlayer||!death.PlayerDeath)){death.gameObject.SetActive(false);Destroy(death.gameObject);}
            deaths.RemoveAll(d=>d==null||!d.gameObject.activeSelf);
        }
        public static void CreateDeath(ActorAnimation actor,bool player,bool trail=false,bool departure=false)
        {
            if(actor==null||actor.Parts==null)return;
            try
            {
                if(!scenes.TryGetValue(actor.gameObject.scene,out var owner)||owner==null||owner.stage==null||!owner.isActiveAndEnabled)return;
                owner.deaths.RemoveAll(d=>d==null);
                if (owner.deaths.Count >= 32)
                {
                    if (!player) return;
                    var oldest = owner.deaths[0];
                    if (oldest != null) { oldest.gameObject.SetActive(false); Destroy(oldest.gameObject); }
                    owner.deaths.RemoveAt(0);
                }
                var go=new GameObject(trail?"Dash Afterimage":"Actor Death Visual");go.transform.SetParent(owner.transform);
                var visual=go.AddComponent<ActorDeathVisual>();visual.Initialize(actor,owner.stage,player,trail,owner.spark,departure);owner.deaths.Add(visual);
            }
            catch(Exception ex){Debug.LogWarning("Death presentation failed: "+ex.Message,actor);}
        }
        public static void ClearActorVisuals(ActorAnimation actor)
        {
            if (!scenes.TryGetValue(actor.gameObject.scene, out var owner) || owner == null) return;
            foreach (var visual in owner.deaths)
            {
                if (visual == null || visual.SourceId != actor.GetInstanceID() || visual.Departure) continue;
                visual.gameObject.SetActive(false);
                Destroy(visual.gameObject);
            }
            owner.deaths.RemoveAll(visual => visual == null || !visual.gameObject.activeSelf);
        }
        private void ClearFeedback()
        {
            foreach (var pulse in pulses) if (pulse != null) { pulse.gameObject.SetActive(false); Destroy(pulse.gameObject); }
            pulses.Clear();
            if (voices != null) foreach (var voice in voices) if (voice != null) voice.Stop();
            Array.Clear(deadlines, 0, deadlines.Length);
            hudUntil = 0;
            if (hudFlash != null) hudFlash.color = Color.clear;
            if (shopFeedback != null) shopFeedback.text = "";
        }
        private void Update()
        {
            pulses.RemoveAll(p => p == null);
            deaths.RemoveAll(d=>d==null);
            if (hudFlash != null && Time.unscaledTime >= hudUntil) hudFlash.color = Color.clear;
            if (shopFeedback != null && Time.unscaledTime >= messageUntil) shopFeedback.text = "";
            if (voices == null || stage == null) return;
            foreach (var voice in voices)
            {
                // UI sounds remain available while the gameplay clock is paused.
                if (voice.clip != null && voice.clip.name != "Click" && voice.clip.name != "Purchase" && voice.clip.name != "Denied")
                {
                    if (Time.timeScale <= 0) voice.Pause(); else voice.UnPause();
                }
            }
        }
        public static void Emit(Component source, FeedbackCue cue, Vector3 position)
        {
            if (source == null) return;
            try
            {
                if (scenes.TryGetValue(source.gameObject.scene, out var owner) && owner != null && owner.isActiveAndEnabled)
                    owner.Play(source, cue, position);
            }
            catch (Exception exception) { Debug.LogWarning("Presentation observer failed: " + exception.Message, source); }
        }
        public static void BuffPulse(Component source, Color color, Vector3 position, float radius, float duration)
        {
            if (source == null || !scenes.TryGetValue(source.gameObject.scene, out var owner) || owner == null ||
                !owner.isActiveAndEnabled || owner.spark == null || owner.pulses.Count >= 64) return;
            var go = new GameObject("Buff Feedback", typeof(SpriteRenderer));
            go.transform.SetParent(owner.transform);
            go.transform.position = position;
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = owner.spark; renderer.color = color; renderer.sortingOrder = 25;
            var pulse = go.AddComponent<PresentationPulse>();
            float scale = radius * 2 / (owner.spark.bounds.size.y * 2.8f);
            pulse.Initialize(scale, duration);
            owner.pulses.Add(pulse);
        }
        private void Play(Component source, FeedbackCue cue, Vector3 position)
        {
            int index = (int)cue;
            Counts[index]++;
            bool ui = cue == FeedbackCue.Click || cue == FeedbackCue.Purchase || cue == FeedbackCue.Denied;
            float now = ui ? Time.unscaledTime : Time.time;
            if (now >= deadlines[index])
            {
                deadlines[index] = now + (cue == FeedbackCue.Shot ? .09f : .055f);
                if (clips != null && index < clips.Length && clips[index] != null)
                    foreach (var voice in voices)
                        if (!voice.isPlaying) { voice.clip = clips[index]; voice.Play(); break; }
            }
            if (cue == FeedbackCue.Hurt || cue == FeedbackCue.Shield)
            {
                if (hudFlash != null) hudFlash.color = cue == FeedbackCue.Hurt ? new Color(1, .12f, .18f, .2f) : new Color(.2f, .85f, 1, .15f);
                hudUntil = Time.unscaledTime + .16f;
            }
            if (ui)
            {
                if (shopFeedback != null && cue != FeedbackCue.Click)
                {
                    shopFeedback.text = cue == FeedbackCue.Purchase ? "强化已装载" : "当前商品不可购买，请检查资源与等级";
                    shopFeedback.color = cue == FeedbackCue.Purchase ? new Color(.4f, 1, .8f) : new Color(1, .5f, .4f);
                    messageUntil = Time.unscaledTime + 1.4f;
                }
                return;
            }
            source.GetComponent<ActorAnimation>()?.Feedback(cue);
            var actor = source.GetComponent<ActorVisual>();
            if (cue == FeedbackCue.Hit || cue == FeedbackCue.Hurt) actor?.Flash();
            bool replaced = false;
            MonsterFXActor.Safe(source, fx => replaced = fx.ReceiveCue(cue, position));
            if (replaced) return;
            if (pulses.Count >= 64 || spark == null) return;
            Color color = Color.cyan;
            if (cue == FeedbackCue.Kill || cue == FeedbackCue.Warning) color = new Color(1, .35f, .12f);
            if (cue == FeedbackCue.Gold) color = new Color(1, .8f, .18f);
            if (cue == FeedbackCue.Health) color = new Color(.2f, 1, .5f);
            if (cue == FeedbackCue.Phase) color = new Color(1, .2f, .75f);
            var go = new GameObject("Feedback " + cue);
            go.transform.SetParent(transform);
            go.transform.position = position;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = spark; renderer.color = color; renderer.sortingOrder = 25;
            var pulse = go.AddComponent<PresentationPulse>();
            pulse.Initialize(cue == FeedbackCue.Kill || cue == FeedbackCue.Phase ? .7f : .25f, cue == FeedbackCue.Kill ? .32f : .16f);
            pulses.Add(pulse);
        }
    }
}
