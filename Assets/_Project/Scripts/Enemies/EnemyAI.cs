using UnityEngine;
using UnityEngine.AI;
using ExtincionInversa.Player;

namespace ExtincionInversa.Enemies
{
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(EnemyController))]
    public class EnemyAI : MonoBehaviour
    {
        private enum AIState { Patrol, Chase, Attack }

        [Header("Patrulla")]
        [SerializeField] private float patrolSpeed = 2f;
        [SerializeField] private float waypointArrivalThreshold = 0.3f;
        [SerializeField] private Transform[] patrolPoints;

        [Header("Detección")]
        [SerializeField] private float detectionRadius = 8f;
        [SerializeField] private float chaseSpeed = 4f;

        [Header("Ataque")]
        [SerializeField] private float attackRange = 1.8f;
        [SerializeField] private float attackDamage = 10f;
        [SerializeField] private float attackCooldown = 1.5f;

        [Header("Animación de ataque")]
        [Tooltip("Componente CazadorAttackVisual del hijo Rastreador_Visual o Quebrantador_Visual.")]
        [SerializeField] private CazadorAttackVisual ataqueVisual;

        private NavMeshAgent _agent;
        private EnemyController _enemyController;
        private Transform _playerTransform;
        private PlayerHealth _playerHealth;
        private AIState _currentState = AIState.Patrol;
        private int _currentPatrolIndex;
        private float _attackTimer;
        private bool _strikePending;
        private float _strikeTimer;
        private float _strikeDuration;
        public bool IsPreparingStrike => isActiveAndEnabled && _strikePending && !_isBlockedByBarrier && AgentReady && _playerHealth && !_playerHealth.IsDead && _enemyController && _enemyController.CurrentState != EnemyController.EnemyState.Purified;
        public float StrikeRange => attackRange;
        public float StrikeConeDegrees => strikeCone;
        public float StrikeWindupProgress => _strikePending ? 1f-Mathf.Clamp01(_strikeTimer/Mathf.Max(.001f,_strikeDuration)) : 0f;
        [Header("Combate legible")]
        [SerializeField, Min(.1f)] private float fallbackWindup = .45f;
        [SerializeField, Range(20f, 180f)] private float strikeCone = 110f;
        [SerializeField, Min(1f)] private float facingSpeed = 360f;
        private ExcavatorEnemy _excavator;
        private bool AgentReady => _agent && _agent.enabled && _agent.isOnNavMesh;

        private bool _isBlockedByBarrier;
        private bool _legacyBarrierBlock;
        private readonly System.Collections.Generic.HashSet<UnityEngine.Object> _barrierSources = new System.Collections.Generic.HashSet<UnityEngine.Object>();
        public bool IsBlocked => _isBlockedByBarrier;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _enemyController = GetComponent<EnemyController>();
            _excavator = GetComponent<ExcavatorEnemy>();
            if (!GetComponent<EnemyAttackCue>()) gameObject.AddComponent<EnemyAttackCue>();
            // Prefer an explicit Inspector reference; otherwise use the visual child.
            if (ataqueVisual == null)
                ataqueVisual = GetComponentInChildren<CazadorAttackVisual>(true);
        }

        private void Start()
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                _playerTransform = playerObject.transform;
                _playerHealth = playerObject.GetComponent<PlayerHealth>();
            }
            else
            {
                Debug.LogWarning("[EnemyAI] No se encontró ningún GameObject con tag 'Player' en la escena.");
            }

            if (patrolPoints == null || patrolPoints.Length == 0)
                Debug.LogWarning($"[EnemyAI] {gameObject.name} no tiene Patrol Points asignados.");

            _agent.speed = patrolSpeed;
        }

        private void Update()
        {
            if (_enemyController.CurrentState == EnemyController.EnemyState.Purified)
            {
                if (AgentReady) _agent.isStopped = true;
                CancelarAnimacionAtaque();
                return;
            }

            if (Time.timeScale <= 0f) return;
            if (!AgentReady || _isBlockedByBarrier || !_playerTransform || !_playerHealth || _playerHealth.IsDead)
            {
                CancelarAnimacionAtaque();
                if (AgentReady) _agent.isStopped = true;
                return;
            }
            _attackTimer = Mathf.Max(0f, _attackTimer - Time.deltaTime);
            // A committed attack cannot snap around to follow a dodging player.
            if (_strikePending)
            {
                _agent.isStopped = true;
                _strikeTimer -= Time.deltaTime;
                if (_strikeTimer <= 0f) ResolveStrike();
                return;
            }

            float distanceToPlayer = Vector3.Distance(transform.position, _playerTransform.position);
            switch (_currentState)
            {
                case AIState.Patrol: TickPatrol(distanceToPlayer); break;
                case AIState.Chase: TickChase(distanceToPlayer); break;
                case AIState.Attack: TickAttack(distanceToPlayer); break;
            }
        }

        public void SetBlockedByBarrier(bool blocked)
        {
            _legacyBarrierBlock = blocked;
            ApplyBarrierBlock(_legacyBarrierBlock || _barrierSources.Count > 0);
        }

        public void SetBlockedByBarrier(UnityEngine.Object source, bool blocked)
        {
            if (ReferenceEquals(source, null)) return;
            if (blocked) _barrierSources.Add(source);
            else _barrierSources.Remove(source);
            _barrierSources.RemoveWhere(item => !item);
            ApplyBarrierBlock(_legacyBarrierBlock || _barrierSources.Count > 0);
        }

        private void ApplyBarrierBlock(bool blocked)
        {
            if (_isBlockedByBarrier == blocked) return;
            _isBlockedByBarrier = blocked;
            if (blocked)
            {
                if (AgentReady) _agent.isStopped = true;
                CancelarAnimacionAtaque();
                Debug.Log($"[EnemyAI] {gameObject.name} quedó bloqueado por una barrera.");
            }
            else
            {
                if (AgentReady) _agent.isStopped = false;
                Debug.Log($"[EnemyAI] {gameObject.name} fue liberado de la barrera.");
            }
        }

        private void TickPatrol(float distanceToPlayer)
        {
            if (distanceToPlayer <= detectionRadius)
            {
                EnterChase(); return;
            }
            if (patrolPoints == null || patrolPoints.Length == 0) return;
            if (!patrolPoints[_currentPatrolIndex])
            {
                _currentPatrolIndex = (_currentPatrolIndex + 1) % patrolPoints.Length;
                return;
            }
            _agent.isStopped = false;
            _agent.SetDestination(patrolPoints[_currentPatrolIndex].position);
            if (!_agent.pathPending && _agent.remainingDistance <= waypointArrivalThreshold)
                _currentPatrolIndex = (_currentPatrolIndex + 1) % patrolPoints.Length;
        }

        private void TickChase(float distanceToPlayer)
        {
            if (distanceToPlayer <= attackRange)
            {
                EnterAttack(); return;
            }
            if (distanceToPlayer > detectionRadius * 1.5f)
            {
                EnterPatrol(); return;
            }
            _agent.isStopped = false;
            _agent.SetDestination(_playerTransform.position);
        }

        private void TickAttack(float distanceToPlayer)
        {
            if (distanceToPlayer > attackRange)
            {
                EnterChase(); return;
            }
            _agent.isStopped = true;
            Vector3 direction = _playerTransform.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > .001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(direction), facingSpeed * Time.deltaTime);
            if (_attackTimer > 0f || Vector3.Angle(transform.forward, direction) > 15f) return;

            // Damage follows the visible strike, instead of the first wind-up frame.
            bool animated = ataqueVisual != null && ataqueVisual.TryPlayAttack();
            float duration = animated ? Mathf.Max(.2f, ataqueVisual.duration) : fallbackWindup * 2f;
            _strikeTimer = animated ? duration * .52f : fallbackWindup;
            _strikeDuration = _strikeTimer;
            _attackTimer = Mathf.Max(attackCooldown, duration + .15f);
            _strikePending = true;
        }

        private void ResolveStrike()
        {
            _strikePending = false;
            bool heavy = ataqueVisual != null && (ataqueVisual.style == CazadorAttackVisual.AttackStyle.Axe ||
                ataqueVisual.name.ToLowerInvariant().Contains("quebrantador"));
            ForestSfx.Play(_excavator ? "machine_strike" : heavy ? "axe_swing" : "crossbow",
                transform.position, heavy ? .42f : .34f, 105);
            if (!_playerHealth || _playerHealth.IsDead || _isBlockedByBarrier ||
                _enemyController.CurrentState == EnemyController.EnemyState.Purified) return;
            Vector3 delta = _playerTransform.position - transform.position;
            if (delta.magnitude > attackRange) return;
            delta.y = 0f;
            if (delta.sqrMagnitude > .001f && Vector3.Angle(transform.forward, delta) > strikeCone * .5f) return;
            if (!HasClearStrikePath()) return;
            _playerHealth.TakeDamage(attackDamage);
        }

        private bool HasClearStrikePath()
        {
            Vector3 origin = transform.position + Vector3.up;
            Vector3 target = _playerTransform.position + Vector3.up;
            Vector3 delta = target - origin;
            if (delta.sqrMagnitude < .001f) return true;
            foreach (var hit in Physics.RaycastAll(origin, delta.normalized, delta.magnitude, ~0,
                QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(transform) || hit.transform.IsChildOf(_playerTransform)) continue;
                return false;
            }
            return true;
        }

        private void EnterPatrol()
        {
            _currentState = AIState.Patrol;
            _agent.speed = patrolSpeed;
        }
        private void EnterChase()
        {
            _currentState = AIState.Chase;
            _agent.speed = chaseSpeed;
        }
        private void EnterAttack()
        {
            _currentState = AIState.Attack;
            // Keep recovery when a target briefly leaves and re-enters range.
        }
        private void CancelarAnimacionAtaque()
        {
            _strikePending = false;
            if (ataqueVisual != null && ataqueVisual.IsAttacking)
                ataqueVisual.CancelAttack();
        }
        private void OnDisable() { CancelarAnimacionAtaque(); }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectionRadius);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }
    }
}
