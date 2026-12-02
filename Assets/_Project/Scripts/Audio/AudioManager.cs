using UnityEngine;
using ExtincionInversa.Ecosystem;

namespace ExtincionInversa.Audio
{
    public class AudioManager : MonoBehaviour
    {
        [Header("Fuentes de audio")]
        [SerializeField] private AudioSource industrialSource;
        [SerializeField] private AudioSource natureSource;

        [Header("Canciones")]
        [SerializeField] private AudioClip industrialClip;
        [SerializeField] private AudioClip natureClip;

        [Header("Volumen máximo")]
        [SerializeField, Range(0f, 1f)]
        private float industrialMaxVolume = 0.35f;

        [SerializeField, Range(0f, 1f)]
        private float natureMaxVolume = 0.65f;

        [Header("Transición")]
        [SerializeField, Range(0.1f, 1f)]
        private float restorationForFullNature = 0.5f;

        [SerializeField, Min(0.1f)]
        private float transitionSeconds = 2f;

        [Header("Diagnóstico: observar durante Play")]
        [SerializeField] private float restorationRead;
        [SerializeField] private float currentMix;

        private void Start()
        {
            if (industrialSource == null || natureSource == null ||
                industrialSource == natureSource)
            {
                Debug.LogError(
                    "[AudioManager] Asigna DOS AudioSources diferentes.", this);

                enabled = false;
                return;
            }

            PrepareSource(industrialSource, industrialClip);
            PrepareSource(natureSource, natureClip);

            ReadRestoration();
            currentMix = GetTargetMix();
            ApplyVolumes();

            if (industrialSource.clip != null)
                industrialSource.Play();

            if (natureSource.clip != null)
                natureSource.Play();
        }

        private void PrepareSource(AudioSource source, AudioClip clip)
        {
            source.Stop();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.mute = false;
            source.volume = 0f;

            // Este controlador ajusta directamente el volumen.
            source.outputAudioMixerGroup = null;

            if (clip != null)
                source.clip = clip;

            if (source.clip == null)
            {
                Debug.LogWarning(
                    $"[AudioManager] Falta una canción en {source.name}.",
                    source);
            }
        }

        private void Update()
        {
            ReadRestoration();

            currentMix = Mathf.MoveTowards(
                currentMix,
                GetTargetMix(),
                Time.deltaTime / Mathf.Max(0.1f, transitionSeconds));

            ApplyVolumes();
        }

        private void ReadRestoration()
        {
            if (EcosystemManager.Instance != null)
            {
                restorationRead =
                    EcosystemManager.Instance.RestorationLevel;
            }
        }

        private float GetTargetMix()
        {
            return Mathf.Clamp01(
                restorationRead /
                Mathf.Max(0.1f, restorationForFullNature));
        }

        private void ApplyVolumes()
        {
            industrialSource.volume =
                industrialMaxVolume * (1f - currentMix)*ExtincionInversa.Campaign.GamePreferences.Music*(Time.timeScale<=0?.35f:1);

            natureSource.volume =
                natureMaxVolume * currentMix*ExtincionInversa.Campaign.GamePreferences.Music*(Time.timeScale<=0?.35f:1);
        }
    }
}