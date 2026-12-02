using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ExtincionInversa.Enemies;
using ExtincionInversa.Player;

namespace ExtincionInversa.Campaign
{
    [DefaultExecutionOrder(350),DisallowMultipleComponent]
    public sealed class GuardianMelee:MonoBehaviour
    {
        public int ComboStep {get;private set;}
        public int HeavyAttacks {get;private set;}
        public float AttackTravelled {get;private set;}
        float stepApplied,stepDistance;Vector3 stepDirection;
        EnemyHealth stepTarget;
        public ReturningThorn ActiveThorn {get;private set;}
        public int ThrowsLaunched {get;private set;}
        public int ThrowsCaught {get;private set;}
        public int ThrowsBlocked {get;private set;}
        public bool CanControlThorn=>CanAct;
        public bool CanStartAction=>CanAct&&motion&&motion.CanAttack&&Time.time>=nextStrike;
        public float ThornDamage=>(30+CampaignProgress.Power*6)*(IsFurious?1.45f:1);
        bool throwing;Vector3 throwAim;EnemyHealth throwTarget;CharacterController body;
        public Vector3 ThornAnchor=>body?body.bounds.center+Vector3.up*Mathf.Min(.4f,body.height*.15f):transform.position+Vector3.up;
        Vector3 AimAt(EnemyHealth enemy) {
            var collider=enemy.GetComponentInChildren<Collider>();
            return collider?collider.bounds.center:enemy.transform.position+Vector3.up*.6f;
        }
        public int StrikesLanded {get;private set;}
        public int Finishers {get;private set;}
        public float Fury {get;private set;}
        public bool IsFurious=>Time.time<furyUntil;
        public EnemyHealth LockedTarget {get;private set;}
        public EnemyHealth FinisherTarget {get;private set;}
        public bool IsStriking=>pending;
        AlerionMotion motion;PlayerHealth health;PlayerController controller;
        float nextStrike,comboUntil,animationStarted,animationLength,furyUntil,finisherReady,scanAt,notificationUntil;
        float queuedThrowUntil,damageBoost=1,queuedHeavyUntil,advanceUntil; bool pending,heavy,finishing;EnemyHealth executionTarget;
        Transform leftArm,rightArm,leftForearm,rightForearm;
        Quaternion leftRest,rightRest,leftElbowRest,rightElbowRest;
        GUIStyle label;bool stickCycled;
        bool CanAct=>health&&!health.IsDead&&Time.timeScale>0&&(!CampaignDirector.Instance||!CampaignDirector.Instance.Intermission&&!CampaignDirector.Instance.Loading);
        void Start()
        {
            body=GetComponent<CharacterController>();motion=GetComponentInChildren<AlerionMotion>();health=GetComponent<PlayerHealth>();controller=GetComponent<PlayerController>();
            if(!motion||!health){enabled=false;return;}
            motion.onAttackRelease.AddListener(Release);
            var legacy=GetComponent<ExtincionInversa.Combat.PlayerCombat>();if(legacy)legacy.enabled=false;
            foreach(var input in GetComponentsInChildren<AlerionAttackInput>())input.enabled=false;
            foreach(var bone in motion.GetComponentsInChildren<Transform>()){
                if(bone.name=="LArm")leftArm=bone;if(bone.name=="RArm")rightArm=bone;
                if(bone.name=="LForearm")leftForearm=bone;if(bone.name=="RForearm")rightForearm=bone;
            }
            if(leftArm)leftRest=leftArm.localRotation;if(rightArm)rightRest=rightArm.localRotation;
            if(leftForearm)leftElbowRest=leftForearm.localRotation;if(rightForearm)rightElbowRest=rightForearm.localRotation;
            if(!GetComponent<GuardianGuard>())gameObject.AddComponent<GuardianGuard>();
            if(!GetComponent<EnemyIntentHUD>())gameObject.AddComponent<EnemyIntentHUD>();
            health.OnDamaged+=Damaged; if(!GetComponent<GuardianBlades>())gameObject.AddComponent<GuardianBlades>();
        }
        void OnDestroy(){if(motion)motion.onAttackRelease.RemoveListener(Release);if(health)health.OnDamaged-=Damaged;}
        void Damaged(float current,float maximum){if(motion)motion.Recoil();AddFury(.09f);CinematicCombatFeedback.Impact(.45f,transform.position,new Color(1,.25f,.17f));}
        public void AddFury(float amount){if(!IsFurious)Fury=Mathf.Clamp01(Fury+amount);}
        void Update()
        {
            if(!CanAct)return;var mouse=Mouse.current;var keys=Keyboard.current;var pad=Gamepad.current;
            
            if((mouse!=null&&mouse.rightButton.wasPressedThisFrame)||(pad!=null&&pad.dpad.right.wasPressedThisFrame))queuedHeavyUntil=Time.time+.24f;
            if(Time.time<queuedHeavyUntil&&TryHeavyAttack())queuedHeavyUntil=0;
            if((mouse!=null&&mouse.leftButton.wasPressedThisFrame)||(pad!=null&&pad.buttonWest.wasPressedThisFrame)){
                if(ActiveThorn)ActiveThorn.Recall();else queuedThrowUntil=Time.time+.23f;
            }
            if(Time.time<queuedThrowUntil&&TryThrow())queuedThrowUntil=0;
            if((keys!=null&&keys.qKey.wasPressedThisFrame)||(pad!=null&&pad.dpad.up.wasPressedThisFrame))TryFury();
            if((keys!=null&&keys.rKey.wasPressedThisFrame)||(pad!=null&&pad.dpad.down.wasPressedThisFrame))TryFinisher();
            if(pad!=null){
                float stick=pad.rightStick.ReadValue().x;if(Mathf.Abs(stick)<.35f)stickCycled=false;
                if(LockedTarget&&!stickCycled&&Mathf.Abs(stick)>.7f){CycleLock(stick>0?1:-1);stickCycled=true;}
            }
            if(LockedTarget&&mouse!=null&&Mathf.Abs(mouse.scroll.ReadValue().y)>.01f)CycleLock(mouse.scroll.ReadValue().y>0?1:-1);
            if((keys!=null&&keys.tabKey.wasPressedThisFrame)||(pad!=null&&pad.rightStickButton.wasPressedThisFrame))ToggleLock();
            if(Time.time>=scanAt){scanAt=Time.time+.15f;FindFinisher();UpdateAlert();}
            if(LockedTarget&&(LockedTarget.IsPurified||Vector3.Distance(LockedTarget.transform.position,transform.position)>28))LockedTarget=null;
            if(controller) {
                controller.CombatTarget=LockedTarget?LockedTarget.transform:null;
                controller.ActionMoveScale=motion.IsAttacking?(throwing?.65f:.28f):1f;
            }
            ApplyAttackStep();
        }
        void ApplyAttackStep()
        {
            if(!motion||!motion.IsAttacking||!body||!body.enabled)return;
            float t=motion.AttackProgress;
            float desired=stepDistance*Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.12f)/.38f));
            float distance=Mathf.Max(0,desired-stepApplied);stepApplied=desired;
            if(distance<=0)return;
            Vector3 direction=stepDirection;
            var target=finishing?executionTarget:stepTarget;
            if(target&&!target.IsPurified){
                Vector3 delta=target.transform.position-transform.position;delta.y=0;
                if(delta.sqrMagnitude>.01f)direction=delta.normalized;
                distance=Mathf.Min(distance,Mathf.Max(0,delta.magnitude-1.4f));
            }
            Vector3 before=transform.position;body.Move(direction*distance);
            AttackTravelled+=Vector3.Distance(before,transform.position);
        }
        EnemyHealth ApproachTarget()
        {
            EnemyHealth best=null;float nearest=5.5f;
            foreach(var enemy in RegionalEnemy.Active){
                if(!enemy)continue;var h=enemy.GetComponent<EnemyHealth>();if(!h||h.IsPurified)continue;
                Vector3 delta=enemy.transform.position-transform.position;delta.y=0;
                if(delta.magnitude<nearest&&Vector3.Angle(transform.forward,delta)<65&&ClearPath(h)){best=h;nearest=delta.magnitude;}
            }
            return best;
        }
        public void CancelForEvade() {
            stepDistance=stepApplied=0;stepTarget=null;pending=false;throwing=false;throwTarget=null;executionTarget=null;queuedThrowUntil=0;queuedHeavyUntil=0;advanceUntil=0;
            if(motion)motion.CancelAttack();if(controller)controller.ActionMoveScale=1;
            nextStrike=Time.time+.18f;
        }
        public bool TryLightAttack(){return TryThrow();}
        public bool TryThrow(Vector3 aim=default)
        {
            if(!CanAct)return false;
            if(ActiveThorn){ActiveThorn.Recall();return true;}
            if(!BeginAttack(false,false))return false;
            Physics.SyncTransforms();throwing=true;throwTarget=aim.sqrMagnitude>.001f?null:LockedTarget;
            if(aim.sqrMagnitude>.001f)throwAim=aim.normalized;
            else if(LockedTarget)throwAim=(AimAt(LockedTarget)-(ThornAnchor+transform.forward*.65f)).normalized;
            else {
                var camera=Camera.main;throwAim=transform.forward;
                if(camera) {
                    var ray=camera.ViewportPointToRay(new Vector3(.5f,.5f));
                    Vector3 target=ray.GetPoint(35);
                    var hits=Physics.RaycastAll(ray,50,~0,QueryTriggerInteraction.Ignore);
                    System.Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
                    foreach(var hit in hits)if(!hit.transform.IsChildOf(transform)){target=hit.point;break;}
                    throwAim=(target-(ThornAnchor+transform.forward*.65f)).normalized;
                }
            }
            stepTarget=throwTarget;stepDirection=throwAim;stepDirection.y=0;stepDirection=stepDirection.sqrMagnitude>.001f?stepDirection.normalized:transform.forward;
            return true;
        }
        public bool TryThrowAt(EnemyHealth target)
        {
            if(!target||target.IsPurified)return false;
            if(ActiveThorn)return TryThrow();
            if(!TryThrow())return false;
            throwTarget=target;stepTarget=target;Vector3 delta=target.transform.position-transform.position;delta.y=0;if(delta.sqrMagnitude>.01f)stepDirection=delta.normalized;return true;
        }
        public void ThornHit(EnemyHealth enemy,float dealt) {
            StrikesLanded++;AddFury(dealt*.0016f);if(IsFurious)health.Heal(4);
            var color=new Color(.3f,1,.65f);
            CombatNumbers.Show(enemy.transform.position+Vector3.up*1.8f,Mathf.RoundToInt(dealt).ToString(),color);
            CinematicCombatFeedback.Impact(.22f,enemy.transform.position+Vector3.up,color);
            ForestSfx.Play("impact",enemy.transform.position,.35f,45);
        }
        public void ThornCaught(ReturningThorn thorn){if(ActiveThorn!=thorn)return;ThrowsCaught++;ActiveThorn=null;ForestSfx.Play("beam_charge",transform.position,.2f,80);}
        public void ThornBlocked(){ThrowsBlocked++;}
        public void ThornRemoved(ReturningThorn thorn){if(ActiveThorn==thorn)ActiveThorn=null;}
        public bool TryHeavyAttack(){return BeginAttack(true,false);}
        bool BeginAttack(bool isHeavy,bool isFinisher)
        {
            if(!CanAct||!motion||motion.IsAttacking||Time.time<nextStrike)return false;
            heavy=isHeavy;finishing=isFinisher;throwing=false;
            int step=Time.time<comboUntil?ComboStep%3+1:1;
            animationLength=isHeavy?.82f:IsFurious?.48f:.62f;
            motion.StrikeStyle=isFinisher?8:isHeavy?(HeavyAttacks%2==0?4:6):5;motion.attackDuration=animationLength;motion.attackCooldown=.035f;
            var defense=GetComponent<GuardianGuard>();if(defense)defense.ReleaseGuard();
            if(!motion.TryAttack())return false;
            damageBoost=isHeavy&&!isFinisher&&defense&&defense.TryConsumeCounter()?1.65f:1;
            if(isHeavy&&!isFinisher)HeavyAttacks++;
            stepApplied=0;stepDistance=isFinisher?.55f:isHeavy?1.05f:.42f;
            stepDirection=transform.forward;stepTarget=isHeavy?ApproachTarget():null;
            advanceUntil=Time.time+animationLength;ComboStep=isHeavy?3:step;comboUntil=Time.time+1.25f;nextStrike=Time.time+animationLength+.045f;animationStarted=Time.time;pending=true;
            ForestSfx.Play(isHeavy?"axe_swing":"beam_charge",transform.position,isHeavy?.55f:.25f,50);return true;
        }
        public bool TryFury()
        {
            if(!CanAct||Fury<.999f||IsFurious)return false;
            Fury=0;furyUntil=Time.time+8;health.Heal(15);health.Protect(.7f);
            CampaignVfx.Pulse(transform.position,new Color(1,.7f,.25f),8,1);
            CinematicCombatFeedback.Impact(.8f,transform.position,new Color(1,.66f,.22f));
            CampaignDirector.Instance?.Announce("FURIA DEL GUARDIÁN","Ocho segundos de lanzamientos rápidos y ataques que recuperan vida.",3);return true;
        }
        public bool TryFinisher()
        {
            FindFinisher();if(!CanAct||!FinisherTarget||Time.time<finisherReady)return false;
            executionTarget=FinisherTarget;if(!ClearPath(executionTarget)){executionTarget=null;return false;}if(!BeginAttack(true,true)){executionTarget=null;return false;}
            var actor=executionTarget.GetComponent<RegionalEnemy>();if(actor)actor.Stun(1.1f);finisherReady=Time.time+3;health.Protect(1);return true;
        }
        void UpdateAlert()
        {
            Transform threat=null;float nearest=18;
            foreach(var enemy in RegionalEnemy.Active){
                if(!enemy)continue;var h=enemy.GetComponent<EnemyHealth>();if(!h||h.IsPurified)continue;
                float distance=Vector3.Distance(transform.position,enemy.transform.position);
                if(distance<nearest){nearest=distance;threat=enemy.transform;}
            }
            if(motion)motion.SetThreat(threat,threat?threat.position-transform.position:transform.forward);
        }
        void FindFinisher()
        {
            FinisherTarget=null;float nearest=4;
            foreach(var enemy in RegionalEnemy.Active){
                if(!enemy)continue;var h=enemy.GetComponent<EnemyHealth>();if(!h||h.IsPurified||h.CurrentContamination/h.MaxContamination>.24f)continue;
                float d=Vector3.Distance(enemy.transform.position,transform.position);if(d<nearest){nearest=d;FinisherTarget=h;}
            }
        }
        public void ToggleLock()
        {
            if(LockedTarget){LockedTarget=null;return;}
            float best=float.MaxValue;var camera=Camera.main;
            foreach(var enemy in RegionalEnemy.Active){
                if(!enemy)continue;var h=enemy.GetComponent<EnemyHealth>();if(!h||h.IsPurified)continue;
                float distance=Vector3.Distance(transform.position,enemy.transform.position);if(distance>26)continue;
                Vector3 v=camera?camera.WorldToViewportPoint(enemy.transform.position+Vector3.up):new Vector3(.5f,.5f,1);
                if(v.z<=0)continue;float score=distance+Mathf.Abs(v.x-.5f)*16;if(score<best){best=score;LockedTarget=h;}
            }
        }
        public bool CycleLock(int direction){
            var camera=Camera.main;if(!camera||!LockedTarget)return false;
            var options=new List<EnemyHealth>();
            foreach(var enemy in RegionalEnemy.Active){
                if(!enemy)continue;var h=enemy.GetComponent<EnemyHealth>();if(!h||h.IsPurified||Vector3.Distance(transform.position,h.transform.position)>28)continue;
                var v=camera.WorldToViewportPoint(AimAt(h));if(v.z>0&&v.x>=0&&v.x<=1&&v.y>=-.1f&&v.y<=1.1f)options.Add(h);
            }
            if(options.Count<2)return false;
            options.Sort((a,b)=>camera.WorldToViewportPoint(AimAt(a)).x.CompareTo(camera.WorldToViewportPoint(AimAt(b)).x));
            int index=options.IndexOf(LockedTarget);if(index<0){LockedTarget=options[direction>=0?0:options.Count-1];return true;}
            LockedTarget=options[(index+(direction>=0?1:-1)+options.Count)%options.Count];return true;
        }
        void Release()
        {
            if(!pending||!CanAct)return;pending=false;
            if(throwing) {
                var origin=ThornAnchor+transform.forward*.65f;
                Physics.SyncTransforms();if(throwTarget&&!throwTarget.IsPurified)throwAim=(AimAt(throwTarget)-origin).normalized;throwTarget=null;
                ActiveThorn=ReturningThorn.Launch(this,origin,throwAim);
                ThrowsLaunched++;throwing=false;return;
            }
            float radius=heavy?4.6f:ComboStep==3?4.1f:3.5f;
            float amount=(heavy?47:ComboStep==3?37:24)+CampaignProgress.Power*6;
            if(IsFurious)amount*=1.45f;amount*=damageBoost;
            Color color=IsFurious?new Color(1,.63f,.2f):heavy?new Color(.9f,1,.6f):new Color(.35f,1,.7f);
            CombatSlash.Create(transform.position+Vector3.up,transform.rotation,radius,color,heavy);
            var unique=new HashSet<EnemyHealth>();int hitCount=0;
            foreach(var collider in Physics.OverlapSphere(transform.position+Vector3.up,radius)){
                var enemy=collider.GetComponentInParent<EnemyHealth>();if(!enemy||enemy.IsPurified||!unique.Add(enemy))continue;
                Vector3 delta=enemy.transform.position-transform.position;delta.y=0;
                if(!finishing&&Vector3.Angle(transform.forward,delta)>(heavy?100:75))continue;
                if(finishing&&enemy!=executionTarget)continue;
                if(!ClearPath(enemy))continue;
                var behavior=enemy.GetComponent<RegionalEnemy>();if(finishing&&behavior)behavior.Stun(.7f);
                float before=enemy.CurrentContamination;enemy.TakeDamage(finishing?10000:amount);float dealt=before-enemy.CurrentContamination;
                if(dealt<=0){CampaignVfx.Pulse(enemy.transform.position,new Color(1,.52f,.16f),1,.4f);continue;}
                if(behavior)behavior.Knockback(delta,heavy?1.1f:.4f);
                hitCount++;StrikesLanded++;AddFury(dealt*.0016f);if(IsFurious)health.Heal(5);
                CombatNumbers.Show(enemy.transform.position+Vector3.up*1.8f,Mathf.RoundToInt(dealt).ToString(),color);
                if(finishing){Finishers++;health.Heal(12);AddFury(.2f);notificationUntil=Time.time+1.5f;CampaignVfx.Pulse(enemy.transform.position,color,5,1);}
            }
            if(hitCount>0){CinematicCombatFeedback.Impact(finishing?1:heavy?.7f:.35f,transform.position+transform.forward*2,color);ForestSfx.Play(finishing?"purified":"impact",transform.position,.6f,30);}
            else ForestSfx.Play("axe_swing",transform.position,.26f,80);
            executionTarget=null;
        }
        bool ClearPath(EnemyHealth enemy)
        {
            Vector3 a=transform.position+Vector3.up,b=enemy.transform.position+Vector3.up;
            foreach(var hit in Physics.RaycastAll(a,(b-a).normalized,Vector3.Distance(a,b),~0,QueryTriggerInteraction.Ignore))
                if(!hit.transform.IsChildOf(transform)&&!hit.transform.IsChildOf(enemy.transform)&&!hit.collider.GetComponentInParent<EnemyHealth>())return false;
            return true;
        }
        void OnGUI()
        {
            if(!CanAct)return;if(label==null)label=new GUIStyle(GUI.skin.label){fontSize=15,fontStyle=FontStyle.Bold,normal={textColor=new Color(.9f,.96f,.9f)}};
            float s=Mathf.Min(Screen.width/1920f,Screen.height/1080f);GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1920*s)/2,(Screen.height-1080*s)/2,0),Quaternion.identity,Vector3.one*s);GUI.depth=-900;
            GUI.color=new Color(.02f,.04f,.04f,.9f);GUI.DrawTexture(new Rect(30,929,490,128),Texture2D.whiteTexture);GUI.color=Color.white;
            GUI.Label(new Rect(49,945,455,28),"CLIC  LANZA / RECOBRA  ·  DER.  FUERTE",label);
            GUI.Label(new Rect(49,979,455,24),IsFurious?"FURIA ACTIVA":Fury>=.999f?"[ Q ]  DESATAR FURIA":"FURIA DEL GUARDIÁN",label);
            GUI.color=IsFurious?new Color(1,.65f,.2f):new Color(.4f,.9f,.62f);GUI.DrawTexture(new Rect(49,1010,451*(IsFurious?Mathf.Clamp01((furyUntil-Time.time)/8):Fury),6),Texture2D.whiteTexture);GUI.color=Color.white;
            GUI.Label(new Rect(49,1027,455,23),"TAB  FIJAR · RUEDA  CAMBIAR · F  RAYO",label);
            if(ActiveThorn)GUI.Label(new Rect(575,956,410,38),ActiveThorn.IsReturning?"LANZA EN REGRESO":"CLIC PARA RECOBRAR LA LANZA",label);
            GUI.color=new Color(.65f,1,.8f,.8f);
            GUI.DrawTexture(new Rect(952,539,6,2),Texture2D.whiteTexture);GUI.DrawTexture(new Rect(963,539,6,2),Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(959,532,2,6),Texture2D.whiteTexture);GUI.DrawTexture(new Rect(959,543,2,6),Texture2D.whiteTexture);GUI.color=Color.white;
            if(FinisherTarget)GUI.Label(new Rect(730,710,500,45),"[ R ]  REMATE VITAL",label);
            if(Time.time<notificationUntil)GUI.Label(new Rect(730,650,500,45),"PURIFICACIÓN DECISIVA",label);
            if(LockedTarget&&Camera.main){var v=Camera.main.WorldToViewportPoint(LockedTarget.transform.position+Vector3.up*2.2f);if(v.z>0)GUI.Label(new Rect(v.x*1920-20,(1-v.y)*1080-30,80,50),"◇",label);}
        }
    }
}
