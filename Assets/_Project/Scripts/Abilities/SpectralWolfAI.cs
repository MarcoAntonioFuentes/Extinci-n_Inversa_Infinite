using UnityEngine;
using UnityEngine.AI;
using ExtincionInversa.Enemies;

namespace ExtincionInversa.Abilities
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class SpectralWolfAI : MonoBehaviour
    {
        [Header("Comportamiento")]
        [SerializeField] private float searchRadius = 12f;
        [SerializeField] private float attackRange = 1.5f;
        [SerializeField] private float purificationBurstDamage = 15f;
        [SerializeField] private float lifetimeIfNoTarget = 5f;
        [SerializeField] private float moveSpeed = 6f;

        [Header("Animación del lobo")]
        [SerializeField] private SpiritWolfMotion wolfVisual;

        private NavMeshAgent _agent;
        private EnemyController _targetEnemy;
        private bool _attackDelivered;
        private NavMeshPath _candidatePath;
        private float _nextSearch, _expiresAt, _idleUntil;
        public EnemyController Target => _targetEnemy;
        private bool AgentReady => _agent != null && _agent.enabled && _agent.isOnNavMesh;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _agent.speed = moveSpeed;
            _agent.stoppingDistance = Mathf.Min(_agent.stoppingDistance, attackRange * .7f);
            _candidatePath = new NavMeshPath();

            if (wolfVisual == null)
            {
                wolfVisual =
                    GetComponentInChildren<SpiritWolfMotion>(true);
            }

            if (wolfVisual != null)
            {
                // La carrera observa el movimiento de este objeto.
                wolfVisual.movementSource = transform;
            }
            else
            {
                Debug.LogWarning(
                    "[SpectralWolfAI] No se encontró SpiritWolfMotion. " +
                    "Añade Azhur como hijo del prefab que invoca la habilidad.",
                    this
                );
            }
        }

        private void Start()
        {
            _expiresAt = Time.time + Mathf.Max(12f, lifetimeIfNoTarget);
            _idleUntil = Time.time + Mathf.Max(.1f, lifetimeIfNoTarget);
        }

        private bool IsValid(EnemyController enemy)
        {
            if (!enemy || !enemy.isActiveAndEnabled || enemy.CurrentState == EnemyController.EnemyState.Purified) return false;
            var health = enemy.GetComponent<EnemyHealth>();
            return health && !health.IsPurified;
        }

        private bool TryPath(EnemyController enemy)
        {
            if (!AgentReady || !IsValid(enemy)) return false;
            var filter = new NavMeshQueryFilter { agentTypeID = _agent.agentTypeID, areaMask = _agent.areaMask };
            if (!NavMesh.SamplePosition(enemy.transform.position, out var hit, 2f, filter)) return false;
            return _agent.CalculatePath(hit.position, _candidatePath) && _candidatePath.status == NavMeshPathStatus.PathComplete;
        }

        private void Update()
        {
            if (_attackDelivered || Time.timeScale <= 0f) return;
            if (Time.time >= _expiresAt) { Destroy(gameObject); return; }
            if (Time.time >= _nextSearch)
            {
                _nextSearch = Time.time + .25f;
                if (!TryPath(_targetEnemy))
                {
                    _targetEnemy = FindNearestActiveEnemy();
                    if (_targetEnemy) TryPath(_targetEnemy);
                }
                if (_targetEnemy && AgentReady)
                {
                    _agent.isStopped = false;
                    _agent.SetPath(_candidatePath);
                    _idleUntil = Time.time + Mathf.Max(.1f, lifetimeIfNoTarget);
                }
                else if (AgentReady) _agent.ResetPath();
            }
            if (!IsValid(_targetEnemy))
            {
                if (Time.time >= _idleUntil) Destroy(gameObject);
                return;
            }
            if (!AgentReady) return;
            // NavMesh raycast prevents biting through a navigation obstacle.
            if (Vector3.Distance(transform.position, _targetEnemy.transform.position) <= attackRange
                && !_agent.Raycast(_targetEnemy.transform.position, out var obstruction)) DeliverAttack();
        }

        private void DeliverAttack()
        {
            if (_attackDelivered || !IsValid(_targetEnemy))
                return;

            _attackDelivered = true;
            ForestSfx.Play("wolf_bite",transform.position,.44f,65);

            if (_agent.enabled && _agent.isOnNavMesh)
            {
                _agent.isStopped = true;
            }

            float disappearanceDelay = 0.5f;

            if (wolfVisual != null &&
                wolfVisual.isActiveAndEnabled)
            {
                wolfVisual.PlayAttack();

                // Deja terminar el gesto antes de desaparecer.
                disappearanceDelay = Mathf.Max(
                    disappearanceDelay,
                    wolfVisual.biteDuration + 0.15f
                );
            }

            if (_targetEnemy != null)
            {
                EnemyHealth enemyHealth =
                    _targetEnemy.GetComponent<EnemyHealth>();

                if (enemyHealth != null)
                {
                    enemyHealth.TakeDamage(
                        purificationBurstDamage
                    );

                    Debug.Log(
                        $"[SpectralWolfAI] Lobo golpeó a " +
                        $"{_targetEnemy.name} con " +
                        $"{purificationBurstDamage} de purificación."
                    );
                }
            }

            Destroy(gameObject, disappearanceDelay);
        }

        private EnemyController FindNearestActiveEnemy()
        {
            EnemyController nearest = null;
            float nearestDistance = searchRadius;
            foreach (var enemy in FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
            {
                if (!IsValid(enemy)) continue;
                float distance = Vector3.Distance(transform.position, enemy.transform.position);
                if (distance > nearestDistance || !TryPath(enemy)) continue;
                nearestDistance = distance;
                nearest = enemy;
            }
            return nearest;
        }
    }
}
