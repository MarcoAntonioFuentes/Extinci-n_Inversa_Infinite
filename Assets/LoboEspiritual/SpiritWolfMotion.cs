using UnityEngine;

[DisallowMultipleComponent]
public class SpiritWolfMotion : MonoBehaviour
{
    [Tooltip("El cubo que ya mueve tu habilidad. Si esta vacio, utiliza el padre.")]
    public Transform movementSource;
    [Min(.1f)] public float referenceSpeed = 4f;
    [Min(.2f)] public float strideLength = 2f;
    [Range(0,45)] public float legSwing = 25f;
    [Min(.1f)] public float biteDuration = .5f;
    public float LocomotionPhase => phase;
    public float LocomotionWeight => weight;
    public bool IsAttacking { get { return biting; } }
    readonly string[] names={"FrontL","FrontR","HindL","HindR","FrontLLower","FrontRLower","HindLLower","HindRLower","Tail","Head","Jaw"};
    Transform[] joints;
    Quaternion[] rest;
    Vector3 previous;
    Transform sampledSource;
    float phase,weight,biteTime,currentBiteDuration;
    bool biting;
    void OnEnable()
    {
        if(!movementSource)movementSource=transform.parent;
        joints=new Transform[names.Length];rest=new Quaternion[names.Length];
        var all=GetComponentsInChildren<Transform>(true);
        for(int i=0;i<names.Length;i++)
        {
            foreach(var t in all)if(t.name==names[i]){joints[i]=t;break;}
            rest[i]=joints[i]?joints[i].localRotation:Quaternion.identity;
        }
        for(int i=0;i<8;i++)if(!joints[i]){Debug.LogWarning("SpiritWolfMotion: falta "+names[i]+". Usa el prefab generado y coloca el script en Azhur_Visual.",this);enabled=false;return;}
        sampledSource=movementSource;previous=movementSource?movementSource.position:transform.position;
        phase=weight=biteTime=0;biting=false;
    }
    void Pose(int i,float x,float y=0,float z=0)
    {if(joints[i])joints[i].localRotation=rest[i]*Quaternion.Euler(x,y,z);}
    void LateUpdate()
    {
        if(Time.deltaTime<=0)return;
        float speed=0;
        if(movementSource)
        {
            if(sampledSource!=movementSource){sampledSource=movementSource;previous=movementSource.position;weight=0;}
            Vector3 delta=movementSource.position-previous;previous=movementSource.position;delta.y=0;
            speed=delta.magnitude/Time.deltaTime;
            if(speed>25){speed=0;weight=0;} // Ignore teleporting/spawning jumps.
            if(speed<.04f)speed=0;
        }
        weight=Mathf.Lerp(weight,Mathf.Clamp01(speed/Mathf.Max(.1f,referenceSpeed)),1-Mathf.Exp(-12*Time.deltaTime));
        if(speed==0 && weight<.001f)weight=0;
        phase=Mathf.Repeat(phase+speed*Time.deltaTime*Mathf.PI*2/Mathf.Max(.2f,strideLength),Mathf.PI*2);
        float run = Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.8f,3.6f,speed));
        for(int i=0;i<4;i++)
        {
            float diagonal=(i==0||i==3)?0:Mathf.PI;
            float bound=i<2?i*.3f:Mathf.PI+(i-2)*.3f;
            LocomotionCycle.Sample(phase+diagonal,out float walkLeg,out float walkKnee);
            LocomotionCycle.Sample(phase+bound,out float runLeg,out float runKnee);
            Pose(i,Mathf.Lerp(walkLeg,runLeg,run)*legSwing*weight);
            Pose(i+4,Mathf.Lerp(walkKnee,runKnee,run)*(i<2?48:55)*weight);
        }
        Pose(8,-8*weight+Mathf.Sin(phase-.6f)*9*weight,Mathf.Sin(Time.time*1.7f)*7*(1-weight));
        Pose(9,Mathf.Sin(phase)*3*weight-3*weight,Mathf.Sin(Time.time*.6f)*4*(1-weight));
        Pose(10,0);
        if(!biting)return;
        biteTime+=Time.deltaTime;
        float t=Mathf.Clamp01(biteTime/currentBiteDuration);
        float open=t<.4f?Mathf.SmoothStep(0,1,t/.4f):1-Mathf.SmoothStep(0,1,(t-.4f)/.3f);
        float snap=Mathf.Sin(Mathf.Clamp01((t-.35f)/.65f)*Mathf.PI);
        Pose(10,open*32);Pose(9,-open*7+snap*12);
        if(t>=1)biting=false;
    }
    // Optional: call from your existing ability's actual attack event, once per hit.
    public void PlayAttack()
    {
        if(!isActiveAndEnabled || !Application.isPlaying || Time.timeScale<=0 || biting)return;
        biteTime=0;currentBiteDuration=Mathf.Max(.1f,biteDuration);biting=true;
    }
    [ContextMenu("Probar mordida (solo en Play)")]
    void TestBite(){PlayAttack();}
    public void CancelAttack(){biting=false;if(joints!=null){Pose(9,0);Pose(10,0);}}
    void OnDisable()
    {
        biting=false;
        if(joints!=null)for(int i=0;i<joints.Length;i++)if(joints[i])joints[i].localRotation=rest[i];
    }
}
