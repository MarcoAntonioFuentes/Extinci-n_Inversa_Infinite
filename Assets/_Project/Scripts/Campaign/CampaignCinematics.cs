using System;
using System.Collections;
using UnityEngine.AI;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using Unity.Cinemachine;
using TMPro;
using ExtincionInversa.Player;
using ExtincionInversa.Enemies;
using ExtincionInversa.Animals;

namespace ExtincionInversa.Campaign
{
    [DefaultExecutionOrder(1200),DisallowMultipleComponent]
    public sealed class CampaignCinematics:MonoBehaviour
    {
        public static CampaignCinematics Instance {get;private set;}
        public static bool IsPlaying=>Instance&&Instance.playing;
        public string SequenceName {get;private set;}
        public int CompletedSequences {get;private set;}
        public float Progress=>playing?Mathf.Clamp01(age/duration):1;
        bool playing;float age,duration,previousScale;int kind,chapter;
        Camera shotCamera;CinemachineBrain brain;bool brainEnabled;
        Vector3 savedPosition,focus,focusForward,heroFace;Quaternion savedRotation;float savedFov;
        sealed class CrowdActor {public EnemyHealth actor;public Bounds bounds;public readonly System.Collections.Generic.List<Renderer> hidden=new System.Collections.Generic.List<Renderer>();}
        readonly System.Collections.Generic.List<CrowdActor> crowd=new System.Collections.Generic.List<CrowdActor>();readonly System.Collections.Generic.List<Renderer> portraitHidden=new System.Collections.Generic.List<Renderer>();float nextOcclusion;
        PlayerHealth player;TrappedAnimal rescued;Transform visual;Vector3 visualPosition;
        CursorLockMode savedLock;bool savedCursor;
        readonly List<Canvas> hidden=new List<Canvas>();
        GameObject overlay,motes;Image fade;TextMeshProUGUI title,subtitle,skip;
        AudioSource sound,score;AudioClip drone;Material moteMaterial;Texture2D moteMask;Action completed;
        CinematicActorPerformance performance;
        public int ShotIndex {get;private set;}=-1;
        public static bool IsReturning=>Instance&&Instance.returning;
        public bool SignatureShown {get;private set;}
        public bool SignatureVisible=>signatureRing&&signatureRing.enabled;
        bool returning;Coroutine returnRoutine;LineRenderer signatureRing;Light signatureLight;float signatureAt=-99,shotYaw;readonly Vector3[] ringPoints=new Vector3[97];
        public int AnimatedNodes=>performance!=null?performance.NodeCount:0;
        struct Shot {public Vector3 from,to,lookFrom,lookTo;public float fovFrom,fovTo;public string caption;}
        readonly Shot[] shots=new Shot[3];Vector3 cameraVelocity;
        Image progressLine,accentLine;RectTransform topBand,bottomBand;TextMeshProUGUI shotLabel;CanvasGroup narrative;GameObject lighting;
        public void PlayArrival(int region){Begin(0,region,null,null);}
        public void PlayGuardian(int region,EnemyHealth boss){Begin(1,region,boss,null);}
        public void PlayRestoration(int region,Action done){Begin(2,region,null,done);}
        public void PlayRescue(int region,TrappedAnimal animal){var grounding=animal?animal.GetComponent<FaunaGrounding>():null;if(grounding)grounding.Snap();Begin(3,region,null,null,animal);}
        void Awake(){Instance=this;}
        void Begin(int sequence,int region,EnemyHealth subject,Action done,TrappedAnimal animal=null){
            if(playing)Finish(false);CancelReturn();
            shotCamera=Camera.main;player=UnityEngine.Object.FindFirstObjectByType<PlayerHealth>();
            if(!shotCamera||!player||player.IsDead){done?.Invoke();return;}
            var combat=player.GetComponent<GuardianMelee>();if(combat)combat.CancelForEvade();
            kind=sequence;chapter=region;completed=done;rescued=animal;age=0;duration=kind==0?7.8f:kind==1?6.2f:kind==3?4.8f:5.8f;ShotIndex=-1;cameraVelocity=Vector3.zero;SignatureShown=false;signatureAt=-99;shotYaw=0;
            SequenceName=kind==0?"LLEGADA":kind==1?"GUARDIÁN":kind==3?"GRATITUD":"RESTAURACIÓN";
            savedPosition=shotCamera.transform.position;savedRotation=shotCamera.transform.rotation;savedFov=shotCamera.fieldOfView;
            brain=shotCamera.GetComponent<CinemachineBrain>();brainEnabled=brain&&brain.enabled;if(brain)brain.enabled=false;
            focus=rescued?rescued.transform.position:subject?subject.transform.position:player.transform.position;focusForward=subject?subject.transform.forward:player.transform.forward;
            previousScale=Time.timeScale;savedLock=Cursor.lockState;savedCursor=Cursor.visible;
            foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if(canvas.isActiveAndEnabled&&canvas.renderMode==RenderMode.ScreenSpaceOverlay){hidden.Add(canvas);canvas.enabled=false;}
            var motion=player.GetComponentInChildren<AlerionMotion>();visual=motion?motion.transform:null;if(visual){visualPosition=visual.localPosition;heroFace=visual.position+Vector3.up;foreach(var bone in visual.GetComponentsInChildren<Transform>(true))if(bone.name=="Head"){heroFace=bone.position;break;}}
            if(!overlay)Build();overlay.SetActive(true);shotLabel.alpha=1;accentLine.color=CampaignProgress.Colors[chapter];progressLine.rectTransform.parent.gameObject.SetActive(true);
            title.text=kind==0?CampaignProgress.Names[chapter]:kind==1?(chapter==0?"GUARDABOSQUE DE HIERRO":chapter==1?"KHARU · ESCARABAJO DEL SIROCO":"IGNAR · TITÁN DE OBSIDIANA"):kind==3?"UNA VIDA VUELVE AL MUNDO":"LA VIDA VUELVE A RESPIRAR";
            subtitle.text=kind==0?(chapter==0?"Bajo el hierro, el bosque aún recuerda tu nombre.":chapter==1?"Cada gota guarda la memoria de un mundo vivo.":"Entre las cenizas, una última semilla se resiste."):
                kind==1?"El guardián ha despertado. Tu próximo paso decidirá el destino de esta región.":chapter==2?"Tres regiones. Una promesa cumplida. La naturaleza vuelve a levantarse.":"El ecosistema renace. Alerion está preparado para continuar.";
            skip.text="ESPACIO / ESC · SALTAR     |     MANDO: SUR / START";
            playing=true;Time.timeScale=0;Cursor.lockState=CursorLockMode.None;Cursor.visible=false;
            sound.volume=.5f*GamePreferences.Effects;sound.clip=Resources.Load<AudioClip>(kind==1?"ForestSfx/machine_strike":kind>=2?"ForestSfx/purified":"ForestSfx/wolf_summon");if(sound.clip)sound.Play();
            CacheCrowd(subject);performance=new CinematicActorPerformance(player,subject,kind,rescued);BuildShots();CreateLighting();CreateMotes();CreateSignature();score.Play();Pose();
        }
        void Update(){
            if(!playing)return;
            if(!shotCamera||!player||player.IsDead){Finish(false);return;}
            var k=Keyboard.current;var p=Gamepad.current;
            if((k!=null&&(k.spaceKey.wasPressedThisFrame||k.escapeKey.wasPressedThisFrame))||(p!=null&&(p.buttonSouth.wasPressedThisFrame||p.startButton.wasPressedThisFrame))){Skip();return;}
            age+=Time.unscaledDeltaTime;Pose();if(age>=duration)Finish(true);
        }
        public void Skip(){if(playing)Finish(true);}
        static float Ease(float t){t=Mathf.Clamp01(t);return t*t*t*(t*(t*6-15)+10);}
        void AddShot(int index,Vector3 from,Vector3 to,Vector3 lookFrom,Vector3 lookTo,float firstFov,float lastFov,string caption){shots[index]=new Shot{from=from,to=to,lookFrom=lookFrom,lookTo=lookTo,fovFrom=firstFov,fovTo=lastFov,caption=caption};}
        void BuildShots(){
            Vector3 hero=player.transform.position,f=player.transform.forward,r=player.transform.right;
            if(kind==3){BuildRescueShots(hero,f,r);return;}
            if(kind==0){
                float side=chapter==1?-1:1;float height=chapter==2?6.5f:5.2f;
                AddShot(0,hero+f*6+r*10*side+Vector3.up*height,hero+f*5+r*8*side+Vector3.up*(height-.8f),hero+f*8+Vector3.up,hero+f*5+Vector3.up*1.2f,60,55,chapter==0?"El silencio no es paz.":chapter==1?"El desierto conserva una memoria antigua.":"La ceniza no ha conseguido apagarlo todo.");
                AddShot(1,heroFace+f*3.4f+r*1.6f*side+Vector3.up*.3f,heroFace+f*3+r*1.1f*side+Vector3.up*.22f,heroFace-Vector3.up*.18f,heroFace-Vector3.up*.15f,48,43,"ALERION · EL GUARDIÁN DEL RENACER");
                AddShot(2,hero-f*5+r*2.5f*side+Vector3.up*2.6f,hero-f*4.2f+r*1.4f*side+Vector3.up*2.2f,hero+f*7+Vector3.up*1.2f,hero+f*10+Vector3.up,61,64,chapter==0?"Devuelve al bosque su voz.":chapter==1?"Haz que el agua vuelva a encontrar su camino.":"Protege la última semilla.");
            }else if(kind==1){
                f=focusForward;r=Vector3.Cross(Vector3.up,f);float h=chapter==2?3.2f:1.4f;float distance=chapter==2?10.5f:9;
                AddShot(0,focus+f*distance+r*4.4f+Vector3.up*(h+1.5f),focus+f*(distance-.8f)+r*3.3f+Vector3.up*(h+.9f),focus+Vector3.up*h,focus+Vector3.up*h,56,52,chapter==0?"El hierro ha tomado el corazón del bosque.":chapter==1?"Kharu despierta bajo la arena.":"Ignar se alza desde las entrañas de la caldera.");
                AddShot(1,focus+f*(chapter==0?8.5f:chapter==2?6.5f:5.5f)-r*(chapter==0?3.2f:2.2f)+Vector3.up*(h+(chapter==0?2.6f:.8f)),focus+f*(chapter==0?7.8f:chapter==2?6:5)-r*(chapter==0?2.4f:1.5f)+Vector3.up*(h+(chapter==0?2.2f:.6f)),focus+Vector3.up*(h+(chapter==0?.9f:.65f)),focus+Vector3.up*(h+(chapter==0?1:.75f)),chapter==0?57:51,chapter==0?53:47,chapter==0?"Cada golpe de su pala deja una oportunidad.":chapter==1?"La memoria del oasis sigue viva en su coraza.":"Un corazón de fuego. Una voluntad por liberar.");
                AddShot(2,focus+f*(distance+.5f)+r*1.5f+Vector3.up*1.2f,focus+f*distance+r*2+Vector3.up*1.6f,focus+Vector3.up*h,focus+Vector3.up*(h+.2f),61,58,"PURIFICA AL GUARDIÁN · RESTAURA LA REGIÓN");
            }else{
                AddShot(0,heroFace+f*4.3f+r*2.5f+Vector3.up*.3f,heroFace+f*3.9f+r*2+Vector3.up*.2f,heroFace-Vector3.up*.3f,heroFace-Vector3.up*.25f,53,49,"Lo que parecía perdido vuelve a despertar.");
                AddShot(1,hero-f*3+r*6+Vector3.up*3.5f,hero-f*4+r*5+Vector3.up*4.6f,hero+f*3+Vector3.up,hero+f*5+Vector3.up,61,65,chapter==0?"El bosque vuelve a respirar.":chapter==1?"La memoria del agua regresa al oasis.":"La vida también puede nacer de la ceniza.");
                AddShot(2,hero-f*6+r*3+Vector3.up*5,hero-f*7+r*2+Vector3.up*6,hero+f*7+Vector3.up,hero+f*10+Vector3.up,65,68,chapter==2?"Tres regiones. Una promesa cumplida.":"Otro camino se abre ante Alerion.");
            }
        }
        void BuildRescueShots(Vector3 hero,Vector3 forward,Vector3 right){
            Vector3 animalFocus=focus+Vector3.up*.6f;float radius=.7f;
            if(rescued){
                bool found=false;Bounds bounds=new Bounds();
                foreach(var renderer in rescued.GetComponentsInChildren<Renderer>())if(renderer.enabled&&(renderer is MeshRenderer||renderer is SkinnedMeshRenderer)){if(!found){bounds=renderer.bounds;found=true;}else bounds.Encapsulate(renderer.bounds);}
                if(found){animalFocus=bounds.center;radius=Mathf.Clamp(Mathf.Max(bounds.extents.x,bounds.extents.y,bounds.extents.z),.35f,1.8f);}
                var fauna=FaunaGrounding.FindVisualRoot(rescued.transform);if(fauna)foreach(var bone in fauna.GetComponentsInChildren<Transform>())if(bone.name=="Head"){animalFocus=bone.position;break;}
            }
            Vector3 shared=(heroFace+animalFocus)*.5f;Vector3 separation=focus-hero;separation.y=0;
            Vector3 view=Mathf.Abs(Vector3.Dot(separation.normalized,forward))<.7f?forward:right;
            float pairDistance=Mathf.Max(4.8f,separation.magnitude*1.2f+2.8f);
            AddShot(0,shared+view*pairDistance+Vector3.up*1.1f,shared+view*(pairDistance-.6f)+Vector3.up*.8f,shared,shared,58,54,"Las cadenas se rompen. La vida vuelve a elegir su camino.");
            Vector3 animalForward=rescued?rescued.transform.forward:forward,animalRight=Vector3.Cross(Vector3.up,animalForward);float portrait=Mathf.Clamp(radius*2.2f,1.5f,4.5f);
            AddShot(1,animalFocus+animalForward*(portrait+.3f)+animalRight*.9f+Vector3.up*.35f,animalFocus+animalForward*portrait+animalRight*.65f+Vector3.up*.25f,animalFocus-Vector3.up*.1f,animalFocus-Vector3.up*.12f,52,48,"Tu fuerza también está en aquello que proteges.");
            AddShot(2,hero-forward*4.5f+right*2+Vector3.up*2.3f,hero-forward*5+right*1.5f+Vector3.up*2.6f,shared,shared+forward*.4f,61,64,"LA REGIÓN RECUERDA ESTE RESCATE");
        }
        void Pose(){
            if(!shotCamera||!player)return;float t=Mathf.Clamp01(age/duration);
            int index=t<.3f?0:t<.62f?1:2;float start=index==0?0:index==1?.3f:.62f;float end=index==0?.3f:index==1?.62f:.86f;
            bool changed=ShotIndex!=index;
            if(changed){ShotIndex=index;subtitle.text=shots[index].caption;shotLabel.text="CAPÍTULO 0"+(chapter+1)+"     ·     "+(index+1)+" / 3";cameraVelocity=Vector3.zero;
                if(index>0){var cue=Resources.Load<AudioClip>(index==1?"ForestSfx/beam_charge":kind==1?"ForestSfx/impact":"ForestSfx/purified");if(cue)sound.PlayOneShot(cue,index==1?.3f:.22f);}
            }
            float u=GamePreferences.ReduceMotion?.5f:Ease((t-start)/(end-start));var shot=shots[index];
            Vector3 look=Vector3.Lerp(shot.lookFrom,shot.lookTo,u),rawPoint=Vector3.Lerp(shot.from,shot.to,u);
            if(changed)shotYaw=ChooseClearAngle(look,rawPoint);
            Vector3 point=ClearCamera(look,look+Quaternion.AngleAxis(shotYaw,Vector3.up)*(rawPoint-look));
            Quaternion rotation=Quaternion.LookRotation((look-point).normalized,Vector3.up);
            if(changed||GamePreferences.ReduceMotion)shotCamera.transform.SetPositionAndRotation(point,rotation);
            else{shotCamera.transform.position=Vector3.SmoothDamp(shotCamera.transform.position,point,ref cameraVelocity,.13f,Mathf.Infinity,Time.unscaledDeltaTime);shotCamera.transform.rotation=Quaternion.Slerp(shotCamera.transform.rotation,rotation,1-Mathf.Exp(-12*Time.unscaledDeltaTime));}
            shotCamera.transform.position=ClearCamera(look,shotCamera.transform.position);
            shotCamera.fieldOfView=GamePreferences.ReduceMotion?58:Mathf.Lerp(shot.fovFrom,shot.fovTo,u);
            // Restore the gameplay view only under a complete fade, never through the actor.
            if(t>.91f){shotCamera.transform.SetPositionAndRotation(savedPosition,savedRotation);shotCamera.fieldOfView=savedFov;}
            if(visual)visual.localPosition=visualPosition+Vector3.up*(Mathf.Sin(age*2.2f)*.008f);
            performance?.Evaluate(age,t);UpdateSignature(t);UpdateFrameVisibility(look);
            float opacity=Mathf.Max(1-Mathf.Clamp01(age/.5f),Ease((t-.84f)/.055f));
            opacity=Mathf.Max(opacity,Mathf.Max(1-Mathf.Clamp01(Mathf.Abs(t-.3f)/.023f),1-Mathf.Clamp01(Mathf.Abs(t-.62f)/.023f)));
            fade.color=new Color(.005f,.012f,.01f,opacity);
            narrative.alpha=Mathf.Min(Mathf.Clamp01(age/.8f),1-Mathf.Clamp01((t-.8f)/.06f));
            float band=96*Ease(age/.65f);topBand.sizeDelta=new Vector2(0,band);topBand.anchoredPosition=new Vector2(0,-band*.5f);bottomBand.sizeDelta=new Vector2(0,band);bottomBand.anchoredPosition=new Vector2(0,band*.5f);
            progressLine.rectTransform.anchorMax=new Vector2(t,1);skip.alpha=Mathf.Clamp01(age-1);
            score.volume=.22f*GamePreferences.Music*Mathf.Min(Mathf.Clamp01(age/.8f),Mathf.Clamp01((duration-age)/.7f));
        }
        void CacheCrowd(EnemyHealth subject){
            RestoreFrameVisibility();nextOcclusion=0;
            foreach(var actor in UnityEngine.Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None)){
                if(actor==subject)continue;var entry=new CrowdActor{actor=actor};bool found=false;
                foreach(var renderer in actor.GetComponentsInChildren<Renderer>())if(renderer.enabled&&(renderer is MeshRenderer||renderer is SkinnedMeshRenderer)){if(!found){entry.bounds=renderer.bounds;found=true;}else entry.bounds.Encapsulate(renderer.bounds);}
                if(found)crowd.Add(entry);
            }
        }
        void RestorePortrait(){foreach(var renderer in portraitHidden)if(renderer)renderer.enabled=true;portraitHidden.Clear();}
        void UpdateFrameVisibility(Vector3 look){
            if(kind==3&&ShotIndex==1){if(portraitHidden.Count==0&&visual)foreach(var renderer in visual.GetComponentsInChildren<Renderer>())if(renderer.enabled){portraitHidden.Add(renderer);renderer.enabled=false;}}
            else if(portraitHidden.Count>0)RestorePortrait();
            if(Time.unscaledTime<nextOcclusion)return;nextOcclusion=Time.unscaledTime+.08f;
            Vector3 cameraPosition=shotCamera.transform.position;Vector3 delta=look-cameraPosition;float length=delta.magnitude;if(length<.01f)return;var ray=new Ray(cameraPosition,delta/length);
            foreach(var entry in crowd){
                if(!entry.actor)continue;
                bool blocks=entry.hidden.Count>0||entry.bounds.SqrDistance(cameraPosition)<3.24f||(entry.bounds.IntersectRay(ray,out var distance)&&distance<length-.15f);
                if(!blocks)continue;
                foreach(var renderer in entry.actor.GetComponentsInChildren<Renderer>())if(renderer.enabled&&(renderer is MeshRenderer||renderer is SkinnedMeshRenderer)){entry.hidden.Add(renderer);renderer.enabled=false;}
            }
        }
        void RestoreFrameVisibility(){RestorePortrait();foreach(var entry in crowd)foreach(var renderer in entry.hidden)if(renderer)renderer.enabled=true;crowd.Clear();}
        void CreateLighting(){
            lighting=new GameObject("Iluminación cinematográfica");Vector3 origin=kind==1?focus:player.transform.position;Vector3 forward=kind==1?focusForward:player.transform.forward;
            var key=new GameObject("Luz del rostro").AddComponent<Light>();key.transform.SetParent(lighting.transform);key.type=LightType.Point;key.transform.position=origin+forward*3+Vector3.up*3.5f;key.color=chapter==2?new Color(1,.65f,.4f):new Color(1,.88f,.65f);signatureLight=key;key.intensity=8;key.range=10;key.shadows=LightShadows.None;
            var rim=new GameObject("Contorno regional").AddComponent<Light>();rim.transform.SetParent(lighting.transform);rim.type=LightType.Point;rim.transform.position=origin-forward*2+Vector3.up*2.5f;rim.color=CampaignProgress.Colors[chapter];rim.intensity=2;rim.range=8;rim.shadows=LightShadows.None;
        }
        float ChooseClearAngle(Vector3 look,Vector3 desired){
            float original=(desired-look).magnitude,best=Vector3.Distance(look,ClearCamera(look,desired));float angle=0;
            if(best>=original-.25f)return 0;
            foreach(float candidate in new[]{-40f,-22f,22f,40f}){
                Vector3 point=look+Quaternion.AngleAxis(candidate,Vector3.up)*(desired-look);
                float clear=Vector3.Distance(look,ClearCamera(look,point));
                if(clear>best+.35f){best=clear;angle=candidate;}
            }return angle;
        }
        void CreateSignature(){
            if(kind==0)return;
            signatureRing=new GameObject("Onda del despertar").AddComponent<LineRenderer>();signatureRing.enabled=false;signatureRing.useWorldSpace=true;signatureRing.positionCount=ringPoints.Length;
            signatureRing.sharedMaterial=CampaignVfx.Energy;signatureRing.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;signatureRing.receiveShadows=false;signatureRing.startWidth=signatureRing.endWidth=.065f;
        }
        void UpdateSignature(float progress){
            if(!signatureRing)return;
            if(!SignatureShown&&progress>=.5f){
                SignatureShown=true;signatureAt=age;
                var cue=Resources.Load<AudioClip>(kind>=2?"ForestSfx/purified":chapter==0?"ForestSfx/machine_strike":chapter==1?"ForestSfx/thorn_grow":"ForestSfx/impact");if(cue)sound.PlayOneShot(cue,.7f);
            }
            if(!SignatureShown)return;float u=Mathf.Clamp01((age-signatureAt)/1.25f);signatureRing.enabled=u<1;
            Vector3 center=kind==1?focus:player.transform.position;if(NavMesh.SamplePosition(center,out var ground,4,NavMesh.AllAreas))center=ground.position;center+=Vector3.up*.12f;
            float radius=Mathf.Lerp(.4f,kind==1?6:4,Ease(u));
            for(int i=0;i<ringPoints.Length;i++){float angle=i*Mathf.PI*2/(ringPoints.Length-1);ringPoints[i]=center+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*radius;}
            signatureRing.SetPositions(ringPoints);var color=CampaignProgress.Colors[chapter];color.a=(1-u)*.8f;signatureRing.startColor=signatureRing.endColor=color;signatureRing.startWidth=signatureRing.endWidth=.065f*(1-u);
            if(signatureLight)signatureLight.intensity=8+(GamePreferences.ReduceMotion?0:(1-u)*4);
            if(kind==1&&!GamePreferences.ReduceMotion&&age-signatureAt<.25f){
                float impact=1-(age-signatureAt)/.25f;Vector3 offset=shotCamera.transform.right*Mathf.Sin(age*71)*.018f*impact;
                shotCamera.transform.position+=offset;
            }
        }
        void CancelReturn(){if(returnRoutine!=null)StopCoroutine(returnRoutine);returnRoutine=null;returning=false;if(overlay)overlay.SetActive(false);}
        IEnumerator FadeBack(){
            returning=true;narrative.alpha=0;shotLabel.alpha=0;skip.alpha=0;accentLine.color=Color.clear;progressLine.rectTransform.parent.gameObject.SetActive(false);
            topBand.sizeDelta=bottomBand.sizeDelta=Vector2.zero;float elapsed=0;
            while(elapsed<.4f){fade.color=new Color(.005f,.012f,.01f,1-Ease(elapsed/.4f));elapsed+=Time.unscaledDeltaTime;yield return null;}
            overlay.SetActive(false);returning=false;returnRoutine=null;
        }
        Vector3 ClearCamera(Vector3 look,Vector3 point){
            Vector3 delta=point-look;float length=delta.magnitude;if(length<.1f)return point;
            float clear=length;
            foreach(var hit in Physics.SphereCastAll(look,.22f,delta/length,length,~0,QueryTriggerInteraction.Ignore)){
                if(hit.collider.GetComponentInParent<PlayerHealth>()||hit.collider.GetComponentInParent<EnemyHealth>())continue;
                clear=Mathf.Min(clear,Mathf.Max(.8f,hit.distance-.2f));
            }
            return look+delta.normalized*clear;
        }
        void Finish(bool invoke){
            if(!playing)return;playing=false;
            if(shotCamera){shotCamera.transform.SetPositionAndRotation(savedPosition,savedRotation);shotCamera.fieldOfView=savedFov;}
            performance?.Restore();performance=null;RestoreFrameVisibility();
            if(lighting)Destroy(lighting);if(score)score.Stop();
            if(brain)brain.enabled=brainEnabled;if(visual)visual.localPosition=visualPosition;
            foreach(var canvas in hidden)if(canvas)canvas.enabled=true;hidden.Clear();
            if(signatureRing)Destroy(signatureRing.gameObject);if(motes)Destroy(motes);if(sound)sound.Stop();
            if(!invoke&&overlay)overlay.SetActive(false);
            Time.timeScale=previousScale;Cursor.lockState=savedLock;Cursor.visible=savedCursor;
            if(player){var controller=player.GetComponent<PlayerController>();if(controller)controller.ResetLookAfterPause();}
            if(invoke&&player)player.Protect(.55f);
            if(invoke&&isActiveAndEnabled)returnRoutine=StartCoroutine(FadeBack());
            var callback=completed;completed=null;CompletedSequences++;if(invoke)callback?.Invoke();
        }
        RectTransform Box(Transform parent,string name,Vector2 min,Vector2 max,Vector2 offset,Vector2 size){
            var g=new GameObject(name,typeof(RectTransform));var r=(RectTransform)g.transform;r.SetParent(parent,false);r.anchorMin=min;r.anchorMax=max;r.anchoredPosition=offset;r.sizeDelta=size;return r;
        }
        Image Paint(RectTransform r,Color color){var image=r.gameObject.AddComponent<Image>();image.color=color;image.raycastTarget=false;return image;}
        TextMeshProUGUI Text(Transform parent,string name,float y,float height,float size){
            var r=Box(parent,name,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(0,y),new Vector2(1600,height));
            var text=r.gameObject.AddComponent<TextMeshProUGUI>();text.font=TMP_Settings.defaultFontAsset;text.fontSize=size;text.alignment=TextAlignmentOptions.Center;text.color=new Color(.9f,.96f,.91f);text.raycastTarget=false;return text;
        }
        void Build(){
            var root=Box(transform,"Secuencia cinematográfica",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);overlay=root.gameObject;
            var canvas=overlay.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=250;
            var scaler=overlay.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            topBand=Box(root,"Banda superior",new Vector2(0,1),Vector2.one,new Vector2(0,-48),new Vector2(0,96));Paint(topBand,Color.black);
            bottomBand=Box(root,"Banda inferior",Vector2.zero,new Vector2(1,0),new Vector2(0,48),new Vector2(0,96));Paint(bottomBand,Color.black);
            accentLine=Paint(Box(root,"Línea de vida",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(0,-327),new Vector2(150,3)),new Color(.5f,.9f,.65f));
            var textRoot=Box(root,"Narrativa",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);narrative=textRoot.gameObject.AddComponent<CanvasGroup>();
            Paint(Box(textRoot,"Fondo de lectura",new Vector2(0,0),new Vector2(1,0),new Vector2(0,162),new Vector2(0,170)),new Color(.005f,.015f,.012f,.47f));
            title=Text(textRoot,"Título",-367,60,38);title.fontStyle=FontStyles.Bold;
            subtitle=Text(textRoot,"Relato",-425,60,24);skip=Text(root,"Saltar",502,40,17);
            shotLabel=Text(root,"Plano",502,40,16);shotLabel.rectTransform.anchoredPosition=new Vector2(-650,502);shotLabel.rectTransform.sizeDelta=new Vector2(500,40);
            var track=Box(root,"Progreso",new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,28),new Vector2(540,2));Paint(track,new Color(.2f,.3f,.25f));
            var fill=Box(track,"Vida",Vector2.zero,new Vector2(0,1),Vector2.zero,Vector2.zero);progressLine=Paint(fill,new Color(.5f,.9f,.65f));
            fade=Paint(Box(root,"Fundido",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero),Color.black);
            sound=gameObject.AddComponent<AudioSource>();sound.playOnAwake=false;sound.spatialBlend=0;sound.priority=15;
            score=gameObject.AddComponent<AudioSource>();score.playOnAwake=false;score.loop=true;score.spatialBlend=0;score.priority=100;
            const int rate=44100;var samples=new float[rate*4];for(int i=0;i<samples.Length;i++){float at=i/(float)rate;float envelope=Mathf.Pow(Mathf.Sin(Mathf.PI*at/4),2);samples[i]=envelope*.1f*(Mathf.Sin(at*44*Mathf.PI*2)+.35f*Mathf.Sin(at*66*Mathf.PI*2));}
            drone=AudioClip.Create("Pulso del renacer",samples.Length,1,rate,false);drone.SetData(samples,0);score.clip=drone;
            moteMask=new Texture2D(64,64,TextureFormat.RGBA32,false);moteMask.name="Semilla de borde suave";moteMask.wrapMode=TextureWrapMode.Clamp;moteMask.filterMode=FilterMode.Bilinear;var mask=new Color[64*64];
            for(int y=0;y<64;y++)for(int x=0;x<64;x++){float radius=Vector2.Distance(new Vector2(x,y),new Vector2(31.5f,31.5f))/31.5f;float alpha=Mathf.Pow(Mathf.Clamp01(1-radius),2);mask[y*64+x]=new Color(1,1,1,alpha);}moteMask.SetPixels(mask);moteMask.Apply();
            moteMaterial=new Material(CampaignVfx.Energy);moteMaterial.name="Semillas cinematográficas";if(moteMaterial.HasProperty("_BaseMap"))moteMaterial.SetTexture("_BaseMap",moteMask);if(moteMaterial.HasProperty("_MainTex"))moteMaterial.SetTexture("_MainTex",moteMask);
        }
        void CreateMotes(){
            motes=new GameObject("Semillas del renacer");motes.transform.position=player.transform.position+Vector3.up*1.8f;
            var particles=motes.AddComponent<ParticleSystem>();particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=particles.main;main.useUnscaledTime=true;main.startLifetime=3;main.startSpeed=chapter==2?.55f:.22f;main.startSize=new ParticleSystem.MinMaxCurve(.018f,.045f);main.maxParticles=60;main.startColor=CampaignProgress.Colors[chapter];
            var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=4;
            var emission=particles.emission;emission.rateOverTime=chapter==2?18:12;
            var velocity=particles.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;velocity.x=chapter==1?.35f:.02f;velocity.y=chapter==2?.45f:.12f;velocity.z=.02f;
            var fading=particles.colorOverLifetime;fading.enabled=true;var color=CampaignProgress.Colors[chapter];var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(color,0),new GradientColorKey(color,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.65f,.2f),new GradientAlphaKey(0,1)});fading.color=gradient;
            var renderer=particles.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=moteMaterial;particles.Play();
        }
        void OnDisable(){if(playing)Finish(false);CancelReturn();}
        void OnDestroy(){if(playing)Finish(false);if(drone)Destroy(drone);if(moteMaterial)Destroy(moteMaterial);if(moteMask)Destroy(moteMask);if(Instance==this)Instance=null;}
    }
}