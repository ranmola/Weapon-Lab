using UnityEngine;
namespace WeaponLab
{
    [RequireComponent(typeof(Rigidbody2D),typeof(CircleCollider2D))]
    public sealed class EnemyProjectile:MonoBehaviour
    {
        [SerializeField] private float speed=5,lifetime=4;
        [SerializeField] private int damage=1;
        private BossAttack source;
        private EnemySkill skill;
        private PlayerHealth player;
        private StageManager stage;
        private string run,phase;
        private Rigidbody2D body;
        private bool consumed;
        public void Initialize(BossAttack boss,PlayerHealth target,StageManager owner,string runId,string phaseId,Vector2 direction)
        {
            source=boss;player=target;stage=owner;run=runId;phase=phaseId;body=GetComponent<Rigidbody2D>();body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;body.linearVelocity=direction.normalized*speed;Destroy(gameObject,lifetime);
        }
        public void Initialize(EnemySkill owner, Vector2 direction, float velocity, float seconds)
        {
            skill=owner;player=owner.Player;stage=owner.Stage;run=owner.Run;phase=owner.PhaseId;
            body=GetComponent<Rigidbody2D>();body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;body.linearVelocity=direction.normalized*velocity;Destroy(gameObject,seconds);
            MonsterFXProjectile.Attach(this, owner);
        }
        private bool Valid=>(source!=null ? source.Authorized : skill!=null && skill.Authorized)&&stage!=null&&stage.CanReceiveContactDamage(player,run,phase);
        private void Update(){if(!consumed&&!Valid&&Time.timeScale>0)Retire();}
        private void OnTriggerEnter2D(Collider2D other)
        {
            if(consumed||!Valid)return;
            if(other.GetComponentInParent<PlayerHealth>()==player){MonsterFXProjectile.Impact(this);Retire();player.TakeDamage(damage);}
            else if(!other.isTrigger&&other.GetComponentInParent<EnemyChase>()==null){MonsterFXProjectile.Impact(this);Retire();}
        }
        public void Retire(){if(consumed)return;consumed=true;MonsterFXProjectile.Stop(this);GetComponent<Collider2D>().enabled=false;if(body!=null){body.linearVelocity=Vector2.zero;body.simulated=false;}Destroy(gameObject);}
    }
}
