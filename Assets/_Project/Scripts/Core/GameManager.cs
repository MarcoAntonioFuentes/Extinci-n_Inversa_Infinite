using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using ExtincionInversa.Player;
using ExtincionInversa.Ecosystem;
using ExtincionInversa.Animals;

namespace ExtincionInversa.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public enum GameState
        {
            Playing,
            Victory,
            Defeat
        }

        [Header("Flujo de nivel")]
        [SerializeField] private float restartDelayOnDeath = 2f;
        [SerializeField] private bool freezeTimeOnVictory = true;
        [SerializeField] private float victoryToResultsDelay = 2.5f;
        [SerializeField] private string resultsSceneName = "Results";

        public event Action<GameState> OnGameStateChanged;
        public GameState CurrentState { get; private set; } = GameState.Playing;

        private PlayerHealth _playerHealth;
        private EcosystemManager _ecosystem;
        private bool _initialized;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[GameManager] Ya existe una instancia en la escena. Destruyendo duplicado.");
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnEnable()
        {
            // On the first activation, wait for Start so every active Awake has run.
            if (_initialized) SubscribeToEvents();
        }

        private void SubscribeToEvents()
        {
            UnsubscribeFromEvents();
            _ecosystem = EcosystemManager.Instance;
            if (_ecosystem != null)
                _ecosystem.OnVictoryThresholdReached += HandleVictory;
            else
                Debug.LogWarning("[GameManager] No hay EcosystemManager activo.", this);

            if (_playerHealth != null)
                _playerHealth.OnDeath += HandleDefeat;
        }

        private void UnsubscribeFromEvents()
        {
            if (_ecosystem != null)
                _ecosystem.OnVictoryThresholdReached -= HandleVictory;
            _ecosystem = null;

            if (_playerHealth != null)
                _playerHealth.OnDeath -= HandleDefeat;
        }

        private void OnDisable()
        {
            UnsubscribeFromEvents();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            if (Instance != this) return;
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                _playerHealth = playerObject.GetComponent<PlayerHealth>();
                if (_playerHealth == null)
                {
                    Debug.LogWarning("[GameManager] El GameObject 'Player' no tiene PlayerHealth.");
                }
            }
            else
            {
                Debug.LogWarning("[GameManager] No se encontró ningún GameObject con tag 'Player'.");
            }

            _initialized = true;
            SubscribeToEvents();
            SetState(GameState.Playing);
            Time.timeScale = 1f;
        }

        private void HandleDefeat()
        {
            if (CurrentState != GameState.Playing) return;

            SetState(GameState.Defeat);
            Debug.Log($"[GameManager] Derrota. Reiniciando nivel en {restartDelayOnDeath}s...");
            Invoke(nameof(RestartLevel), restartDelayOnDeath);
        }

        private void HandleVictory()
        {
            if (CurrentState != GameState.Playing) return;

            SetState(GameState.Victory);
            Debug.Log("[GameManager] Victoria. Capturando estadísticas...");

            CaptureSessionStats();

            if (freezeTimeOnVictory && !ExtincionInversa.Campaign.CampaignDirector.Instance)
            {
                Time.timeScale = 0f;
            }

            StartCoroutine(GoToResultsAfterDelay());
        }

        private void CaptureSessionStats()
        {
            if (EcosystemManager.Instance != null)
            {
                GameSessionStats.RestorationLevel = EcosystemManager.Instance.RestorationLevel;
                GameSessionStats.EnemiesPurified = EcosystemManager.Instance.PurifiedEnemiesCount;
            }

            if (AnimalRescue.Instance != null)
            {
                GameSessionStats.AnimalsRescued = AnimalRescue.Instance.RescuedCount;
                GameSessionStats.TotalAnimals = AnimalRescue.Instance.TotalRegistered;
            }

            if (EcosystemManager.Instance != null)
            {
                GameSessionStats.BiodiversityIndex = EcosystemManager.Instance.CalculateBiodiversityIndex(
                    GameSessionStats.AnimalsRescued, GameSessionStats.TotalAnimals);
            }
        }

        private IEnumerator GoToResultsAfterDelay()
        {
            // La pantalla de victoria debe avanzar incluso con el juego pausado.
            yield return new WaitForSecondsRealtime(Mathf.Max(0f, victoryToResultsDelay));
            GoToResults();
        }

        private void GoToResults()
        {
            Time.timeScale = 1f;
            if(ExtincionInversa.Campaign.CampaignDirector.Instance)
            {
                ExtincionInversa.Campaign.CampaignDirector.Instance.CompleteChapter();return;
            }
            SceneManager.LoadScene(resultsSceneName);
        }

        private void SetState(GameState newState)
        {
            CurrentState = newState;
            OnGameStateChanged?.Invoke(newState);
        }

        public void RestartLevel()
        {
            if(ExtincionInversa.Campaign.CampaignDirector.Instance)ExtincionInversa.Campaign.CampaignProgress.Load();
            Time.timeScale = 1f;
            Scene currentScene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(currentScene.name);
        }
    }
}
