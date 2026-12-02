using System.Collections.Generic;
using UnityEngine;
using ExtincionInversa.Enemies;
using ExtincionInversa.Visuals;

namespace ExtincionInversa.Campaign
{
    [DefaultExecutionOrder(550),DisallowMultipleComponent]
    public sealed class EnemyCombatMotion:MonoBehaviour
    {
        public bool HasArticulatedBody {get;private set;}
        public float LocomotionPhase=>Mathf.Repeat(phase,Mathf.PI*2);
        public int AttackPoseFrames {get;private set;}
        public int ReactionFrames {get;private set;}
        RegionalEnemy enemy;EnemyHealth health;Transform visual;
        Transform costume,grip;Vector3 costumePosition;Quaternion costumeRotation,gripRotation;
        Transform[] joints,upper;Quaternion[] rest,upperRotations;Vector3[] upperPositions;
        Vector3 visualPosition,previous;Quaternion visualRotation;
        float phase,speed,hitUntil,purifiedAt=-1,seed;bool ready;
        readonly string[] names={"LLeg","RLeg","LShin","RShin","LArm","RArm","LForearm","RForearm","Head"};
        void Start()
        {
            enemy=GetComponent<RegionalEnemy>();health=GetComponent<EnemyHealth>();
            if(!enemy||enemy.boss&&enemy.region>0){enabled=false;return;}
            var walk=GetComponentInChildren<CazadorWalk>();
            if(!walk){enabled=false;return;}
            visual=walk.transform;walk.enabled=false;
            var attack=visual.GetComponent<CazadorAttackVisual>();if(attack)attack.enabled=false;
            var presence=visual.GetComponent<CharacterMotionPresence>();if(presence)presence.enabled=false;
            joints=new Transform[names.Length];rest=new Quaternion[names.Length];
            var children=visual.GetComponentsInChildren<Transform>(true);
            for(int i=0;i<names.Length;i++){
                foreach(var child in children)if(child.name==names[i]){joints[i]=child;break;}
                rest[i]=joints[i]?joints[i].localRotation:Quaternion.identity;
            }
            foreach(var child in children)if(child.name=="AttackWeaponGrip"){grip=child;gripRotation=child.localRotation;break;}
            costume=transform.Find("Vestidura regional");if(costume){costumePosition=costume.localPosition;costumeRotation=costume.localRotation;}
            HasArticulatedBody=joints[0]&&joints[1]&&joints[2]&&joints[3]&&joints[4]&&joints[5];
            if(!HasArticulatedBody){walk.enabled=true;if(attack)attack.enabled=true;if(presence)presence.enabled=true;enabled=false;return;}
            var list=new List<Transform>();
            foreach(Transform child in visual)if(child.name!="LLeg"&&child.name!="RLeg"&&child.name!="Pelvis")list.Add(child);
            upper=list.ToArray();upperPositions=new Vector3[upper.Length];upperRotations=new Quaternion[upper.Length];
            for(int i=0;i<upper.Length;i++){upperPositions[i]=upper[i].localPosition;upperRotations[i]=upper[i].localRotation;}
            visualPosition=visual.localPosition;visualRotation=visual.localRotation;previous=transform.position;
            seed=Mathf.Abs(GetInstanceID()%100)*.1f;
            health.OnDamaged+=Hit;health.OnFullyPurified+=Purified;ready=true;
        }
        void Hit(float value,float maximum){hitUntil=Time.time+.36f;}
        void Purified(){purifiedAt=Time.time;}
        void Pose(int index,Vector3 angles){if(joints[index])joints[index].localRotation=rest[index]*Quaternion.Euler(angles);}
        void Blend(int index,Vector3 angles,float weight){
            if(joints[index])joints[index].localRotation=Quaternion.Slerp(joints[index].localRotation,rest[index]*Quaternion.Euler(angles),weight);
        }
        static float Smooth(float value){return Mathf.SmoothStep(0,1,Mathf.Clamp01(value));}
        void LateUpdate()
        {
            if(!ready||!visual||Time.deltaTime<=0)return;
            float dt=Time.deltaTime;
            Vector3 delta=transform.position-previous;previous=transform.position;delta.y=0;
            float measured=delta.magnitude/dt;if(measured>22)measured=0;
            speed=Mathf.Lerp(speed,measured,1-Mathf.Exp(-10*dt));float weight=Mathf.Clamp01(speed/3.6f);
            phase+=speed*dt*Mathf.PI*2/(enemy.region==1?1.75f:1.55f);
            Vector3 travel=delta.sqrMagnitude>.00001f?transform.InverseTransformDirection(delta.normalized):Vector3.forward;
            for(int i=0;i<upper.Length;i++)if(upper[i]){upper[i].localPosition=upperPositions[i];upper[i].localRotation=upperRotations[i];}
            if(grip)grip.localRotation=gripRotation;
            float aimWeight=0;float step=Mathf.Sin(phase),breath=Mathf.Sin(Time.time*2+seed);
            Pose(0,new Vector3(step*38*weight*travel.z,0,-step*25*weight*travel.x));
            Pose(1,new Vector3(-step*38*weight*travel.z,0,step*25*weight*travel.x));
            Pose(2,new Vector3(Mathf.Max(0,-step)*62*weight,0,0));Pose(3,new Vector3(Mathf.Max(0,step)*62*weight,0,0));
            Pose(4,new Vector3(-18-step*25*weight,0,-9));Pose(5,new Vector3(-24+step*25*weight,0,9));
            Pose(6,new Vector3(-28+breath*4,0,0));Pose(7,new Vector3(-35-breath*4,0,0));
            Pose(8,new Vector3(breath*1.5f,-step*4*weight,0));
            float yaw=step*7*weight,lean=weight*6,drop=0;
            if(enemy.AttackMotionActive&&!enemy.IsStunned&&purifiedAt<0){
                AttackPoseFrames++;float t=enemy.AttackMotionProgress,w=enemy.WindupProgress;
                float anticipation=Smooth(w/.65f),contact=Smooth((w-.65f)/.35f);
                float recover=1-Smooth((t-.68f)/.32f);float load=anticipation*recover;
                if(enemy.ranged) {
                    aimWeight=load;
                    Blend(5,new Vector3(-82+contact*13,0,7),load);Blend(7,new Vector3(-12-contact*15,0,0),load);
                    Blend(4,new Vector3(-58,20,-14),load);Blend(6,new Vector3(-45,0,0),load);
                    yaw=Mathf.Lerp(-18,6,contact)*load;lean=-contact*8*recover;
                } else {
                    bool sweep=enemy.region==1||enemy.AttacksStarted%2==0;
                    Blend(5,sweep?new Vector3(-65,Mathf.Lerp(-80,65,contact),25):new Vector3(Mathf.Lerp(-152,-35,contact),-10,12),load);
                    Blend(7,new Vector3(Mathf.Lerp(-80,-8,contact),0,0),load);
                    Blend(4,new Vector3(-40,-10,-18),load);Blend(6,new Vector3(-65,0,0),load);
                    Blend(0,new Vector3(-27,0,-7),load);Blend(1,new Vector3(9,0,7),load);
                    Blend(2,new Vector3(38,0,0),load);Blend(3,new Vector3(24,0,0),load);
                    yaw=Mathf.Lerp(sweep?-40:-16,sweep?52:14,contact)*load;
                    lean=Mathf.Lerp(-12,20,contact)*load;drop=-Mathf.Sin(w*Mathf.PI)*.07f*recover;
                }
                if(enemy.IsCharging){lean=23;Blend(5,new Vector3(-42,0,18),1);Blend(4,new Vector3(-42,0,-18),1);}
            }
            float hit=Mathf.Clamp01((hitUntil-Time.time)/.36f);
            if(hit>0){
                ReactionFrames++;float recoil=Mathf.Sin((1-hit)*Mathf.PI);
                lean-=recoil*20;yaw+=recoil*(enemy.AttacksStarted%2==0?14:-14);
                Blend(4,new Vector3(-32,0,-35),recoil);Blend(5,new Vector3(-25,0,35),recoil);
                Blend(2,new Vector3(35,0,0),recoil);Blend(3,new Vector3(28,0,0),recoil);
            }
            if(purifiedAt>=0){float kneel=Smooth((Time.time-purifiedAt)/.7f);drop-=kneel*.18f;lean+=kneel*18;Blend(2,new Vector3(65,0,0),kneel);Blend(3,new Vector3(55,0,0),kneel);}
            Quaternion spine=Quaternion.Euler(lean,yaw,-step*2*weight);
            Vector3 pivot=new Vector3(0,1.12f,0);
            for(int i=0;i<upper.Length;i++)if(upper[i]){
                upper[i].localPosition=pivot+spine*(upperPositions[i]-pivot);
                upper[i].localRotation=spine*upper[i].localRotation;
            }
            visual.localPosition=visualPosition+Vector3.up*(drop+breath*.009f*(1-weight)+Mathf.Abs(step)*.025f*weight);
            visual.localRotation=visualRotation;
            if(costume){
                Quaternion localSpine=visual.localRotation*spine*Quaternion.Inverse(visual.localRotation);
                Vector3 actorPivot=transform.InverseTransformPoint(visual.TransformPoint(pivot));
                costume.localPosition=actorPivot+localSpine*(costumePosition-actorPivot);
                costume.localRotation=localSpine*costumeRotation;
            }
            if(grip&&enemy.ranged)grip.rotation=Quaternion.Slerp(joints[7].rotation*gripRotation,transform.rotation,aimWeight);
        }
        void OnDestroy(){if(health){health.OnDamaged-=Hit;health.OnFullyPurified-=Purified;}}
    }
}