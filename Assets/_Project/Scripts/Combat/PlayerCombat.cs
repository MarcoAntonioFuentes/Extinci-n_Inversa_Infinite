using UnityEngine;
using UnityEngine.InputSystem;
using ExtincionInversa.Enemies;

namespace ExtincionInversa.Combat
{
    public class PlayerCombat : MonoBehaviour
    {
        [Header("Ataque")]
        [SerializeField] private Transform attackPoint;
        [SerializeField] private float attackRadius = 1.5f;
        [SerializeField] private float purificationDamage = 20f;
        [SerializeField] private float attackCooldown = 0.5f;

        private PlayerControls _controls;
        private float _cooldownTimer;

        private void Awake()
        {
            _controls = new PlayerControls();

            if (attackPoint == null)
            {
                Debug.LogWarning($"[PlayerCombat] No se asignó 'Attack Point' en {gameObject.name}. " +
                                 "El ataque no detectará enemigos hasta que arrastres la referencia en el Inspector.");
            }
        }

        private void OnEnable()
        {
            _controls.Player.Enable();
            _controls.Player.Attack.performed += OnAttack;
        }

        private void OnDisable()
        {
            _controls.Player.Attack.performed -= OnAttack;
            _controls.Player.Disable();
        }

        private void Update()
        {
            if (_cooldownTimer > 0f)
            {
                _cooldownTimer -= Time.deltaTime;
            }
        }

        private void OnAttack(InputAction.CallbackContext ctx)
        {
            if (_cooldownTimer > 0f || attackPoint == null) return;

            _cooldownTimer = attackCooldown;
            PerformAttack();
        }

        private void PerformAttack()
        {
            ForestSfx.Play("beam_release",transform.position,.45f,50);
            Collider[] hits = Physics.OverlapSphere(attackPoint.position, attackRadius);

            foreach (Collider hit in hits)
            {
                EnemyHealth enemyHealth = hit.GetComponentInParent<EnemyHealth>();
                if (enemyHealth != null)
                {
                    enemyHealth.TakeDamage(purificationDamage);
                    Debug.Log($"[PlayerCombat] Golpeó a {hit.name} con {purificationDamage} de purificación.");
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (attackPoint == null) return;

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(attackPoint.position, attackRadius);
        }
    }
}
