using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ExtincionInversa.Enemies;
using ExtincionInversa.Player;

namespace ExtincionInversa.Campaign
{
    [DisallowMultipleComponent]
    public sealed class ElementalSkills : MonoBehaviour
    {
        public float TideRemaining=>Mathf.Max(0,tideReady-Time.time);
        public float PhoenixRemaining=>Mathf.Max(0,phoenixReady-Time.time);
        public float DashRemaining=>Mathf.Max(0,dashReady-Time.time);
        public int PrecisionEvades {get;private set;}
        public float PrecisionRemaining=>Mathf.Max(0,precisionUntil-Time.time);
        float precisionUntil;
        bool TimedThreat(){
            if(EnemyProjectile.HasIncomingThreat(health,.18f))return true;
            foreach(var enemy in RegionalEnemy.Active){
                if(!enemy||!enemy.IsPreparing||enemy.IsStunned||enemy.ranged||enemy.WindupRemaining>.16f)continue;
                Vector3 delta=transform.position-enemy.transform.position;delta.y=0;
                if(delta.magnitude<(enemy.AttackIsCharge?8:3.5f)&&Vector3.Angle(enemy.transform.forward,delta)<45){
                    bool covered=false;
                    foreach(var hit in Physics.RaycastAll(enemy.transform.position+Vector3.up*.4f,delta.normalized,delta.magnitude,~0,QueryTriggerInteraction.Ignore))
                        if(!hit.transform.IsChildOf(transform)&&!hit.collider.GetComponentInParent<EnemyHealth>()){covered=true;break;}
                    if(!covered)return true;
                }
            }
            return false;
        }
        public bool TideUnlocked=>CampaignProgress.Chapter>=1;
        public bool PhoenixUnlocked=>CampaignProgress.Chapter>=2;
        PlayerHealth health;CharacterController body;
        float tideReady,phoenixReady,dashReady,dashUntil;
        Vector3 dashDirection;
        readonly List<EnemyAI> rooted=new List<EnemyAI>();
        float releaseRoots;
        void Start()
        {
            health=GetComponent<PlayerHealth>();body=GetComponent<CharacterController>();
            if(health)health.AddMaximumHealth(CampaignProgress.Vitality*25);
            var beam=GetComponent<GuardianBeamCombat>();if(beam)beam.damage+=CampaignProgress.Power*7;
        }
        void Update()
        {
            if(Time.timeScale<=0||!health||health.IsDead)return;
            var keyboard=Keyboard.current;var pad=Gamepad.current;
            if((keyboard!=null&&keyboard.digit3Key.wasPressedThisFrame)||(pad!=null&&pad.leftTrigger.wasPressedThisFrame))TryTide();
            if((keyboard!=null&&keyboard.digit4Key.wasPressedThisFrame)||(pad!=null&&pad.rightTrigger.wasPressedThisFrame))TryPhoenix();
            if((keyboard!=null&&keyboard.leftShiftKey.wasPressedThisFrame)||(pad!=null&&pad.rightShoulder.wasPressedThisFrame))TryDash();
            if(Time.time<dashUntil&&body)body.Move(dashDirection*17*Time.deltaTime);
            if(rooted.Count>0&&Time.time>=releaseRoots)ReleaseRoots();
        }
        public bool TryDash()
        {
            if(!health||health.IsDead||Time.timeScale<=0||Time.time<dashReady)return false;
            bool precise=TimedThreat();dashReady=Time.time+Mathf.Max(1,1.6f-CampaignProgress.Resonance*.2f);dashUntil=Time.time+.23f;dashDirection=transform.forward;
            if(Keyboard.current!=null) {
                var k=Keyboard.current;Vector3 dir=transform.forward*((k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0))+transform.right*((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0));
                if(dir.sqrMagnitude>.01f)dashDirection=dir.normalized;
            }
            if(Gamepad.current!=null&&Gamepad.current.leftStick.ReadValue().sqrMagnitude>.1f){var stick=Gamepad.current.leftStick.ReadValue();dashDirection=(transform.right*stick.x+transform.forward*stick.y).normalized;}
            var defense=GetComponent<GuardianGuard>();if(defense)defense.ReleaseGuard();
            if(precise){PrecisionEvades++;precisionUntil=Time.time+.8f;dashReady=Time.time+.65f;defense?.RewardPrecisionEvade();CinematicCombatFeedback.Impact(.35f,transform.position,new Color(.35f,.8f,1));}var melee=GetComponent<GuardianMelee>();if(melee)melee.CancelForEvade();var motion=GetComponentInChildren<AlerionMotion>();if(motion)motion.Evade(dashDirection);health.Protect(.4f);CampaignVfx.Pulse(transform.position,CampaignProgress.Colors[CampaignProgress.Chapter],2,.45f);ForestSfx.Play("wolf_summon",transform.position,.25f,60);return true;
        }
        public bool TryTide()
        {
            if(!TideUnlocked||!health||health.IsDead||Time.timeScale<=0||Time.time<tideReady)return false;
            tideReady=Time.time+Mathf.Max(7,13-CampaignProgress.Resonance*2);
            CampaignVfx.Pulse(transform.position,new Color(.2f,.85f,1),10,1);
            releaseRoots=Mathf.Max(releaseRoots,Time.time+3);
            var targets=new HashSet<EnemyHealth>();
            foreach(var c in Physics.OverlapSphere(transform.position,10)) {
                var e=c.GetComponentInParent<EnemyHealth>();if(!e||e.IsPurified||!targets.Add(e))continue;
                var ai=e.GetComponent<EnemyAI>();if(ai){ai.SetBlockedByBarrier(this,true);if(!rooted.Contains(ai))rooted.Add(ai);}
                var regional=e.GetComponent<RegionalEnemy>();if(regional)regional.Stun(3);
                e.TakeDamage(35+CampaignProgress.Power*10);
            }
            health.Heal(12);ForestSfx.Play("thorn_grow",transform.position,.65f,40);
            CampaignDirector.Instance?.Announce("MAREA ANCESTRAL","La memoria del agua inmoviliza y purifica.",3);return true;
        }
        public bool TryPhoenix()
        {
            if(!PhoenixUnlocked||!health||health.IsDead||Time.timeScale<=0||Time.time<phoenixReady)return false;
            phoenixReady=Time.time+Mathf.Max(10,20-CampaignProgress.Resonance*2);
            health.Protect(2);health.Heal(20);
            CampaignVfx.CancelHostile();
            for(int i=0;i<3;i++)CampaignVfx.Pulse(transform.position+Vector3.up*i*.5f,new Color(1,.64f,.23f),5+i*3,1.1f);
            var targets=new HashSet<EnemyHealth>();
            foreach(var c in Physics.OverlapSphere(transform.position,12)) {
                var e=c.GetComponentInParent<EnemyHealth>();if(!e||e.IsPurified||!targets.Add(e))continue;
                var ai=e.GetComponent<EnemyAI>();if(ai){ai.SetBlockedByBarrier(this,true);if(!rooted.Contains(ai))rooted.Add(ai);}
                e.TakeDamage(65+CampaignProgress.Power*12);
            }
            releaseRoots=Mathf.Max(releaseRoots,Time.time+1.5f);ForestSfx.Play("purified",transform.position,.8f,20);
            CampaignDirector.Instance?.Announce("FÉNIX DEL RENACER","El fuego que protege la vida: purificación, reparación y escudo.",3);return true;
        }
        void ReleaseRoots(){foreach(var ai in rooted)if(ai)ai.SetBlockedByBarrier(this,false);rooted.Clear();}
        void OnDisable(){ReleaseRoots();}
    }
}
