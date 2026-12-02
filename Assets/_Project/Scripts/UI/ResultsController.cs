using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using ExtincionInversa.Core;

namespace ExtincionInversa.UI
{
    public class ResultsController : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI restorationValueText;
        [SerializeField] private TextMeshProUGUI animalsValueText;
        [SerializeField] private TextMeshProUGUI enemiesValueText;
        [SerializeField] private TextMeshProUGUI biodiversityValueText;
        [SerializeField] private string mainMenuSceneName = "MainMenu";
        private bool leaving;

        private void Start()
        {
            if (restorationValueText != null)
            {
                restorationValueText.text = $"Área recuperada: {GameSessionStats.RestorationLevel:P0}";
            }

            if (animalsValueText != null)
            {
                animalsValueText.text = $"Animales liberados: {GameSessionStats.AnimalsRescued}/{GameSessionStats.TotalAnimals}";
            }

            if (enemiesValueText != null)
            {
                enemiesValueText.text = $"Amenazas purificadas: {GameSessionStats.EnemiesPurified}";
            }

            if (biodiversityValueText != null)
            {
                biodiversityValueText.text = $"Índice de biodiversidad: {GameSessionStats.BiodiversityIndex:P0}";
            }
        }

        public void OnBackToMenuPressed()
        {
            if (leaving) return;
            leaving = true;
            if (ResultsSoundscape.Instance) ResultsSoundscape.Instance.Leave(ReturnToMenu);
            else ReturnToMenu();
        }

        private void ReturnToMenu()
        {
            GameSessionStats.Reset();
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }
}
