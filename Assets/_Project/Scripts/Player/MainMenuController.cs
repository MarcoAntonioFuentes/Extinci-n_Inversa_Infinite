using UnityEngine;
using UnityEngine.SceneManagement;

namespace ExtincionInversa.UI
{
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private string gameSceneName = "Level_01_ForestCore";
        [SerializeField] private GameObject controlsPanel;
        [SerializeField] private GameObject ods15Panel;
        private bool leaving;

        public void OnPlayPressed()
        {
            if(leaving||ExtincionInversa.Campaign.GameOptions.IsOpen)return;
            if(ExtincionInversa.Campaign.CampaignProgress.HasCheckpoint){ExtincionInversa.Campaign.GameOptions.ConfirmNewRun(BeginNewRun);return;}
            BeginNewRun();
        }
        private void BeginNewRun()
        {
            if(leaving)return;leaving=true;
            ExtincionInversa.Campaign.CampaignProgress.NewRun();
            string chapter=ExtincionInversa.Campaign.CampaignProgress.Scenes[0];
            if(MainMenuSoundscape.Instance)MainMenuSoundscape.Instance.Leave(()=>SceneManager.LoadScene(chapter));
            else SceneManager.LoadScene(chapter);
        }

        public void OnControlsPressed()
        {
            if(leaving)return;MainMenuSoundscape.Instance?.Confirm();
            ExtincionInversa.Campaign.GameOptions.ShowControls();
        }

        public void OnODS15Pressed()
        {
            if(leaving)return;MainMenuSoundscape.Instance?.Confirm();
            if (ods15Panel != null) ods15Panel.SetActive(true);
        }

        public void OnClosePanelsPressed()
        {
            if(leaving)return;MainMenuSoundscape.Instance?.Confirm(true);
            if (controlsPanel != null) controlsPanel.SetActive(false);
            if (ods15Panel != null) ods15Panel.SetActive(false);
        }

        public void OnQuitPressed()
        {
            if(leaving)return;leaving=true;
            if(MainMenuSoundscape.Instance)MainMenuSoundscape.Instance.Leave(QuitNow);
            else QuitNow();
        }
        private void QuitNow()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
