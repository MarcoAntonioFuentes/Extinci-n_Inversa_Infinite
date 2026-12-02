using UnityEngine;
using ExtincionInversa.Player;
using ExtincionInversa.Enemies;
using ExtincionInversa.Animals;

[DisallowMultipleComponent, DefaultExecutionOrder(600)]
public sealed class ForestCharacterAudio : MonoBehaviour
{
    PlayerHealth player;
    EnemyHealth enemy;
    TrappedAnimal animal;
    CharacterController controller;
    AlerionMotion guardian;
    CazadorWalk hunter;ExtincionInversa.Campaign.EnemyCombatMotion enemyBody;
    Vector3 previous;
    float distance, previousPhase, lastStep=-10, nextCall;
    int variant;
    bool heavy, deer, machine, wasGrounded=true;
    void OnEnable()
    {
        player=GetComponent<PlayerHealth>();enemy=GetComponent<EnemyHealth>();animal=GetComponent<TrappedAnimal>();
        controller=GetComponent<CharacterController>();guardian=GetComponentInChildren<AlerionMotion>();hunter=GetComponentInChildren<CazadorWalk>();
        var presence=GetComponentInChildren<CharacterMotionPresence>();deer=presence&&presence.kind==CharacterMotionPresence.Kind.Deer;
        heavy=presence&&presence.kind==CharacterMotionPresence.Kind.Heavy;
        machine=GetComponent<ExcavatorEnemy>()!=null;
        previous=transform.position;distance=0;previousPhase=guardian?guardian.LocomotionPhase:hunter?hunter.LocomotionPhase:0;
        variant=Mathf.Abs(GetInstanceID()%5);nextCall=Time.time+10+Mathf.Abs(GetInstanceID()%9);
        if(player)player.OnDamaged+=PlayerHurt;
        if(enemy){enemy.OnDamaged+=EnemyHurt;enemy.OnFullyPurified+=Purified;}
        if(animal)animal.OnFreed+=Rescued;
    }
    void PlayerHurt(float current,float maximum){ForestSfx.Play("hero_hurt",transform.position,.42f,60);}
    void EnemyHurt(float current,float maximum){if(current>0)ForestSfx.Play(machine?"machine_hit":"enemy_hurt",transform.position,machine ? .4f : .32f,90);}
    void Purified(){if(!GetComponent<ExtincionInversa.Combat.PurificationSystem>())ForestSfx.Play("purified",transform.position,.62f,35);}
    void Rescued(TrappedAnimal freed){ForestSfx.Play("rescue",transform.position,.35f,70);ForestSfx.Play(deer?"deer_call":"rabbit_rustle",transform.position,.26f,150);}
    void LateUpdate()
    {
        if(Time.deltaTime<=0){previous=transform.position;return;}
        var delta=transform.position-previous;previous=transform.position;delta.y=0;
        float speed=delta.magnitude/Time.deltaTime;
        if(!enemyBody&&enemy)enemyBody=GetComponent<ExtincionInversa.Campaign.EnemyCombatMotion>();
        bool articulated=enemyBody&&enemyBody.HasArticulatedBody;
        float phase=guardian?guardian.LocomotionPhase:articulated?enemyBody.LocomotionPhase:hunter?hunter.LocomotionPhase:0;
        bool contact=(phase<previousPhase)||(previousPhase<Mathf.PI&&phase>=Mathf.PI);previousPhase=phase;
        if((player&&player.IsDead)||(enemy&&enemy.IsPurified)){distance=0;return;}
        bool grounded=!controller||controller.isGrounded;
        if(!wasGrounded&&grounded&&player)Step(.45f);
        wasGrounded=grounded;
        if(grounded&&speed>.18f&&speed<18){
            if(guardian||articulated||hunter&&hunter.enabled){if(contact)Step(player ? .34f : heavy ? .32f : .22f);}
            else {distance+=delta.magnitude;if(distance>(animal ? .7f : .85f)){distance=0;Step(.18f);}}
        }else distance=0;
        if(animal&&animal.IsTrapped&&Time.time>=nextCall){
            nextCall=Time.time+15+Mathf.Abs(GetInstanceID()%10);
            ForestSfx.Play(deer?"deer_call":"rabbit_rustle",transform.position,.17f,200);
        }
    }
    void Step(float volume)
    {
        if(machine)return;
        if(Time.time-lastStep<.13f)return;lastStep=Time.time;
        string category=player?"hero":enemy?"heavy":"paw";
        ForestSfx.Play(category+"_step_"+variant,transform.position,volume,190);
        // Five recorded contacts, random order without consecutive duplicates.
        variant=(variant+UnityEngine.Random.Range(1,5))%5;
    }
    void OnDisable()
    {
        if(player)player.OnDamaged-=PlayerHurt;
        if(enemy){enemy.OnDamaged-=EnemyHurt;enemy.OnFullyPurified-=Purified;}
        if(animal)animal.OnFreed-=Rescued;
    }
}
