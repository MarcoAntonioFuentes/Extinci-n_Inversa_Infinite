using System;
using UnityEngine;

namespace ExtincionInversa.Player
{
    public class PlayerHealth : MonoBehaviour
    {
        [Header("Vida")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float invulnerabilityDuration = 1f;

        [Header("Depuración (solo para pruebas en esta fase)")]
        [SerializeField] private float debugDamageAmount = 10f;

        // Eventos públicos: UIManager y GameManager se suscribirán en fases futuras.
        public event Action<float, float> OnDamaged;       // (currentHealth, maxHealth)
        public event Action<float, float> OnHealthChanged;  // para refrescar barra de vida en HUD
        public event Action OnDeath;

        public float CurrentHealth { get; private set; }
        public float MaxHealth => maxHealth;
        public bool IsDead { get; private set; }
        public bool IsInvulnerable { get; private set; }

        private float _invulnerabilityTimer;

        private void Awake()
        {
            CurrentHealth = maxHealth;
        }

        private void Update()
        {
            if (!IsInvulnerable) return;

            _invulnerabilityTimer -= Time.deltaTime;
            if (_invulnerabilityTimer <= 0f)
            {
                IsInvulnerable = false;
            }
        }

        /// <summary>
        /// Método público que usarán los enemigos (fases futuras) para infligir daño.
        /// </summary>
        public void TakeDamage(float amount)
        {
            if (IsDead || amount <= 0f) return;

            if (IsInvulnerable)
            {
                Debug.Log("[PlayerHealth] Daño ignorado: jugador invulnerable.");
                return;
            }

            amount*=ExtincionInversa.Campaign.GamePreferences.IncomingMultiplier;
            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            Debug.Log($"[PlayerHealth] Daño recibido: {amount}. Vida actual: {CurrentHealth}/{maxHealth}");

            // Establish protection before callbacks: listeners may themselves request damage.
            bool lethal = CurrentHealth <= 0f;
            IsDead = lethal;
            IsInvulnerable = !lethal;
            _invulnerabilityTimer = lethal ? 0f : invulnerabilityDuration;
            OnDamaged?.Invoke(CurrentHealth, maxHealth);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
            if (lethal) Die();
        }

        public bool TakeCombatDamage(float amount,Vector3 origin,ExtincionInversa.Enemies.EnemyHealth attacker=null,bool unblockable=false)
        {
            if(IsDead||amount<=0||IsInvulnerable)return false;
            var guard=GetComponent<ExtincionInversa.Campaign.GuardianGuard>();
            if(guard&&guard.ResolveHit(amount,origin,attacker,unblockable,out bool parried))return parried;
            TakeDamage(amount);return false;
        }
        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;

            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
            Debug.Log($"[PlayerHealth] Jugador curado. Vida actual: {CurrentHealth}/{maxHealth}");
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        public void Protect(float seconds)
        {
            if(IsDead)return;
            IsInvulnerable=true;_invulnerabilityTimer=Mathf.Max(_invulnerabilityTimer,seconds);
        }

        public void AddMaximumHealth(float amount)
        {
            if(amount<=0)return;maxHealth+=amount;CurrentHealth=Mathf.Min(maxHealth,CurrentHealth+amount);
            OnHealthChanged?.Invoke(CurrentHealth,maxHealth);
        }

        private void Die()
        {
            IsDead = true;
            IsInvulnerable = false;
            Debug.Log("[PlayerHealth] El jugador ha muerto.");
            OnDeath?.Invoke();
        }

        /// <summary>
        /// Restablece la vida. Será llamado por GameManager al reiniciar el nivel.
        /// </summary>
        public void ResetHealth()
        {
            CurrentHealth = maxHealth;
            IsDead = false;
            IsInvulnerable = false;
            _invulnerabilityTimer = 0f;
            Debug.Log($"[PlayerHealth] Vida restablecida completamente: {CurrentHealth}/{maxHealth}");
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        [ContextMenu("DEBUG: Recibir daño de prueba")]
        private void DebugTakeDamage()
        {
            TakeDamage(debugDamageAmount);
        }

        [ContextMenu("DEBUG: Curar completamente")]
        private void DebugFullHeal()
        {
            ResetHealth();
        }
    }
}
