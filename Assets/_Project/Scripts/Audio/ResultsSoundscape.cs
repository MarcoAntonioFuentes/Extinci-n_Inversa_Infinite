using System;
using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ResultsSoundscape : MonoBehaviour
{
    public static ResultsSoundscape Instance { get; private set; }
    [Range(0, 1)] public float ambienceVolume = .28f;
    [Range(0, 1)] public float effectsVolume = .38f;
    public bool IsLeaving { get; private set; }
    public int HoverCount { get; private set; }
    public int ReturnCount { get; private set; }
    AudioSource ambience, effects;
    AudioClip hover, back;
    float lastHover = -1;

    void Awake()
    {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        ambience = gameObject.AddComponent<AudioSource>();
        ambience.playOnAwake = false; ambience.loop = true; ambience.spatialBlend = 0;
        ambience.priority = 150; ambience.volume = 0;
        ambience.clip = Resources.Load<AudioClip>("ResultsNature/results_sanctuary");
        effects = gameObject.AddComponent<AudioSource>();
        effects.playOnAwake = false; effects.spatialBlend = 0; effects.priority = 30;
        effects.volume = effectsVolume*ExtincionInversa.Campaign.GamePreferences.Effects;
        hover = Resources.Load<AudioClip>("ResultsNature/results_hover");
        back = Resources.Load<AudioClip>("ResultsNature/results_return");
        var reveal = Resources.Load<AudioClip>("ResultsNature/results_reveal");
        foreach (var clip in new[] { ambience.clip, hover, back, reveal }) if (clip) clip.LoadAudioData();
        if (ambience.clip) ambience.Play();
        if (reveal) effects.PlayOneShot(reveal, .65f);
    }
    void Update()
    {
        if (!IsLeaving) ambience.volume = Mathf.MoveTowards(ambience.volume, ambienceVolume*ExtincionInversa.Campaign.GamePreferences.Music, Time.unscaledDeltaTime * ambienceVolume / 2f);
        effects.volume = effectsVolume*ExtincionInversa.Campaign.GamePreferences.Effects;
    }
    public void Hover()
    {
        if (IsLeaving || !isActiveAndEnabled || !hover || Time.unscaledTime - lastHover < .085f) return;
        lastHover = Time.unscaledTime; effects.PlayOneShot(hover, .4f); HoverCount++;
    }
    public void Leave(Action complete)
    {
        if (IsLeaving) return;
        IsLeaving = true; ReturnCount++;
        effects.Stop();
        if (back) effects.PlayOneShot(back, .7f);
        StartCoroutine(FadeAndLeave(complete));
    }
    IEnumerator FadeAndLeave(Action complete)
    {
        float elapsed = 0, startVolume = ambience.volume;
        while (elapsed < .46f)
        {
            elapsed += Time.unscaledDeltaTime;
            ambience.volume = startVolume * (1 - Mathf.Clamp01(elapsed / .46f));
            yield return null;
        }
        ambience.Stop(); complete?.Invoke();
    }
    void OnDisable() { if (ambience) ambience.Stop(); if (effects) effects.Stop(); }
    void OnDestroy() { if (Instance == this) Instance = null; }
}
