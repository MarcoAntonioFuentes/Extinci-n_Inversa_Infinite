using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using ExtincionInversa.Player;
using ExtincionInversa.Enemies;
using ExtincionInversa.Ecosystem;
using ExtincionInversa.Core;

namespace ExtincionInversa.Campaign
{
    [DefaultExecutionOrder(200)]
    public sealed class CampaignDirector : MonoBehaviour
    {
        public static CampaignDirector Instance {get;private set;}
        public int Chapter {get;private set;}
        public bool BossAwakened=>bossSpawned;
        public EnemyHealth Boss=>boss;
        public bool Intermission {get;private set;}
        public bool Loading {get;private set;}
        CampaignLibrary library;
        PlayerHealth player;
        ElementalSkills skills;
        EcosystemManager ecosystem;
        EnemyHealth boss;
        RegionalEnemy bossBehavior;CampaignCinematics presentation;ExtincionInversa.Animals.AnimalRescue rescue;
        public bool RescueSceneSeen {get;private set;}
        GuardianJourneyHUD originalHud;
        float enteredAt,elapsed,nextCheck,nextReinforcement,noticeUntil;
        string noticeTitle,noticeBody;
        bool completed,bossSpawned,bossRestored;
        GUIStyle style,button;
        readonly Color white=new Color(.92f,.95f,.9f),muted=new Color(.64f,.73f,.7f);
        Color Accent=>CampaignProgress.Colors[Chapter];
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset(){Instance=null;SceneManager.sceneLoaded-=Loaded;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;Loaded(SceneManager.GetActiveScene(),LoadSceneMode.Single);}
        static void Loaded(Scene scene,LoadSceneMode mode)
        {
            int index=System.Array.IndexOf(CampaignProgress.Scenes,scene.name);
            if(index>=0 && !Object.FindFirstObjectByType<CampaignDirector>())new GameObject("Campaña — Extinción Inversa").AddComponent<CampaignDirector>();
            if(scene.name=="MainMenu" && !Object.FindFirstObjectByType<CampaignMenu>())new GameObject("Continuar aventura").AddComponent<CampaignMenu>();
        }
        void Awake(){Instance=this;}
        IEnumerator Start()
        {
            Chapter=Mathf.Max(0,System.Array.IndexOf(CampaignProgress.Scenes,SceneManager.GetActiveScene().name));
            CampaignProgress.Chapter=Chapter;
            library=Resources.Load<CampaignLibrary>("CampaignLibrary");
            if(library)CampaignVfx.Energy=library.energy;
            player=Object.FindFirstObjectByType<PlayerHealth>();ecosystem=EcosystemManager.Instance;
            originalHud=Object.FindFirstObjectByType<GuardianJourneyHUD>();
            if(!player||!ecosystem||!library){Debug.LogError("[Campaign] Faltan jugador, ecosistema o biblioteca.");enabled=false;yield break;}
            // Remove authored prototype previews; player-invoked abilities remain available.
            foreach(var zone in Object.FindObjectsByType<ExtincionInversa.Abilities.ThornBarrierZone>(FindObjectsSortMode.None))
                if(zone.name=="ThornBarrier_TEMP"){zone.gameObject.SetActive(false);Destroy(zone.gameObject);}
            foreach(var wolf in Object.FindObjectsByType<ExtincionInversa.Abilities.SpectralWolfAI>(FindObjectsSortMode.None))
                if(wolf.name=="SpectralWolf_TEMP"){wolf.gameObject.SetActive(false);Destroy(wolf.gameObject);}
            ecosystem.VictoryGate=()=>bossRestored;
            skills=player.GetComponent<ElementalSkills>();if(!skills)skills=player.gameObject.AddComponent<ElementalSkills>();
            if(!player.GetComponent<GuardianMelee>())player.gameObject.AddComponent<GuardianMelee>();
            if(!player.GetComponent<CinematicCombatFeedback>())player.gameObject.AddComponent<CinematicCombatFeedback>();
            if(!player.GetComponent<ExpeditionGuide>())player.gameObject.AddComponent<ExpeditionGuide>();
            presentation=gameObject.AddComponent<CampaignCinematics>();
            foreach(var animal in Object.FindObjectsByType<ExtincionInversa.Animals.TrappedAnimal>(FindObjectsSortMode.None))if(!animal.GetComponent<FaunaGrounding>())animal.gameObject.AddComponent<FaunaGrounding>();
            rescue=ExtincionInversa.Animals.AnimalRescue.Instance;if(rescue)rescue.OnDirectRescue+=DirectRescue;
            BattleArt.Refine(player.transform,true,Chapter);
            int enemyIndex=0;
            foreach(var actor in Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None)){
                if(!actor.GetComponent<RegionalEnemy>()){
                    var behavior=actor.gameObject.AddComponent<RegionalEnemy>();behavior.region=Chapter;
                    behavior.ranged=!actor.GetComponent<ExcavatorEnemy>()&&enemyIndex%3==0;
                }enemyIndex++;
            }
            CampaignProgress.Save();enteredAt=Time.unscaledTime;
            yield return null;
            Announce("CAPÍTULO 0"+(Chapter+1)+"  /  "+CampaignProgress.Names[Chapter],Chapter==0?
                "CLIC: lanza / recobrar · CLIC DER.: golpe fuerte · TAB: fijar objetivo · F: rayo. Purifica amenazas y rescata fauna para despertar al guardián.":Chapter==1?
                "El agua conserva la memoria del mundo. Recupera el oasis y domina la Marea Ancestral [3].":
                "En el corazón de la ceniza espera la última semilla. Despierta el Fénix del Renacer [4].",8);
            Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
            yield return new WaitForEndOfFrame();presentation.PlayArrival(Chapter);
        }
        void Update()
        {
            if(!player||!ecosystem||Intermission||Loading||CampaignCinematics.IsPlaying||CampaignCinematics.IsReturning)return;
            if(Time.timeScale>0&&!player.IsDead)elapsed+=Time.deltaTime;
            if(Time.time<nextCheck)return;nextCheck=Time.time+.2f;
            if(!bossSpawned && ecosystem.RestorationLevel>=ecosystem.VictoryThreshold-.001f)AwakenBoss();
            if(bossRestored)ecosystem.ReevaluateVictory();
        }
        void DirectRescue(ExtincionInversa.Animals.TrappedAnimal animal){
            if(RescueSceneSeen||!animal||!player||player.IsDead||Intermission||Loading||BossAwakened||CampaignCinematics.IsPlaying||CampaignCinematics.IsReturning)return;
            RescueSceneSeen=true;presentation.PlayRescue(Chapter,animal);
        }
        public string CurrentObjective {
            get {
                if(boss&&!boss.IsPurified)return "GUARDIÁN DESPIERTO\nPurifícalo para abrir el siguiente camino.";
                if(bossSpawned&&(!boss||boss.IsPurified))return "EL GUARDIÁN RENACE\nLa región está recuperando su equilibrio.";
                if(player&&player.CurrentHealth<player.MaxHealth*.3f)return "RECUPERA FUERZAS\nRescatar fauna devuelve vida a Alerion.";
                if(rescue&&rescue.FindNearestTrappedAnimal())return "UNA VIDA TE NECESITA\nLibera al animal que tienes cerca.";
                if(!ecosystem)return "EXPLORA LA REGIÓN\nSigue el rastro vital para orientarte.";
                int remaining=Mathf.Max(0,Mathf.RoundToInt(ecosystem.VictoryThreshold*100)-Mathf.RoundToInt(ecosystem.RestorationLevel*100));
                if(remaining==0)return "EL GUARDIÁN ESTÁ POR DESPERTAR\nPrepárate para su llegada.";
                if(ecosystem.RestorationLevel>=.5f)return (Chapter==0?"EL BOSQUE RESPONDE":Chapter==1?"EL OASIS RESPONDE":"LA CALDERA RESPIRA")+"\nFaltan "+remaining+" puntos de restauración.";
                return "DESPIERTA AL GUARDIÁN\nPurifica amenazas y rescata fauna.";
            }
        }
        void AwakenBoss()
        {
            if(boss||!library.machine)return;
            Vector3 desired=player.transform.position+player.transform.forward*16;
            desired.x=Mathf.Clamp(desired.x,-30,30);desired.z=Mathf.Clamp(desired.z,-20,30);
            if(!NavMesh.SamplePosition(desired,out var hit,25,NavMesh.AllAreas)) {Debug.LogWarning("[Campaign] Esperando un lugar navegable para el guardián.");return;}
            var actor=Instantiate(library.machine,hit.position,Quaternion.identity);actor.name="Guardián de la región";
            boss=actor.GetComponent<EnemyHealth>();boss.ConfigureMaximum(Chapter==0?300:Chapter==1?400:540);
            bossSpawned=true;boss.OnFullyPurified+=()=>StartCoroutine(WaitForBossRestoration());
            bossBehavior=actor.AddComponent<RegionalEnemy>();bossBehavior.region=Chapter;bossBehavior.boss=true;
            actor.transform.localScale*=Chapter==2?1.55f:1.3f;
            var agent=actor.GetComponent<NavMeshAgent>();if(agent){agent.radius=Mathf.Min(agent.radius*1.2f,1.7f);agent.Warp(hit.position);}
            var barrierOnly=actor.GetComponent<ExcavatorEnemy>();if(barrierOnly)barrierOnly.enabled=false;
            boss.CanBeDamaged=null;
            CampaignVfx.Pulse(hit.position,Accent,8,2);Announce(bossBehavior.DisplayName,"El guardián ha despertado. Evita las marcas rojas; al perder la mitad de su contaminación entrará en furia.",7);
            ForestSfx.Play("machine_strike",hit.position,.8f,10);
            presentation.PlayGuardian(Chapter,boss);
        }
        IEnumerator WaitForBossRestoration()
        {
            while(boss)yield return null;
            presentation.PlayRestoration(Chapter,()=>{bossRestored=true;if(ecosystem)ecosystem.ReevaluateVictory();});
        }
        public void SpawnReinforcement()
        {
            if(Time.time<nextReinforcement||!library.hunter||!boss)return;nextReinforcement=Time.time+9;
            if(Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None).Length>12)return;
            Vector3 p=boss.transform.position+boss.transform.right*4;
            if(!NavMesh.SamplePosition(p,out var hit,5,NavMesh.AllAreas))return;
            var actor=Instantiate(library.hunter,hit.position,Quaternion.identity);actor.name="Vigía invocado";
            var regional=actor.AddComponent<RegionalEnemy>();regional.region=Chapter;regional.ranged=true;
            CampaignVfx.Pulse(hit.position,Accent,2,.8f);
        }
        public void Announce(string title,string body,float duration=4)
        {
            noticeTitle=title;noticeBody=body;noticeUntil=Time.unscaledTime+duration;
        }
        public void CompleteChapter()
        {
            if(completed)return;completed=true;
            CampaignProgress.TotalPurified+=GameSessionStats.EnemiesPurified;CampaignProgress.TotalRescued+=GameSessionStats.AnimalsRescued;CampaignProgress.TotalAnimals+=GameSessionStats.TotalAnimals;CampaignProgress.Seconds+=elapsed;
            if(Chapter==2) {
                GameSessionStats.EnemiesPurified=CampaignProgress.TotalPurified;GameSessionStats.AnimalsRescued=CampaignProgress.TotalRescued;GameSessionStats.TotalAnimals=CampaignProgress.TotalAnimals;
                GameSessionStats.BiodiversityIndex=Mathf.Clamp01(GameSessionStats.RestorationLevel*.6f+(GameSessionStats.TotalAnimals>0?(float)GameSessionStats.AnimalsRescued/GameSessionStats.TotalAnimals:0)*.4f);
                CampaignProgress.Complete();Time.timeScale=1;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;SceneManager.LoadScene("Results");return;
            }
            if(originalHud){
                foreach(var raycaster in originalHud.GetComponentsInChildren<UnityEngine.UI.GraphicRaycaster>(true))raycaster.enabled=false;
                var canvas=originalHud.GetComponentInParent<Canvas>();if(canvas)canvas.enabled=false;
            }
            Intermission=true;Time.timeScale=0;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        }
        public void ChooseUpgrade(int choice)
        {
            if(!Intermission||Loading)return;
            if(choice==0)CampaignProgress.Power++;else if(choice==1)CampaignProgress.Vitality++;else CampaignProgress.Resonance++;
            CampaignProgress.Chapter=Chapter+1;CampaignProgress.Save();Loading=true;Intermission=false;Time.timeScale=1;
            StartCoroutine(LoadNext());
        }
        IEnumerator LoadNext(){yield return null;var load=SceneManager.LoadSceneAsync(CampaignProgress.Scenes[Chapter+1]);while(!load.isDone)yield return null;}
        void OnDestroy(){if(rescue)rescue.OnDirectRescue-=DirectRescue;if(ecosystem)ecosystem.VictoryGate=null;if(Instance==this)Instance=null;}
        void Styles()
        {
            if(style!=null)return;
            style=new GUIStyle(GUI.skin.label){font=library?library.interfaceFont:null,wordWrap=true,padding=new RectOffset(0,0,0,0)};
            button=new GUIStyle(GUI.skin.button){font=library?library.interfaceFont:null,fontSize=23,fontStyle=FontStyle.Bold};
            button.normal.background=Texture2D.whiteTexture;button.hover.background=Texture2D.whiteTexture;button.active.background=Texture2D.whiteTexture;
            button.normal.textColor=new Color(.025f,.06f,.05f);button.hover.textColor=Color.black;
        }
        void Panel(float x,float y,float w,float h,Color c){var old=GUI.color;GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=old;}
        void Label(string s,float x,float y,float w,float h,int size,Color c,bool bold=false,TextAnchor align=TextAnchor.UpperLeft)
        {
            style.fontSize=size;style.normal.textColor=c;style.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;style.alignment=align;GUI.Label(new Rect(x,y,w,h),s,style);
        }
        void OnGUI()
        {
            if(!library||!player||CampaignCinematics.IsPlaying)return;Styles();GUI.depth=-1000;
            float s=Mathf.Min(Screen.width/1920f,Screen.height/1080f);GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1920*s)/2,(Screen.height-1080*s)/2,0),Quaternion.identity,Vector3.one*s);
            if(Loading){Panel(-1000,-1000,4000,4000,new Color(.018f,.035f,.035f));Label("EL MUNDO ESTÁ DESPERTANDO…",350,470,1220,70,36,Accent,true,TextAnchor.MiddleCenter);return;}
            if(Intermission){DrawIntermission();return;}
            if(Time.timeScale<=0 || player.IsDead)return;
            Label("0"+(Chapter+1)+" / 03  ·  "+CampaignProgress.Names[Chapter],620,139,680,30,15,Accent,true,TextAnchor.MiddleCenter);
            if(boss&&!boss.IsPurified) {
                Panel(640,181,640,68,new Color(.018f,.035f,.035f,.92f));
                Label(bossBehavior?bossBehavior.DisplayName:"GUARDIÁN",660,192,600,30,21,white,true,TextAnchor.MiddleCenter);
                Panel(665,235,590,5,new Color(.2f,.13f,.1f));Panel(665,235,590*boss.CurrentContamination/boss.MaxContamination,5,bossBehavior&&bossBehavior.IsFurious?new Color(1,.35f,.17f):Accent);
                if(bossBehavior&&bossBehavior.IsFurious)Label("FASE II · FURIA",660,258,600,28,15,new Color(1,.5f,.3f),true,TextAnchor.MiddleCenter);
                DrawMarker(boss.transform.position+Vector3.up*3,"GUARDIÁN",Accent);
            }
            if(skills) {
                Panel(580,1010,760,47,new Color(.018f,.035f,.035f,.9f));
                Label("SHIFT  ESQUIVA "+(skills.DashRemaining>0?skills.DashRemaining.ToString("0.0")+"s":"LISTA"),598,1024,240,25,14,white,true);
                Label(skills.TideUnlocked?"3  MAREA "+(skills.TideRemaining>0?skills.TideRemaining.ToString("0")+"s":"LISTA"):"3  MAREA · CAPÍTULO II",850,1024,240,25,14,skills.TideUnlocked?new Color(.4f,.9f,1):muted,true);
                Label(skills.PhoenixUnlocked?"4  FÉNIX "+(skills.PhoenixRemaining>0?skills.PhoenixRemaining.ToString("0")+"s":"LISTO"):"4  FÉNIX · CAPÍTULO III",1100,1024,230,25,14,skills.PhoenixUnlocked?new Color(1,.67f,.35f):muted,true);
            }
            if(Time.unscaledTime<noticeUntil) {
                float alpha=Mathf.Min(1,(noticeUntil-Time.unscaledTime)*2);
                Panel(410,780,1100,148,new Color(.018f,.04f,.037f,.94f*alpha));Panel(410,780,4,148,Accent);
                Label(noticeTitle,443,802,1030,42,27,Accent,true);Label(noticeBody,443,853,1030,65,21,white);
            }
            float fade=1-Mathf.Clamp01((Time.unscaledTime-enteredAt)/1.6f);
            if(fade>0)Panel(-1000,-1000,4000,4000,new Color(.005f,.015f,.015f,fade));
        }
        void DrawMarker(Vector3 p,string text,Color c)
        {
            var camera=Camera.main;if(!camera)return;Vector3 v=camera.WorldToViewportPoint(p);if(v.z<=0)return;
            float x=Mathf.Clamp(v.x*1920,130,1790),y=Mathf.Clamp((1-v.y)*1080,320,710);
            Label("◇  "+text,x-120,y,240,32,16,c,true,TextAnchor.MiddleCenter);
        }
        void DrawIntermission()
        {
            Panel(-1000,-1000,4000,4000,new Color(.012f,.03f,.03f,.98f));
            Label("CAPÍTULO 0"+(Chapter+1)+"  /  ECOSISTEMA RECUPERADO",160,150,1600,40,20,Accent,true);
            Label("LA VIDA ABRE OTRO CAMINO.",154,224,1620,100,64,white,true);
            Label("Elige cómo evolucionará Alerion. Tu siguiente destino: "+CampaignProgress.Names[Chapter+1]+".",160,359,1550,65,25,muted);
            string[] names={"PODER DEL GUARDIÁN","CORAZÓN DEL BOSQUE","RESONANCIA ANCESTRAL"};
            string[] descriptions={"El rayo vital y los nuevos poderes\npurifican con más fuerza.\n\n+7 de daño del rayo\nMás potencia elemental","La vida de Alerion se fortalece.\n\n+25 de vida máxima\nComienzas la región recuperado","Tus nuevos poderes regresan antes.\n\n−2 s de recarga elemental\n−0,2 s de recarga de esquiva"};
            for(int i=0;i<3;i++) {
                float x=160+i*540;Panel(x,488,510,385,new Color(.055f,.11f,.095f));Panel(x,488,510,3,Accent);
                Label("0"+(i+1),x+30,515,450,50,38,Accent,true);Label(names[i],x+30,585,450,55,23,white,true);Label(descriptions[i],x+30,655,450,145,21,muted);
                var old=GUI.backgroundColor;GUI.backgroundColor=Accent;
                if(GUI.Button(new Rect(x+30,804,450,46),"ELEGIR Y VIAJAR  →",button))ChooseUpgrade(i);GUI.backgroundColor=old;
            }
            Label("PUNTO DE CONTROL AUTOMÁTICO AL EMPEZAR CADA REGIÓN",160,952,1600,30,16,muted,true);
        }
    }
    public sealed class CampaignMenu : MonoBehaviour
    {
        GUIStyle style;
        bool leaving;
        void OnGUI()
        {
            if(GameOptions.IsOpen||leaving)return;
            if(style==null)style=new GUIStyle(GUI.skin.button){fontSize=16,fontStyle=FontStyle.Bold};
            float settingsScale=Mathf.Min(Screen.width/1920f,Screen.height/1080f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1920*settingsScale)/2,(Screen.height-1080*settingsScale)/2,0),Quaternion.identity,Vector3.one*settingsScale);
            if(GUI.Button(new Rect(1640,32,240,48),"AJUSTES · F10",style))GameOptions.Open();
            if(!CampaignProgress.HasCheckpoint)return;
            if(style==null)style=new GUIStyle(GUI.skin.button){fontSize=16,fontStyle=FontStyle.Bold};
            float scale=Mathf.Min(Screen.width/1920f,Screen.height/1080f);GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1920*scale)/2,(Screen.height-1080*scale)/2,0),Quaternion.identity,Vector3.one*scale);
            if(GUI.Button(new Rect(1360,989,510,56),"CONTINUAR · "+CampaignProgress.Names[CampaignProgress.Checkpoint],style)) {
                leaving=true;CampaignProgress.Load();Time.timeScale=1;SceneManager.LoadScene(CampaignProgress.Scenes[CampaignProgress.Chapter]);
            }
        }
    }
}
