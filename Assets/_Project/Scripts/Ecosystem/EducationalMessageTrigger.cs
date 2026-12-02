using System;
using UnityEngine;
using ExtincionInversa.Combat;
using ExtincionInversa.Animals;

namespace ExtincionInversa.Ecosystem
{
    public class EducationalMessageTrigger : MonoBehaviour
    {
        public static event Action<string> OnMessage;

        [Header("Umbrales de restauración ya notificados (evita repetir mensajes)")]
        [SerializeField] private float[] restorationMilestones = { 0.25f, 0.5f, 0.75f };

        private bool _firstPurificationShown;
        private bool _firstRescueShown;
        private readonly bool[] _milestoneShown = new bool[3];

        private void OnEnable()
        {
            PurificationSystem.OnPurificationComplete += HandlePurificationComplete;

            if (EcosystemManager.Instance != null)
            {
                EcosystemManager.Instance.OnRestorationLevelChanged += HandleRestorationLevelChanged;
            }

            if (AnimalRescue.Instance != null)
            {
                AnimalRescue.Instance.OnAnimalRescuedCountChanged += HandleAnimalRescued;
            }
        }

        private void OnDisable()
        {
            PurificationSystem.OnPurificationComplete -= HandlePurificationComplete;

            if (EcosystemManager.Instance != null)
            {
                EcosystemManager.Instance.OnRestorationLevelChanged -= HandleRestorationLevelChanged;
            }

            if (AnimalRescue.Instance != null)
            {
                AnimalRescue.Instance.OnAnimalRescuedCountChanged -= HandleAnimalRescued;
            }
        }

        private void HandlePurificationComplete(Vector3 position, float radius)
        {
            if (_firstPurificationShown) return;
            _firstPurificationShown = true;

            OnMessage?.Invoke("La restauración de un ecosistema comienza con un solo acto de cuidado.");
        }

        private void HandleAnimalRescued(int rescued, int total)
        {
            if (_firstRescueShown || rescued == 0) return;
            _firstRescueShown = true;

            OnMessage?.Invoke("Cada especie liberada fortalece la biodiversidad del ecosistema.");
        }

        private void HandleRestorationLevelChanged(float level)
        {
            for (int i = 0; i < restorationMilestones.Length; i++)
            {
                if (_milestoneShown[i] || level < restorationMilestones[i]) continue;

                _milestoneShown[i] = true;
                OnMessage?.Invoke(GetMilestoneMessage(restorationMilestones[i]));
            }
        }

        private string GetMilestoneMessage(float milestone)
        {
            if (Mathf.Approximately(milestone, 0.25f))
                return "25% del ecosistema restaurado. La naturaleza empieza a recuperar terreno.";
            if (Mathf.Approximately(milestone, 0.5f))
                return "50% del ecosistema restaurado. La vida silvestre regresa a la zona.";
            return "75% del ecosistema restaurado. La meta de restauración está cerca.";
        }
    }
}