using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Scene-local, bounded voices: tails survive destroyed projectiles, but never scene changes.
public sealed class ForestSfx : MonoBehaviour
{
    public static ForestSfx Instance { get; private set; }
    [Range(0,1)] public float effectsVolume = .72f;
    public int PlayedCount { get; private set; }
    public int DroppedCount { get; private set; }
    public readonly Dictionary<string,int> Counts = new Dictionary<string,int>();
    readonly Dictionary<string,AudioClip> clips = new Dictionary<string,AudioClip>();
    AudioSource[] voices;
    float[] started;
    bool paused;
    Transform listener;
    readonly System.Random variation = new System.Random(8701);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Instance=null;SceneManager.sceneLoaded-=SceneLoaded; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Initialize() { SceneManager.sceneLoaded-=SceneLoaded;SceneManager.sceneLoaded+=SceneLoaded;Install(); }
    static void SceneLoaded(Scene scene,LoadSceneMode mode) { Install(); }
    static void Install()
    {
        if(!Object.FindFirstObjectByType<ExtincionInversa.Player.PlayerController>())return;
        if(!Instance)new GameObject("Sonidos_del_Bosque").AddComponent<ForestSfx>();
        foreach(var p in Object.FindObjectsByType<ExtincionInversa.Player.PlayerHealth>(FindObjectsSortMode.None)) Attach(p.gameObject);
        foreach(var e in Object.FindObjectsByType<ExtincionInversa.Enemies.EnemyHealth>(FindObjectsSortMode.None)) {
            Attach(e.gameObject);
            if(e.GetComponent<ExtincionInversa.Enemies.ExcavatorEnemy>()&&!e.GetComponent<ForestMachineAudio>())e.gameObject.AddComponent<ForestMachineAudio>();
        }
        foreach(var a in Object.FindObjectsByType<ExtincionInversa.Animals.TrappedAnimal>(FindObjectsSortMode.None)) Attach(a.gameObject);
    }
    public static void Attach(GameObject actor) { if(actor&&!actor.GetComponent<ForestCharacterAudio>())actor.AddComponent<ForestCharacterAudio>(); }
    void Awake()
    {
        if(Instance&&Instance!=this){Destroy(gameObject);return;}Instance=this;
        foreach(var clip in Resources.LoadAll<AudioClip>("ForestSfx"))clips[clip.name]=clip;
        voices=new AudioSource[20];started=new float[voices.Length];
        for(int i=0;i<voices.Length;i++){
            var g=new GameObject("Efecto_"+i);g.transform.SetParent(transform,false);
            var source=g.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=false;
            source.spatialBlend=1;source.rolloffMode=AudioRolloffMode.Linear;
            source.minDistance=3;source.maxDistance=30;source.dopplerLevel=0;source.priority=130;
            voices[i]=source;
        }
    }
    public static bool Play(string cue,Vector3 position,float volume=.5f,int priority=100)
    {
        if(!Instance||Time.timeScale<=0||!Instance.isActiveAndEnabled)return false;
        return Instance.Emit(cue,position,volume,priority);
    }
    bool Emit(string cue,Vector3 position,float volume,int priority)
    {
        if(paused){foreach(var voice in voices)voice.UnPause();paused=false;}
        if(!clips.TryGetValue(cue,out var clip)||!clip){DroppedCount++;return false;}
        if(!listener){var l=Object.FindFirstObjectByType<AudioListener>();if(l)listener=l.transform;}
        if(listener&&(listener.position-position).sqrMagnitude>900){DroppedCount++;return false;}
        int slot=-1;
        for(int i=0;i<voices.Length;i++)if(!voices[i].isPlaying){slot=i;break;}
        // Important abilities may replace a low-priority footstep; footsteps never cut an ability.
        if(slot<0){for(int i=0;i<voices.Length;i++)if(voices[i].priority>priority&&(slot<0||started[i]<started[slot]))slot=i;}
        if(slot<0){DroppedCount++;return false;}
        var source=voices[slot];source.Stop();source.transform.position=position;source.clip=clip;
        bool footstep=cue.Contains("_step_");
        source.minDistance=footstep?2f:3f;source.maxDistance=footstep?13f:30f;
        source.volume=Mathf.Clamp01(volume)*effectsVolume*ExtincionInversa.Campaign.GamePreferences.Effects;source.priority=priority;
        bool tonal=cue=="purified"||cue=="rescue";
        source.pitch=tonal?1f:.97f+(float)variation.NextDouble()*.06f;
        source.volume*=.95f+(float)variation.NextDouble()*.05f;
        source.Play();started[slot]=Time.unscaledTime;
        PlayedCount++;Counts.TryGetValue(cue,out int count);Counts[cue]=count+1;return true;
    }
    void Update()
    {
        bool shouldPause=Time.timeScale<=0;
        if(paused==shouldPause)return;paused=shouldPause;
        foreach(var source in voices){if(paused)source.Pause();else source.UnPause();}
    }
    void OnDisable(){if(voices!=null)foreach(var source in voices)if(source)source.Stop();}
    void OnDestroy(){if(Instance==this)Instance=null;}
}
