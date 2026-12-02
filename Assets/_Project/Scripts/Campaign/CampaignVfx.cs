using UnityEngine;
using ExtincionInversa.Enemies;
using ExtincionInversa.Player;

namespace ExtincionInversa.Campaign
{
    public sealed class CampaignVfx : MonoBehaviour
    {
        public static Material Energy;
        LineRenderer ring;
        float duration,expires,radius;
        Vector3 center;
        bool harmful,resolved;
        EnemyHealth owner;
        float damage;
        Color color;
        public static void CancelHostile(){foreach(var effect in Object.FindObjectsByType<CampaignVfx>(FindObjectsSortMode.None))if(effect.harmful)Object.Destroy(effect.gameObject);}
        public static void Pulse(Vector3 point,Color color,float size=3,float seconds=.7f)
        {
            var v=new GameObject("Onda de energía").AddComponent<CampaignVfx>();v.Setup(point,color,size,seconds,false,null,0);
        }
        public static void Warning(EnemyHealth source,Vector3 point,float radius,float delay,float amount)
        {
            var v=new GameObject("Ataque anunciado").AddComponent<CampaignVfx>();v.Setup(point,new Color(1,.22f,.13f),radius,delay,true,source,amount);
        }
        void Setup(Vector3 p,Color c,float r,float seconds,bool hazard,EnemyHealth source,float amount)
        {
            center=Ground(p);radius=r;duration=Mathf.Max(.1f,seconds);expires=Time.time+duration;harmful=hazard;owner=source;damage=amount;color=c;
            ring=gameObject.AddComponent<LineRenderer>();ring.useWorldSpace=true;ring.loop=true;ring.positionCount=65;
            ring.sharedMaterial=Energy;ring.startColor=ring.endColor=c;ring.widthMultiplier=.07f;ring.numCapVertices=3;
            ring.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        public static Vector3 Ground(Vector3 p)
        {
            var hits=Physics.RaycastAll(p+Vector3.up*8,Vector3.down,50,~0,QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
            foreach(var hit in hits) {
                if(hit.normal.y<.45f||hit.collider.GetComponentInParent<CharacterController>()||hit.collider.GetComponentInParent<EnemyHealth>()||hit.collider.GetComponentInParent<UnityEngine.AI.NavMeshAgent>())continue;
                p.y=hit.point.y+.075f;return p;
            }
            p.y=.075f;
            return p;
        }
        void Update()
        {
            if(Time.timeScale<=0)return;
            if(harmful && (!owner || owner.IsPurified)) {Destroy(gameObject);return;}
            float t=1-Mathf.Clamp01((expires-Time.time)/duration);
            float r=radius*(harmful?1:.25f+t*.75f);
            ring.widthMultiplier=harmful?.06f+t*.12f:(1-t)*.12f;
            Color c=color;c.a=harmful?.6f+.4f*Mathf.Sin(t*40):1-t;ring.startColor=ring.endColor=c;
            for(int i=0;i<65;i++) {float a=i*Mathf.PI*2/64;ring.SetPosition(i,center+new Vector3(Mathf.Cos(a)*r,.025f,Mathf.Sin(a)*r));}
            if(Time.time<expires)return;
            if(harmful&&!resolved) {
                resolved=true;var player=Object.FindFirstObjectByType<PlayerHealth>();
                if(player && Vector3.Distance(player.transform.position,center)<radius+1)player.TakeDamage(damage);
                Pulse(center,new Color(1,.53f,.2f),radius,.35f);ForestSfx.Play("machine_strike",center,.5f,80);
            }
            Destroy(gameObject);
        }
    }
}
