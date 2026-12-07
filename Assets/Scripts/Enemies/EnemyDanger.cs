using UnityEngine;
namespace WeaponLab
{
    public sealed class EnemyDanger : MonoBehaviour
    {
        private EnemySkill source;
        private LineRenderer line;
        private Vector2 center, direction;
        private float radius, delay, duration, elapsed, sweep, offset;
        private bool acid, beam, submitted, retired, warningOnly;
        private Vector2 launch;
        private LineRenderer glob;
        public bool IsAcid => acid && !retired;
        public EnemySkill Source => source;
        public bool IsBeam => beam;
        public bool IsPreview => warningOnly;
        public bool Retired => retired;
        public Vector2 Center => center;
        public float Radius => radius;
        public float WarningProgress => Mathf.Clamp01(elapsed / Mathf.Max(.001f, beam ? duration : delay));
        public bool ActiveArea => !warningOnly && elapsed >= delay;
        public Vector2 VisualGlobPosition => Vector2.Lerp(launch, center, WarningProgress) + Vector2.up * (Mathf.Sin(WarningProgress * Mathf.PI) * .8f);
        public Vector2 VisualGlobDirection => (center - launch + Vector2.up * Mathf.Cos(WarningProgress * Mathf.PI) * .8f * Mathf.PI).normalized;
        public Vector2 BeamStart => beamStart;
        public Vector2 BeamEnd => beamEnd;
        public float BeamOffset => offset;
        public Vector2 LockedBeamDirection => Quaternion.Euler(0, 0, offset) * direction;
        public void SetFXVisuals(bool hasGlob, bool hasBeam)
        {
            if (glob != null && hasGlob) glob.enabled = false;
            if (line != null && beam && !warningOnly && hasBeam) line.enabled = false;
        }
        public void Initialize(EnemySkill owner, Vector2 point, float size, float warning, float seconds, bool isAcid)
        {
            source = owner; center = point; radius = size; delay = warning; duration = seconds; acid = isAcid;
            MakeLine(); if (acid)
            {
                source.Spawner.RegisterAcid(this); launch = source.Body.position;
                glob = new GameObject("Acid glob").AddComponent<LineRenderer>(); glob.transform.SetParent(transform,false);
                glob.material = line.sharedMaterial; glob.useWorldSpace = true; glob.widthMultiplier = .11f; glob.positionCount = 13;
                glob.startColor = glob.endColor = new Color(.55f,1,.1f,1); glob.sortingOrder = 45;
            }
            MonsterFXDanger.Attach(this);
        }
        public void InitializeBeam(EnemySkill owner, Vector2 aim, float seconds, float degrees, float angle, bool preview = false)
        {
            source = owner; direction = aim; duration = seconds; sweep = degrees; offset = angle; beam = true; warningOnly = preview;
            MakeLine();
            MonsterFXDanger.Attach(this);
        }
        private void MakeLine()
        {
            line = gameObject.AddComponent<LineRenderer>(); line.useWorldSpace = true;
            line.material = new Material(Shader.Find("Sprites/Default")); line.widthMultiplier = .055f; line.sortingOrder = 40;
        }
        private void Update()
        {
            if (retired) return;
            if (source == null || !source.IdentityValid) { Retire(); return; }
            if (!source.Authorized || Time.timeScale <= 0) return;
            elapsed += Time.deltaTime;
            Color color = elapsed < delay || warningOnly ? new Color(1,.65f,.15f,.8f) : acid ? new Color(.4f,1,.12f,.8f) : new Color(1,.15f,.2f,.9f);
            line.startColor = line.endColor = color;
            line.enabled = true;
            if (beam) DrawBeam(); else DrawCircle();
            if (glob != null)
            {
                float t = Mathf.Clamp01(elapsed / Mathf.Max(.001f,delay));
                Vector2 point = Vector2.Lerp(launch,center,t) + Vector2.up * (Mathf.Sin(t*Mathf.PI)*.8f);
                glob.enabled = elapsed < delay;
                if(glob.enabled)for(int i=0;i<13;i++)glob.SetPosition(i,point+new Vector2(Mathf.Cos(i*Mathf.PI/6),Mathf.Sin(i*Mathf.PI/6))*.09f);
            }
            if (!warningOnly && elapsed >= delay && (acid || beam || !submitted))
            {
                MonsterFXDanger.Activate(this);
                submitted = true;
                if (TouchesPlayer()) source.Player.TakeDamage(1);
            }
            if (elapsed >= delay + duration) Retire();
        }
        private Vector2 beamStart, beamEnd;
        private void DrawBeam()
        {
            center = source.Body.position;
            float angle = offset + Mathf.Lerp(-sweep*.5f,sweep*.5f,Mathf.Clamp01(elapsed/duration));
            Vector2 aim = Quaternion.Euler(0,0,angle) * direction;
            if (warningOnly && sweep > 0)
            {
                line.widthMultiplier=.055f; line.positionCount=19;
                line.SetPosition(0,center);
                for(int i=0;i<17;i++)
                {
                    Vector2 ray=Quaternion.Euler(0,0,offset-sweep*.5f+sweep*i/16)*direction;
                    line.SetPosition(i+1,center+ray.normalized*BeamDistance(ray));
                }
                line.SetPosition(18,center);return;
            }
            float distance = BeamDistance(aim);
            beamStart = sweep == 0 ? center - aim.normalized * BeamDistance(-aim) : center;
            beamEnd = center + aim.normalized * distance;
            line.positionCount = 2; line.widthMultiplier = warningOnly ? .055f : .35f; line.SetPosition(0, beamStart); line.SetPosition(1, beamEnd);
        }
        private float BeamDistance(Vector2 aim)
        {
            float distance=6;
            foreach(var hit in Physics2D.RaycastAll(center,aim,distance))
                if (!hit.collider.isTrigger && hit.collider.GetComponentInParent<EnemyChase>() == null && hit.collider.GetComponentInParent<PlayerHealth>() == null)
                    distance=Mathf.Min(distance,hit.distance);
            return distance;
        }
        private void DrawCircle()
        {
            line.positionCount = 49;
            for (int i = 0; i < 49; i++) line.SetPosition(i, center + new Vector2(Mathf.Cos(i*Mathf.PI/24),Mathf.Sin(i*Mathf.PI/24))*radius);
        }
        private bool TouchesPlayer()
        {
            var hits = beam ? Physics2D.OverlapCapsuleAll((beamStart+beamEnd)*.5f, new Vector2(Vector2.Distance(beamStart,beamEnd),.35f), CapsuleDirection2D.Horizontal,
                Mathf.Atan2(beamEnd.y-beamStart.y,beamEnd.x-beamStart.x)*Mathf.Rad2Deg) : Physics2D.OverlapCircleAll(center,radius);
            foreach (var hit in hits) if (hit.GetComponentInParent<PlayerHealth>() == source.Player) return true;
            return false;
        }
        public void Retire()
        {
            if (retired) return; retired = true;
            if (line != null) line.enabled = false;
            if (glob != null) glob.enabled = false;
            MonsterFXDanger.Stop(this);
            Destroy(gameObject);
        }
        private void OnDestroy() { if (line != null && line.sharedMaterial != null) Destroy(line.sharedMaterial); }
    }
}
