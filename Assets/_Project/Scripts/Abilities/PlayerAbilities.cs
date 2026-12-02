using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ExtincionInversa.Abilities
{
    public class PlayerAbilities : MonoBehaviour
    {
        [Header("Lobo Espectral")]
        [SerializeField] private AbilityData spectralWolfData;
        [SerializeField] private SpectralWolfSummon spectralWolfSummon;

        [Header("Barrera de Espinas")]
        [SerializeField] private AbilityData thornBarrierData;
        [SerializeField] private ThornBarrier thornBarrier;

        // UIManager (Fase 14) se suscribirá a esto para pintar iconos y cooldowns.
        public event Action<AbilityData> OnAbilityActivated;
        public event Action<AbilityData, float> OnCooldownTick; // (data, remainingSeconds)

        private PlayerControls _controls;
        private ExtincionInversa.Player.PlayerHealth _health;
        public bool HasSpectralWolf => spectralWolfData != null && spectralWolfSummon != null;
        public bool HasThornBarrier => thornBarrierData != null && thornBarrier != null;
        private bool CanAct => Time.timeScale > 0f && (_health == null || !_health.IsDead);
        private float _wolfCooldownTimer;
        private float _barrierCooldownTimer;

        private void Awake()
        {
            _controls = new PlayerControls();
            _health = GetComponent<ExtincionInversa.Player.PlayerHealth>();

            if (spectralWolfSummon == null)
            {
                Debug.LogWarning($"[PlayerAbilities] No se asignó 'Spectral Wolf Summon' en {gameObject.name}.");
            }

            if (thornBarrier == null)
            {
                Debug.LogWarning($"[PlayerAbilities] No se asignó 'Thorn Barrier' en {gameObject.name}.");
            }
        }

        private void OnEnable()
        {
            if (_controls == null) _controls = new PlayerControls();
            _controls.Player.Enable();
            _controls.Player.AbilityWolf.performed += OnAbilityWolfInput;
            _controls.Player.AbilityBarrier.performed += OnAbilityBarrierInput;
        }

        private void OnDisable()
        {
            if (_controls == null) return;
            _controls.Player.AbilityWolf.performed -= OnAbilityWolfInput;
            _controls.Player.AbilityBarrier.performed -= OnAbilityBarrierInput;
            _controls.Player.Disable();
        }

        private void OnDestroy() { _controls?.Dispose(); }

        private void Update()
        {
            if (_wolfCooldownTimer > 0f)
            {
                _wolfCooldownTimer -= Time.deltaTime;
                OnCooldownTick?.Invoke(spectralWolfData, Mathf.Max(0f, _wolfCooldownTimer));
            }

            if (_barrierCooldownTimer > 0f)
            {
                _barrierCooldownTimer -= Time.deltaTime;
                OnCooldownTick?.Invoke(thornBarrierData, Mathf.Max(0f, _barrierCooldownTimer));
            }
        }

        private void OnAbilityWolfInput(InputAction.CallbackContext ctx) => TryActivateSpectralWolf();
        private void OnAbilityBarrierInput(InputAction.CallbackContext ctx) => TryActivateThornBarrier();

        public bool IsSpectralWolfOnCooldown => _wolfCooldownTimer > 0f;
        public float SpectralWolfCooldownRemaining => Mathf.Max(0f, _wolfCooldownTimer);

        public bool IsThornBarrierOnCooldown => _barrierCooldownTimer > 0f;
        public float ThornBarrierCooldownRemaining => Mathf.Max(0f, _barrierCooldownTimer);

        private void TryActivateSpectralWolf()
        {
            if (!CanAct || _wolfCooldownTimer > 0f || spectralWolfSummon == null || spectralWolfData == null) return;

            bool activated = spectralWolfSummon.Activate();
            if (!activated) return;

            _wolfCooldownTimer = spectralWolfData.cooldown;
            OnAbilityActivated?.Invoke(spectralWolfData);
            Debug.Log($"[PlayerAbilities] {spectralWolfData.abilityName} activada. Cooldown: {spectralWolfData.cooldown}s.");
        }

        private void TryActivateThornBarrier()
        {
            if (!CanAct || _barrierCooldownTimer > 0f || thornBarrier == null || thornBarrierData == null) return;

            bool activated = thornBarrier.Activate();
            if (!activated) return;

            _barrierCooldownTimer = thornBarrierData.cooldown;
            OnAbilityActivated?.Invoke(thornBarrierData);
            Debug.Log($"[PlayerAbilities] {thornBarrierData.abilityName} activada. Cooldown: {thornBarrierData.cooldown}s.");
        }
    }
}
