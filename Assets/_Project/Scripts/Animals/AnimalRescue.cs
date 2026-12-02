using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ExtincionInversa.Combat;
using ExtincionInversa.Ecosystem;

namespace ExtincionInversa.Animals
{
    public class AnimalRescue : MonoBehaviour
    {
        public static AnimalRescue Instance { get; private set; }

        [Header("Interacción directa del jugador")]
        [SerializeField] private float interactRadius = 2.5f;

        [Header("Gratitud del bosque")]
        [SerializeField, Min(0f)] private float rescueHealing = 12f;
        public event Action<TrappedAnimal, float> OnRescueReward;
        public event Action<TrappedAnimal> OnDirectRescue;
        private readonly HashSet<TrappedAnimal> rewardedAnimals = new HashSet<TrappedAnimal>();

        // UIManager (fase futura) se suscribirá a esto para mostrar el contador.
        public event Action<int, int> OnAnimalRescuedCountChanged; // (rescued, total)

        public int RescuedCount { get; private set; }
        public int TotalRegistered { get; private set; }

        private readonly List<TrappedAnimal> _registeredAnimals = new List<TrappedAnimal>();

        private PlayerControls _controls;
        private Transform _playerTransform;
        private ExtincionInversa.Player.PlayerHealth _playerHealth;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[AnimalRescue] Ya existe una instancia en la escena. Destruyendo duplicado.");
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _controls = new PlayerControls();
        }

        private void OnEnable()
        {
            if (_controls == null) _controls = new PlayerControls();
            _controls.Player.Enable();
            _controls.Player.Interact.performed += OnInteractInput;

            PurificationSystem.OnPurificationComplete += HandlePurificationComplete;
        }

        private void OnDisable()
        {
            if (_controls != null)
            {
                _controls.Player.Interact.performed -= OnInteractInput;
                _controls.Player.Disable();
            }

            PurificationSystem.OnPurificationComplete -= HandlePurificationComplete;
        }

        private void OnDestroy()
        {
            foreach (var animal in _registeredAnimals)
                if (animal != null) animal.OnFreed -= HandleAnimalFreed;
            _controls?.Dispose();
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                _playerTransform = playerObject.transform;
                _playerHealth = playerObject.GetComponent<ExtincionInversa.Player.PlayerHealth>();
            }
            else
            {
                Debug.LogWarning("[AnimalRescue] No se encontró ningún GameObject con tag 'Player'.");
            }
        }

        public void RegisterAnimal(TrappedAnimal animal)
        {
            if (animal == null || !animal.IsTrapped || _registeredAnimals.Contains(animal)) return;

            _registeredAnimals.Add(animal);
            animal.OnFreed += HandleAnimalFreed;
            TotalRegistered++;

            OnAnimalRescuedCountChanged?.Invoke(RescuedCount, TotalRegistered);
        }

        private void HandleAnimalFreed(TrappedAnimal animal)
        {
            if (animal == null || !rewardedAnimals.Add(animal)) return;
            animal.OnFreed -= HandleAnimalFreed;
            RescuedCount++;
            float healed = 0f;
            if (_playerHealth != null && !_playerHealth.IsDead)
            {
                float before = _playerHealth.CurrentHealth;
                _playerHealth.Heal(Mathf.Max(0f, rescueHealing));
                healed = Mathf.Max(0f, _playerHealth.CurrentHealth - before);
            }
            if (healed > 0f && _playerHealth != null)
            {
                var effect = _playerHealth.GetComponent<RescueLifeVfx>();
                if (!effect) effect = _playerHealth.gameObject.AddComponent<RescueLifeVfx>();
                effect.PlayRecovery(healed);
            }
            OnRescueReward?.Invoke(animal, healed);

            Debug.Log($"[AnimalRescue] Progreso de rescate: {RescuedCount}/{TotalRegistered}.");

            if (EcosystemManager.Instance != null)
            {
                EcosystemManager.Instance.NotifyAnimalRescued(animal.transform.position);
            }

            OnAnimalRescuedCountChanged?.Invoke(RescuedCount, TotalRegistered);
        }

        private void HandlePurificationComplete(Vector3 position, float radius)
        {
            foreach (TrappedAnimal animal in _registeredAnimals)
            {
                if (animal == null || !animal.IsTrapped) continue;

                float distance = Vector3.Distance(position, animal.transform.position);
                if (distance <= radius)
                {
                    animal.Free();
                }
            }
        }

        private void OnInteractInput(InputAction.CallbackContext ctx)
        {
            TryFreeNearestAnimal();
        }

        public bool TryFreeNearestAnimal()
        {
            if (Time.timeScale <= 0f || (_playerHealth != null && _playerHealth.IsDead)) return false;
            var animal=FindNearestTrappedAnimal();if(!animal)return false;
            animal.Free();OnDirectRescue?.Invoke(animal);return true;
        }

        /// <summary>
        /// Consulta el animal atrapado más cercano dentro del radio de interacción, SIN liberarlo.
        /// Usado por UIManager para decidir si mostrar el prompt de interacción.
        /// </summary>
        public TrappedAnimal FindNearestTrappedAnimal()
        {
            if (_playerTransform == null) return null;

            TrappedAnimal nearest = null;
            float nearestDistance = interactRadius;

            foreach (TrappedAnimal animal in _registeredAnimals)
            {
                if (animal == null || !animal.IsTrapped) continue;

                float distance = Vector3.Distance(_playerTransform.position, animal.transform.position);
                if (distance <= nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = animal;
                }
            }

            return nearest;
        }
    }
}

