using System.Collections.Generic;
using UnityEngine;
using ExtincionInversa.Enemies;

namespace ExtincionInversa.Campaign
{
    public sealed class ReturningThorn : MonoBehaviour
    {
        GuardianMelee owner;
        Vector3 direction;
        float distance,age;
        bool occluded,blocked;
        readonly HashSet<EnemyHealth> outward=new HashSet<EnemyHealth>();
        readonly HashSet<EnemyHealth> inward=new HashSet<EnemyHealth>();
        Transform spear;
        public bool IsReturning {get;private set;}
        public int HitEvents {get;private set;}
        public static ReturningThorn Launch(GuardianMelee source,Vector3 origin,Vector3 aim)
        {
            var root=new GameObject("Lanza del Renacer — ida y regreso");
            root.transform.position=origin;
            var flight=root.AddComponent<ReturningThorn>();flight.owner=source;
            flight.direction=aim.sqrMagnitude>.001f?aim.normalized:source.transform.forward;
            flight.Build();return flight;
        }
        void Build()
        {
            spear=BattleArt.Group(transform,"Lanza ancestral");
            var wood=BattleArt.Material(new Color(.16f,.09f,.045f),.1f,.35f);
            var metal=BattleArt.Material(new Color(.42f,.3f,.12f),.65f,.55f);
            var energy=BattleArt.Material(new Color(.16f,1,.65f),.15f,.6f,true);
            BattleArt.Limb(spear,"Asta",new Vector3(0,0,-.7f),new Vector3(0,0,.45f),.035f,wood);
            var blade=BattleArt.Part(spear,"Punta de jade",PrimitiveType.Cube,new Vector3(0,0,.6f),new Vector3(.15f,.055f,.38f),metal);
            blade.localRotation=Quaternion.Euler(0,0,45);
            BattleArt.Part(spear,"Nucleo vital",PrimitiveType.Sphere,new Vector3(0,0,.42f),new Vector3(.11f,.11f,.18f),energy);
            for(int i=0;i<6;i++) {
                float a=i*Mathf.PI/3;
                var leaf=BattleArt.Part(spear,"Espina helicoidal",PrimitiveType.Cube,
                    new Vector3(Mathf.Cos(a)*.07f,Mathf.Sin(a)*.07f,-.35f+i*.12f),new Vector3(.035f,.14f,.18f),metal);
                leaf.localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg);
            }
            var trail=gameObject.AddComponent<TrailRenderer>();trail.sharedMaterial=CampaignVfx.Energy;
            trail.time=.22f;trail.startWidth=.12f;trail.endWidth=0;trail.minVertexDistance=.05f;
            trail.startColor=new Color(.25f,1,.65f,.8f);trail.endColor=new Color(.15f,.7f,.45f,0);
        }
        public void Recall(){IsReturning=true;}
        void Update()
        {
            if(Time.timeScale<=0)return;
            if(!owner||!owner.CanControlThorn){Destroy(gameObject);return;}
            age+=Time.deltaTime;
            if(age>5){owner.ThornCaught(this);Destroy(gameObject);return;}
            Vector3 target=owner.ThornAnchor;
            if(IsReturning) {
                Vector3 delta=target-transform.position;
                if(delta.magnitude<.65f){owner.ThornCaught(this);Destroy(gameObject);return;}
                direction=delta.normalized;
            }
            float speed=IsReturning?23:18;
            float length=Mathf.Min(speed*Time.deltaTime,IsReturning?Vector3.Distance(target,transform.position):speed*Time.deltaTime);
            bool returningAtStart=IsReturning;
            var hits=Physics.SphereCastAll(transform.position,.2f,direction,length,~0,QueryTriggerInteraction.Collide);
            System.Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
            foreach(var hit in hits) {
                if(hit.transform.IsChildOf(owner.transform))continue;
                var enemy=hit.collider.GetComponentInParent<EnemyHealth>();
                if(enemy) {
                    var pass=returningAtStart?inward:outward;
                    if(!enemy.IsPurified&&!occluded&&pass.Add(enemy)) {
                        float before=enemy.CurrentContamination;
                        enemy.TakeDamage(owner.ThornDamage*(returningAtStart?.65f:1));
                        float dealt=before-enemy.CurrentContamination;
                        if(dealt>0) {
                            HitEvents++;owner.ThornHit(enemy,dealt);
                            var ai=enemy.GetComponent<RegionalEnemy>();if(ai)ai.Knockback(direction,.25f);
                        }
                    }
                    continue;
                }
                if(hit.collider.isTrigger)continue;
                if(!returningAtStart) {
                    transform.position+=direction*Mathf.Max(0,hit.distance-.04f);
                    Recall();
                    if(!blocked){blocked=true;owner.ThornBlocked();}
                    CampaignVfx.Pulse(transform.position,new Color(.4f,.9f,.6f),.5f,.2f);
                    return;
                }
                // Returning through cover is cosmetic; it cannot damage targets beyond that cover.
                occluded=true;
            }
            transform.position+=direction*length;distance+=length;
            transform.rotation=Quaternion.LookRotation(direction);
            spear.localRotation=Quaternion.Euler(0,0,age*620);
            if(!IsReturning&&distance>=15)Recall();
        }
        void OnDestroy(){if(owner)owner.ThornRemoved(this);}
    }
}