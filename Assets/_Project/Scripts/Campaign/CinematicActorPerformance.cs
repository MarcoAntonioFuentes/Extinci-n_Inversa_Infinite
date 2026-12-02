using System.Collections.Generic;
using UnityEngine;
using ExtincionInversa.Player;
using ExtincionInversa.Enemies;
using ExtincionInversa.Visuals;
using ExtincionInversa.Animals;

namespace ExtincionInversa.Campaign
{
    // Visual joints only. Every local pose is restored before gameplay resumes.
    public sealed class CinematicActorPerformance
    {
        sealed class Joint {public Transform bone;public Quaternion rotation;public Vector3 position;public int role;}
        readonly List<Joint> joints=new List<Joint>();
        readonly TrappedAnimal companion;readonly PlayerHealth hero;readonly EnemyHealth subject;readonly int kind;
        bool subjectBound;ExcavadoraMovimientoVisual machinery;
        public int NodeCount=>joints.Count;
        public CinematicActorPerformance(PlayerHealth hero,EnemyHealth subject,int kind,TrappedAnimal animal=null){
            companion=animal;this.hero=hero;this.subject=subject;this.kind=kind;
            var model=hero.GetComponentInChildren<AlerionMotion>();
            if(model)foreach(var t in model.GetComponentsInChildren<Transform>(true)){
                int role=t.name=="Head"?0:t.name=="RArm"?1:t.name=="RForearm"?2:t.name=="LArm"?3:t.name=="LForearm"?4:-1;
                if(role>=0)Remember(t,role);
            }
            if(animal){var fauna=FaunaGrounding.FindVisualRoot(animal.transform);if(fauna)foreach(var t in fauna.GetComponentsInChildren<Transform>(true)){if(t.name=="Head")Remember(t,30);else if(t.name=="Tail")Remember(t,31);}}
            BindSubject();
        }
        void Remember(Transform bone,int role){joints.Add(new Joint{bone=bone,rotation=bone.localRotation,position=bone.localPosition,role=role});}
        void BindSubject(){
            if(subjectBound||!subject)return;
            var regional=subject.GetComponent<RegionalEnemy>();if(!regional)return;
            if(regional.region==0){
                machinery=subject.GetComponentInChildren<ExcavadoraMovimientoVisual>();if(!machinery)return;
                if(machinery.torreta)Remember(machinery.torreta,10);if(machinery.brazo)Remember(machinery.brazo,11);if(machinery.antebrazo)Remember(machinery.antebrazo,12);subjectBound=true;
            }else{
                var rig=subject.transform.Find("Criatura de la región");if(!rig)return;
                foreach(var t in rig.GetComponentsInChildren<Transform>(true)){
                    if(t.name=="Titán"||t.name=="Caparazón")Remember(t,20);
                    else if(t.name=="Cabeza del titán"||t.name=="Cabeza del escarabajo")Remember(t,21);
                    else if(t.name=="Brazo del titán")Remember(t,t.localPosition.x<0?22:23);
                    else if(t.name.StartsWith("Pata articulada"))Remember(t,24);
                    else if(t.name=="Élitro labrado")Remember(t,25);
                    else if(t.name=="Mandíbula"||t.name=="Garra curva")Remember(t,26);
                }subjectBound=true;
            }
        }
        public void Evaluate(float age,float progress){
            BindSubject();float breathe=Mathf.Sin(age*2.1f),gesture=Smooth(.12f,.34f,progress)*(1-Smooth(.65f,.85f,progress));
            float challenge=Smooth(.24f,.42f,progress)*(1-Smooth(.48f,.64f,progress));float settle=Smooth(.48f,.55f,progress)*(1-Smooth(.55f,.68f,progress));
            float gaze=kind==0?Mathf.Lerp(-13,3,Smooth(.05f,.5f,progress)):kind>=2?Mathf.Lerp(-7,7,Smooth(.1f,.7f,progress)):0;
            if(kind==1&&subject){Vector3 delta=hero.transform.InverseTransformDirection(subject.transform.position-hero.transform.position);gaze=Mathf.Clamp(Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg,-18,18);}
            if(kind==3&&companion){Vector3 delta=hero.transform.InverseTransformDirection(companion.transform.position-hero.transform.position);gaze=Mathf.Clamp(Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg,-25,25);}
            foreach(var joint in joints){
                if(!joint.bone)continue;Vector3 angles=Vector3.zero,offset=Vector3.zero;
                switch(joint.role){
                    case 0:angles=new Vector3(-2+2*breathe,gaze+Mathf.Sin(age*.65f)*2,0);break;
                    case 1:angles=new Vector3(-gesture*(kind>=2?8:35),0,gesture*4);break;
                    case 2:angles=new Vector3(-gesture*30,0,0);break;
                    case 3:angles=new Vector3(-gesture*(kind>=2?45:15),0,-gesture*(kind>=2?24:6));break;
                    case 4:angles=new Vector3(-gesture*(kind>=2?35:12),0,0);break;
                    case 10:angles=new Vector3(0,Mathf.Sin(age*.7f)*5,0);break;
                    case 11:angles=new Vector3(-challenge*30+settle*14,0,0);break;
                    case 12:angles=new Vector3(challenge*22-settle*12,0,0);break;
                    case 20:angles=new Vector3(0,Mathf.Sin(age*.6f)*3,0);offset=Vector3.up*breathe*.018f;break;
                    case 21:angles=new Vector3(breathe*3,Mathf.Sin(age*.7f)*6,0);break;
                    case 22:angles=new Vector3(-challenge*68+settle*16,0,-challenge*16);break;
                    case 23:angles=new Vector3(-challenge*72+settle*16,0,challenge*16);break;
                    case 24:angles=new Vector3(Mathf.Sin(age*1.4f+joint.position.z)*5,0,breathe*2+Mathf.Sign(joint.position.x)*challenge*7);break;
                    case 25:angles=new Vector3(0,0,Mathf.Sign(joint.position.x)*challenge*20);break;
                    case 26:angles=new Vector3(0,Mathf.Sign(joint.position.x)*challenge*12,0);break;
                    case 30:angles=new Vector3(-5+Mathf.Sin(age*1.5f)*5,Mathf.Sin(age*.7f)*8,0);break;
                    case 31:angles=new Vector3(0,Mathf.Sin(age*3)*12,0);break;
                }
                joint.bone.localRotation=joint.rotation*Quaternion.Euler(angles);joint.bone.localPosition=joint.position+offset;
            }
            if(machinery)machinery.UpdatePiston();
        }
        static float Smooth(float from,float to,float value)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,value));
        public void Restore(){
            foreach(var joint in joints)if(joint.bone){joint.bone.localRotation=joint.rotation;joint.bone.localPosition=joint.position;}
            if(machinery)machinery.UpdatePiston();joints.Clear();
        }
    }
}