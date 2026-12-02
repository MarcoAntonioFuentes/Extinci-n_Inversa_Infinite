using System;
using UnityEngine;

namespace ExtincionInversa.Enemies
{
    public class EnemyHealth : MonoBehaviour
    {
        [Header("Contaminación")]
        [SerializeField] private float maxContamination = 100f;

        [Header("Depuración (solo para pruebas en esta fase)")]
        [SerializeField] private float debugPurificationAmount = 20f;

        // Si se asigna, TakeDamage() solo aplica daño cuando esta función devuelve true.
        // Null = sin restricciones (comportamiento habitual de enemigos comunes).
        public Func<bool> CanBeDamaged;

        // Eventos públicos: PurificationSystem y UIManager se suscribirán en fases futuras.
        public event Action<float, float> OnDamaged;   // (currentContamination, maxContamination)
        public event Action OnFullyPurified;

        public float CurrentContamination { get; private set; }
        public float MaxContamination => maxContamination;
        public bool IsPurified { get; private set; }

        private void Awake()
        {
            CurrentContamination = maxContamination;
        }

        public void ConfigureMaximum(float value)
        {
            maxContamination=Mathf.Max(1,value);CurrentContamination=maxContamination;IsPurified=false;
        }

        /// <summary>
        /// Método público que usará PlayerCombat para aplicar daño de purificación.
        /// </summary>
        public void TakeDamage(float amount)
        {
            if (IsPurified || amount <= 0f) return;

            // Condición de vulnerabilidad
            if (CanBeDamaged != null && !CanBeDamaged())
            {
                Debug.Log($"[EnemyHealth] {gameObject.name} ignoró el daño (condición de vulnerabilidad no cumplida).");
                return;
            }

            CurrentContamination = Mathf.Max(0f, CurrentContamination - amount);
            Debug.Log($"[EnemyHealth] {gameObject.name} recibió {amount} de purificación. " +
                      $"Contaminación restante: {CurrentContamination}/{maxContamination}");

            // Commit the terminal state before callbacks can apply more damage.
            bool completed = CurrentContamination <= 0f;
            if (completed) IsPurified = true;
            OnDamaged?.Invoke(CurrentContamination, maxContamination);

            if (completed)
            {
                Debug.Log($"[EnemyHealth] {gameObject.name} ha sido completamente purificado.");
                OnFullyPurified?.Invoke();
            }
        }

        [ContextMenu("DEBUG: Aplicar daño de purificación")]
        private void DebugTakeDamage()
        {
            TakeDamage(debugPurificationAmount);
        }
    }
}
