using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ExtincionInversa.Ecosystem
{
    public class VegetationController : MonoBehaviour
    {
        [Header("Terreno")]
        [SerializeField] private Material groundMaterial;
        [SerializeField] private Terrain groundTerrain;

        [Header("Vegetación (pool)")]
        [SerializeField] private GameObject[] vegetationPrefabs;
        [SerializeField, Min(1)] private int poolSizePerPrefab = 30;
        [SerializeField, Min(1)] private int spawnCountPerZone = 6;
        [SerializeField, Min(0.1f)] private float spawnJitterRadius = 5f;

        [Header("Distribución")]
        [SerializeField, Min(0.1f)]
        private float minimumSpacing = 1.5f;

        [SerializeField, Range(0f, 60f)]
        private float maximumSlope = 35f;

        [Header("Aparición")]
        [SerializeField, Min(0f)] private float growthDuration = 1.2f;

        private static readonly int LifeAmountPropertyId =
            Shader.PropertyToID("_LifeAmount");

        private sealed class Plant
        {
            public GameObject Object;
            public Vector3 OriginalScale;
        }

        private readonly List<Plant> _pool = new List<Plant>();
        private readonly List<Vector3> _occupiedPositions =
            new List<Vector3>();

        private EcosystemManager _ecosystem;
        private TerrainCollider _terrainCollider;
        private Coroutine _connectionRoutine;

        private void Awake()
        {
            if (groundTerrain != null)
                _terrainCollider =
                    groundTerrain.GetComponent<TerrainCollider>();

            BuildPool();
        }

        private void OnEnable()
        {
            _connectionRoutine = StartCoroutine(ConnectToEcosystem());
        }

        private IEnumerator ConnectToEcosystem()
        {
            // Espera a que termine Awake en los objetos de la escena.
            yield return null;

            while (EcosystemManager.Instance == null)
                yield return null;

            _ecosystem = EcosystemManager.Instance;

            _ecosystem.OnRestorationLevelChanged +=
                HandleRestorationLevelChanged;

            _ecosystem.OnZoneRestored += HandleZoneRestored;

            HandleRestorationLevelChanged(_ecosystem.RestorationLevel);
            _connectionRoutine = null;
        }

        private void OnDisable()
        {
            if (_connectionRoutine != null)
            {
                StopCoroutine(_connectionRoutine);
                _connectionRoutine = null;
            }

            if (_ecosystem != null)
            {
                _ecosystem.OnRestorationLevelChanged -=
                    HandleRestorationLevelChanged;

                _ecosystem.OnZoneRestored -= HandleZoneRestored;
                _ecosystem = null;
            }

            StopAllCoroutines();

            // Si se interrumpe el crecimiento, completa su escala.
            foreach (Plant plant in _pool)
            {
                if (plant.Object != null && plant.Object.activeSelf)
                    plant.Object.transform.localScale = plant.OriginalScale;
            }
        }

        private void BuildPool()
        {
            if (vegetationPrefabs == null)
                return;

            foreach (GameObject prefab in vegetationPrefabs)
            {
                if (prefab == null)
                    continue;

                for (int i = 0; i < Mathf.Max(1, poolSizePerPrefab); i++)
                {
                    GameObject instance = Instantiate(prefab, transform);
                    instance.SetActive(false);

                    _pool.Add(new Plant
                    {
                        Object = instance,
                        OriginalScale = instance.transform.localScale
                    });
                }
            }

            if (_pool.Count == 0)
                Debug.LogWarning(
                    "[VegetationController] Asigna los prefabs de vegetación.",
                    this);
        }

        private void HandleRestorationLevelChanged(float newLevel)
        {
            if (groundMaterial == null)
                return;

            if (groundMaterial.HasProperty(LifeAmountPropertyId))
                groundMaterial.SetFloat(
                    LifeAmountPropertyId, Mathf.Clamp01(newLevel));
        }

        private void HandleZoneRestored(Vector3 position, float radius)
        {
            if (groundTerrain == null || _terrainCollider == null)
            {
                Debug.LogWarning(
                    "[VegetationController] Asigna Ground Terrain " +
                    "con su Terrain Collider habilitado.",
                    this);
                return;
            }

            float areaRadius = Mathf.Min(
                Mathf.Max(0f, radius),
                Mathf.Max(0f, spawnJitterRadius));

            for (int i = 0; i < spawnCountPerZone; i++)
            {
                if (!TryFindGroundPosition(
                    position, areaRadius, out Vector3 groundPosition))
                    continue;

                Plant plant = GetRandomAvailablePlant();

                if (plant == null)
                {
                    Debug.LogWarning(
                        "[VegetationController] Pool agotado. " +
                        "Aumenta Pool Size Per Prefab.",
                        this);
                    return;
                }

                Transform plantTransform = plant.Object.transform;

                plantTransform.position = groundPosition;
                plantTransform.rotation = Quaternion.Euler(
                    0f, Random.Range(0f, 360f), 0f);

                plantTransform.localScale =
                    growthDuration > 0f
                    ? plant.OriginalScale * 0.01f
                    : plant.OriginalScale;

                _occupiedPositions.Add(groundPosition);
                plant.Object.SetActive(true);

                if (growthDuration > 0f)
                    StartCoroutine(Grow(plant));
            }
        }

        private bool TryFindGroundPosition(
            Vector3 center, float radius, out Vector3 result)
        {
            result = Vector3.zero;

            if (!_terrainCollider.enabled ||
                !groundTerrain.gameObject.activeInHierarchy)
                return false;

            Bounds bounds = _terrainCollider.bounds;
            float rayHeight = bounds.max.y + 5f;
            float rayLength = bounds.size.y + 10f;

            for (int attempt = 0; attempt < 24; attempt++)
            {
                Vector2 offset = Random.insideUnitCircle * radius;

                Vector3 origin = new Vector3(
                    center.x + offset.x,
                    rayHeight,
                    center.z + offset.y);

                // Solo consulta el terreno: no enemigos ni sus colliders.
                Ray ray = new Ray(origin, Vector3.down);

                if (!_terrainCollider.Raycast(
                    ray, out RaycastHit hit, rayLength))
                    continue;

                if (Vector3.Angle(hit.normal, Vector3.up) > maximumSlope)
                    continue;

                bool tooClose = false;

                foreach (Vector3 occupied in _occupiedPositions)
                {
                    Vector2 difference = new Vector2(
                        occupied.x - hit.point.x,
                        occupied.z - hit.point.z);

                    if (difference.sqrMagnitude <
                        minimumSpacing * minimumSpacing)
                    {
                        tooClose = true;
                        break;
                    }
                }

                if (tooClose)
                    continue;

                result = hit.point;
                return true;
            }

            return false;
        }

        private Plant GetRandomAvailablePlant()
        {
            // Selección aleatoria entre todas las plantas disponibles.
            Plant selected = null;
            int availableCount = 0;

            foreach (Plant plant in _pool)
            {
                if (plant.Object == null || plant.Object.activeSelf)
                    continue;

                availableCount++;

                if (Random.Range(0, availableCount) == 0)
                    selected = plant;
            }

            return selected;
        }

        private IEnumerator Grow(Plant plant)
        {
            float duration = Mathf.Max(0.01f, growthDuration);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                if (plant.Object == null || !plant.Object.activeSelf)
                    yield break;

                elapsed += Time.deltaTime;

                float t = Mathf.SmoothStep(
                    0f, 1f, Mathf.Clamp01(elapsed / duration));

                plant.Object.transform.localScale =
                    plant.OriginalScale * Mathf.Lerp(0.01f, 1f, t);

                yield return null;
            }

            if (plant.Object != null)
                plant.Object.transform.localScale = plant.OriginalScale;
        }
    }
}