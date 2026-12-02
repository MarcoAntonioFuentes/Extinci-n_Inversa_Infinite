using UnityEngine;
using UnityEngine.InputSystem;
using ExtincionInversa.Player;
using ExtincionInversa.Enemies;

namespace ExtincionInversa.Campaign
{
    [DefaultExecutionOrder(400),DisallowMultipleComponent]
    public sealed class GuardianGuard:MonoBehaviour
    {
        public bool IsGuarding {get;private set;}
        public float Stability {get;private set;}=100;
        public bool IsBroken=>Time.time<brokenUntil;
        public bool CounterReady=>Time.time<counterUntil;
        public int Parries {get;private set;}
        public int Blocks {get;private set;}
        public int Reflections {get;private set;}
        PlayerHealth health;GuardianMelee combat;AlerionMotion motion;PlayerController controller;
        Transform shield;float started,brokenUntil,counterUntil,lastHit,blend,flash,noticeUntil;
        string notice;
        GUIStyle label;
        bool CanUse=>health&&!health.IsDead&&Time.timeScale>0&&(!CampaignDirector.Instance||!CampaignDirector.Instance.Intermission&&!CampaignDirector.Instance.Loading);
        void Start(){
            health=GetComponent<PlayerHealth>();combat=GetComponent<GuardianMelee>();controller=GetComponent<PlayerController>();
            motion=GetComponentInChildren<AlerionMotion>();
            if(!motion)return;
            Transform forearm=null;foreach(var joint in motion.GetComponentsInChildren<Transform>())if(joint.name=="LForearm")forearm=joint;
            if(!forearm)return;
            shield=BattleArt.Group(forearm,"Escudo de la Semilla");shield.localPosition=new Vector3(0,-.24f,.07f);
            var wood=BattleArt.Material(new Color(.12f,.22f,.14f),.2f,.35f);
            var bronze=BattleArt.Material(new Color(.55f,.36f,.14f),.65f,.5f);
            var soul=BattleArt.Material(new Color(.17f,.8f,.5f),.1f,.55f,true);
            for(int i=0;i<8;i++){
                float angle=i*Mathf.PI/4;var plate=BattleArt.Part(shield,"Petalo de corteza",PrimitiveType.Cube,
                    new Vector3(Mathf.Cos(angle)*.23f,Mathf.Sin(angle)*.23f,0),new Vector3(.18f,.38f,.055f),i%2==0?wood:bronze);
                plate.localRotation=Quaternion.Euler(0,0,angle*Mathf.Rad2Deg-90);
            }
            BattleArt.Part(shield,"Semilla del escudo",PrimitiveType.Sphere,new Vector3(0,0,.05f),new Vector3(.16f,.19f,.07f),soul);
            shield.localScale=Vector3.zero;
        }
        public bool BeginGuard(){
            if(!CanUse||IsBroken||Stability<12||IsGuarding)return false;
            externallyHeld=false;combat?.CancelForEvade();IsGuarding=true;started=Time.time;return true;
        }
        public void EndGuard(){IsGuarding=false;externallyHeld=false;}
        public bool TryConsumeCounter(){if(!CounterReady)return false;counterUntil=0;Show("CONTRAATAQUE");return true;}
        public void RewardPrecisionEvade(){
            counterUntil=Time.time+1.8f;Stability=Mathf.Min(100,Stability+12);
            combat?.AddFury(.12f);Show("ESQUIVA PRECISA · DER. CONTRAATACA");
        }
        public void Reflected(){Reflections++;Show("PROYECTIL DEVUELTO");}
        void Show(string text){notice=text;noticeUntil=Time.time+1.1f;}
        public bool ResolveHit(float amount,Vector3 origin,EnemyHealth attacker,bool unblockable,out bool parried)
        {
            parried=false;
            if(!CanUse||!IsGuarding||IsBroken)return false;
            Vector3 delta=origin-transform.position;delta.y=0;
            if(delta.sqrMagnitude>.001f&&Vector3.Angle(transform.forward,delta)>70)return false;
            if(unblockable){Show("¡ESQUIVA!");return false;}
            lastHit=Time.time;
            if(Time.time-started<=.18f){
                parried=true;Parries++;Stability=Mathf.Max(0,Stability-8);counterUntil=Time.time+2.4f;
                if(attacker){var ai=attacker.GetComponent<RegionalEnemy>();if(ai)ai.Interrupt(1.2f);}
                combat?.AddFury(.2f);flash=1;Show("DESVÍO PERFECTO · DER. CONTRAATACA");
                CinematicCombatFeedback.Impact(.45f,transform.position+transform.forward,new Color(.45f,1,.7f));
                ForestSfx.Play("impact",transform.position,.5f,40);return true;
            }
            Stability=Mathf.Max(0,Stability-amount*2.2f);flash=.6f;
            if(Stability<=0){IsGuarding=false;brokenUntil=Time.time+.85f;motion?.Recoil();Show("GUARDIA ROTA");return false;}
            Blocks++;Show("BLOQUEO");ForestSfx.Play("impact",transform.position,.3f,55);return true;
        }
        void Update()
        {
            if(Time.timeScale<=0)return;
            var keys=Keyboard.current;var pad=Gamepad.current;
            bool pressed=(keys!=null&&keys.cKey.wasPressedThisFrame)||(pad!=null&&pad.selectButton.wasPressedThisFrame);
            bool held=(keys!=null&&keys.cKey.isPressed)||(pad!=null&&pad.selectButton.isPressed);
            if(!CanUse)EndGuard();
            else{if(pressed)BeginGuard();if(!held&&IsGuarding&&!externallyHeld)EndGuard();}
            if(!IsGuarding&&Time.time>lastHit+.7f)Stability=Mathf.MoveTowards(Stability,100,32*Time.deltaTime);
            blend=Mathf.MoveTowards(blend,IsGuarding?1:0,Time.deltaTime*12);
            flash=Mathf.MoveTowards(flash,0,Time.deltaTime*5);
            if(motion){motion.DefenseWeight=blend;motion.DefenseImpact=flash;}
            if(controller&&IsGuarding)controller.ActionMoveScale=.3f;
        }
        // Public calls can drive a held guard, as can the input adapter.
        bool externallyHeld;
        public bool HoldGuard(){bool result=BeginGuard();if(result)externallyHeld=true;return result;}
        public void ReleaseGuard(){externallyHeld=false;EndGuard();}
        void LateUpdate(){
            if(!shield)return;shield.localScale=Vector3.one*(blend*.95f);
            shield.rotation=Quaternion.LookRotation(transform.forward,Vector3.up)*Quaternion.Euler(0,0,(1-blend)*75);
        }
        void OnDisable(){EndGuard();if(motion){motion.DefenseWeight=0;motion.DefenseImpact=0;}if(shield)shield.localScale=Vector3.zero;}
        void OnGUI(){
            if(!CanUse)return;
            if(label==null)label=new GUIStyle(GUI.skin.label){fontSize=15,fontStyle=FontStyle.Bold,normal={textColor=new Color(.86f,.96f,.9f)}};
            float scale=Mathf.Min(Screen.width/1920f,Screen.height/1080f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1920*scale)/2,(Screen.height-1080*scale)/2,0),Quaternion.identity,Vector3.one*scale);GUI.depth=-910;
            GUI.color=new Color(.02f,.04f,.04f,.88f);GUI.DrawTexture(new Rect(1420,965,470,90),Texture2D.whiteTexture);GUI.color=Color.white;
            GUI.Label(new Rect(1438,978,440,27),IsBroken?"GUARDIA ROTA":CounterReady?"CLIC DER. · CONTRAATAQUE":"C · GUARDIA / DESVÍO PRECISO",label);
            GUI.color=CounterReady?new Color(1,.8f,.3f):new Color(.4f,.85f,.6f);GUI.DrawTexture(new Rect(1438,1020,430*Stability/100,7),Texture2D.whiteTexture);GUI.color=Color.white;
            if(Time.time<noticeUntil)GUI.Label(new Rect(670,790,690,35),notice,label);
        }
    }
}