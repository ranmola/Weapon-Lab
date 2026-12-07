using System.Collections.Generic;
using UnityEngine;
namespace WeaponLab
{
    public enum BossMove { Dash, Ring, Alternating }
    public enum BossMoveState { Cooling, Warning, Dashing, Recovery }
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(EnemyChase),typeof(EnemyHealth))]
    public sealed class BossAttack : MonoBehaviour
    {
        [SerializeField] private BossMove pattern;
        [SerializeField] private EnemyProjectile projectile;
        [SerializeField] private LineRenderer warning;
        [SerializeField] private float warningSeconds=.8f, dashSpeed=8, dashSeconds=.55f, recoverySeconds=1, cooldown=4, secondCooldown=3.2f;
        [SerializeField] private int ringCount=12, secondRingCount=16;
        private EnemyChase chase;
        private EnemyHealth health;
        private Rigidbody2D body;
        private PlayerHealth player;
        private StageManager stage;
        private string run,phase;
        private float timer;
        private Vector2 direction;
        private bool bound,retired,ring,nextRing;
        private readonly List<EnemyProjectile> shots=new List<EnemyProjectile>();
        public event System.Action RingFired;
        public bool IsRingMove => ring;
        public BossMoveState State {get;private set;}
        public bool SecondPhase {get;private set;}
        public int LastRingCount {get;private set;}
        public bool Authorized => bound&&!retired&&isActiveAndEnabled&&health!=null&&!health.IsDead&&stage!=null&&stage.CanReceiveContactDamage(player,run,phase);
        private void Awake(){chase=GetComponent<EnemyChase>();health=GetComponent<EnemyHealth>();body=GetComponent<Rigidbody2D>();if(warning!=null)warning.enabled=false;}
        public void Initialize(PlayerHealth target,StageManager owner,string runId,string phaseId)
        {
            if(bound)throw new System.InvalidOperationException("Boss attack already initialized");
            player=target;stage=owner;run=runId;phase=phaseId;bound=true;timer=cooldown;
        }
        private void Update()
        {
            if(!bound||retired || GetComponent<EnemySkill>() != null)return;
            if(health.IsDead||stage==null||stage.State!=RunStageState.Combat||stage.RunId!=run||stage.PhaseId!=phase){Retire();return;}
            if(State==BossMoveState.Cooling) ApplySecondPhase();
            if(warning!=null&&warning.enabled)DrawWarning();
        }
        private void FixedUpdate()
        {
            if(!Authorized || GetComponent<EnemySkill>() != null)return;
            timer-=Time.fixedDeltaTime;
            switch(State)
            {
                case BossMoveState.Cooling:
                    if(timer<=0){ring=pattern==BossMove.Ring||(pattern==BossMove.Alternating&&nextRing);direction=(player.GetComponent<Rigidbody2D>().position-body.position).normalized;if(direction==Vector2.zero)direction=Vector2.right;chase.OverrideMotion(this,Vector2.zero);State=BossMoveState.Warning;timer=warningSeconds;warning.enabled=true;DrawWarning();CombatPresentation.Emit(this,FeedbackCue.Warning,body.position);}break;
                case BossMoveState.Warning:
                    if(timer>0)break;
                    warning.enabled=false;
                    if(ring){FireRing();FinishMove();}else{State=BossMoveState.Dashing;timer=dashSeconds;}break;
                case BossMoveState.Dashing:
                    float dt=Mathf.Min(Time.fixedDeltaTime,Mathf.Max(0,timer+Time.fixedDeltaTime));
                    Vector2 wanted=body.position+direction*dashSpeed*dt;
                    Vector2 limited=chase.LimitPosition(wanted);
                    chase.OverrideMotion(this,(limited-body.position)/Time.fixedDeltaTime);
                    if(timer<=0||(limited-wanted).sqrMagnitude>.000001f){State=BossMoveState.Recovery;timer=recoverySeconds;}break;
                case BossMoveState.Recovery:
                    chase.OverrideMotion(this,Vector2.zero);if(timer<=0)FinishMove();break;
            }
        }
        private void FinishMove()
        {
            ApplySecondPhase();
            nextRing=!ring;State=BossMoveState.Cooling;timer=SecondPhase?secondCooldown:cooldown;chase.ReleaseMotion(this);
        }
        private void ApplySecondPhase()
        {
            if (SecondPhase || pattern != BossMove.Alternating || health.CurrentHealth > health.MaximumHealth * .5f) return;
            SecondPhase = true;
            CombatPresentation.Emit(this, FeedbackCue.Phase, body.position);
            timer = Mathf.Min(timer, secondCooldown);
            GetComponent<SpriteRenderer>().color = new Color(1, .25f, .65f);
        }
        private void FireRing()
        {
            LastRingCount=SecondPhase?secondRingCount:ringCount;
            for(int i=0;i<LastRingCount;i++)
            {
                Vector2 d=Quaternion.Euler(0,0,360f*i/LastRingCount)*Vector2.right;
                var shot=Instantiate(projectile,body.position+d*1.1f,Quaternion.identity);
                shot.Initialize(this,player,stage,run,phase,d);shots.Add(shot);
            }
            shots.RemoveAll(x=>x==null);
            ShopNotifications.Publish(RingFired,this);
        }
        private void DrawWarning()
        {
            if(ring){warning.positionCount=33;for(int i=0;i<33;i++){float a=i*Mathf.PI*2/32;warning.SetPosition(i,(Vector3)(body.position+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*1.8f)+Vector3.back*.1f);}}
            else
            {
                Vector2 end=chase.LimitPosition(body.position+direction*dashSpeed*dashSeconds);
                Vector2 normal=new Vector2(-direction.y,direction.x);
                var half=GetComponent<BoxCollider2D>().bounds.extents;
                float width=Mathf.Abs(normal.x)*half.x+Mathf.Abs(normal.y)*half.y;
                Vector2 side=normal*width;
                warning.positionCount=8;
                warning.SetPositions(new[]{(Vector3)(body.position-side),(Vector3)(end-side),(Vector3)(end+side),(Vector3)(body.position+side),(Vector3)(body.position-side),(Vector3)(end-direction*.6f-side*.7f),(Vector3)end,(Vector3)(end-direction*.6f+side*.7f)});
            }
        }
        public void Retire()
        {
            retired=true;if(warning!=null)warning.enabled=false;if(chase!=null)chase.ReleaseMotion(this);
            foreach(var shot in shots)if(shot!=null)shot.Retire();shots.Clear();
        }
        private void OnDisable()=>Retire();
        private void OnDestroy()=>Retire();
    }
}
