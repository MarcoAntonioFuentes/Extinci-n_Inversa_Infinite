using UnityEngine;

namespace ExtincionInversa.Enemies
{
    [RequireComponent(typeof(EnemyHealth))]
    public class EnemyController : MonoBehaviour
    {
        // La Fase 5 añadirá: Patrol, Alert, Attack, Blocked.
        public enum EnemyState
        {
            Active,
            Purified
        }

        public EnemyState CurrentState { get; private set; } = EnemyState.Active;

        private EnemyHealth _enemyHealth;
        private Collider _collider;

        private void Awake()
        {
            _enemyHealth = GetComponent<EnemyHealth>();
            _collider = GetComponent<Collider>();
        }

        private void OnEnable()
        {
            _enemyHealth.OnFullyPurified += HandleFullyPurified;
        }

        private void OnDisable()
        {
            _enemyHealth.OnFullyPurified -= HandleFullyPurified;
        }

        private void HandleFullyPurified()
        {
            if (CurrentState == EnemyState.Purified) return;

            CurrentState = EnemyState.Purified;

            // Desactiva la interacción de combate. El aspecto visual completo
            // (raíces, musgo, flores, absorción) lo controla PurificationSystem.
            if (_collider != null)
            {
                _collider.enabled = false;
            }

            Debug.Log($"[EnemyController] {gameObject.name} entró en estado Purified.");
        }
    }
}