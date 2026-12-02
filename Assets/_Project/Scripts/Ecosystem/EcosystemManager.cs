using System;
using System.Collections.Generic;
using UnityEngine;
using ExtincionInversa.Combat;

namespace ExtincionInversa.Ecosystem
{
    public class EcosystemManager : MonoBehaviour
    {
        public static EcosystemManager Instance { get; private set; }

        public struct RestorationZone
        {
            public Vector3 Position;
            public float Radius;
        }

        [Header("Restauración global")]
        [SerializeField] private float restorationPerPurification = 0.1f;
        [SerializeField] private float restorationPerAnimalRescue = 0.05f;
        [SerializeField, Range(0f, 1f)] private float victoryThreshold = 0.8f;

        [Header("Depuración (solo para pruebas en esta fase)")]
        [SerializeField] private float debugRestorationAmount = 0.1f;

        public event Action<float> OnRestorationLevelChanged;
        public event Action OnVictoryThresholdReached;
        public event Action<Vector3, float> OnZoneRestored;

        public float RestorationLevel { get; private set; }
        public float VictoryThreshold => victoryThreshold;
        public int PurifiedEnemiesCount { get; private set; }

        private readonly List<RestorationZone> _restoredZones = new List<RestorationZone>();
        public IReadOnlyList<RestorationZone> RestoredZones => _restoredZones;

        private bool _victoryTriggered;
        public Func<bool> VictoryGate;
        public void ReevaluateVictory()
        {
            if(!_victoryTriggered && RestorationLevel>=victoryThreshold && (VictoryGate==null||VictoryGate()))
            {
                _victoryTriggered=true;OnVictoryThresholdReached?.Invoke();
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[EcosystemManager] Ya existe una instancia en la escena. Destruyendo duplicado.");
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnEnable()
        {
            PurificationSystem.OnPurificationComplete += HandlePurificationComplete;
        }

        private void OnDisable()
        {
            PurificationSystem.OnPurificationComplete -= HandlePurificationComplete;
        }

        private void HandlePurificationComplete(Vector3 position, float radius)
        {
            PurifiedEnemiesCount++;
            RegisterRestoration(position, radius, restorationPerPurification);
        }

        public void NotifyAnimalRescued(Vector3 position)
        {
            RegisterRestoration(position, 3f, restorationPerAnimalRescue);
        }

        public float CalculateBiodiversityIndex(int animalsRescued, int totalAnimals)
        {
            float animalRatio = totalAnimals > 0 ? (float)animalsRescued / totalAnimals : 0f;
            return Mathf.Clamp01((RestorationLevel * 0.6f) + (animalRatio * 0.4f));
        }

        private void RegisterRestoration(Vector3 position, float radius, float amount)
        {
            _restoredZones.Add(new RestorationZone { Position = position, Radius = radius });

            RestorationLevel = Mathf.Clamp01(RestorationLevel + amount);
            Debug.Log($"[EcosystemManager] Restauración +{amount:P0}. Nivel actual: {RestorationLevel:P0}");

            OnRestorationLevelChanged?.Invoke(RestorationLevel);
            OnZoneRestored?.Invoke(position, radius);

            ReevaluateVictory();
        }

        [ContextMenu("DEBUG: Agregar restauración manual")]
        private void DebugAddRestoration()
        {
            RegisterRestoration(transform.position, 5f, debugRestorationAmount);
        }

        [ContextMenu("DEBUG: Reiniciar nivel de restauración")]
        private void DebugReset()
        {
            RestorationLevel = 0f;
            PurifiedEnemiesCount = 0;
            _victoryTriggered = false;
            _restoredZones.Clear();
            OnRestorationLevelChanged?.Invoke(RestorationLevel);
            Debug.Log("[EcosystemManager] Nivel de restauración reiniciado a 0.");
        }
    }
}
