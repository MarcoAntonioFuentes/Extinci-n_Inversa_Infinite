using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.Cinemachine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

namespace ExtincionInversa.Campaign
{
    [DefaultExecutionOrder(900)]
    public sealed class CinematicCombatFeedback:MonoBehaviour
    {
        public static CinematicCombatFeedback Instance {get;private set;}
        public static int Impacts {get;private set;}
        float trauma,flash,scanAt;Vector3 applied;Camera shaken;
        ColorAdjustments grade;Bloom bloom;Vignette vignette;Tonemapping tone;
        readonly List<Renderer> hidden=new List<Renderer>();
        readonly Dictionary<RegionalEnemy,Renderer[]> silhouettes=new Dictionary<RegionalEnemy,Renderer[]>();
        CinemachineThirdPersonFollow shoulder;
        public int ShoulderSide {get;private set;}=1;
        public float ShoulderX=>shoulder?shoulder.ShoulderOffset.x:0;
        public int NearbyThreats {get;private set;}
        public void SetShoulder(int side){ShoulderSide=side<0?-1:1;}
        public void SwapShoulder(){ShoulderSide=-ShoulderSide;GamePreferences.Instance?.RememberShoulder(ShoulderSide);}
        CinemachineCamera follow;ExtincionInversa.Player.PlayerHealth health;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset(){Instance=null;Impacts=0;SceneManager.sceneLoaded-=SceneLoaded;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install(){SceneManager.sceneLoaded-=SceneLoaded;SceneManager.sceneLoaded+=SceneLoaded;SceneLoaded(SceneManager.GetActiveScene(),LoadSceneMode.Single);}
        static void SceneLoaded(Scene scene,LoadSceneMode mode)
        {
            if(scene.name!="MainMenu")return;
            foreach(var hero in Object.FindObjectsByType<AlerionMotion>(FindObjectsSortMode.None))BattleArt.Refine(hero.transform,true,0);
            var light=new GameObject("Luz de presentación del guardián").AddComponent<Light>();light.type=LightType.Directional;light.color=new Color(1,.88f,.7f);light.intensity=1.35f;light.shadows=LightShadows.Soft;light.transform.rotation=Quaternion.Euler(32,-25,0);
            RenderSettings.ambientLight=new Color(.42f,.5f,.55f);
        }
        void Awake(){Instance=this;health=GetComponent<ExtincionInversa.Player.PlayerHealth>();}
        void OnEnable(){RenderPipelineManager.beginCameraRendering+=BeforeCamera;RenderPipelineManager.endCameraRendering+=AfterCamera;}
        void Start()
        {
            ShoulderSide=GamePreferences.Shoulder;follow=Object.FindFirstObjectByType<CinemachineCamera>();
            if(follow){follow.Lens.FieldOfView=64;shoulder=follow.GetComponent<CinemachineThirdPersonFollow>();if(shoulder){shoulder.ShoulderOffset=new Vector3(.65f*ShoulderSide,.15f,0);shoulder.VerticalArmLength=.6f;shoulder.CameraDistance=4.4f;}}
            var volume=Object.FindFirstObjectByType<Volume>();if(volume){var profile=volume.profile;
                if(!profile.TryGet(out grade))grade=profile.Add<ColorAdjustments>(true);
                if(!profile.TryGet(out bloom))bloom=profile.Add<Bloom>(true);
                if(!profile.TryGet(out vignette))vignette=profile.Add<Vignette>(true);
                if(!profile.TryGet(out tone))tone=profile.Add<Tonemapping>(true);
                tone.mode.Override(TonemappingMode.ACES);bloom.intensity.Override(.35f);bloom.threshold.Override(1.1f);vignette.intensity.Override(.19f);vignette.smoothness.Override(.6f);
            }
            AddLight("Luz cálida del traje",new Vector3(-1.4f,2.7f,-2.2f),new Color(1,.81f,.57f),2.8f,7);
            AddLight("Contorno del guardián",new Vector3(1.8f,2.2f,1.4f),new Color(.35f,.72f,1),2,5);
        }
        void AddLight(string name,Vector3 point,Color color,float intensity,float range)
        {
            var light=new GameObject(name).AddComponent<Light>();light.transform.SetParent(transform,false);light.transform.localPosition=point;light.color=color;light.intensity=intensity;light.range=range;light.shadows=LightShadows.None;
        }
        public static void Impact(float force,Vector3 point,Color color)
        {
            Impacts++;if(!Instance)return;Instance.trauma=Mathf.Min(1,Instance.trauma+force);Instance.flash=Mathf.Max(Instance.flash,force);
            CampaignVfx.Pulse(point,color,force> .65f?2.6f:1,.35f);
        }
        void LateUpdate()
        {
            if(Time.timeScale<=0)return;trauma=Mathf.MoveTowards(trauma,0,Time.deltaTime*3.5f);flash=Mathf.MoveTowards(flash,0,Time.deltaTime*4);
            if(grade){grade.contrast.Override(12);grade.saturation.Override(Mathf.Clamp(grade.saturation.value,-16,14));grade.postExposure.Override(Mathf.Max(.2f,grade.postExposure.value));}
            if(bloom)bloom.intensity.Override(.32f+flash*.17f);
            if(Keyboard.current!=null&&Keyboard.current.vKey.wasPressedThisFrame)SwapShoulder();
            int threats=0;foreach(var enemy in RegionalEnemy.Active)if(enemy&&Vector3.Distance(enemy.transform.position,transform.position)<8){var h=enemy.GetComponent<ExtincionInversa.Enemies.EnemyHealth>();if(h&&!h.IsPurified)threats++;}
            NearbyThreats=threats;
            var skills=GetComponent<ElementalSkills>();bool precision=skills&&skills.PrecisionRemaining>0;
            var controller=GetComponent<ExtincionInversa.Player.PlayerController>();
            if(follow)follow.Lens.FieldOfView=Mathf.Lerp(follow.Lens.FieldOfView,GamePreferences.ReduceMotion?64:(precision?61:64)+Mathf.Min(4,threats)*.65f+(controller&&controller.IsSprinting?4:0)+trauma*2.4f,Time.deltaTime*8);
            if(shoulder){
                var offset=shoulder.ShoulderOffset;offset.x=Mathf.Lerp(offset.x,.65f*ShoulderSide,Time.deltaTime*9);shoulder.ShoulderOffset=offset;
                float distance=threats>=3?5.3f:4.6f;
                if(controller&&controller.CombatTarget&&Vector3.Distance(transform.position,controller.CombatTarget.position)>12)distance=5.6f;
                shoulder.CameraDistance=Mathf.Lerp(shoulder.CameraDistance,distance,Time.deltaTime*5);
            }
            if(CampaignProgress.Chapter==0){var ambient=RenderSettings.ambientSkyColor;RenderSettings.ambientSkyColor=new Color(Mathf.Max(ambient.r,.33f),Mathf.Max(ambient.g,.41f),Mathf.Max(ambient.b,.48f));var sun=RenderSettings.sun;if(sun)sun.intensity=Mathf.Max(sun.intensity,1.2f);}
        }
        void BeforeCamera(ScriptableRenderContext context,Camera camera)
        {
            if(camera!=Camera.main||Time.timeScale<=0)return;
            foreach(var enemy in RegionalEnemy.Active){
                if(!enemy)continue;
                if(!silhouettes.TryGetValue(enemy,out var parts)){parts=enemy.GetComponentsInChildren<Renderer>();silhouettes[enemy]=parts;}
                foreach(var part in parts)if(part&&part.enabled&&(part is MeshRenderer||part is SkinnedMeshRenderer)&&part.bounds.SqrDistance(camera.transform.position)<1.1f){part.enabled=false;hidden.Add(part);}
            }
            if(trauma<=.001f||GamePreferences.ReduceMotion)return;
            float t=Time.unscaledTime;applied=camera.transform.right*(Mathf.Sin(t*83)*trauma*.045f)+camera.transform.up*(Mathf.Sin(t*67)*trauma*.028f);camera.transform.position+=applied;shaken=camera;
        }
        void AfterCamera(ScriptableRenderContext context,Camera camera){if(camera==Camera.main){foreach(var part in hidden)if(part)part.enabled=true;hidden.Clear();}if(shaken==camera){camera.transform.position-=applied;applied=Vector3.zero;shaken=null;}}
        void OnDisable(){RenderPipelineManager.beginCameraRendering-=BeforeCamera;RenderPipelineManager.endCameraRendering-=AfterCamera;if(shaken)shaken.transform.position-=applied;shaken=null;foreach(var part in hidden)if(part)part.enabled=true;hidden.Clear();}
        void OnDestroy(){if(Instance==this)Instance=null;}
    }
}
