using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using ExtincionInversa.Enemies;
using ExtincionInversa.Player;

namespace ExtincionInversa.Campaign
{
    [DisallowMultipleComponent,RequireComponent(typeof(EnemyHealth))]
    public sealed class RegionalEnemy : MonoBehaviour
    {
        public int region=1;
        public bool boss,ranged;
        public string DisplayName=>boss?(region==0?"GUARDABOSQUE DE HIERRO":region==1?"KHARU · ESCARABAJO DEL SIROCO":"IGNAR · TITÁN DE OBSIDIANA"):
            machine?(region==0?"EXTRACTOR ACORAZADO":region==1?"DRAGADOR DEL SIROCO":"PERFORADOR DE CENIZA"):
            region==0?(ranged?"CAZADOR DEL SILENCIO":"GUARDAESPINAS"):
            region==1?(ranged?"VIGÍA DEL SIROCO":"DANZANTE DE LAS DUNAS"):(ranged?"HERALDO DE CENIZA":"ROMPEBASALTO");
        public bool IsFurious=>boss&&health&&health.CurrentContamination<health.MaxContamination*.5f;
        public bool IsStunned=>Time.time<stunnedUntil;
        public bool IsPreparing=>pending&&Time.time<windupUntil;
        public bool IsCharging=>Time.time<chargeUntil;
        public float WindupRemaining=>pending?Mathf.Max(0,windupUntil-Time.time):0;
        public bool IsFlanking=>flanking;
        public bool AttackIsCharge=>charge;
        public bool AttackMotionActive=>pending||IsCharging||Time.time<recoverUntil;
        public float AttackMotionProgress=>Mathf.Clamp01((Time.time-attackStarted)/Mathf.Max(.1f,windupLength+.42f));
        public float WindupProgress=>Mathf.Clamp01((Time.time-attackStarted)/Mathf.Max(.1f,windupLength));
        float attackStarted,windupLength,recoverUntil,attackStep;
        public bool NavigationReady=>agent&&agent.enabled&&agent.isOnNavMesh;
        public int AttacksStarted {get;private set;}
        public float DistanceTravelled {get;private set;}
        public Vector3 Home=>home;
        public static readonly List<RegionalEnemy> Active=new List<RegionalEnemy>();
        static float attackWindow,nextGroupCharge;static int reservations;
        EnemyHealth health;EnemyAI original;NavMeshAgent agent;PlayerHealth player;CazadorAttackVisual attack;
        Vector3 home,previous,attackDirection,aimPoint;
        float ready,repathAt,repairAt,chargeUntil,windupUntil,stunnedUntil,alertUntil,nextWander,phase,contactAt;
        bool machine,pending,charge,initialized,flanking;
        float armorOpenUntil;Collider hull;CharacterController playerBody;
        public bool IsMachine=>machine;
        public bool IsArmorOpen=>machine&&(boss||Time.time<armorOpenUntil||(original&&original.IsBlocked));
        public float SafeBodyDistance=>(hull is BoxCollider box?Mathf.Max(Mathf.Abs(box.size.x*transform.lossyScale.x),Mathf.Abs(box.size.z*transform.lossyScale.z))*.5f:hull?Mathf.Max(hull.bounds.extents.x,hull.bounds.extents.z):1.5f)+(playerBody?playerBody.radius:.4f)+.3f;
        public void Stun(float seconds){if(machine&&seconds>=.6f)armorOpenUntil=Mathf.Max(armorOpenUntil,Time.time+seconds);stunnedUntil=Mathf.Max(stunnedUntil,Time.time+(boss?Mathf.Min(seconds,.65f):seconds));if(!boss){pending=false;chargeUntil=0;}}
        public void Interrupt(float seconds){
            pending=false;chargeUntil=0;recoverUntil=Time.time+.35f;ready=Mathf.Max(ready,Time.time+seconds+.25f);Stun(seconds);
        }
        public void Knockback(Vector3 direction,float distance)
        {
            if(!NavigationReady||boss||machine||health&&health.IsPurified)return;
            direction.y=0;agent.Move(direction.normalized*Mathf.Min(distance,1.5f));Stun(.22f);
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset(){Active.Clear();attackWindow=nextGroupCharge=0;reservations=0;}
        void OnEnable(){if(!Active.Contains(this))Active.Add(this);}
        void OnDisable(){Active.Remove(this);if(NavigationReady)agent.isStopped=true;}
        void Start()
        {
            health=GetComponent<EnemyHealth>();original=GetComponent<EnemyAI>();agent=GetComponent<NavMeshAgent>();
            player=Object.FindFirstObjectByType<PlayerHealth>();attack=GetComponentInChildren<CazadorAttackVisual>();
            machine=(!boss||region==0)&&GetComponent<ExcavatorEnemy>();hull=GetComponent<Collider>();playerBody=player?player.GetComponent<CharacterController>():null;if(machine)ranged=false;
            if(original)original.enabled=false;
            var oldMachine=GetComponent<ExcavatorEnemy>();if(oldMachine)oldMachine.enabled=false;
            health.CanBeDamaged=machine&&!boss?(System.Func<bool>)(()=>IsArmorOpen):null;
            if(machine&&agent&&hull){agent.radius=Mathf.Clamp(Mathf.Max(hull.bounds.extents.x,hull.bounds.extents.z)*.85f,.8f,2.2f);}
            home=previous=transform.position;phase=(Mathf.Abs(home.x*1.7f+home.z*.91f)%6.28f);
            ready=Time.time+1.6f+phase*.3f;initialized=true;
            if(agent){agent.speed=boss?2.9f:machine?2.2f:ranged?3.1f:region==1?4.7f:3.7f;agent.stoppingDistance=.3f;agent.acceleration=18;agent.angularSpeed=420;agent.updateRotation=false;agent.autoRepath=true;agent.obstacleAvoidanceType=ObstacleAvoidanceType.HighQualityObstacleAvoidance;agent.avoidancePriority=25+Mathf.Abs(GetInstanceID()%50);}
            health.OnFullyPurified+=Purified;health.OnDamaged+=Damaged;
            ForestSfx.Attach(gameObject);
            if(!GetComponent<RegionalCostume>())gameObject.AddComponent<RegionalCostume>();
            if(!GetComponent<EnemyCombatMotion>())gameObject.AddComponent<EnemyCombatMotion>();
            if(boss&&region>0&&!GetComponent<RegionalCreatureRig>())gameObject.AddComponent<RegionalCreatureRig>();
            RecoverNavigation();
        }
        void OnDestroy(){Active.Remove(this);if(health){health.OnFullyPurified-=Purified;health.OnDamaged-=Damaged;}}
        void Damaged(float value,float maximum){
            alertUntil=Time.time+10;Stun(boss?.07f:.28f);
            if(!boss){pending=false;chargeUntil=0;recoverUntil=Mathf.Max(recoverUntil,Time.time+.32f);ready=Mathf.Max(ready,Time.time+.6f);}
        }
        void Purified()
        {
            pending=false;if(NavigationReady)agent.isStopped=true;
            if(boss){CampaignVfx.Pulse(transform.position,CampaignProgress.Colors[region],10,1.6f);if(player)player.Heal(30);}
        }
        public bool RecoverNavigation()
        {
            if(!agent)return false;
            if(NavigationReady)return true;
            if(Time.time<repairAt)return false;repairAt=Time.time+1;
            var filter=new NavMeshQueryFilter{agentTypeID=agent.agentTypeID,areaMask=agent.areaMask};
            if(!NavMesh.SamplePosition(transform.position,out var hit,8,filter))return false;
            agent.enabled=false;transform.position=hit.position;agent.enabled=true;
            return agent.isOnNavMesh&&agent.Warp(hit.position);
        }
        void Update()
        {
            if(!initialized||Time.timeScale<=0||!player||player.IsDead||health.IsPurified)return;
            DistanceTravelled+=Vector3.Distance(previous,transform.position);previous=transform.position;
            if(!RecoverNavigation())return;
            if(original&&original.IsBlocked){if(pending||IsCharging)Interrupt(.15f);agent.isStopped=true;return;}
            if(IsStunned){agent.isStopped=true;return;}
            Vector3 delta=player.transform.position-transform.position;delta.y=0;float distance=delta.magnitude;
            if(distance<21||boss)alertUntil=Time.time+8;
            if(Time.time<chargeUntil){
                agent.isStopped=true;AdvanceSafely(attackDirection*Time.deltaTime*(boss?13:10));
                if(distance<(boss?3:1.7f)&&Time.time>=contactAt&&ClearStrike()){player.TakeCombatDamage(boss?24:13,transform.position,health,true);contactAt=Time.time+1;}
                return;
            }
            if(pending){
                agent.isStopped=true;
                if(!ranged&&!boss&&!charge&&!machine) {
                    float desired=.6f*Mathf.SmoothStep(0,1,Mathf.Clamp01((WindupProgress-.35f)/.65f));
                    float advance=Mathf.Max(0,desired-attackStep);attackStep=desired;
                    advance=Mathf.Min(advance,Mathf.Max(0,distance-1.45f));
                    if(advance>0) {
                        Vector3 destination=agent.nextPosition+attackDirection*advance;
                        if(NavMesh.Raycast(agent.nextPosition,destination,out var obstruction,agent.areaMask))destination=obstruction.position;
                        agent.Move(destination-agent.nextPosition);
                    }
                }
                if(Time.time>=windupUntil){pending=false;ResolveAttack();recoverUntil=Time.time+(machine?2.4f:.42f);}
                return;
            }
            if(Time.time<recoverUntil){agent.isStopped=true;return;}
            if(Time.time>alertUntil && !boss){Patrol();return;}
            if(distance>45&&!boss){Patrol();return;}
            if(delta.sqrMagnitude>.01f)transform.rotation=machine?Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(delta),75*Time.deltaTime):Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(delta),Time.deltaTime*(ranged?5:8));
            if(Time.time>=repathAt){
                repathAt=Time.time+.25f;Vector3 destination;
                Vector3 side=Vector3.Cross(Vector3.up,delta.normalized)*(Mathf.Sin(phase)>0?1:-1);
                if(machine){flanking=false;destination=player.transform.position-delta.normalized*(SafeBodyDistance+.15f);}
                else if(ranged){float desired=region==1?10:12;destination=player.transform.position-delta.normalized*desired+side*(3+Mathf.Sin(Time.time+phase)*2);}
                else{
                    int closer=0;
                    if(!boss)foreach(var other in Active){
                        if(!other||other==this||other.ranged||other.boss||!other.health||other.health.IsPurified)continue;
                        float otherDistance=Vector3.Distance(other.transform.position,player.transform.position);
                        if(otherDistance<distance-.001f||(Mathf.Abs(otherDistance-distance)<=.001f&&other.GetInstanceID()<GetInstanceID()))closer++;
                    }
                    flanking=!boss&&closer>=2;
                    if(flanking){float a=Time.time*.2f+phase;destination=player.transform.position+new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*6.2f;}
                    else{float flank=distance>5?2.5f:1;destination=player.transform.position+side*flank-delta.normalized*(boss?2.5f:1.1f);}
                }
                foreach(var other in Active)if(other&&other!=this&&(other.transform.position-transform.position).sqrMagnitude<5){Vector3 away=transform.position-other.transform.position;destination+=away.normalized*1.3f;}
                Navigate(destination);
            }
            if(machine&&distance<SafeBodyDistance-.15f){AdvanceSafely(-delta.normalized*Time.deltaTime*1.6f);return;}
            if(Time.time<ready||distance>(boss?24:ranged?22:12))return;
            if(flanking&&!ranged&&!boss)return;
            if(machine&&distance>SafeBodyDistance+1)return;
            if(!machine&&!ranged&&!boss&&distance>3.2f&&(distance<6||Time.time<nextGroupCharge))return;
            if(machine&&Vector3.Angle(transform.forward,delta)>18)return;
            if(!ReserveAttack(boss)){ready=Time.time+.35f+phase*.06f;return;}
            StartAttack(delta,distance);
        }
        void Navigate(Vector3 destination)
        {
            if(!NavigationReady)return;
            if(NavMesh.SamplePosition(destination,out var hit,4,agent.areaMask)){agent.isStopped=false;agent.SetDestination(hit.position);}
        }
        void Patrol()
        {
            if(Time.time<nextWander)return;nextWander=Time.time+2.4f+phase*.25f;
            float angle=Time.time*.29f+phase;Navigate(home+new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*(ranged?4:6));
        }
        static bool ReserveAttack(bool boss)
        {
            if(Time.time>attackWindow){attackWindow=Time.time+.85f;reservations=0;}
            if(!boss&&reservations>=2)return false;reservations++;return true;
        }
        void StartAttack(Vector3 delta,float distance)
        {
            AttacksStarted++;attackStarted=Time.time;attackStep=0;pending=true;attackDirection=delta.normalized;var playerBody=player.GetComponent<CharacterController>();aimPoint=playerBody?playerBody.bounds.center:player.transform.position;
            charge=!machine&&((!ranged&&distance>=(boss?5:6)&&(boss||Time.time>=nextGroupCharge))||(boss&&region==2&&IsFurious));if(charge&&!boss)nextGroupCharge=Time.time+2.6f;
            windupLength=machine?.95f:charge?.8f:ranged?.65f:.5f;windupUntil=Time.time+windupLength;ready=windupUntil+(boss?(IsFurious?1.6f:2.7f):machine?3.8f:ranged?2.7f:1.7f);
            if(attack)attack.TryPlayAttack();
            if(charge)for(int i=1;i<=4;i++)CampaignVfx.Pulse(transform.position+attackDirection*i*2.5f,new Color(1,.36f,.1f),.4f,.8f);
            else CampaignVfx.Pulse(transform.position,new Color(1,.53f,.15f),boss?2.5f:1,.55f);
        }
        void ResolveAttack()
        {
            if(!health||health.IsPurified||!player||player.IsDead)return;
            if(charge){chargeUntil=Time.time+.7f;contactAt=0;return;}
            if(boss&&!machine){
                if(region==1){
                    int count=IsFurious?12:8;for(int i=0;i<count;i++){float a=i*Mathf.PI*2/count;EnemyProjectile.Launch(health,transform.position+Vector3.up*1.5f,new Vector3(Mathf.Sin(a),0,Mathf.Cos(a)),CampaignProgress.Colors[1],11,12);}
                    CampaignVfx.Warning(health,player.transform.position,3,1,19);if(CampaignDirector.Instance)CampaignDirector.Instance.SpawnReinforcement();
                }else{
                    CampaignVfx.Warning(health,player.transform.position,3.5f,.95f,22);
                    if(IsFurious)for(int i=-1;i<=1;i+=2)CampaignVfx.Warning(health,player.transform.position+player.transform.right*i*5,2.8f,1.45f,17);
                }
            }else if(ranged){
                var collider=GetComponent<Collider>();Vector3 origin=collider?collider.bounds.center+Vector3.up*Mathf.Min(.4f,collider.bounds.extents.y*.3f):transform.position+Vector3.up;EnemyProjectile.Launch(health,origin,(aimPoint-origin).normalized,CampaignProgress.Colors[Mathf.Clamp(region,0,2)],region==1?14:11,region==2?14:11);if(region==1&&AttacksStarted%3==0)EnemyProjectile.Launch(health,origin,Quaternion.AngleAxis(9,Vector3.up)*(aimPoint-origin).normalized,CampaignProgress.Colors[1],13,9);ForestSfx.Play("crossbow",origin,.4f,65);
            }else{
                Vector3 delta=player.transform.position-transform.position;delta.y=0;
                if(machine)armorOpenUntil=Mathf.Max(armorOpenUntil,Time.time+2.4f);
                if(delta.magnitude<(machine?SafeBodyDistance+1.1f:2.8f)&&Vector3.Angle(attackDirection,delta)<65&&ClearStrike())player.TakeCombatDamage(boss?24:machine?17:12,transform.position,health,boss);
                CampaignVfx.Pulse(transform.position+attackDirection,CampaignProgress.Colors[Mathf.Clamp(region,0,2)],1.4f,.3f);ForestSfx.Play(machine?"machine_strike":"axe_swing",transform.position,.45f,65);
            }
        }
        void AdvanceSafely(Vector3 movement)
        {
            if(!NavigationReady||movement.sqrMagnitude<.000001f)return;
            if(!hull||!hull.enabled)foreach(var candidate in GetComponents<Collider>())if(candidate.enabled&&!candidate.isTrigger){hull=candidate;break;}
            Vector3 origin=hull&&hull.enabled?hull.bounds.center:transform.position+Vector3.up;
            float distance=movement.magnitude;Vector3 direction=movement/distance;
            foreach(var hit in Physics.SphereCastAll(origin,machine?.7f:.28f,direction,distance+.12f,~0,QueryTriggerInteraction.Ignore)){
                if(hit.transform.IsChildOf(transform)||hit.normal.y>.65f)continue;
                distance=Mathf.Min(distance,Mathf.Max(0,hit.distance-.12f));
            }
            Vector3 destination=agent.nextPosition+direction*distance;
            if(NavMesh.Raycast(agent.nextPosition,destination,out var edge,agent.areaMask))destination=edge.position;
            agent.Move(destination-agent.nextPosition);
        }
        bool ClearStrike()
        {
            Vector3 origin=transform.position+Vector3.up,target=player.transform.position+Vector3.up;
            foreach(var hit in Physics.RaycastAll(origin,(target-origin).normalized,Vector3.Distance(origin,target),~0,QueryTriggerInteraction.Ignore))if(!hit.transform.IsChildOf(transform)&&!hit.transform.IsChildOf(player.transform))return false;
            return true;
        }
    }
}
