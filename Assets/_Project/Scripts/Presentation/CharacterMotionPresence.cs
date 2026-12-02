using UnityEngine;

// Secondary motion affects the visual child only, never its controller or collider.
[DisallowMultipleComponent, DefaultExecutionOrder(220)]
public sealed class CharacterMotionPresence : MonoBehaviour
{
    public enum Kind { Guardian, Scout, Heavy, Deer, Rabbit, Wolf }
    public Kind kind;
    public Transform source;
    Vector3 restPosition, previous, forward;
    Quaternion restRotation;
    Transform[] ears;
    Quaternion[] earRest;
    float speed, turn, phase, seed, attackLean;
    Vector3 previousVelocity, inertia;
    Quaternion bodyRotation;
    AlerionMotion guardian;
    CazadorAttackVisual attack;
    CazadorWalk walk;
    FaunaRescateVisual fauna;
    SpiritWolfMotion wolf;
    ExtincionInversa.Player.PlayerHealth health;
    ExtincionInversa.Enemies.EnemyHealth enemyHealth;
    float hitElapsed = 1f, hitStrength, hitSide = 1f, previousHealth;
    void OnDamage(float current, float maximum)
    {
        hitStrength = Mathf.Clamp((previousHealth-current)/Mathf.Max(1f,maximum)*4f,.35f,1f);
        previousHealth = current;hitElapsed = 0f;hitSide = -hitSide;
    }
    void OnHealthChanged(float current, float maximum) { previousHealth=current; }
    void OnEnable()
    {
        if (!source) source=transform.parent;
        restPosition=transform.localPosition;restRotation=transform.localRotation;
        previous=source?source.position:transform.position;forward=source?source.forward:transform.forward;
        guardian=GetComponent<AlerionMotion>();attack=GetComponent<CazadorAttackVisual>();walk=GetComponent<CazadorWalk>();
        fauna=GetComponent<FaunaRescateVisual>();wolf=GetComponent<SpiritWolfMotion>();
        hitElapsed=1f;hitStrength=0;
        if(kind==Kind.Guardian && source)
        {
            health=source.GetComponent<ExtincionInversa.Player.PlayerHealth>();
            if(health){previousHealth=health.CurrentHealth;health.OnDamaged+=OnDamage;health.OnHealthChanged+=OnHealthChanged;}
        }
        if((kind==Kind.Scout||kind==Kind.Heavy)&&source) { enemyHealth=source.GetComponent<ExtincionInversa.Enemies.EnemyHealth>(); if(enemyHealth){previousHealth=enemyHealth.CurrentContamination;enemyHealth.OnDamaged+=OnDamage;} }
        var list=new System.Collections.Generic.List<Transform>();
        foreach(var t in GetComponentsInChildren<Transform>(true))if(t.name=="EarL"||t.name=="EarR"||t.name=="Oreja")list.Add(t);
        ears=list.ToArray();earRest=new Quaternion[ears.Length];for(int i=0;i<ears.Length;i++)earRest[i]=ears[i].localRotation;
        previousVelocity=inertia=Vector3.zero;bodyRotation=restRotation;
        seed=(Mathf.Abs(transform.position.x*7+transform.position.z*13)%20);speed=turn=phase=0;
    }
    void LateUpdate()
    {
        if(!source||Time.timeScale<=0||Time.deltaTime<=0)return;
        float dt=Time.deltaTime;var delta=source.position-previous;previous=source.position;delta.y=0;
        float measured=delta.magnitude/dt;
        bool teleported=measured>25;
        Vector3 velocity=teleported?Vector3.zero:delta/dt;
        Vector3 acceleration=teleported?Vector3.zero:(velocity-previousVelocity)/Mathf.Max(.008f,dt);
        previousVelocity=velocity;
        Vector3 localAcceleration=source.InverseTransformDirection(Vector3.ClampMagnitude(acceleration,18f));
        inertia=Vector3.Lerp(inertia,localAcceleration,1-Mathf.Exp(-6f*dt));
        if(teleported){measured=0;inertia=Vector3.zero;}
        float groundedWeight=1f;
        var cc=source.GetComponent<CharacterController>();
        if(cc&&!cc.isGrounded)groundedWeight=0f;
        speed=Mathf.Lerp(speed,measured,1-Mathf.Exp(-9*dt));
        float angular=Mathf.Clamp(Vector3.SignedAngle(forward,source.forward,Vector3.up)/dt,-180,180);forward=source.forward;
        turn=Mathf.Lerp(turn,angular/180,1-Mathf.Exp(-7*dt));
        float amount=Mathf.Clamp01(speed/3.5f);bool rabbit=kind==Kind.Rabbit;
        phase+=speed*dt*(rabbit?8:kind==Kind.Heavy?3.6f:5f);
        if(guardian)phase=guardian.LocomotionPhase;
        else if(walk)phase=walk.LocomotionPhase;
        else if(fauna){phase=fauna.LocomotionPhase;amount=fauna.LocomotionWeight;}
        else if(wolf){phase=wolf.LocomotionPhase;amount=wolf.LocomotionWeight;}
        float breath=Mathf.Sin(Time.time*1.7f+seed), step=Mathf.Sin(phase);
        float lift=kind==Kind.Heavy?.045f:kind==Kind.Deer?.055f:rabbit?.12f:kind==Kind.Wolf?.055f:.055f;
        float bounce = Mathf.Abs(step)*lift;
        if(rabbit){float t=Mathf.Repeat(phase/(2*Mathf.PI),1);bounce=t<.24f?-.025f*Mathf.Sin(t/.24f*Mathf.PI):.16f*Mathf.Sin((t-.24f)/.76f*Mathf.PI);}
        else if(kind==Kind.Wolf)bounce=(.5f-.5f*Mathf.Cos(phase*2))*.065f;
        if(kind!=Kind.Guardian)transform.localPosition=restPosition+Vector3.up*(bounce*amount+breath*.004f*(1-amount));
        float lean=amount*(kind==Kind.Heavy?2.5f:5f), bank=-turn*amount*(kind==Kind.Heavy?2:5);
        float sway=step*amount*(kind==Kind.Heavy?2.8f:1.8f);
        if(rabbit)lean+=Mathf.Cos(phase)*5*amount;
        attackLean=Mathf.Lerp(attackLean,guardian&&guardian.IsAttacking?-2f:0f,1-Mathf.Exp(-12*dt));
        if(guardian)lean+=attackLean;
        if(attack&&attack.IsAttacking)lean+=kind==Kind.Heavy?4:1;
        // Acceleration and braking transfer weight through the visual body only.
        float mass=kind==Kind.Heavy?.34f:kind==Kind.Rabbit?.12f:.24f;
        float pitch=Mathf.Clamp(inertia.z*mass,-4f,4f)*groundedWeight;
        float roll=Mathf.Clamp(-inertia.x*mass,-4f,4f)*groundedWeight;
        Quaternion targetRotation=restRotation*Quaternion.Euler(lean+pitch+breath*.35f*(1-amount),-turn*(2f+3f*(1-amount))+step*amount*2.4f,bank+sway+roll);
        bodyRotation=Quaternion.Slerp(bodyRotation,targetRotation,1-Mathf.Exp(-14f*dt));
        transform.localRotation=bodyRotation;
        if((kind==Kind.Guardian||enemyHealth) && hitElapsed<.38f)
        {
            hitElapsed=Mathf.Min(.38f,hitElapsed+dt);
            float t=hitElapsed/.38f;
            float recoil=Mathf.Sin(Mathf.PI*t)*Mathf.Exp(-2f*t)*hitStrength;
            float weight=kind==Kind.Heavy?.55f:1f;
            transform.localRotation*=Quaternion.Euler(-12f*recoil*weight,0,hitSide*5f*recoil*weight);
        }
        for(int i=0;i<ears.Length;i++){float twitch=Mathf.Pow(Mathf.Max(0,Mathf.Sin(Time.time*1.1f+seed+i*.8f)),12);ears[i].localRotation=earRest[i]*Quaternion.Euler(-amount*8+twitch*6,0,(i%2==0?1:-1)*twitch*5);}
    }
    void OnDisable()
    {
        if(enemyHealth){enemyHealth.OnDamaged-=OnDamage;enemyHealth=null;}
        if(health){health.OnDamaged-=OnDamage;health.OnHealthChanged-=OnHealthChanged;health=null;}
        hitElapsed=1f;hitStrength=0;
        if(kind!=Kind.Guardian)transform.localPosition=restPosition;transform.localRotation=restRotation;
        if(ears!=null)for(int i=0;i<ears.Length;i++)if(ears[i])ears[i].localRotation=earRest[i];
    }
}
