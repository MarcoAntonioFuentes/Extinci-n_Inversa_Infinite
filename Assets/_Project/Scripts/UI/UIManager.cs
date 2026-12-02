using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ExtincionInversa.Player;
using ExtincionInversa.Abilities;
using ExtincionInversa.Ecosystem;
using ExtincionInversa.Animals;

namespace ExtincionInversa.UI
{
    public class UIManager : MonoBehaviour
    {
        [Header("Vida")]
        [SerializeField] private Image healthFillImage;

        [Header("Restauración")]
        [SerializeField] private Image restorationFillImage;

        [Header("Animales")]
        [SerializeField] private TextMeshProUGUI animalCounterText;

        [Header("Biodiversidad")]
        [SerializeField] private TextMeshProUGUI biodiversityText;

        [Header("Habilidades")]
        [SerializeField] private AbilityIconUI wolfIconUI;
        [SerializeField] private AbilityIconUI barrierIconUI;
        [SerializeField] private AbilityData spectralWolfData;
        [SerializeField] private AbilityData thornBarrierData;

        [Header("Interacción")]
        [SerializeField] private GameObject interactionPromptObject;

        [Header("Victoria")]
        [SerializeField] private GameObject victoryScreenObject;

        private PlayerHealth _playerHealth;
        private PlayerAbilities _playerAbilities;

        private void Start()
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                _playerHealth = playerObject.GetComponent<PlayerHealth>();
                _playerAbilities = playerObject.GetComponent<PlayerAbilities>();
            }
            else
            {
                Debug.LogWarning("[UIManager] No se encontró ningún GameObject con tag 'Player'.");
            }

            SubscribeToEvents();
            InitializeVisualState();
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
        }

        private void SubscribeToEvents()
        {
            if (_playerHealth != null)
            {
                _playerHealth.OnHealthChanged += HandleHealthChanged;
            }

            if (_playerAbilities != null)
            {
                _playerAbilities.OnCooldownTick += HandleCooldownTick;
            }

            if (EcosystemManager.Instance != null)
            {
                EcosystemManager.Instance.OnRestorationLevelChanged += HandleRestorationLevelChanged;
                EcosystemManager.Instance.OnVictoryThresholdReached += HandleVictoryReached;
            }

            if (AnimalRescue.Instance != null)
            {
                AnimalRescue.Instance.OnAnimalRescuedCountChanged += HandleAnimalCountChanged;
            }
        }

        private void UnsubscribeFromEvents()
        {
            if (_playerHealth != null)
            {
                _playerHealth.OnHealthChanged -= HandleHealthChanged;
            }

            if (_playerAbilities != null)
            {
                _playerAbilities.OnCooldownTick -= HandleCooldownTick;
            }

            if (EcosystemManager.Instance != null)
            {
                EcosystemManager.Instance.OnRestorationLevelChanged -= HandleRestorationLevelChanged;
                EcosystemManager.Instance.OnVictoryThresholdReached -= HandleVictoryReached;
            }

            if (AnimalRescue.Instance != null)
            {
                AnimalRescue.Instance.OnAnimalRescuedCountChanged -= HandleAnimalCountChanged;
            }
        }

        private void InitializeVisualState()
        {
            if (_playerHealth != null)
            {
                HandleHealthChanged(_playerHealth.CurrentHealth, _playerHealth.MaxHealth);
            }

            if (EcosystemManager.Instance != null)
            {
                HandleRestorationLevelChanged(EcosystemManager.Instance.RestorationLevel);
            }

            if (AnimalRescue.Instance != null)
            {
                HandleAnimalCountChanged(AnimalRescue.Instance.RescuedCount, AnimalRescue.Instance.TotalRegistered);
            }

            if (interactionPromptObject != null)
            {
                interactionPromptObject.SetActive(false);
            }

            if (victoryScreenObject != null)
            {
                victoryScreenObject.SetActive(false);
            }
        }

        private void Update()
        {
            UpdateInteractionPrompt();
        }

        private void UpdateInteractionPrompt()
        {
            if (interactionPromptObject == null || AnimalRescue.Instance == null) return;

            bool hasNearbyAnimal = Time.timeScale > 0f && (_playerHealth == null || !_playerHealth.IsDead)
                && AnimalRescue.Instance.FindNearestTrappedAnimal() != null;
            if (interactionPromptObject.activeSelf != hasNearbyAnimal)
            {
                interactionPromptObject.SetActive(hasNearbyAnimal);
            }
        }

        private void HandleHealthChanged(float current, float max)
        {
            if (healthFillImage == null || max <= 0f) return;
            healthFillImage.fillAmount = current / max;
        }

        private void HandleRestorationLevelChanged(float level)
        {
            if (restorationFillImage != null)
            {
                restorationFillImage.fillAmount = level;
            }

            if (AnimalRescue.Instance != null)
            {
                UpdateBiodiversityDisplay(AnimalRescue.Instance.RescuedCount, AnimalRescue.Instance.TotalRegistered);
            }
        }

        private void HandleAnimalCountChanged(int rescued, int total)
        {
            if (animalCounterText != null)
            {
                animalCounterText.text = $"Animales: {rescued}/{total}";
            }

            UpdateBiodiversityDisplay(rescued, total);
        }

        private void UpdateBiodiversityDisplay(int animalsRescued, int totalAnimals)
        {
            if (biodiversityText == null || EcosystemManager.Instance == null) return;

            float index = EcosystemManager.Instance.CalculateBiodiversityIndex(animalsRescued, totalAnimals);
            biodiversityText.text = $"Biodiversidad: {index:P0}";
        }

        private void HandleCooldownTick(AbilityData data, float remainingSeconds)
        {
            if (data == spectralWolfData && wolfIconUI != null)
            {
                wolfIconUI.SetCooldownFraction(remainingSeconds / Mathf.Max(0.01f, spectralWolfData.cooldown));
            }
            else if (data == thornBarrierData && barrierIconUI != null)
            {
                barrierIconUI.SetCooldownFraction(remainingSeconds / Mathf.Max(0.01f, thornBarrierData.cooldown));
            }
        }

        private void HandleVictoryReached()
        {
            if (victoryScreenObject != null)
            {
                victoryScreenObject.SetActive(true);
            }
        }
    }
}