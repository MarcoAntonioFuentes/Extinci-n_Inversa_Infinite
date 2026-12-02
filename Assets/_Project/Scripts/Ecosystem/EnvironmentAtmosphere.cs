using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ExtincionInversa.Ecosystem
{
    public class EnvironmentAtmosphere : MonoBehaviour
    {
        [Header("Post-procesado")]
        [SerializeField] private Volume postProcessVolume;
        [SerializeField] private float fogDensityAtStart = 0.02f;
        [SerializeField] private float fogDensityAtFullRestoration = 0f;
        [SerializeField] private float saturationAtStart = -60f;
        [SerializeField] private float saturationAtFullRestoration = 10f;

        [Header("Sol")]
        [SerializeField] private Light sunLight;
        [SerializeField] private Color sunColorAtStart = new Color(0.85f, 0.85f, 0.9f);
        [SerializeField] private Color sunColorAtFullRestoration = new Color(1f, 0.95f, 0.8f);
        [SerializeField] private float sunIntensityAtStart = 0.9f;
        [SerializeField] private float sunIntensityAtFullRestoration = 1.4f;

        [Header("Cielo (Skybox Procedural)")]
        [SerializeField] private Material skyboxMaterial;
        [SerializeField] private Color skyTintAtStart = new Color(0.43f, 0.45f, 0.47f);
        [SerializeField] private Color skyTintAtFullRestoration = new Color(0.4f, 0.65f, 0.95f);
        [SerializeField] private Color groundColorAtStart = new Color(0.2f, 0.18f, 0.14f);
        [SerializeField] private Color groundColorAtFullRestoration = new Color(0.35f, 0.45f, 0.25f);

        [Header("Luz ambiental (Gradient)")]
        [SerializeField] private Color ambientSkyAtStart = new Color(0.47f, 0.49f, 0.51f);
        [SerializeField] private Color ambientSkyAtFullRestoration = new Color(0.55f, 0.75f, 0.95f);
        [SerializeField] private Color ambientGroundAtStart = new Color(0.24f, 0.22f, 0.18f);
        [SerializeField] private Color ambientGroundAtFullRestoration = new Color(0.3f, 0.4f, 0.2f);

        private static readonly int SkyTintPropertyId = Shader.PropertyToID("_SkyTint");
        private static readonly int GroundColorPropertyId = Shader.PropertyToID("_GroundColor");

        private ColorAdjustments _colorAdjustments;

        private void Awake()
        {
            if (postProcessVolume != null && postProcessVolume.profile.TryGet(out ColorAdjustments colorAdjustments))
            {
                _colorAdjustments = colorAdjustments;
            }

            if (sunLight == null)
            {
                Debug.LogWarning($"[EnvironmentAtmosphere] No se asignó 'Sun Light' en {gameObject.name}.");
            }

            if (skyboxMaterial == null)
            {
                Debug.LogWarning($"[EnvironmentAtmosphere] No se asignó 'Skybox Material' en {gameObject.name}.");
            }
        }

        private void OnEnable()
        {
            if (EcosystemManager.Instance != null)
            {
                EcosystemManager.Instance.OnRestorationLevelChanged += HandleRestorationLevelChanged;
                HandleRestorationLevelChanged(EcosystemManager.Instance.RestorationLevel);
            }
        }

        private void OnDisable()
        {
            if (EcosystemManager.Instance != null)
            {
                EcosystemManager.Instance.OnRestorationLevelChanged -= HandleRestorationLevelChanged;
            }
        }

        private void HandleRestorationLevelChanged(float level)
        {
            UpdateFog(level);
            UpdateColorGrading(level);
            UpdateSun(level);
            UpdateSkybox(level);
            UpdateAmbientLight(level);
        }

        private void UpdateFog(float level)
        {
            RenderSettings.fogDensity = Mathf.Lerp(fogDensityAtStart, fogDensityAtFullRestoration, level);
        }

        private void UpdateColorGrading(float level)
        {
            if (_colorAdjustments == null) return;
            _colorAdjustments.saturation.value = Mathf.Lerp(saturationAtStart, saturationAtFullRestoration, level);
        }

        private void UpdateSun(float level)
        {
            if (sunLight == null) return;

            sunLight.color = Color.Lerp(sunColorAtStart, sunColorAtFullRestoration, level);
            sunLight.intensity = Mathf.Lerp(sunIntensityAtStart, sunIntensityAtFullRestoration, level);
        }

        private void UpdateSkybox(float level)
        {
            if (skyboxMaterial == null) return;

            skyboxMaterial.SetColor(SkyTintPropertyId, Color.Lerp(skyTintAtStart, skyTintAtFullRestoration, level));
            skyboxMaterial.SetColor(GroundColorPropertyId, Color.Lerp(groundColorAtStart, groundColorAtFullRestoration, level));
        }

        private void UpdateAmbientLight(float level)
        {
            RenderSettings.ambientSkyColor = Color.Lerp(ambientSkyAtStart, ambientSkyAtFullRestoration, level);
            RenderSettings.ambientGroundColor = Color.Lerp(ambientGroundAtStart, ambientGroundAtFullRestoration, level);
        }
    }
}