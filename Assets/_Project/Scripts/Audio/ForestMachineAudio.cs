using UnityEngine;
using ExtincionInversa.Enemies;

[DisallowMultipleComponent]
public sealed class ForestMachineAudio : MonoBehaviour
{
    AudioSource motor;
    EnemyHealth health;
    EnemyAI enemy;
    bool paused;
    void Awake()
    {
        health=GetComponent<EnemyHealth>();enemy=GetComponent<EnemyAI>();
        motor=gameObject.AddComponent<AudioSource>();motor.playOnAwake=false;motor.loop=true;
        motor.clip=Resources.Load<AudioClip>("ForestSfx/machine_engine");motor.spatialBlend=1;
        motor.rolloffMode=AudioRolloffMode.Linear;motor.minDistance=2;motor.maxDistance=20;
        motor.dopplerLevel=0;motor.priority=180;motor.volume=0;
    }
    void OnEnable(){health.OnFullyPurified+=Shutdown;if(!health.IsPurified&&motor.clip)motor.Play();}
    void Update()
    {
        if(health.IsPurified)return;
        bool pause=Time.timeScale<=0;
        if(pause!=paused){paused=pause;if(pause)motor.Pause();else motor.UnPause();}
        if(pause)return;
        bool blocked=enemy&&enemy.IsBlocked;
        float gain=(ForestSfx.Instance?ForestSfx.Instance.effectsVolume:.72f)*ExtincionInversa.Campaign.GamePreferences.Effects;
        motor.volume=Mathf.MoveTowards(motor.volume,(blocked ? .065f : .13f)*gain,Time.deltaTime*.25f);
        motor.pitch=Mathf.MoveTowards(motor.pitch,blocked ? .68f : 1f,Time.deltaTime);
    }
    void Shutdown(){motor.Stop();ForestSfx.Play("machine_shutdown",transform.position,.48f,35);}
    void OnDisable(){if(health)health.OnFullyPurified-=Shutdown;if(motor)motor.Stop();}
    void OnDestroy(){if(motor)Destroy(motor);}
}
