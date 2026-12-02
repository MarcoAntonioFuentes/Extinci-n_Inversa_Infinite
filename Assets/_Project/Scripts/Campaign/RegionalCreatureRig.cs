using UnityEngine;
using UnityEngine.AI;
using ExtincionInversa.Enemies;
using ExtincionInversa.Visuals;

namespace ExtincionInversa.Campaign
{
    public sealed class RegionalCreatureRig:MonoBehaviour
    {
        public string CreatureIdentity {get;private set;}
        Transform rig,body,head;readonly Transform[] limbs=new Transform[6];
        RegionalEnemy enemy;EnemyHealth health;NavMeshAgent agent;
        float phase,purifiedAt=-1;Vector3 previous,restScale;
        void Start()
        {
            enemy=GetComponent<RegionalEnemy>();health=GetComponent<EnemyHealth>();agent=GetComponent<NavMeshAgent>();
            if(!enemy||!enemy.boss||enemy.region<1){enabled=false;return;}
            transform.localScale=Vector3.one;
            if(agent){agent.baseOffset=0;agent.radius=1.3f;agent.height=enemy.region==1?3.3f:6.5f;if(NavMesh.SamplePosition(transform.position,out var ground,8,agent.areaMask))agent.Warp(ground.position);}
            foreach(var renderer in GetComponentsInChildren<Renderer>())renderer.enabled=false;
            foreach(var motion in GetComponentsInChildren<CazadorWalk>())motion.enabled=false;
            foreach(var motion in GetComponentsInChildren<ExcavadoraMovimientoVisual>())motion.enabled=false;
            rig=BattleArt.Group(transform,"Criatura de la región");
            var stone=BattleArt.Material(enemy.region==1?new Color(.45f,.3f,.12f):new Color(.085f,.1f,.16f),.42f,.47f);
            var gold=BattleArt.Material(enemy.region==1?new Color(.73f,.57f,.27f):new Color(.3f,.32f,.4f),.74f,.6f);
            var dark=BattleArt.Material(new Color(.055f,.075f,.085f),.2f,.25f);
            var glow=BattleArt.Material(enemy.region==1?new Color(.025f,.55f,1):new Color(1,.11f,.015f),0,.5f,true);
            if(enemy.region==1){CreatureIdentity="Kharu";BuildScarab(stone,gold,dark,glow);}else{CreatureIdentity="Ignar";BuildTitan(stone,gold,dark,glow);}
            if(enemy.region==2)foreach(var surface in rig.GetComponentsInChildren<MeshFilter>()){var renderer=surface.GetComponent<Renderer>();if(renderer&&renderer.sharedMaterial==stone&&surface.sharedMesh&&surface.sharedMesh.name=="Cube")surface.sharedMesh=BattleArt.SculptedStone;}
            restScale=Vector3.one*(enemy.region==1?1.4f:1.2f);rig.localScale=restScale;previous=transform.position;
            foreach(var collider in GetComponents<Collider>())collider.enabled=false;
            var hit=gameObject.AddComponent<CapsuleCollider>();hit.radius=1.35f;hit.height=enemy.region==1?3.3f:6.5f;hit.center=Vector3.up*hit.height*.5f;
            health.OnFullyPurified+=Purified;
        }
        void BuildScarab(Material shell,Material gold,Material dark,Material glow)
        {
            body=BattleArt.Group(rig,"Caparazón");
            BattleArt.Part(body,"Vientre",PrimitiveType.Sphere,new Vector3(0,1.32f,0),new Vector3(2.6f,1.45f,3.5f),dark);
            for(int side=-1;side<=1;side+=2){
                var plate=BattleArt.Part(body,"Élitro labrado",PrimitiveType.Sphere,new Vector3(side*.61f,1.77f,-.1f),new Vector3(1.5f,1,3.2f),shell);plate.localRotation=Quaternion.Euler(0,0,side*-12);
                for(int j=0;j<5;j++)BattleArt.Part(body,"Inscripción turquesa",PrimitiveType.Cube,new Vector3(side*(.6f+j*.06f),2.23f-j*.04f,-1.1f+j*.48f),new Vector3(.07f,.06f,.31f),glow);
            }
            head=BattleArt.Group(body,"Cabeza del escarabajo");head.localPosition=new Vector3(0,1.35f,1.65f);
            BattleArt.Part(head,"Máscara",PrimitiveType.Sphere,Vector3.zero,new Vector3(1.6f,1,1.2f),gold);
            for(int side=-1;side<=1;side+=2){
                BattleArt.Part(head,"Ojo de agua",PrimitiveType.Sphere,new Vector3(side*.46f,.1f,.48f),new Vector3(.3f,.23f,.13f),glow);
                BattleArt.Limb(head,"Mandíbula",new Vector3(side*.55f,-.16f,.35f),new Vector3(side*.96f,-.28f,1.1f),.13f,gold);
                BattleArt.Limb(head,"Garra curva",new Vector3(side*.96f,-.28f,1.1f),new Vector3(side*.35f,-.2f,1.48f),.09f,gold);
            }
            for(int i=0;i<6;i++){
                int side=i<3?-1:1;float z=(i%3-1)*1.1f;var pivot=BattleArt.Group(rig,"Pata articulada "+i);pivot.localPosition=new Vector3(side*1.05f,1.2f,z);limbs[i]=pivot;
                Vector3 knee=new Vector3(side*1.25f,-.12f,-.15f),toe=new Vector3(side*1.8f,-1.13f,.25f);
                BattleArt.Limb(pivot,"Fémur blindado",Vector3.zero,knee,.18f,shell);BattleArt.Part(pivot,"Articulación",PrimitiveType.Sphere,knee,Vector3.one*.43f,gold);BattleArt.Limb(pivot,"Tibia",knee,toe,.11f,gold);
            }
        }
        void BuildTitan(Material stone,Material metal,Material dark,Material glow)
        {
            body=BattleArt.Group(rig,"Titán");
            var chest=BattleArt.Part(body,"Torso de obsidiana",PrimitiveType.Cube,new Vector3(0,3.05f,0),new Vector3(2.5f,1.9f,1.25f),stone);chest.localRotation=Quaternion.Euler(0,0,4);
            BattleArt.Part(body,"Cintura",PrimitiveType.Sphere,new Vector3(0,2.05f,0),new Vector3(1.6f,.95f,1.1f),dark);
            BattleArt.Part(body,"Corazón ígneo",PrimitiveType.Sphere,new Vector3(0,3.15f,.7f),new Vector3(.58f,.78f,.22f),glow);
            for(int i=-2;i<=2;i++)BattleArt.Limb(body,"Fisura de fuego",new Vector3(i*.18f,2.5f,.66f),new Vector3(i*.4f,3.7f,.67f),.025f,glow);
            head=BattleArt.Group(body,"Cabeza del titán");head.localPosition=Vector3.up*4.22f;
            BattleArt.Part(head,"Máscara pétrea",PrimitiveType.Cube,Vector3.zero,new Vector3(.92f,.95f,.83f),stone);
            BattleArt.Part(head,"Mirada de magma",PrimitiveType.Cube,new Vector3(0,.09f,.44f),new Vector3(.68f,.1f,.08f),glow);
            for(int side=-1;side<=1;side+=2){
                BattleArt.Limb(head,"Cuerno",new Vector3(side*.3f,.35f,0),new Vector3(side*.61f,1.15f,-.14f),.11f,stone);
                var arm=BattleArt.Group(body,"Brazo del titán");arm.localPosition=new Vector3(side*1.47f,3.55f,0);limbs[side<0?0:1]=arm;
                BattleArt.Part(arm,"Hombrera",PrimitiveType.Cube,Vector3.zero,new Vector3(.9f,.8f,1),stone).localRotation=Quaternion.Euler(0,20,side*24);
                BattleArt.Limb(arm,"Brazo",Vector3.zero,new Vector3(side*.18f,-.9f,0),.32f,dark);
                BattleArt.Part(arm,"Puño de guerra",PrimitiveType.Cube,new Vector3(side*.2f,-1.45f,.1f),new Vector3(.75f,.95f,.85f),stone);
                BattleArt.Part(arm,"Sello del puño",PrimitiveType.Sphere,new Vector3(side*.2f,-1.4f,.55f),new Vector3(.33f,.4f,.07f),glow);
                var leg=BattleArt.Group(rig,"Pierna del titán");leg.localPosition=new Vector3(side*.64f,1.86f,0);limbs[side<0?2:3]=leg;
                BattleArt.Part(leg,"Muslo",PrimitiveType.Cube,new Vector3(0,-.43f,0),new Vector3(.77f,.95f,.77f),stone);
                BattleArt.Part(leg,"Rodilla",PrimitiveType.Sphere,new Vector3(0,-.98f,.1f),Vector3.one*.66f,metal);
                BattleArt.Part(leg,"Espinilla",PrimitiveType.Cube,new Vector3(0,-1.37f,0),new Vector3(.62f,.75f,.65f),stone);
                BattleArt.Part(leg,"Pie",PrimitiveType.Cube,new Vector3(0,-1.73f,.26f),new Vector3(.8f,.28f,1.15f),stone);
            }
        }
        void Purified(){purifiedAt=Time.time;foreach(var collider in GetComponents<Collider>())collider.enabled=false;}
        void LateUpdate()
        {
            if(!rig||Time.deltaTime<=0)return;
            float measured=Vector3.Distance(transform.position,previous)/Time.deltaTime;previous=transform.position;
            float speed=Mathf.Min(15,Mathf.Max(measured,agent&&agent.enabled&&agent.isOnNavMesh?agent.velocity.magnitude:0));phase+=Time.deltaTime*(1+speed*1.6f);
            body.localPosition=Vector3.up*Mathf.Sin(phase*2)*(.025f+speed*.01f);
            if(enemy.region==1){for(int i=0;i<6;i++)if(limbs[i])limbs[i].localRotation=Quaternion.Euler(Mathf.Sin(phase+i*Mathf.PI)*10,Mathf.Sin(phase+i*2.1f)*12,Mathf.Sin(phase+i*Mathf.PI)*Mathf.Min(14,speed*4));head.localRotation=Quaternion.Euler(Mathf.Sin(Time.time*1.4f)*5,0,0);}
            else{
                float anticipation=Mathf.SmoothStep(0,1,Mathf.Clamp01(enemy.WindupProgress/.7f));
                float contact=Mathf.SmoothStep(0,1,Mathf.Clamp01((enemy.WindupProgress-.7f)/.3f));
                float recover=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((enemy.AttackMotionProgress-.7f)/.3f));
                for(int i=0;i<4;i++)if(limbs[i]){
                    float walk=Mathf.Sin(phase+i*Mathf.PI)*Mathf.Min(i<2?22:28,speed*7);
                    float swing=enemy.AttackMotionActive&&i<2?Mathf.Lerp(-110,30,contact)*anticipation*recover:walk;
                    limbs[i].localRotation=Quaternion.Euler(swing,0,i<2&&enemy.AttackMotionActive?(i==0?-12:12)*anticipation*recover:0);
                }
                body.localRotation=Quaternion.Euler(enemy.AttackMotionActive?Mathf.Lerp(-8,16,contact)*anticipation*recover:0,Mathf.Sin(phase)*3,0);
            }
            if(purifiedAt>=0)rig.localScale=restScale*Mathf.Max(0,1-(Time.time-purifiedAt)/1.75f);
        }
        void OnDestroy(){if(health)health.OnFullyPurified-=Purified;}
    }
}
