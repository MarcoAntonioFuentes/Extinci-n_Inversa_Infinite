using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.AI;
using ExtincionInversa.Player;
using ExtincionInversa.Enemies;
using ExtincionInversa.Abilities;
using ExtincionInversa.Core;

namespace ExtincionInversa.Campaign
{
    public sealed class CampaignPlaytest : MonoBehaviour
    {
        readonly List<string> checks=new List<string>();
        readonly List<string> errors=new List<string>();
        string output;
        static readonly string[] Keys={"chapter","power","vitality","resonance","purified","rescued","animals","completed"};
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"--campaign-qa");
            if(index<0||index+1>=args.Length)return;
            var o=new GameObject("Verificación automática de campaña");DontDestroyOnLoad(o);var test=o.AddComponent<CampaignPlaytest>();test.output=Path.GetFullPath(args[index+1]);
        }
        IEnumerator Start()
        {
            Directory.CreateDirectory(output);var previous=new Dictionary<string,int>();
            foreach(var key in Keys)previous[key]=PlayerPrefs.HasKey("EI.campaign."+key)?PlayerPrefs.GetInt("EI.campaign."+key):int.MinValue;
            bool hadSeconds=PlayerPrefs.HasKey("EI.campaign.seconds");float previousSeconds=PlayerPrefs.GetFloat("EI.campaign.seconds");
            var preferences=GamePreferences.Instance;var savedPreferences=preferences.Capture();
            bool hadPreferences=PlayerPrefs.HasKey(GamePreferences.StorageKey);string rawPreferences=PlayerPrefs.GetString(GamePreferences.StorageKey,"");
            preferences.Apply(GamePreferences.Defaults,false);
            Application.logMessageReceived+=Log;
            IEnumerator routine=Run();string failure=null;
            while(true) {
                bool more=false;object step=null;
                try{more=routine.MoveNext();if(more)step=routine.Current;}
                catch(Exception exception){failure=exception.ToString();}
                if(failure!=null||!more)break;yield return step;
            }
            Application.logMessageReceived-=Log;
            if(GameOptions.IsOpen)GameOptions.Instance.Close();
            preferences.Apply(savedPreferences,false);
            if(hadPreferences)PlayerPrefs.SetString(GamePreferences.StorageKey,rawPreferences);else PlayerPrefs.DeleteKey(GamePreferences.StorageKey);
            foreach(var pair in previous){if(pair.Value==int.MinValue)PlayerPrefs.DeleteKey("EI.campaign."+pair.Key);else PlayerPrefs.SetInt("EI.campaign."+pair.Key,pair.Value);}
            if(hadSeconds)PlayerPrefs.SetFloat("EI.campaign.seconds",previousSeconds);else PlayerPrefs.DeleteKey("EI.campaign.seconds");PlayerPrefs.Save();
            if(errors.Count>0)failure=(failure??"")+"\nRuntime errors:\n"+string.Join("\n",errors);
            File.WriteAllText(Path.Combine(output,"campaign-playtest.txt"),(failure==null?"PASS":"FAIL")+"\n"+string.Join("\n",checks)+"\n"+failure);
            Debug.Log(failure==null?"CAMPAIGN_PLAYTEST_PASS":"CAMPAIGN_PLAYTEST_FAIL "+failure);Application.Quit(failure==null?0:1);
        }
        void Log(string message,string trace,LogType type){if(type==LogType.Exception||type==LogType.Error)errors.Add(message+"\n"+trace);}
        void Check(bool condition,string text){if(!condition)throw new Exception("FAILED: "+text);checks.Add("PASS: "+text);}
        IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(1);
            var preferences=GamePreferences.Instance;Check(preferences&&GameOptions.Instance,"Sistema de ajustes persistentes instalado");
            var standard=GamePreferences.Defaults;var custom=standard;
            custom.master=.55f;custom.music=.4f;custom.effects=.6f;custom.sensitivity=1.4f;custom.invertY=true;custom.reduceMotion=true;custom.difficulty=0;custom.quality=0;
            preferences.Apply(custom);preferences.Flush();preferences.Reload();
            Check(Mathf.Abs(GamePreferences.Master-.55f)<.001f&&Mathf.Abs(AudioListener.volume-.55f)<.001f,"Volumen general aplicado y guardado");
            Check(Mathf.Abs(GamePreferences.Music-.4f)<.001f&&Mathf.Abs(GamePreferences.Effects-.6f)<.001f,"Controles separados de ambiente y efectos");
            Check(Mathf.Abs(GamePreferences.Sensitivity-1.4f)<.001f&&GamePreferences.InvertY&&GamePreferences.ReduceMotion,"Ajustes de cámara conservados al recargar");
            Check(Mathf.Abs(GamePreferences.IncomingMultiplier-.7f)<.001f,"Dificultad de exploración configurada");
            yield return null;
            Check(preferences.AppliedRenderScale<=.76f,"Perfil ligero reduce resolución de render");
            preferences.Apply(standard,false);
            GameOptions.ShowControls();yield return new WaitForEndOfFrame();
            Check(GameOptions.IsOpen&&GameOptions.Instance.VisibleLabelCount>6,"Página completa de controles visible");
            CaptureUI("UI-controles-menu.png");GameOptions.Instance.Close();
            bool acceptedNewRun=false;bool checkpointBefore=CampaignProgress.HasCheckpoint;
            GameOptions.ConfirmNewRun(()=>acceptedNewRun=true);
            Check(GameOptions.IsOpen&&GameOptions.Instance.IsConfirmation,"Confirmación antes de reemplazar una aventura");
            GameOptions.Instance.Close();
            Check(!acceptedNewRun&&CampaignProgress.HasCheckpoint==checkpointBefore,"Cancelar conserva el punto de control");
            GameOptions.Open();yield return new WaitForEndOfFrame();
            Check(GameOptions.IsOpen&&Time.timeScale>0,"Ajustes accesibles desde el menú");
                        UnityEngine.UI.Slider volumeSlider=null;
            foreach(var slider in GameOptions.Instance.GetComponentsInChildren<UnityEngine.UI.Slider>())if(slider.name=="Volumen general")volumeSlider=slider;
            Check(volumeSlider,"Control de volumen interactivo presente");
            if(volumeSlider){
                volumeSlider.value=.35f;Check(Mathf.Abs(AudioListener.volume-.35f)<.01f,"Cambiar volumen desde la interfaz aplica el ajuste");
                volumeSlider.value=1;Canvas.ForceUpdateCanvases();
                Check(volumeSlider.fillRect.rect.width<=((RectTransform)volumeSlider.transform).rect.width+1,"Barra de volumen permanece dentro de su pista");
            }
            CaptureUI("UI-ajustes-menu.png");GameOptions.Instance.Close();
            CampaignProgress.NewRun();
            var load=SceneManager.LoadSceneAsync(CampaignProgress.Scenes[0]);yield return load;
            for(int chapter=0;chapter<3;chapter++) {
                yield return new WaitForSecondsRealtime(1.5f);
                var director=CampaignDirector.Instance;var player=UnityEngine.Object.FindFirstObjectByType<PlayerHealth>();
                Check(director&&director.Chapter==chapter,"Capítulo "+chapter+": director instalado");
                Check(CampaignCinematics.IsPlaying,"Capítulo "+chapter+": llegada cinematográfica activa");
                Transform cinematicHead=null;foreach(var bone in player.GetComponentInChildren<AlerionMotion>().GetComponentsInChildren<Transform>())if(bone.name=="Head"){cinematicHead=bone;break;}
                Quaternion headBefore=cinematicHead?cinematicHead.localRotation:Quaternion.identity;
                Vector3 cinematicStart=Camera.main.transform.position;float protectedHealth=player.CurrentHealth;
                yield return new WaitForSecondsRealtime(.35f);
                Check(Time.timeScale==0&&player.CurrentHealth==protectedHealth,"Cinemática detiene combate y protege al jugador");
                Check(Vector3.Distance(cinematicStart,Camera.main.transform.position)>.01f,"Cámara de cinemática se desplaza en tiempo real");
                Check(CampaignCinematics.Instance.AnimatedNodes>=5,"Alerion tiene articulaciones activas durante el relato");
                Check(cinematicHead&&Quaternion.Angle(headBefore,cinematicHead.localRotation)>.02f,"Alerion mueve la cabeza mientras el combate está detenido");
                Capture(chapter,player.transform,"-cinematica-llegada");CaptureUI("UI-cinematica-"+chapter+".png");
                while(CampaignCinematics.IsPlaying&&CampaignCinematics.Instance.Progress<.38f)yield return null;
                Check(CampaignCinematics.Instance.ShotIndex==1,"Secuencia avanza al primer plano de Alerion");CaptureUI("UI-primer-plano-"+chapter+".png");
                if(chapter==0){var originalPreference=GamePreferences.Instance.Capture();var smooth=originalPreference;smooth.reduceMotion=true;GamePreferences.Instance.Apply(smooth,false);yield return null;yield return null;Vector3 fixedFrame=Camera.main.transform.position;yield return new WaitForSecondsRealtime(.1f);Check(Vector3.Distance(fixedFrame,Camera.main.transform.position)<.002f&&Mathf.Abs(Camera.main.fieldOfView-58)<.01f,"Cámara suave estabiliza la toma y su campo de visión");GamePreferences.Instance.Apply(originalPreference,false);}
                                if(chapter==0){
                    Vector3 look=cinematicHead.position;Vector3 delta=Camera.main.transform.position-look;
                    var cinemaWall=GameObject.CreatePrimitive(PrimitiveType.Cube);cinemaWall.name="Obstáculo temporal de cámara QA";cinemaWall.transform.SetPositionAndRotation(look+delta*.6f,Quaternion.LookRotation(delta));cinemaWall.transform.localScale=new Vector3(2,3,.3f);Physics.SyncTransforms();
                    yield return new WaitForSecondsRealtime(.2f);
                    Check(Vector3.Distance(cinemaWall.GetComponent<Collider>().ClosestPoint(Camera.main.transform.position),Camera.main.transform.position)>.22f,"Cámara conserva espacio ante un obstáculo durante el plano");
                    cinemaWall.SetActive(false);Destroy(cinemaWall);yield return null;
                }
                while(CampaignCinematics.IsPlaying&&CampaignCinematics.Instance.Progress<.7f)yield return null;
                Check(CampaignCinematics.Instance.ShotIndex==2,"Secuencia encadena tres planos");CaptureUI("UI-tercer-plano-"+chapter+".png");
                if(chapter==0){float end=Time.unscaledTime+8;while(CampaignCinematics.IsPlaying&&Time.unscaledTime<end)yield return null;}else CampaignCinematics.Instance.Skip();
                Check(CampaignCinematics.IsReturning,"La cinemática inicia un fundido de regreso con el control restaurado");
                Check(!CampaignCinematics.IsPlaying&&Time.timeScale>0&&Camera.main.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled,"Finalizar o saltar devuelve cámara y control");
                yield return new WaitForSecondsRealtime(.7f);
                Check(!CampaignCinematics.IsReturning,"Fundido de regreso termina sin dejar la pantalla bloqueada");
                Check(player&&player.GetComponent<GuardianBeamCombat>(),"Capítulo "+chapter+": Alerion y rayo originales");
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"--rescue-probe")>=0){var probe=CheckDirectRescue(chapter,player);while(probe.MoveNext())yield return probe.Current;yield break;}
                var avatar=player.GetComponentInChildren<AlerionAscended>();
                Check(avatar&&avatar.IsBuilt&&avatar.ArmorPieces>=25,"Capitulo "+chapter+": Alerion remodelado con armadura articulada");
                Check(avatar.MantleMotion>.001f,"Capitulo "+chapter+": manto con deformacion activa");if(chapter==0)Portrait(player.transform);
                Check(player.GetComponentsInChildren<Renderer>().Length>10,"Capítulo "+chapter+": modelo 3D original conservado");
                var abilities=player.GetComponent<PlayerAbilities>();Check(abilities&&abilities.HasSpectralWolf&&abilities.HasThornBarrier,"Capítulo "+chapter+": lobo y zarza conservados");
                int previews=0;
                foreach(var zone in UnityEngine.Object.FindObjectsByType<ThornBarrierZone>(FindObjectsSortMode.None))if(zone.name=="ThornBarrier_TEMP")previews++;
                foreach(var wolf in UnityEngine.Object.FindObjectsByType<SpectralWolfAI>(FindObjectsSortMode.None))if(wolf.name=="SpectralWolf_TEMP")previews++;
                Check(previews==0,"Capitulo "+chapter+": inicio sin muestras temporales");
                var skills=player.GetComponent<ElementalSkills>();Check(skills,"Capítulo "+chapter+": habilidades nuevas instaladas");
                var enemies=UnityEngine.Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None);
                Check(enemies.Length>=5,"Capítulo "+chapter+": encuentros de combate presentes");
                int validAgents=0;foreach(var enemy in enemies){var agent=enemy.GetComponent<NavMeshAgent>();if(agent&&agent.isOnNavMesh)validAgents++;}
                Check(validAgents>=3,"Capítulo "+chapter+": navegación activa");
                Check(validAgents>=Mathf.CeilToInt(enemies.Length*.9f),"Capítulo "+chapter+": al menos 90% de enemigos navegables");
                var combat=player.GetComponent<GuardianMelee>();Check(combat,"Capítulo "+chapter+": combate cuerpo a cuerpo instalado");
                var movementBefore=new Dictionary<RegionalEnemy,float>();foreach(var behavior in RegionalEnemy.Active)if(behavior)movementBefore[behavior]=behavior.DistanceTravelled;
                if(chapter==0){
                    var defense=player.GetComponent<GuardianGuard>();Check(defense,"Guardia de madera instalada");
                    foreach(var actor in RegionalEnemy.Active)if(actor)actor.Interrupt(4);
                    Vector3 front=player.transform.position+player.transform.forward*2;
                    player.ResetHealth();int parries=defense.Parries;
                    Check(defense.HoldGuard(),"Desplegar guardia");
                    Check(player.TakeCombatDamage(20,front)&&defense.Parries==parries+1,"Desvio en ventana precisa");
                    Check(player.CurrentHealth==player.MaxHealth&&defense.CounterReady,"Desvio protege y prepara contraataque");
                    Check(defense.TryConsumeCounter()&&!defense.CounterReady,"Contraataque consume la oportunidad");
                    Check(!defense.TryConsumeCounter(),"No repite la bonificacion del mismo desvio");
                    defense.ReleaseGuard();
                    Check(defense.HoldGuard(),"Mantener guardia para bloqueo");
                    yield return new WaitForSeconds(.24f);
                    Capture(chapter,player.transform,"-escudo");
                    player.ResetHealth();float stability=defense.Stability;int blocks=defense.Blocks;
                    player.TakeCombatDamage(20,front);
                    Check(defense.Blocks==blocks+1&&defense.Stability<stability&&player.CurrentHealth==player.MaxHealth,"Bloqueo frontal consume estabilidad");
                    player.TakeCombatDamage(7,player.transform.position-player.transform.forward*2);
                    Check(Mathf.Abs(player.CurrentHealth-(player.MaxHealth-7))<.01f,"Guardia no protege la espalda");
                    defense.ReleaseGuard();Check(defense.HoldGuard(),"Preparar prueba de ruptura");
                    yield return new WaitForSeconds(.24f);player.ResetHealth();
                    player.TakeCombatDamage(60,front);
                    Check(defense.IsBroken&&!defense.IsGuarding&&player.CurrentHealth<player.MaxHealth,"Exceso de impacto rompe la guardia");
                    float guardDeadline=Time.time+2;while((defense.IsBroken||defense.Stability<12)&&Time.time<guardDeadline)yield return null;
                    player.ResetHealth();Check(defense.HoldGuard(),"Recuperacion tras ruptura");
                    parries=defense.Parries;player.TakeCombatDamage(25,front,null,true);
                    Check(defense.Parries==parries&&Mathf.Abs(player.CurrentHealth-(player.MaxHealth-25))<.01f,"Cargas imbloqueables requieren esquiva");
                    defense.ReleaseGuard();player.ResetHealth();
                    EnemyHealth shooter=null;foreach(var enemy in enemies)if(!enemy.GetComponent<ExcavatorEnemy>()){shooter=enemy;break;}
                    Check(shooter,"Enemigo para desvio de proyectil");
                    var shooterAI=shooter.GetComponent<RegionalEnemy>();if(shooterAI)shooterAI.Interrupt(3);
                    var shooterAgent=shooter.GetComponent<NavMeshAgent>();
                    if(NavMesh.SamplePosition(player.transform.position+player.transform.forward*1.7f,out var reflectPoint,3,NavMesh.AllAreas))shooterAgent.Warp(reflectPoint.position);
                    Physics.SyncTransforms();
                    int reflected=defense.Reflections;Check(defense.HoldGuard(),"Guardia lista ante proyectil");
                    Vector3 center=player.GetComponent<CharacterController>().bounds.center;
                    EnemyProjectile.Launch(shooter,center+player.transform.forward*1.1f,-player.transform.forward,Color.yellow,35,12);
                    guardDeadline=Time.time+1.5f;while(defense.Reflections==reflected&&Time.time<guardDeadline)yield return null;
                    Check(defense.Reflections>reflected,"Desvio real devuelve un proyectil enemigo");
                    defense.ReleaseGuard();player.ResetHealth();defense.TryConsumeCounter();
                    Vector3 dodgeOrigin=player.transform.position;
                    Vector3 precisionCenter=player.GetComponent<CharacterController>().bounds.center;
                    var precisionBolt=EnemyProjectile.Launch(shooter,precisionCenter+player.transform.forward*.9f,-player.transform.forward,Color.cyan,8,12);
                    Check(EnemyProjectile.HasIncomingThreat(player,.18f),"Prediccion de proyectil entrante");
                    int precisionBefore=skills.PrecisionEvades;
                    Check(skills.TryDash()&&skills.PrecisionEvades==precisionBefore+1,"Esquiva precisa ante amenaza real");
                    Check(defense.CounterReady&&skills.PrecisionRemaining>0,"Esquiva precisa concede contraataque y enfoque");
                    float dodgeDeadline=Time.time+2;while(skills.DashRemaining>0&&Time.time<dodgeDeadline)yield return null;
                    if(precisionBolt)Destroy(precisionBolt.gameObject);
                    var testBody=player.GetComponent<CharacterController>();testBody.enabled=false;player.transform.position=dodgeOrigin;testBody.enabled=true;Physics.SyncTransforms();
                    var cameraFeedback=player.GetComponent<CinematicCombatFeedback>();Check(cameraFeedback,"Camara adaptable instalada");
                    int sideBefore=cameraFeedback.ShoulderSide;cameraFeedback.SwapShoulder();
                    yield return new WaitForSeconds(.25f);
                    Check(cameraFeedback.ShoulderSide==-sideBefore&&cameraFeedback.ShoulderX*cameraFeedback.ShoulderSide>.1f,"Cambio real al hombro izquierdo");
                    Capture(chapter,player.transform,"-hombro-izquierdo");
                    cameraFeedback.SwapShoulder();Check(cameraFeedback.ShoulderSide==sideBefore,"Restaurar hombro derecho");
                    combat.ToggleLock();Check(combat.LockedTarget,"Fijacion de objetivo");
                    var firstTarget=combat.LockedTarget;
                    Check(combat.CycleLock(1)&&combat.LockedTarget!=firstTarget,"Cambiar objetivo con selector lateral");
                    combat.ToggleLock();
                    defense.ReleaseGuard();player.ResetHealth();
                }
                player.ResetHealth();player.TakeDamage(17);float damaged=player.CurrentHealth;
                Check(Mathf.Abs(damaged-(player.MaxHealth-17))<.01f,"Capítulo "+chapter+": daño real");
                Check(skills.TryDash(),"Capítulo "+chapter+": esquiva activada");player.TakeDamage(5);
                Check(player.CurrentHealth==damaged,"Capítulo "+chapter+": protección de esquiva");player.Protect(120);yield return new WaitForSeconds(.45f);
                if(chapter==0) {
                    foreach(var oldZone in UnityEngine.Object.FindObjectsByType<ThornBarrierZone>(FindObjectsSortMode.None))Destroy(oldZone.gameObject);
                    yield return null;
                    var locomotion=player.GetComponent<PlayerController>();var capsule=player.GetComponent<CharacterController>();
                    Vector3 strafeStart=player.transform.position;bool movementEnabled=locomotion.enabled;locomotion.enabled=false;
                    var objectiveGuide=player.GetComponent<ExpeditionGuide>();Check(objectiveGuide,"Rastro vital instalado");
                    objectiveGuide.SetGuidance(true);yield return new WaitForSeconds(.45f);
                    Check(objectiveGuide.Target,"Rastro encuentra un objetivo pendiente");
                    Check(objectiveGuide.HasRoute&&objectiveGuide.RoutePoints>=2,"Rastro calcula recorrido sobre NavMesh");
                    Capture(chapter,player.transform,"-rastro-vital");objectiveGuide.SetGuidance(false);
                    var livingMotion=player.GetComponentInChildren<AlerionMotion>();
                    yield return new WaitForSeconds(.4f);
                    Vector3 idleRoot=player.transform.position,idleVisual=livingMotion.transform.localPosition;
                    Transform idleArm=null;foreach(var joint in livingMotion.GetComponentsInChildren<Transform>())if(joint.name=="RArm")idleArm=joint;
                    Quaternion idleArmPose=idleArm?idleArm.localRotation:Quaternion.identity;float idleArmChange=0,idleShift=0;
                    float observeUntil=Time.time+2.2f;
                    while(Time.time<observeUntil){
                        yield return null;
                        idleShift=Mathf.Max(idleShift,Vector3.Distance(idleVisual,livingMotion.transform.localPosition));
                        if(idleArm)idleArmChange=Mathf.Max(idleArmChange,Quaternion.Angle(idleArmPose,idleArm.localRotation));
                    }
                    Check(Vector3.Distance(player.transform.position,idleRoot)<.05f,"Reposo activo conserva la posicion de juego");
                    Check(idleArm&&idleArmChange>4,"Hombros y guardia se mueven sin pulsar teclas ("+idleArmChange.ToString("F1")+" grados)");
                    Check(idleShift>.012f,"Respiracion y cambio de peso visibles ("+idleShift.ToString("F3")+" m)");
                    Capture(chapter,player.transform,"-guardia-viva");
                    Transform leg=null;foreach(var joint in player.GetComponentInChildren<AlerionMotion>().GetComponentsInChildren<Transform>())if(joint.name=="LLeg")leg=joint;
                    Quaternion legBefore=leg?leg.localRotation:Quaternion.identity;float legChange=0;
                    float strafeUntil=Time.time+.65f;
                    while(Time.time<strafeUntil){
                        capsule.Move(player.transform.right*3.2f*Time.deltaTime);
                        yield return null;if(leg)legChange=Mathf.Max(legChange,Quaternion.Angle(legBefore,leg.localRotation));
                    }
                    Check(Vector3.Distance(player.transform.position,strafeStart)>.3f,"Desplazamiento lateral real con colision ("+Vector3.Distance(player.transform.position,strafeStart).ToString("F2")+" m)");
                    Check(leg&&legChange>6,"Piernas articuladas durante pasos laterales");
                    Capture(chapter,player.transform,"-paso-lateral");
                    capsule.enabled=false;player.transform.position=strafeStart;capsule.enabled=true;locomotion.enabled=movementEnabled;
                    EnemyHealth victim=null;foreach(var e in enemies)if(!e.GetComponent<ExcavatorEnemy>()){victim=e;break;}
                    Check(victim,"Objetivo de prueba de combate");
                    victim.ConfigureMaximum(360);victim.CanBeDamaged=null;
                    var agent=victim.GetComponent<NavMeshAgent>();var behavior=victim.GetComponent<RegionalEnemy>();if(behavior)behavior.Stun(12);
                    Vector3 desired=player.transform.position+player.transform.forward*2.3f;
                    if(NavMesh.SamplePosition(desired,out var meleePoint,4,NavMesh.AllAreas))agent.Warp(meleePoint.position);
                    var heroMotion=player.GetComponentInChildren<AlerionMotion>();
                    Check(player.GetComponent<GuardianBlades>()&&player.GetComponent<GuardianBlades>().BladeCount==2,"Dos hojas ancestrales articuladas");
                    heroMotion.Recoil();Check(heroMotion.RecoilWeight>.8f,"Reaccion corporal al dano");
                    heroMotion.Evade(player.transform.right);Check(heroMotion.EvadeWeight>.8f,"Postura de esquiva direccional");
                    Physics.SyncTransforms();
                    Vector3 victimAim=(victim.GetComponent<Collider>().bounds.center-(combat.ThornAnchor+player.transform.forward*.65f)).normalized;
                    Check(combat.TryThrowAt(victim),"Lanzar Lanza del Renacer al objetivo actual");
                    Check(heroMotion.StrikeStyle==5,"Animacion propia de lanzamiento");
                    Check(!combat.TryThrow(player.transform.forward),"No duplica lanzas durante la preparacion");
                    float flightDeadline=Time.time+1.5f;
                    while(combat.ThrowsLaunched==0&&Time.time<flightDeadline)yield return null;
                    Check(combat.ThrowsLaunched==1&&combat.ActiveThorn,"Lanza visible al salir de la mano");
                    Capture(chapter,player.transform,"-lanza");
                    while(victim.CurrentContamination>=360&&combat.ActiveThorn&&Time.time<flightDeadline)yield return null;
                    Check(combat.StrikesLanded>0&&victim.CurrentContamination<360,"Lanza aplica dano al atravesar enemigo");
                    float caughtDeadline=Time.time+3;
                    while(combat.ActiveThorn&&Time.time<caughtDeadline)yield return null;
                    Check(!combat.ActiveThorn&&combat.ThrowsCaught==1,"Lanza vuelve automaticamente al jugador");
                    while(!combat.CanStartAction)yield return null;
                    int beforeManual=combat.ThrowsLaunched;
                    Check(combat.TryThrow((player.transform.forward+Vector3.up).normalized),"Segundo lanzamiento para llamada manual");
                    flightDeadline=Time.time+1.5f;
                    while(combat.ThrowsLaunched==beforeManual&&Time.time<flightDeadline)yield return null;
                    Check(combat.ActiveThorn&&combat.TryThrow()&&combat.ActiveThorn.IsReturning,"Segundo clic llama la lanza en vuelo");
                    caughtDeadline=Time.time+3;
                    while(combat.ActiveThorn&&Time.time<caughtDeadline)yield return null;
                    Check(!combat.ActiveThorn&&combat.ThrowsCaught==2,"Llamada manual recupera el arma");
                    while(!combat.CanStartAction)yield return null;
                    if(NavMesh.SamplePosition(player.transform.position+player.transform.forward*3.5f,out var coverVictim,4,NavMesh.AllAreas))agent.Warp(coverVictim.position);
                    var cover=GameObject.CreatePrimitive(PrimitiveType.Cube);cover.name="Cobertura de prueba";
                    cover.transform.position=player.transform.position+player.transform.forward*1.55f+Vector3.up*1.3f;
                    cover.transform.rotation=player.transform.rotation;cover.transform.localScale=new Vector3(4,3,.2f);
                    Physics.SyncTransforms();
                    float beforeCover=victim.CurrentContamination;int blocked=combat.ThrowsBlocked;
                    Check(combat.TryThrow(player.transform.forward),"Lanzar contra cobertura");
                    yield return new WaitForSeconds(.9f);
                    Check(combat.ThrowsBlocked>blocked,"Cobertura detiene la ida y activa regreso");
                    Check(Mathf.Abs(victim.CurrentContamination-beforeCover)<.01f,"No atraviesa paredes para danar enemigos");
                    caughtDeadline=Time.time+3;
                    while(combat.ActiveThorn&&Time.time<caughtDeadline)yield return null;
                    Destroy(cover);yield return null;
                    Check(!combat.ActiveThorn&&combat.ThrowsCaught==3,"Lanza recuperada tras chocar");
                    if(NavMesh.SamplePosition(player.transform.position+player.transform.forward*2.3f,out var closeTarget,4,NavMesh.AllAreas))agent.Warp(closeTarget.position);
                    Check(combat.TryHeavyAttack(),"Golpe pesado");Check(heroMotion.StrikeStyle==4,"Golpe fuerte con preparacion elevada");yield return new WaitForSeconds(.3f);Capture(chapter,player.transform,"-heavy");yield return new WaitForSeconds(.7f);
                    while(!combat.CanStartAction)yield return null;
                    Check(combat.TryHeavyAttack(),"Segundo golpe fuerte encadenado");
                    Check(heroMotion.StrikeStyle==6,"Segundo fuerte cambia a barrido corporal");
                    yield return new WaitForSeconds(.3f);Capture(chapter,player.transform,"-barrido");
                    yield return new WaitForSeconds(.7f);
                    Check(combat.AttackTravelled>.05f,"Los ataques desplazan realmente al personaje ("+combat.AttackTravelled.ToString("F2")+" m)");
                    var enemyMotion=victim.GetComponent<EnemyCombatMotion>();
                    Check(enemyMotion&&enemyMotion.HasArticulatedBody,"Enemigo con animacion corporal completa");
                    Check(enemyMotion.ReactionFrames>0,"Enemigo reacciona corporalmente al dano real");
                    if(!victim.IsPurified){
                        if(NavMesh.SamplePosition(player.transform.position+player.transform.forward*2,out var executionPoint,4,NavMesh.AllAreas))agent.Warp(executionPoint.position);
                        if(victim.CurrentContamination/victim.MaxContamination>.24f)victim.TakeDamage(victim.CurrentContamination-victim.MaxContamination*.2f);
                        Check(combat.TryFinisher(),"Remate contra enemigo debilitado");var executed=combat.FinisherTarget;yield return new WaitForSeconds(1);
                        Check(combat.Finishers>0&&executed&&executed.IsPurified,"Remate purifica y se registra");
                    }
                    combat.AddFury(1);Check(combat.TryFury()&&combat.IsFurious,"Furia del guardián activada");
                    Portrait(player.transform);
                    int launchedBeforeCancel=combat.ThrowsLaunched;Check(combat.TryThrow(player.transform.forward),"Inicio de lanzamiento para probar cancelacion");
                    Check(skills.TryDash(),"Esquiva durante un ataque");
                    Check(!heroMotion.IsAttacking&&!combat.IsStriking,"Esquiva cancela el golpe y su dano pendiente");
                    yield return new WaitForSeconds(.5f);
                    Check(combat.ThrowsLaunched==launchedBeforeCancel&&!combat.ActiveThorn,"Esquiva evita proyectil y dano fantasma");
                    var pause=UnityEngine.Object.FindFirstObjectByType<ForestPauseMenu>();Check(pause,"Menú de pausa original presente");pause.Open();
                    Check(pause.IsPaused&&Time.timeScale==0,"Pausa detiene el juego");
                    GameOptions.Open();yield return new WaitForEndOfFrame();
                    Check(GameOptions.IsOpen&&Time.timeScale==0,"Ajustes desde pausa mantienen el mundo detenido");
                    CaptureUI("UI-ajustes-pausa.png");GameOptions.Instance.Close();
                    Check(pause.IsPaused&&Time.timeScale==0,"Cerrar ajustes vuelve a la pausa");
                    yield return new WaitForEndOfFrame();CaptureUI("UI-pausa-completa.png");
                    pause.Resume();Check(Time.timeScale>0,"Continuar restaura el juego");
                    Check(!skills.TryTide()&&!skills.TryPhoenix(),"Poderes futuros bloqueados");
                    Check(player.GetComponent<SpectralWolfSummon>().Activate(),"Invocación del lobo sobre NavMesh");
                    Check(player.GetComponent<ThornBarrier>().Activate(),"Invocación de la zarza original");
                } else {
                    Check(skills.TryTide(),"Capítulo "+chapter+": Marea Ancestral");
                    Check(UnityEngine.Object.FindObjectsByType<RegionalEnemy>(FindObjectsSortMode.None).Length>=2,"Capítulo "+chapter+": enemigos regionales");
                    if(chapter==2)Check(skills.TryPhoenix(),"Fénix del Renacer");
                }
                yield return new WaitForSecondsRealtime(2.2f);
                int moving=0,measured=0;foreach(var pair in movementBefore)if(pair.Key){measured++;if(pair.Key.DistanceTravelled-pair.Value>.3f)moving++;}
                Check(moving>=Mathf.CeilToInt(measured*.55f),"Capítulo "+chapter+": mayoría de enemigos patrulla o maniobra");
                foreach(var zone in UnityEngine.Object.FindObjectsByType<ThornBarrierZone>(FindObjectsSortMode.None))Destroy(zone.gameObject);
                yield return null;
                int flankers=0;float flankDeadline=Time.time+3;
                do{
                    flankers=0;foreach(var enemy in RegionalEnemy.Active)if(enemy&&enemy.IsFlanking)flankers++;
                    if(flankers>0)break;yield return null;
                }while(Time.time<flankDeadline);
                yield return null;
                if(flankers==0){
                    int staged=0;
                    foreach(var enemy in RegionalEnemy.Active){
                        if(!enemy||enemy.boss||enemy.ranged||!enemy.NavigationReady)continue;
                        var h=enemy.GetComponent<EnemyHealth>();if(!h||h.IsPurified)continue;
                        float angle=staged*120*Mathf.Deg2Rad;
                        Vector3 encounterPoint=player.transform.position+new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*(4+staged);
                        if(!NavMesh.SamplePosition(encounterPoint,out var slot,4,NavMesh.AllAreas))continue;
                        enemy.Interrupt(.35f);enemy.GetComponent<NavMeshAgent>().Warp(slot.position);
                        if(++staged==3)break;
                    }
                    Check(staged==3,"Capitulo "+chapter+": encuentro controlado con tres rivales");
                    flankDeadline=Time.time+3;
                    do{
                        yield return null;flankers=0;
                        foreach(var enemy in RegionalEnemy.Active)if(enemy&&enemy.IsFlanking)flankers++;
                    }while(flankers==0&&Time.time<flankDeadline);
                }
                Check(flankers>0,"Capitulo "+chapter+": enemigos asignados a flancos");
                int animated=0,attackingFrames=0;
                foreach(var actor in UnityEngine.Object.FindObjectsByType<EnemyCombatMotion>(FindObjectsSortMode.None))
                    if(actor.HasArticulatedBody){animated++;attackingFrames+=actor.AttackPoseFrames;}
                Check(animated>=3,"Capitulo "+chapter+": varios enemigos con rig corporal activo");
                float animationDeadline=Time.time+2;
                while(attackingFrames==0&&Time.time<animationDeadline){
                    yield return null;
                    foreach(var actor in UnityEngine.Object.FindObjectsByType<EnemyCombatMotion>(FindObjectsSortMode.None))if(actor.HasArticulatedBody)attackingFrames+=actor.AttackPoseFrames;
                }
                Check(attackingFrames>0,"Capitulo "+chapter+": enemigos preparan y ejecutan ataques animados");
                Capture(chapter,player.transform);
                if(chapter==0){var routine=CheckMachinery(player);while(routine.MoveNext())yield return routine.Current;}
                var rescueRoutine=CheckDirectRescue(chapter,player);while(rescueRoutine.MoveNext())yield return rescueRoutine.Current;
                foreach(var enemy in enemies)if(enemy&&!enemy.IsPurified){enemy.CanBeDamaged=null;enemy.TakeDamage(100000);}
                foreach(var animal in UnityEngine.Object.FindObjectsByType<ExtincionInversa.Animals.TrappedAnimal>(FindObjectsSortMode.None))if(animal.IsTrapped)animal.Free();
                float deadline=Time.unscaledTime+12;
                while(director&&!director.Boss&&Time.unscaledTime<deadline)yield return null;
                Check(director&&director.Boss,"Capítulo "+chapter+": restauración despierta al guardián");
                yield return new WaitForSecondsRealtime(.3f);
                Check(CampaignCinematics.IsPlaying,"Guardián presentado con secuencia propia");
                Check(CampaignCinematics.Instance.AnimatedNodes>=7,"Guardián tiene actuación visual durante su presentación");
                Capture(chapter,player.transform,"-cinematica-guardian");
                while(CampaignCinematics.IsPlaying&&CampaignCinematics.Instance.Progress<.44f)yield return null;
                Check(CampaignCinematics.Instance.ShotIndex==1,"Guardián encadena plano general y plano de detalle");CaptureUI("UI-detalle-guardian-"+chapter+".png");
                                float presentedLife=player.CurrentHealth,presentedContamination=director.Boss.CurrentContamination;Vector3 presentedPosition=director.Boss.transform.position;
                while(CampaignCinematics.IsPlaying&&CampaignCinematics.Instance.Progress<.56f)yield return null;
                Check(CampaignCinematics.Instance.SignatureShown&&CampaignCinematics.Instance.SignatureVisible,"Guardián ejecuta un desafío visual con onda de despertar");
                Check(player.CurrentHealth==presentedLife&&director.Boss.CurrentContamination==presentedContamination&&Vector3.Distance(presentedPosition,director.Boss.transform.position)<.01f,"Desafío cinematográfico no daña ni desplaza actores del combate");
                CaptureUI("UI-desafio-guardian-"+chapter+".png");
                CampaignCinematics.Instance.Skip();Check(Time.timeScale>0,"Saltar presentación permite combatir al guardián");
                yield return new WaitForSecondsRealtime(.5f);
                Check(!GameObject.Find("Onda del despertar")&&!GameObject.Find("Iluminación cinematográfica"),"Saltar elimina la onda y las luces temporales");
                if(chapter>0)Check(director.Boss.GetComponent<RegionalCreatureRig>(),"Capítulo "+chapter+": guardián con criatura y animación propias");
                Capture(chapter,player.transform,"-boss");
                Check(!director.Intermission,"Capítulo "+chapter+": el guardián bloquea la salida");
                if(chapter==0){Check(director.Boss.GetComponent<RegionalEnemy>().IsMachine,"Guardián mecánico usa la lógica de maquinaria");float bossLife=director.Boss.CurrentContamination;director.Boss.TakeDamage(1);Check(director.Boss.CurrentContamination<bossLife,"Guardián mecánico conserva su vulnerabilidad de jefe");}
                director.Boss.TakeDamage(100000);
                float restorationDeadline=Time.unscaledTime+8;while(!CampaignCinematics.IsPlaying&&Time.unscaledTime<restorationDeadline)yield return null;
                Check(CampaignCinematics.IsPlaying&&CampaignCinematics.Instance.SequenceName=="RESTAURACIÓN","Restauración tiene su propia secuencia antes de viajar");
                yield return new WaitForSecondsRealtime(.6f);CaptureUI("UI-restauracion-"+chapter+".png");
                while(CampaignCinematics.IsPlaying&&CampaignCinematics.Instance.Progress<.45f)yield return null;
                Check(CampaignCinematics.Instance.ShotIndex==1,"Restauración cambia a un plano del ecosistema");CaptureUI("UI-restauracion-panoramica-"+chapter+".png");
                deadline=Time.unscaledTime+12;
                if(chapter<2) {
                    while(director&&!director.Intermission&&Time.unscaledTime<deadline)yield return null;
                    Check(director&&director.Intermission,"Capítulo "+chapter+": victoria abre mejoras");
                    director.ChooseUpgrade(chapter);deadline=Time.unscaledTime+30;
                    while(SceneManager.GetActiveScene().name!=CampaignProgress.Scenes[chapter+1]&&Time.unscaledTime<deadline)yield return null;
                    Check(SceneManager.GetActiveScene().name==CampaignProgress.Scenes[chapter+1],"Viaje al capítulo "+(chapter+1));
                    Check(CampaignProgress.Checkpoint==chapter+1,"Guardado al entrar al capítulo "+(chapter+1));
                    if(chapter==0)Check(CampaignProgress.Power==1,"Mejora de poder conservada");
                    if(chapter==1)Check(CampaignProgress.Vitality==1,"Mejora de vida conservada");
                } else {
                    while(SceneManager.GetActiveScene().name!="Results"&&Time.unscaledTime<deadline)yield return null;
                    Check(SceneManager.GetActiveScene().name=="Results","Campaña termina en resultados originales");
                    Check(!CampaignProgress.HasCheckpoint,"Victoria cierra el punto de control");
                    Check(GameSessionStats.EnemiesPurified>10,"Resultados agregan los tres capítulos");
                }
            }
        }
        void DumpFauna(ExtincionInversa.Animals.TrappedAnimal animal,string suffix){
            if(!animal)return;var dump=new System.Text.StringBuilder();dump.AppendLine("VISUAL "+FaunaGrounding.FindVisualRoot(animal.transform).name+" COMPONENT "+animal.GetComponentInChildren<FaunaRescateVisual>().name);dump.AppendLine("ROOT "+animal.name+" pos="+animal.transform.position+" scale="+animal.transform.lossyScale+" cammask="+Camera.main.cullingMask);
            foreach(var t in animal.GetComponentsInChildren<Transform>(true)){
                var renderer=t.GetComponent<Renderer>();if(!renderer)continue;var filter=t.GetComponent<MeshFilter>();if(filter&&filter.sharedMesh)dump.AppendLine("MESH "+t.name+" cached="+filter.sharedMesh.bounds+" vertex="+FaunaGrounding.TrueBounds(filter.sharedMesh)+" bottom="+FaunaGrounding.MeshBottom(filter)+" readable="+filter.sharedMesh.isReadable);
                dump.AppendLine(t.name+" parent="+(t.parent?t.parent.name:"")+" local="+t.localPosition+" world="+t.position+" scale="+t.lossyScale+" layer="+t.gameObject.layer+" active="+t.gameObject.activeInHierarchy+" enabled="+renderer.enabled+" bounds="+renderer.bounds+" mat="+(renderer.sharedMaterial?renderer.sharedMaterial.name:"null"));
            }
            File.WriteAllText(Path.Combine(output,"fauna-"+suffix+".txt"),dump.ToString());
        }
        IEnumerator CheckDirectRescue(int chapter,PlayerHealth player){
            var rescue=ExtincionInversa.Animals.AnimalRescue.Instance;Check(rescue,"Sistema de rescate directo disponible");
            var controller=player.GetComponent<PlayerController>();bool controlled=controller.enabled;controller.enabled=false;
            foreach(var enemy in RegionalEnemy.Active)if(enemy)enemy.Interrupt(5);
            ExtincionInversa.Animals.TrappedAnimal candidate=null;
            foreach(var animal in UnityEngine.Object.FindObjectsByType<ExtincionInversa.Animals.TrappedAnimal>(FindObjectsSortMode.None))if(animal.IsTrapped&&animal.GetComponent<NavMeshAgent>()&&animal.GetComponentInChildren<FaunaRescateVisual>()){candidate=animal;break;}
            Check(candidate,"Fauna atrapada disponible para rescate personal");
            var animalAgent=candidate.GetComponent<NavMeshAgent>();var filter=new NavMeshQueryFilter{agentTypeID=animalAgent.agentTypeID,areaMask=animalAgent.areaMask};
            Check(NavMesh.SamplePosition(player.transform.position+player.transform.right*1.5f,out var ground,2,filter),"Rescate se prepara sobre navegación válida");
            candidate.transform.position=ground.position;Physics.SyncTransforms();
            candidate=rescue.FindNearestTrappedAnimal();DumpFauna(candidate,"antes-"+chapter);Check(candidate,"Animal dentro del alcance de interacción");int before=rescue.RescuedCount;
            Check(rescue.TryFreeNearestAnimal(),"Interacción directa libera al animal");
            Check(CampaignCinematics.IsPlaying&&CampaignCinematics.Instance.SequenceName=="GRATITUD"&&CampaignDirector.Instance.RescueSceneSeen,"Primer rescate directo presenta la escena de gratitud");
            Check(rescue.RescuedCount==before+1&&!candidate.IsTrapped,"Cinemática conserva el rescate real y su contador");
            Vector3 root=candidate.transform.position;float health=player.CurrentHealth;candidate.Free();
            Check(!rescue.TryFreeNearestAnimal()&&rescue.RescuedCount==before+1&&player.CurrentHealth==health,"Escena no permite duplicar el rescate ni su recompensa");
            Transform head=null;foreach(var bone in FaunaGrounding.FindVisualRoot(candidate.transform).GetComponentsInChildren<Transform>())if(bone.name=="Head"){head=bone;break;}
            float minY=float.PositiveInfinity;foreach(var mesh in FaunaGrounding.FindVisualRoot(candidate.transform).GetComponentsInChildren<MeshFilter>())if(mesh.sharedMesh)minY=Mathf.Min(minY,FaunaGrounding.MeshBottom(mesh));
            Check(NavMesh.SamplePosition(candidate.transform.position,out var floor,4,filter)&&minY>=floor.position.y-.08f,"Modelo de fauna permanece por encima del suelo");
            Quaternion pose=head?head.localRotation:Quaternion.identity;yield return new WaitForSecondsRealtime(.3f);
            Check(Time.timeScale==0&&Vector3.Distance(root,candidate.transform.position)<.01f,"Fauna conserva su posición y ruta durante la escena");
            Check(head&&Quaternion.Angle(pose,head.localRotation)>.02f,"Animal hace un gesto visual durante el rescate");
            yield return new WaitForSecondsRealtime(.4f);CaptureUI("UI-gratitud-pareja-"+chapter+".png");
            while(CampaignCinematics.IsPlaying&&CampaignCinematics.Instance.Progress<.4f)yield return null;
            Check(CampaignCinematics.Instance.ShotIndex==1,"Escena de gratitud muestra el primer plano de la fauna");CaptureUI("UI-gratitud-animal-"+chapter+".png");DumpFauna(candidate,"plano-"+chapter);
            if(chapter==0){float end=Time.unscaledTime+6;while(CampaignCinematics.IsPlaying&&Time.unscaledTime<end)yield return null;}else CampaignCinematics.Instance.Skip();
            Check(!CampaignCinematics.IsPlaying&&Time.timeScale>0,"Gratitud termina o se salta sin retener el control");
            yield return new WaitForSecondsRealtime(.6f);Check(!CampaignCinematics.IsReturning,"Fundido de gratitud termina correctamente");
            float moveEnd=Time.time+3;while(candidate&&Vector3.ProjectOnPlane(candidate.transform.position-root,Vector3.up).magnitude<.25f&&Time.time<moveEnd)yield return null;
            animalAgent=candidate?candidate.GetComponent<NavMeshAgent>():null;
            Check(candidate&&animalAgent&&animalAgent.enabled&&animalAgent.isOnNavMesh&&Vector3.ProjectOnPlane(candidate.transform.position-root,Vector3.up).magnitude>=.25f,"Animal retoma la huida sobre NavMesh al terminar");
            Check(!string.IsNullOrEmpty(CampaignDirector.Instance.CurrentObjective),"Objetivo contextual disponible después del rescate");
            ExtincionInversa.Animals.TrappedAnimal second=null;foreach(var animal in UnityEngine.Object.FindObjectsByType<ExtincionInversa.Animals.TrappedAnimal>(FindObjectsSortMode.None))if(animal.IsTrapped){second=animal;break;}
            if(second){second.transform.position=ground.position;second.GetComponent<FaunaGrounding>()?.Snap();Physics.SyncTransforms();int count=rescue.RescuedCount;Check(rescue.TryFreeNearestAnimal()&&rescue.RescuedCount==count+1&&!CampaignCinematics.IsPlaying,"Segundo rescate conserva su recompensa sin repetir la cinemática");}
            controller.enabled=controlled;player.ResetHealth();
        }
        IEnumerator CheckMachinery(PlayerHealth player){
            RegionalEnemy machine=null;foreach(var enemy in RegionalEnemy.Active)if(enemy&&enemy.IsMachine){machine=enemy;break;}
            Check(machine,"Excavadora real disponible para regresión");
            var hp=machine.GetComponent<EnemyHealth>();var ai=machine.GetComponent<EnemyAI>();var agent=machine.GetComponent<NavMeshAgent>();
            var controller=player.GetComponent<PlayerController>();bool controlled=controller.enabled;controller.enabled=false;
            var isolated=new List<GameObject>();
            foreach(var other in new List<RegionalEnemy>(RegionalEnemy.Active))if(other&&other!=machine){isolated.Add(other.gameObject);other.gameObject.SetActive(false);}
            foreach(var wolf in UnityEngine.Object.FindObjectsByType<SpectralWolfAI>(FindObjectsSortMode.None))Destroy(wolf.gameObject);
            machine.enabled=false;
            yield return new WaitForSeconds(3.1f);
            float contamination=hp.CurrentContamination;hp.TakeDamage(3);
            Check(hp.CurrentContamination==contamination,"Blindaje cerrado rechaza daño sin bloquear permanentemente la purificación");
            ai.SetBlockedByBarrier(this,true);hp.TakeDamage(3);
            Check(Mathf.Abs(hp.CurrentContamination-(contamination-3))<.01f,"Espinas abren el blindaje de la excavadora");
            ai.SetBlockedByBarrier(this,false);
            Vector3 desired=player.transform.position+player.transform.forward*(machine.SafeBodyDistance+.6f);
            Check(NavMesh.SamplePosition(desired,out var spot,5,NavMesh.AllAreas)&&agent.Warp(spot.position),"Excavadora se coloca en navegación válida");
            machine.transform.LookAt(new Vector3(player.transform.position.x,machine.transform.position.y,player.transform.position.z));
            machine.enabled=true;player.ResetHealth();float deadline=Time.time+10;
            while(!machine.IsPreparing&&Time.time<deadline)yield return null;
            File.WriteAllText(Path.Combine(output,"excavadora-estado.txt"),"Position: "+machine.transform.position+" Player: "+player.transform.position+" Safe: "+machine.SafeBodyDistance+" Distance: "+Vector3.Distance(machine.transform.position,player.transform.position)+" Nav: "+machine.NavigationReady+" Blocked: "+ai.IsBlocked+" Stunned: "+machine.IsStunned+" Flank: "+machine.IsFlanking+" Path: "+agent.pathStatus+" Remaining: "+agent.remainingDistance+" Attacks: "+machine.AttacksStarted);
            Capture(0,player.transform,"-excavadora-preparacion");
            Check(machine.IsPreparing&&!machine.AttackIsCharge,"Excavadora prepara golpe de pala sin embestida humana");
            float gap=Vector3.Distance(player.transform.position,machine.transform.position);
            Check(gap>=machine.SafeBodyDistance-.35f,"Excavadora mantiene separación del cuerpo de Alerion");
            ai.SetBlockedByBarrier(this,true);yield return new WaitForSeconds(.15f);
            Check(!machine.IsPreparing&&!machine.IsCharging,"Barrera cancela el ataque pendiente de la excavadora");
            float life=player.CurrentHealth;ai.SetBlockedByBarrier(this,false);yield return new WaitForSeconds(1.15f);
            Check(player.CurrentHealth==life,"Salir de espinas no ejecuta un golpe fantasma");
            deadline=Time.time+8;while(!machine.IsPreparing&&Time.time<deadline)yield return null;
            Check(machine.IsPreparing,"Excavadora recupera su ciclo de ataque tras soltarla");
            yield return new WaitForSeconds(1.05f);
            Check(machine.IsArmorOpen,"Pala deja núcleo expuesto después del ataque");
            contamination=hp.CurrentContamination;hp.TakeDamage(7);
            Check(hp.CurrentContamination<contamination,"Núcleo expuesto recibe daño real");
            Capture(0,player.transform,"-excavadora-corregida");hp.TakeDamage(100000);
            yield return new WaitForSeconds(.1f);
            Check(hp.IsPurified&&agent.isStopped,"Excavadora se purifica y detiene la navegación");
            foreach(var other in isolated)if(other)other.SetActive(true);
            controller.enabled=controlled;player.ResetHealth();
        }
        void CaptureUI(string name){
            // Render overlay canvases explicitly: hidden Windows QA has no presented back buffer.
            var canvases=new List<Canvas>();var layers=new Dictionary<GameObject,int>();
            var obj=new GameObject("Verificación de interfaz");var camera=obj.AddComponent<Camera>();
            camera.enabled=false;camera.orthographic=true;camera.orthographicSize=5;
            camera.transform.position=new Vector3(0,0,-10);camera.nearClipPlane=.1f;camera.farClipPlane=100;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.015f,.03f,.025f);camera.cullingMask=1<<30;
            bool composite=CampaignCinematics.IsPlaying&&Camera.main;
            if(composite){camera.CopyFrom(Camera.main);camera.transform.SetPositionAndRotation(Camera.main.transform.position,Camera.main.transform.rotation);camera.cullingMask|=1<<30;camera.enabled=false;camera.GetUniversalAdditionalCameraData().renderPostProcessing=true;}
            var target=new RenderTexture(1440,900,24);target.Create();
            var pixels=new Texture2D(1440,900,TextureFormat.RGB24,false);var previous=RenderTexture.active;
            try{
                foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)){
                    if(!canvas.isActiveAndEnabled||canvas.renderMode!=RenderMode.ScreenSpaceOverlay)continue;
                    canvases.Add(canvas);
                    foreach(var t in canvas.GetComponentsInChildren<Transform>(true))if(!layers.ContainsKey(t.gameObject)){layers[t.gameObject]=t.gameObject.layer;t.gameObject.layer=30;}
                    canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=composite?camera.nearClipPlane+.2f:1;
                }
                Canvas.ForceUpdateCanvases();
                RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
                RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,1440,900),0,0);pixels.Apply();
                File.WriteAllBytes(Path.Combine(output,name),pixels.EncodeToPNG());
            }finally{
                foreach(var canvas in canvases)if(canvas){canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;}
                foreach(var pair in layers)if(pair.Key)pair.Key.layer=pair.Value;
                Canvas.ForceUpdateCanvases();RenderTexture.active=previous;target.Release();Destroy(target);Destroy(pixels);Destroy(obj);
            }
        }
        void Portrait(Transform player)
        {
            var layers=new Dictionary<GameObject,int>();
            foreach(var t in player.GetComponentsInChildren<Transform>(true)){layers[t.gameObject]=t.gameObject.layer;t.gameObject.layer=31;}
            var obj=new GameObject("Retrato de Alerion");var camera=obj.AddComponent<Camera>();
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.035f,.052f,.055f);
            camera.cullingMask=1<<31;camera.fieldOfView=38;camera.nearClipPlane=.05f;camera.farClipPlane=30;
            var target=new RenderTexture(1200,1200,24);target.Create();
            var pixels=new Texture2D(1200,1200,TextureFormat.RGB24,false);var previous=RenderTexture.active;
            try {
                var bounds=new Bounds();bool first=true;
                foreach(var renderer in player.GetComponentsInChildren<Renderer>())if(renderer.enabled&&(renderer is MeshRenderer||renderer is SkinnedMeshRenderer)){
                    if(first){bounds=renderer.bounds;first=false;}else bounds.Encapsulate(renderer.bounds);
                }
                var focus=bounds.center;
                float distance=Mathf.Max(bounds.size.y,bounds.size.x)/(2*Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f))*1.18f;
                var key=new GameObject("Luz de retrato");key.transform.SetParent(obj.transform,false);
                var light=key.AddComponent<Light>();light.type=LightType.Directional;light.intensity=2.2f;
                light.color=new Color(1,.87f,.72f);light.cullingMask=1<<31;
                for(int side=0;side<3;side++){
                    Vector3 direction=side==0?player.forward:side==1?-player.forward:(player.forward+player.right).normalized;
                    camera.transform.position=focus+direction*distance+Vector3.up*.12f;camera.transform.LookAt(focus);light.transform.rotation=Quaternion.LookRotation((-direction+Vector3.down*.5f).normalized);
                    RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
                    RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,1200,1200),0,0);pixels.Apply();
                    File.WriteAllBytes(Path.Combine(output,"alerion-ascendido-"+side+".png"),pixels.EncodeToPNG());
                }
            }finally{
                foreach(var pair in layers)if(pair.Key)pair.Key.layer=pair.Value;
                RenderTexture.active=previous;target.Release();Destroy(target);Destroy(pixels);Destroy(obj);
            }
        }
        void Capture(int chapter,Transform player,string suffix="")
        {
            var camera=Camera.main;Check(camera,"Capítulo "+chapter+": cámara 3D activa");
            var target=new RenderTexture(1440,900,24,RenderTextureFormat.ARGB32);target.Create();
            var previous=RenderTexture.active;var pixels=new Texture2D(1440,900,TextureFormat.RGB24,false);
            try {
                var request=new UniversalRenderPipeline.SingleCameraRequest { destination=target };
                RenderPipeline.SubmitRenderRequest(camera,request);RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,1440,900),0,0);pixels.Apply();File.WriteAllBytes(Path.Combine(output,"chapter-"+chapter+suffix+"-player.png"),pixels.EncodeToPNG());
                var overviewObject=new GameObject("Cámara de verificación");var overview=overviewObject.AddComponent<Camera>();overview.CopyFrom(camera);
                overview.transform.position=player.position+new Vector3(15,18,5);overview.transform.LookAt(player.position+Vector3.forward*15);
                overview.GetUniversalAdditionalCameraData().renderPostProcessing=true;
                RenderPipeline.SubmitRenderRequest(overview,request);RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,1440,900),0,0);pixels.Apply();
                File.WriteAllBytes(Path.Combine(output,"chapter-"+chapter+suffix+"-world.png"),pixels.EncodeToPNG());Destroy(overviewObject);
            } finally {RenderTexture.active=previous;target.Release();Destroy(target);Destroy(pixels);}
        }
    }
}
