using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using ExtincionInversa.Player;
using ExtincionInversa.Enemies;
using ExtincionInversa.Animals;

namespace ExtincionInversa.Campaign
{
    [DisallowMultipleComponent]
    public sealed class ExpeditionGuide:MonoBehaviour
    {
        public bool GuidanceEnabled {get;private set;}
        public Transform Target {get;private set;}
        public bool HasRoute {get;private set;}
        public int RoutePoints=>line?line.positionCount:0;
        string targetName;bool bossTarget;
        float entered,scanAt,distance;PlayerHealth health;
        LineRenderer line;NavMeshPath path;
        GUIStyle label;
        void Start(){
            entered=Time.time;health=GetComponent<PlayerHealth>();path=new NavMeshPath();
            line=new GameObject("Rastro vital").AddComponent<LineRenderer>();line.useWorldSpace=true;
            line.sharedMaterial=CampaignVfx.Energy?CampaignVfx.Energy:BattleArt.Material(new Color(.3f,1,.65f),0,.4f,true);
            line.startColor=new Color(.25f,.85f,.6f,.55f);line.endColor=new Color(.25f,.85f,.6f,.05f);
            line.startWidth=.055f;line.endWidth=.025f;line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;line.enabled=false;
        }
        public void SetGuidance(bool active){GuidanceEnabled=active;scanAt=0;if(!active&&line)line.enabled=false;}
        bool CanGuide=>health&&!health.IsDead&&Time.timeScale>0&&(!CampaignDirector.Instance||!CampaignDirector.Instance.Intermission&&!CampaignDirector.Instance.Loading);
        void Update(){
            if(((Keyboard.current!=null&&Keyboard.current.gKey.wasPressedThisFrame)||(Gamepad.current!=null&&Gamepad.current.dpad.left.wasPressedThisFrame))&&CanGuide&&!GameOptions.IsOpen)SetGuidance(!GuidanceEnabled);
            if(!CanGuide){if(line)line.enabled=false;return;}
            if(!GuidanceEnabled)return;
            if(Time.time>=scanAt){scanAt=Time.time+.35f;FindObjective();BuildRoute();}
            if(line)line.enabled=HasRoute;
        }
        void FindObjective(){
            Target=null;bossTarget=false;float nearest=float.MaxValue;
            var director=CampaignDirector.Instance;
            if(director&&director.Boss&&!director.Boss.IsPurified){Target=director.Boss.transform;targetName="GUARDIÁN DE LA REGIÓN";bossTarget=true;}
            if(!Target)foreach(var animal in Object.FindObjectsByType<TrappedAnimal>(FindObjectsSortMode.None)){
                if(!animal.IsTrapped)continue;float d=Vector3.Distance(transform.position,animal.transform.position);
                if(d<nearest){nearest=d;Target=animal.transform;targetName="FAUNA ATRAPADA";}
            }
            if(!Target)foreach(var enemy in RegionalEnemy.Active){
                if(!enemy)continue;var h=enemy.GetComponent<EnemyHealth>();if(!h||h.IsPurified)continue;
                float d=Vector3.Distance(transform.position,enemy.transform.position);
                if(d<nearest){nearest=d;Target=enemy.transform;targetName="AMENAZA POR PURIFICAR";}
            }
            distance=Target?Vector3.Distance(transform.position,Target.position):0;
        }
        void BuildRoute(){
            HasRoute=false;if(!line||!Target)return;
            if(!NavMesh.SamplePosition(transform.position,out var start,8,NavMesh.AllAreas)||!NavMesh.SamplePosition(Target.position,out var end,8,NavMesh.AllAreas))return;
            if(!NavMesh.CalculatePath(start.position,end.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)return;
            var corners=path.corners;if(corners.Length<2)return;
            var points=new List<Vector3>();float budget=9;Vector3 previous=corners[0];points.Add(previous+Vector3.up*.09f);distance=0;
            for(int i=1;i<corners.Length;i++)distance+=Vector3.Distance(corners[i-1],corners[i]);
            for(int i=1;i<corners.Length&&budget>0;i++){
                Vector3 delta=corners[i]-previous;float available=Mathf.Min(delta.magnitude,budget);
                for(float at=.6f;at<available;at+=.6f){
                    Vector3 p=previous+delta.normalized*at;
                    if(NavMesh.SamplePosition(p,out var ground,1,NavMesh.AllAreas))p=ground.position;
                    points.Add(p+Vector3.up*.09f);
                }
                points.Add(previous+delta.normalized*available+Vector3.up*.09f);budget-=available;previous=corners[i];
            }
            line.positionCount=points.Count;line.SetPositions(points.ToArray());HasRoute=points.Count>=2;
        }
        void OnGUI(){
            if(!CanGuide)return;
            if(label==null)label=new GUIStyle(GUI.skin.label){fontSize=17,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,wordWrap=true,normal={textColor=new Color(.7f,.98f,.8f)}};
            float scale=Mathf.Min(Screen.width/1920f,Screen.height/1080f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1920*scale)/2,(Screen.height-1080*scale)/2,0),Quaternion.identity,Vector3.one*scale);GUI.depth=-820;
            if(GuidanceEnabled&&Target){
                GUI.Label(new Rect(600,270,720,32),"G · RASTRO VITAL   |   "+targetName+" · "+Mathf.CeilToInt(distance)+" m",label);
                var camera=Camera.main;
                if(camera&&!bossTarget){
                    var v=camera.WorldToViewportPoint(Target.position+Vector3.up*1.4f);
                    float x=v.z>0?v.x*1920:(camera.transform.InverseTransformPoint(Target.position).x>0?1780:140);
                    float y=v.z>0?(1-v.y)*1080:520;
                    GUI.Label(new Rect(Mathf.Clamp(x,160,1760)-120,Mathf.Clamp(y,350,750),240,48),"◇ "+Mathf.CeilToInt(distance)+" m",label);
                }
            }
            if(!GamePreferences.Hints||GameOptions.IsOpen)return;
            float age=Time.time-entered;int tip=(int)((age-8)/12);
            if(age<8||age>56||bossTarget)return;
            string[] tips={
                "C mantiene la guardia. Actívala justo antes del impacto para desviar.",
                "G muestra un rastro hacia la fauna o una amenaza. E libera animales.",
                "V cambia el hombro. Tab fija un enemigo y la rueda cambia de objetivo.",
                "Tras un desvío o una esquiva precisa, usa clic derecho para contraatacar."
            };
            var director=CampaignDirector.Instance;
            if(tip==0&&director&&director.Chapter==1)tips[0]="3 · Marea Ancestral inmoviliza enemigos y recupera vida.";
            if(tip==0&&director&&director.Chapter==2)tips[0]="4 · Fénix protege al guardián y purifica amenazas cercanas.";
            GUI.color=new Color(.02f,.055f,.045f,.9f);GUI.DrawTexture(new Rect(530,314,860,62),Texture2D.whiteTexture);GUI.color=Color.white;
            GUI.Label(new Rect(551,322,818,46),tips[Mathf.Clamp(tip,0,3)],label);
        }
        void OnDestroy(){if(line)Destroy(line.gameObject);}
    }
}