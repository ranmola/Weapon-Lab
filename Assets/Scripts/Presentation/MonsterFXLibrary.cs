using System;
using System.Collections.Generic;
using UnityEngine;

namespace WeaponLab
{
    public sealed class MonsterFXLibrary : MonoBehaviour
    {
        [Serializable]
        public sealed class AtlasAsset
        {
            public string id;
            public Texture2D texture;
            public TextAsset metadata;
        }

        [Serializable]
        private sealed class AtlasData
        {
            public string id;
            public int frameCount;
            public float fps;
            public bool loop;
            public float pixelsPerUnit;
            public SliceData[] slices;
        }

        [Serializable]
        private sealed class SliceData
        {
            public string name;
            public float[] rect;
            public float[] pivot;
            public float durationSeconds;
        }

        public sealed class Clip
        {
            public string Id { get; internal set; }
            public Sprite[] Frames { get; internal set; }
            public float[] Ends { get; internal set; }
            public float Duration { get; internal set; }
            public float Fps { get; internal set; }
            public bool Loop { get; internal set; }
            public int FrameAt(float seconds)
            {
                int low = 0, high = Ends.Length - 1;
                while (low < high)
                {
                    int middle = (low + high) / 2;
                    if (seconds < Ends[middle]) high = middle;
                    else low = middle + 1;
                }
                return low;
            }
        }

        public AtlasAsset[] atlases;
        private readonly Dictionary<string, Clip> clips = new Dictionary<string, Clip>(StringComparer.Ordinal);
        // Unity hot reload can restore private scalar fields while rebuilding dictionaries.
        // This flag must share the cache's nonserialized lifetime.
        [NonSerialized] private bool built;
        public int ClipCount { get { EnsureCache(); return clips.Count; } }
        public int CachedSpriteCount
        {
            get { EnsureCache(); int count = 0; foreach (var clip in clips.Values) count += clip.Frames.Length; return count; }
        }
        public int TextureCount
        {
            get { var textures = new HashSet<Texture2D>(); if (atlases != null) foreach (var atlas in atlases) if (atlas != null && atlas.texture != null) textures.Add(atlas.texture); return textures.Count; }
        }
        public Vector2 WorldSize(string id) => TryGet(id, out var clip) ? (Vector2)clip.Frames[0].bounds.size : Vector2.zero;

        private void Awake() => EnsureCache();
        public bool TryGet(string id, out Clip clip)
        {
            EnsureCache();
            clip = null;
            return !string.IsNullOrEmpty(id) && clips.TryGetValue(id, out clip);
        }

        public void EnsureCache()
        {
            if (built) return;
            if (atlases == null || atlases.Length == 0) return;
            built = true;
            foreach (var asset in atlases)
            {
                var created = new List<Sprite>();
                try
                {
                    if (asset == null || asset.texture == null || asset.metadata == null) throw new InvalidOperationException("Missing atlas texture or JSON.");
                    var data = JsonUtility.FromJson<AtlasData>(asset.metadata.text);
                    if (data == null || string.IsNullOrWhiteSpace(data.id) || data.id != asset.id || clips.ContainsKey(data.id)) throw new InvalidOperationException("Missing, mismatched or duplicate clip ID.");
                    if (!FinitePositive(data.fps) || !FinitePositive(data.pixelsPerUnit) || data.slices == null || data.slices.Length == 0 || data.frameCount != data.slices.Length) throw new InvalidOperationException("Invalid atlas timing or frame count.");
                    var ends = new float[data.slices.Length];
                    float duration = 0;
                    for (int i = 0; i < data.slices.Length; i++)
                    {
                        var slice = data.slices[i];
                        if (slice == null || slice.rect == null || slice.rect.Length != 4 || slice.pivot == null || slice.pivot.Length != 2 || !FinitePositive(slice.durationSeconds)) throw new InvalidOperationException("Invalid slice geometry or duration.");
                        var r = slice.rect;
                        if (!FinitePositive(r[2]) || !FinitePositive(r[3]) || r[0] < 0 || r[1] < 0 || r[0] + r[2] > asset.texture.width || r[1] + r[3] > asset.texture.height) throw new InvalidOperationException("Atlas slice exceeds texture bounds.");
                        var sprite = Sprite.Create(asset.texture, new Rect(r[0], r[1], r[2], r[3]), new Vector2(slice.pivot[0], slice.pivot[1]), data.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                        sprite.name = slice.name;
                        created.Add(sprite);
                        duration += slice.durationSeconds;
                        ends[i] = duration;
                    }
                    clips.Add(data.id, new Clip { Id = data.id, Frames = created.ToArray(), Ends = ends, Duration = duration, Fps = data.fps, Loop = data.loop });
                }
                catch (Exception exception)
                {
                    foreach (var sprite in created) if (sprite != null) Destroy(sprite);
                    Debug.LogError("Monster FX atlas rejected: " + (asset != null ? asset.id : "null") + " — " + exception.Message, this);
                }
            }
        }

        private static bool FinitePositive(float value) => !float.IsNaN(value) && !float.IsInfinity(value) && value > 0;
        private void OnDestroy()
        {
            foreach (var clip in clips.Values) foreach (var sprite in clip.Frames) if (sprite != null) Destroy(sprite);
            clips.Clear();
            built = false;
        }
    }
}
