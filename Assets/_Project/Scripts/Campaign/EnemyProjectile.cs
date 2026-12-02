using UnityEngine;
using ExtincionInversa.Enemies;
using ExtincionInversa.Player;
namespace ExtincionInversa.Campaign
{
    public sealed class EnemyProjectile:MonoBehaviour
    {
        static readonly System.Collections.Generic.List<EnemyProjectile> active=new System.Collections.Generic.List<EnemyProjectile>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetProjectiles(){active.Clear();}
        void OnEnable(){if(!active.Contains(this))active.Add(this);}
        void OnDisable(){active.Remove(this);}
        public static bool HasIncomingThreat(PlayerHealth player,float seconds)
        {
            var body=player.GetComponent<CharacterController>();Vector3 center=body?body.bounds.center:player.transform.position;
            foreach(var p in active){
                if(!p||p.IsReflected||!p.source||p.source.IsPurified||p.velocity.sqrMagnitude<.1f)continue;
                float t=Vector3.Dot(center-p.transform.position,p.velocity)/p.velocity.sqrMagnitude;
                if(t<0||t>seconds||Vector3.Distance(p.transform.position+p.velocity*t,center)>(body?body.radius:.4f)+.25f)continue;
                bool covered=false;Vector3 delta=center-p.transform.position;
                foreach(var hit in Physics.RaycastAll(p.transform.position,delta.normalized,delta.magnitude,~0,QueryTriggerInteraction.Ignore))
                    if(!hit.transform.IsChildOf(player.transform)&&!hit.collider.GetComponentInParent<EnemyHealth>()){covered=true;break;}
                if(!covered)return true;
            }
            return false;
        }
        EnemyHealth source;PlayerHealth defender;Vector3 velocity;float damage,expires;
        public bool IsReflected {get;private set;}
        public static EnemyProjectile Launch(EnemyHealth owner,Vector3 origin,Vector3 direction,Color color,float speed,float amount)
        {
            var o=GameObject.CreatePrimitive(PrimitiveType.Sphere);o.name="Proyectil hostil visible";o.transform.position=origin;o.transform.localScale=Vector3.one*.24f;
            var collider=o.GetComponent<Collider>();collider.enabled=false;Destroy(collider);
            o.GetComponent<Renderer>().sharedMaterial=CampaignVfx.Energy;
            var trail=o.AddComponent<TrailRenderer>();trail.sharedMaterial=CampaignVfx.Energy;trail.time=.18f;trail.startWidth=.15f;trail.endWidth=0;trail.minVertexDistance=.04f;
            var p=o.AddComponent<EnemyProjectile>();p.source=owner;p.velocity=direction.normalized*speed;p.damage=amount;p.expires=Time.time+5;p.SetColor(color);return p;
        }
        void SetColor(Color color){
            var block=new MaterialPropertyBlock();block.SetColor("_BaseColor",color*2);block.SetColor("_Color",color*2);GetComponent<Renderer>().SetPropertyBlock(block);
            var trail=GetComponent<TrailRenderer>();trail.startColor=color;trail.endColor=new Color(color.r,color.g,color.b,0);
        }
        void Update()
        {
            if(Time.timeScale<=0)return;
            if(!source||source.IsPurified||Time.time>expires){Destroy(gameObject);return;}
            Vector3 step=velocity*Time.deltaTime;
            var hits=Physics.SphereCastAll(transform.position,.13f,step.normalized,step.magnitude,~0,QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
            foreach(var hit in hits){
                if(!IsReflected&&hit.transform.IsChildOf(source.transform))continue;
                if(IsReflected&&defender&&hit.transform.IsChildOf(defender.transform))continue;
                var player=hit.collider.GetComponentInParent<PlayerHealth>();
                if(player&&!IsReflected){
                    var ai=source.GetComponent<RegionalEnemy>();
                    if(player.TakeCombatDamage(damage,transform.position-velocity.normalized*2,source,ai&&ai.boss)){
                        defender=player;IsReflected=true;expires=Time.time+3;
                        var sourceCollider=source.GetComponent<Collider>();
                        Vector3 target=sourceCollider?sourceCollider.bounds.center:source.transform.position;
                        velocity=(target-hit.point).normalized*Mathf.Max(16,velocity.magnitude*1.15f);
                        transform.position=hit.point+velocity.normalized*.25f;SetColor(new Color(.3f,1,.65f));
                        player.GetComponent<GuardianGuard>()?.Reflected();return;
                    }
                }
                else if(IsReflected){
                    var enemy=hit.collider.GetComponentInParent<EnemyHealth>();
                    if(enemy){
                        var ai=enemy.GetComponent<RegionalEnemy>();if(ai)ai.Interrupt(.65f);
                        enemy.TakeDamage(45+CampaignProgress.Power*5);
                        defender?.GetComponent<GuardianMelee>()?.AddFury(.08f);
                    }
                }
                CampaignVfx.Pulse(hit.point,IsReflected?new Color(.3f,1,.65f):new Color(1,.5f,.2f),.7f,.2f);Destroy(gameObject);return;
            }
            transform.position+=step;
        }
    }
}