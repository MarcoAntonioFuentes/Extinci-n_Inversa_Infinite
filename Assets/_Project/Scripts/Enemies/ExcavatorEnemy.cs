using UnityEngine;

namespace ExtincionInversa.Enemies
{
    [RequireComponent(typeof(EnemyHealth))]
    [RequireComponent(typeof(EnemyAI))]
    public class ExcavatorEnemy : MonoBehaviour
    {
        private EnemyHealth _enemyHealth;
        private EnemyAI _enemyAI;

        private void Awake()
        {
            _enemyHealth = GetComponent<EnemyHealth>();
            _enemyAI = GetComponent<EnemyAI>();
        }

        private void OnEnable()
        {
            _enemyHealth.CanBeDamaged = IsVulnerable;
        }

        private void OnDisable()
        {
            _enemyHealth.CanBeDamaged = null;
        }

        private bool IsVulnerable()
        {
            // La excavadora solo puede ser purificada mientras está bloqueada
            // por una Barrera de Espinas (EnemyAI.IsBlocked, agregado en la Fase 12).
            return _enemyAI.IsBlocked;
        }
    }
}