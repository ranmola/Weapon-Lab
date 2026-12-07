using UnityEngine;
namespace WeaponLab
{
    public sealed class PresentationPulse : MonoBehaviour
    {
        private SpriteRenderer sprite;
        private float age, lifetime, size;
        private Color color;
        public void Initialize(float diameter, float seconds)
        {
            size = diameter; lifetime = seconds;
            sprite = GetComponent<SpriteRenderer>(); color = sprite.color;
            transform.localScale = Vector3.one * size;
        }
        private void Update()
        {
            if (Time.timeScale <= 0) return;
            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / lifetime);
            transform.localScale = Vector3.one * size * (1 + t * 1.8f);
            sprite.color = new Color(color.r, color.g, color.b, color.a * (1 - t));
            if (t >= 1) Destroy(gameObject);
        }
    }
}
