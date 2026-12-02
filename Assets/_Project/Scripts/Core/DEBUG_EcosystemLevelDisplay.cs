using UnityEngine;
using ExtincionInversa.Ecosystem;
using ExtincionInversa.Animals;

namespace ExtincionInversa.Core
{
    /// <summary>
    /// SCRIPT TEMPORAL DE PRUEBA — se eliminará al implementar UIManager (Fase 16).
    /// </summary>
    public class DEBUG_EcosystemLevelDisplay : MonoBehaviour
    {
        private GUIStyle _style;

        private void OnGUI()
        {
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 24,
                    normal = { textColor = Color.white }
                };
            }

            if (EcosystemManager.Instance != null)
            {
                float level = EcosystemManager.Instance.RestorationLevel;
                GUI.Label(new Rect(20, 20, 400, 40), $"Restauración: {level:P0}", _style);
            }

            if (AnimalRescue.Instance != null)
            {
                GUI.Label(new Rect(20, 55, 400, 40),
                    $"Animales rescatados: {AnimalRescue.Instance.RescuedCount}/{AnimalRescue.Instance.TotalRegistered}",
                    _style);
            }
        }
    }
}