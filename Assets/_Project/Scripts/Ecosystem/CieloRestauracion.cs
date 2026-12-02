using UnityEngine;
using UnityEngine.Rendering;
using ExtincionInversa.Ecosystem;

namespace ExtincionInversa.Visuals
{
    public class CieloRestauracion : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private Material cieloMaterial;
        [SerializeField] private Light luzDelSol;

        [Header("Transición")]
        [SerializeField, Min(0.1f)]
        private float suavizado = 2f;

        [Header("Cielo")]
        [SerializeField]
        private Color cieloOscuro =
            new Color(0.32f, 0.32f, 0.34f);

        [SerializeField]
        private Color cieloClaro =
            new Color(0.50f, 0.60f, 0.72f);

        [SerializeField] private float exposicionOscura = 0.35f;
        [SerializeField] private float exposicionClara = 1.25f;

        [Header("Luz del sol")]
        [SerializeField] private float intensidadOscura = 0.35f;
        [SerializeField] private float intensidadClara = 1.2f;

        [Header("Paleta del ambiente inicial")]
        [SerializeField] private Color colorSolOscuro = new Color(0.72f, 0.76f, 0.84f);
        [SerializeField] private Color colorSolClaro = new Color(1f, 0.95f, 0.82f);
        [SerializeField] private Color ambienteCieloOscuro = new Color(0.18f, 0.20f, 0.24f);
        [SerializeField] private Color ambienteHorizonteOscuro = new Color(0.15f, 0.15f, 0.16f);
        [SerializeField] private Color ambienteSueloOscuro = new Color(0.09f, 0.09f, 0.10f);
        [SerializeField, Range(0f, 5f)] private float atmosferaOscura = 1.8f;

        [Header("Neblina")]
        [SerializeField] private bool usarNeblina = true;

        [SerializeField]
        private Color nieblaOscura =
            new Color(0.25f, 0.26f, 0.28f);

        [SerializeField]
        private Color nieblaClara =
            new Color(0.68f, 0.78f, 0.85f);

        [SerializeField] private float densidadOscura = 0.025f;
        [SerializeField] private float densidadClara = 0.003f;

        [Header("Diagnóstico: nivel de restauración")]
        [SerializeField, Range(0f, 1f)]
        private float nivelVisual;

        private Material _cieloInstancia;
        private Material _cieloAnterior;
        private float _velocidad;

        private void Start()
        {
            if (cieloMaterial == null ||
                cieloMaterial.shader == null ||
                cieloMaterial.shader.name != "Skybox/Procedural")
            {
                Debug.LogError(
                    "[CieloRestauracion] Asigna un material " +
                    "con shader Skybox/Procedural.", this);

                enabled = false;
                return;
            }

            // Copia independiente: no modifica el material del proyecto.
            _cieloAnterior = RenderSettings.skybox;
            _cieloInstancia = new Material(cieloMaterial);
            RenderSettings.skybox = _cieloInstancia;

            if (luzDelSol != null)
                RenderSettings.sun = luzDelSol;

            // Iluminación ambiental que podemos actualizar directamente.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = usarNeblina;
            RenderSettings.fogMode = FogMode.ExponentialSquared;

            nivelVisual = LeerRestauracion();
            AplicarAspecto();
        }

        private void Update()
        {
            if (_cieloInstancia == null) return;

            nivelVisual = Mathf.SmoothDamp(
                nivelVisual,
                LeerRestauracion(),
                ref _velocidad,
                suavizado);

            AplicarAspecto();
        }

        private float LeerRestauracion()
        {
            if (EcosystemManager.Instance == null)
                return 0f;

            return Mathf.Clamp01(
                EcosystemManager.Instance.RestorationLevel);
        }

        private void AplicarAspecto()
        {
            float t = Mathf.Clamp01(nivelVisual);

            _cieloInstancia.SetColor(
                "_SkyTint", Color.Lerp(cieloOscuro, cieloClaro, t));

            _cieloInstancia.SetColor(
                "_GroundColor",
                Color.Lerp(
                    new Color(0.16f, 0.17f, 0.18f),
                    new Color(0.36f, 0.40f, 0.32f), t));

            _cieloInstancia.SetFloat(
                "_Exposure",
                Mathf.Lerp(exposicionOscura, exposicionClara, t));

            _cieloInstancia.SetFloat(
                "_AtmosphereThickness", Mathf.Lerp(atmosferaOscura, 1f, t));

            if (luzDelSol != null)
            {
                luzDelSol.intensity = Mathf.Lerp(
                    intensidadOscura, intensidadClara, t);

                luzDelSol.color = Color.Lerp(
                    colorSolOscuro,
                    colorSolClaro, t);
            }

            RenderSettings.ambientSkyColor = Color.Lerp(
                ambienteCieloOscuro,
                new Color(0.58f, 0.68f, 0.80f), t);

            RenderSettings.ambientEquatorColor = Color.Lerp(
                ambienteHorizonteOscuro,
                new Color(0.43f, 0.47f, 0.39f), t);

            RenderSettings.ambientGroundColor = Color.Lerp(
                ambienteSueloOscuro,
                new Color(0.24f, 0.28f, 0.20f), t);

            if (usarNeblina)
            {
                RenderSettings.fogColor =
                    Color.Lerp(nieblaOscura, nieblaClara, t);

                RenderSettings.fogDensity =
                    Mathf.Lerp(densidadOscura, densidadClara, t);
            }
        }

        private void OnDestroy()
        {
            if (_cieloInstancia == null) return;

            if (RenderSettings.skybox == _cieloInstancia)
                RenderSettings.skybox = _cieloAnterior;

            Destroy(_cieloInstancia);
        }
    }
}