using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class MainMenuSoundscape : MonoBehaviour
{
    public static MainMenuSoundscape Instance {get;private set;}
    [Range(0,1)] public float natureVolume=.3f;
    [Range(0,1)] public float buttonVolume=.4f;
    public int HoverCount {get;private set;}
    public int ClickCount {get;private set;}
    public bool IsLeaving {get;private set;}
    AudioSource nature,buttons;
    AudioClip hover,click,back,enter;
    float lastHover=-1;
    void Awake()
    {
        if(Instance&&Instance!=this){Destroy(gameObject);return;}Instance=this;
        nature=gameObject.AddComponent<AudioSource>();nature.playOnAwake=false;nature.loop=true;nature.spatialBlend=0;nature.priority=150;nature.volume=0;
        nature.clip=Resources.Load<AudioClip>("MenuNature/menu_forest");
        buttons=gameObject.AddComponent<AudioSource>();buttons.playOnAwake=false;buttons.spatialBlend=0;buttons.priority=30;buttons.volume=buttonVolume*ExtincionInversa.Campaign.GamePreferences.Effects;
        hover=Resources.Load<AudioClip>("MenuNature/menu_hover");click=Resources.Load<AudioClip>("MenuNature/menu_click");back=Resources.Load<AudioClip>("MenuNature/menu_back");enter=Resources.Load<AudioClip>("MenuNature/menu_enter");
        foreach(var clip in new[]{nature.clip,hover,click,back,enter})if(clip)clip.LoadAudioData();
        if(nature.clip)nature.Play();
    }
    void Update()
    {
        if(!IsLeaving)nature.volume=Mathf.MoveTowards(nature.volume,natureVolume*ExtincionInversa.Campaign.GamePreferences.Music,Time.unscaledDeltaTime*natureVolume/1.8f);
        buttons.volume=buttonVolume*ExtincionInversa.Campaign.GamePreferences.Effects;
    }
    public void Hover()
    {
        if(IsLeaving||!isActiveAndEnabled||!hover||Time.unscaledTime-lastHover<.085f)return;
        lastHover=Time.unscaledTime;buttons.PlayOneShot(hover,.4f);HoverCount++;
    }
    public void Confirm(bool closing=false)
    {
        if(IsLeaving||!isActiveAndEnabled)return;
        var clip=closing?back:click;if(clip){buttons.PlayOneShot(clip,.7f);ClickCount++;}
    }
    public void Leave(Action complete)
    {
        if(IsLeaving)return;IsLeaving=true;
        if(enter){buttons.PlayOneShot(enter,.85f);ClickCount++;}
        StartCoroutine(FadeAndLeave(complete));
    }
    System.Collections.IEnumerator FadeAndLeave(Action complete)
    {
        float volume=nature.volume,elapsed=0;
        while(elapsed<.34f){elapsed+=Time.unscaledDeltaTime;nature.volume=volume*(1-Mathf.Clamp01(elapsed/.34f));yield return null;}
        nature.Stop();complete?.Invoke();
    }
    void OnDisable(){if(nature)nature.Stop();if(buttons)buttons.Stop();}
    void OnDestroy(){if(Instance==this)Instance=null;}
}
