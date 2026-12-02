using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace ExtincionInversa.Campaign
{
    [DefaultExecutionOrder(-900)]
    public sealed class GamePreferences:MonoBehaviour
    {
        [System.Serializable]
        public struct Profile {
            public float master,music,effects,sensitivity;
            public bool invertY,reduceMotion,hints,vsync;
            public int quality,difficulty,shoulder;
        }
        public const string StorageKey="EI.preferences.v2";
        public static GamePreferences Instance {get;private set;}
        Profile profile;int appliedQuality=-1;bool dirty;float saveAt;
        UniversalRenderPipelineAsset pipeline;RenderPipelineAsset original;
        public static Profile Defaults=>new Profile{master=1,music=.8f,effects=1,sensitivity=1,hints=true,quality=2,difficulty=1,shoulder=1};
        static Profile Current=>Instance?Instance.profile:Defaults;
        public static float Master=>Current.master;
        public static float Music=>Current.music;
        public static float Effects=>Current.effects;
        public static float Sensitivity=>Current.sensitivity;
        public static bool InvertY=>Current.invertY;
        public static bool ReduceMotion=>Current.reduceMotion;
        public static bool Hints=>Current.hints;
        public static int Shoulder=>Current.shoulder;
        public static float IncomingMultiplier=>Current.difficulty==0?.7f:Current.difficulty==2?1.25f:1;
        public float AppliedRenderScale=>pipeline?pipeline.renderScale:1;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics(){Instance=null;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install(){if(!Instance)new GameObject("Ajustes de Extincion Inversa").AddComponent<GamePreferences>();}
        void Awake(){
            if(Instance){Destroy(gameObject);return;}Instance=this;DontDestroyOnLoad(gameObject);
            Reload();gameObject.AddComponent<GameOptions>();SceneManager.sceneLoaded+=SceneLoaded;
        }
        void SceneLoaded(Scene scene,LoadSceneMode mode){ApplyRuntime();}
        public Profile Capture()=>profile;
        public void Reload(){
            var next=Defaults;string raw=PlayerPrefs.GetString(StorageKey,"");
            if(!string.IsNullOrEmpty(raw)){try{next=JsonUtility.FromJson<Profile>(raw);}catch(System.Exception){next=Defaults;}}
            Apply(next,false);
        }
        public void Apply(Profile value,bool save=true){
            value.master=Mathf.Clamp01(value.master);value.music=Mathf.Clamp01(value.music);value.effects=Mathf.Clamp01(value.effects);
            value.sensitivity=Mathf.Clamp(value.sensitivity,.4f,2.2f);
            value.quality=Mathf.Clamp(value.quality,0,2);value.difficulty=Mathf.Clamp(value.difficulty,0,2);value.shoulder=value.shoulder<0?-1:1;
            profile=value;dirty=save;saveAt=Time.unscaledTime+.4f;ApplyRuntime();
        }
        public void RememberShoulder(int side){var p=profile;p.shoulder=side;Apply(p);}
        public void ResetDefaults(){Apply(Defaults);}
        void ApplyRuntime(){
            AudioListener.volume=profile.master;
            if(CinematicCombatFeedback.Instance)CinematicCombatFeedback.Instance.SetShoulder(profile.shoulder);
            QualitySettings.vSyncCount=profile.vsync?1:0;Application.targetFrameRate=profile.vsync?-1:60;
            if(!pipeline){
                original=QualitySettings.renderPipeline?QualitySettings.renderPipeline:GraphicsSettings.defaultRenderPipeline;
                if(original is UniversalRenderPipelineAsset asset){pipeline=Instantiate(asset);pipeline.name="Calidad de la partida";QualitySettings.renderPipeline=pipeline;}
            }
            if(pipeline&&appliedQuality!=profile.quality){
                appliedQuality=profile.quality;
                pipeline.renderScale=profile.quality==0?.75f:profile.quality==1?.9f:1;
                pipeline.msaaSampleCount=profile.quality==2?4:2;
                pipeline.shadowDistance=profile.quality==0?28:profile.quality==1?48:70;
            }
        }
        public void Flush(){if(!dirty)return;PlayerPrefs.SetString(StorageKey,JsonUtility.ToJson(profile));PlayerPrefs.Save();dirty=false;}
        void Update(){if(dirty&&Time.unscaledTime>=saveAt)Flush();}
        void OnApplicationPause(bool paused){if(paused)Flush();}
        void OnApplicationQuit(){Flush();}
        void OnDestroy(){SceneManager.sceneLoaded-=SceneLoaded;if(pipeline){if(QualitySettings.renderPipeline==pipeline)QualitySettings.renderPipeline=original;Destroy(pipeline);}if(Instance==this)Instance=null;}
    }
}