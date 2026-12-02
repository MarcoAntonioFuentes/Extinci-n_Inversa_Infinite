using System;
using UnityEngine;
using UnityEngine.AI;

namespace ExtincionInversa.Animals
{
    public class TrappedAnimal : MonoBehaviour
    {
        public enum AnimalState
        {
            Trapped,
            Freed
        }

        [Header("Visual de la trampa/jaula")]
        [SerializeField] private GameObject cageVisual;

        [Header("Huida post-rescate")]
        [SerializeField] private float fleeDistance = 6f;
        [SerializeField] private float fleeSpeed = 3.5f;

        public event Action<TrappedAnimal> OnFreed;

        public AnimalState State { get; private set; } = AnimalState.Trapped;
        public bool IsTrapped => State == AnimalState.Trapped;

        private NavMeshAgent _agent;
        private Collider _bodyCollider;
        private NavMeshPath _path;
        private Transform _player;
        private Vector3 _home;
        private float _nextWander;
        private bool _escaping;
        private bool _wandering;
        private float _wanderUntil;
        private float _escapeUntil;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _bodyCollider = GetComponent<Collider>();
            _path = new NavMeshPath();

            if (_agent != null)
            {
                _agent.enabled = false; // el animal no se mueve mientras está atrapado
            }
        }

        private void Start()
        {
            AnimalRescue.Instance?.RegisterAnimal(this);
        }

        public void Free()
        {
            if (State == AnimalState.Freed) return;

            State = AnimalState.Freed;

            if (cageVisual != null)
            {
                cageVisual.SetActive(false);
            }

            if (_bodyCollider != null)
            {
                _bodyCollider.enabled = false;
            }

            Debug.Log($"[TrappedAnimal] {gameObject.name} fue liberado.");

            // Notifica el rescate antes de iniciar el movimiento.
            OnFreed?.Invoke(this);

            StartFleeing();
        }

        private void StartFleeing()
        {
            // A single navigation owner; the visual component only animates the rescue.
            foreach (var visual in GetComponentsInChildren<FaunaRescateVisual>())
            {
                bool old = visual.iniciarHuida;
                visual.iniciarHuida = false;
                visual.Liberar();
                visual.iniciarHuida = old;
            }
            if (!_agent) return;
            _agent.enabled = true;
            if (!_agent.isOnNavMesh) { _agent.enabled = false; return; }
            var player = GameObject.FindGameObjectWithTag("Player");
            _player = player ? player.transform : null;
            Vector3 away = _player ? transform.position - _player.position : transform.forward;
            away.y = 0;
            if (away.sqrMagnitude < .01f) away = transform.forward;
            _agent.speed = Mathf.Max(.1f, fleeSpeed);
            _agent.acceleration = 6f;
            _agent.angularSpeed = 180f;
            _agent.stoppingDistance = .35f;
            _agent.autoBraking = true;
            _home = transform.position;
            _escaping = ChoosePath(away.normalized, Mathf.Max(2f, fleeDistance), false);
            _escapeUntil = Time.time + 12f;
            _nextWander = Time.time + 4f;
            if (!_escaping) BeginRest();
        }

        bool ChoosePath(Vector3 direction, float distance, bool roaming)
        {
            for (int attempt = 0; attempt < 12; attempt++)
            {
                float angle = attempt == 0 ? 0 : (attempt % 2 == 0 ? -1 : 1) * Mathf.Ceil(attempt / 2f) * 30f;
                Vector3 heading = Quaternion.Euler(0, angle, 0) * direction;
                Vector3 wanted = transform.position + heading * distance * (attempt < 7 ? 1f : .5f);
                var filter = new NavMeshQueryFilter { agentTypeID = _agent.agentTypeID, areaMask = _agent.areaMask };
                if (!NavMesh.SamplePosition(wanted, out NavMeshHit hit, 2f, filter)) continue;
                if (Vector3.Distance(hit.position, transform.position) < 1.2f) continue;
                if (roaming && Vector3.Distance(hit.position, _home) > 6f) continue;
                if (!_agent.CalculatePath(hit.position, _path) || _path.status != NavMeshPathStatus.PathComplete) continue;
                _agent.isStopped = false;
                return _agent.SetPath(_path);
            }
            return false;
        }

        private void BeginRest()
        {
            _escaping = false;
            _wandering = false;
            _agent.ResetPath();
            _agent.speed = Mathf.Max(.6f, fleeSpeed * .38f);
            _agent.acceleration = 3f;
            _agent.angularSpeed = 120f;
            _nextWander = Time.time + UnityEngine.Random.Range(2.5f, 5f);
        }

        private void Update()
        {
            if (State != AnimalState.Freed || Time.timeScale <= 0 || !_agent || !_agent.enabled || !_agent.isOnNavMesh) return;
            if (_agent.pathPending) return;
            bool arrived = !_agent.hasPath || _agent.remainingDistance <= _agent.stoppingDistance + .1f;
            // Let the agent finish braking before beginning its resting interval.
            bool settled = arrived && _agent.velocity.sqrMagnitude < .04f;
            if (_escaping)
            {
                if (!settled && Time.time < _escapeUntil) return;
                _home = transform.position;
                BeginRest();
                return;
            }
            if (_wandering)
            {
                if (!settled && Time.time < _wanderUntil) return;
                BeginRest();
                return;
            }
            if (Time.time < _nextWander) return;
            Vector2 random = UnityEngine.Random.insideUnitCircle;
            Vector3 heading = new Vector3(random.x, 0, random.y).normalized;
            if (heading.sqrMagnitude < .01f) heading = transform.forward;
            _wandering = ChoosePath(heading, UnityEngine.Random.Range(2f, 4f), true);
            if (_wandering) _wanderUntil = Time.time + 12f;
            else _nextWander = Time.time + UnityEngine.Random.Range(2.5f, 5f);
        }
    }
}
