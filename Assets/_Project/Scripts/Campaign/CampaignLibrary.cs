using UnityEngine;

namespace ExtincionInversa.Campaign
{
    [CreateAssetMenu(menuName="Extinción/Campaign Library")]
    public sealed class CampaignLibrary : ScriptableObject
    {
        public GameObject hunter, heavy, machine;
        public Material energy;
        public Font interfaceFont;
    }
    public static class CampaignProgress
    {
        public static readonly string[] Scenes={"Level_01_RenacerDefinitivo","Level_02_DunasDelEco","Level_03_CalderaRenacer"};
        public static readonly string[] Names={"EL BOSQUE RENACER","DUNAS DEL ECO","LA CALDERA DEL RENACER"};
        public static readonly Color[] Colors={new Color(.47f,.94f,.65f),new Color(.3f,.83f,1),new Color(1,.56f,.27f)};
        public static int Power, Vitality, Resonance;
        public static int TotalPurified, TotalRescued, TotalAnimals;
        public static float Seconds;
        public static int Chapter;
        public static bool HasCheckpoint=>PlayerPrefs.HasKey("EI.campaign.chapter");
        public static int Checkpoint=>Mathf.Clamp(PlayerPrefs.GetInt("EI.campaign.chapter",0),0,2);
        public static void NewRun()
        {
            Power=Vitality=Resonance=TotalPurified=TotalRescued=TotalAnimals=0;Seconds=0;Chapter=0;
            PlayerPrefs.DeleteKey("EI.campaign.chapter");
            Core.GameSessionStats.Reset();Save();
        }
        public static void Save()
        {
            PlayerPrefs.SetInt("EI.campaign.chapter",Chapter);
            PlayerPrefs.SetInt("EI.campaign.power",Power);PlayerPrefs.SetInt("EI.campaign.vitality",Vitality);PlayerPrefs.SetInt("EI.campaign.resonance",Resonance);
            PlayerPrefs.SetInt("EI.campaign.purified",TotalPurified);PlayerPrefs.SetInt("EI.campaign.rescued",TotalRescued);PlayerPrefs.SetInt("EI.campaign.animals",TotalAnimals);
            PlayerPrefs.SetFloat("EI.campaign.seconds",Seconds);PlayerPrefs.Save();
        }
        public static void Load()
        {
            Chapter=Checkpoint;Power=PlayerPrefs.GetInt("EI.campaign.power",0);Vitality=PlayerPrefs.GetInt("EI.campaign.vitality",0);Resonance=PlayerPrefs.GetInt("EI.campaign.resonance",0);
            TotalPurified=PlayerPrefs.GetInt("EI.campaign.purified",0);TotalRescued=PlayerPrefs.GetInt("EI.campaign.rescued",0);TotalAnimals=PlayerPrefs.GetInt("EI.campaign.animals",0);Seconds=PlayerPrefs.GetFloat("EI.campaign.seconds",0);
        }
        public static void Complete()
        {
            PlayerPrefs.DeleteKey("EI.campaign.chapter");PlayerPrefs.SetInt("EI.campaign.completed",1);PlayerPrefs.Save();
        }
    }
}
