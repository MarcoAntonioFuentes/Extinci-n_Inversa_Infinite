using UnityEngine;
using UnityEngine.Events;

// Replaces the original AlerionMotion. Owns locomotion and attack poses together.
[DisallowMultipleComponent, DefaultExecutionOrder(100)]
public class AlerionMotion : MonoBehaviour
{
    public Transform movementSource;
    [Range(0, 2)] public float stride = 1f;
    public float referenceSpeed = 3f;
    [Header("Expresividad corporal")]
    [Range(20, 65)] public float armSwingDegrees = 52f;
    [Range(25, 65)] public float legSwingDegrees = 53f;
    [Range(40, 95)] public float kneeLiftDegrees = 80f;
    [Min(0)] public float combatStanceSeconds = 4f;
    [Header("Ataque visual")]
    [Min(.2f)] public float attackDuration = .7f;
    [Min(0)] public float attackCooldown = .12f;
    public bool alternateArms = true;
    public UnityEvent onAttackRelease = new UnityEvent();
    public bool IsAttacking { get { return attacking; } }
    public bool CanAttack=>isActiveAndEnabled&&Time.timeScale>0&&!attacking&&Time.time>=nextAttackTime;
    public float LocomotionPhase => phase;
    public int StrikeStyle { get; set; }
    public float AttackProgress => attacking ? Mathf.Clamp01(elapsed/currentDuration) : 0;
    public float EvadeWeight => Mathf.Clamp01((evadeUntil-Time.time)/.3f);
    public float RecoilWeight => Mathf.Clamp01((recoilUntil-Time.time)/.32f);
    float evadeUntil,recoilUntil;
    Vector3 evadeLocal;
    public void Evade(Vector3 worldDirection) {
        evadeUntil=Time.time+.3f;
        evadeLocal=movementSource?movementSource.InverseTransformDirection(worldDirection):Vector3.forward;
    }
    public void CancelAttack() {
        attacking=false;released=true;elapsed=0;StrikeStyle=0;
        nextAttackTime=Time.time+.14f;
    }
    public void Recoil() { recoilUntil=Time.time+.32f; guardUntil=Time.time+4; }
    public Transform ActiveHand { get { return useRight ? rightHand : leftHand; } }

    Transform leftLeg, rightLeg, leftArm, rightArm, leftShin, rightShin, head;
    Transform leftForearm, rightForearm, leftHand, rightHand;
    Transform[] joints;
    Quaternion[] restRotations;
    Quaternion[] blendedRotations;
    Vector3 previous, restPosition;
    float phase, speed, elapsed, nextAttackTime, currentDuration;
    float travelDirection = 1f;
    Vector3 smoothedTravel = Vector3.forward, previousForward;
    float turnAmount, airWeight, landing, previousVerticalSpeed;
    float guardWeight, guardUntil;
    public bool IsAlert {get;private set;}
    public float DefenseWeight {get;set;}
    public float DefenseImpact {get;set;}
    Vector3 threatDirection=Vector3.forward,previousVelocity,bodyAcceleration;
    float headLook,runBlend;
    Transform pelvis;Vector3 pelvisPosition;Quaternion pelvisRotation;
    public void SetThreat(bool active,Vector3 direction){IsAlert=active;if(active&&direction.sqrMagnitude>.001f)threatDirection=direction.normalized;}
    bool wasGrounded;
    CharacterController controller;
    Transform[] upperBody;
    Vector3[] upperPositions;
    Quaternion[] upperRotations;
    FootPose leftFootPose, rightFootPose;
    // Contact, loading, mid-support, push-off, folded swing, then extension.
    static readonly AnimationCurve thighCurve = GaitCurve(new[]{0f,.12f,.34f,.58f,.72f,.88f,1f}, new[]{-.78f,-.53f,.12f,.62f,.08f,-.72f,-.78f});
    static readonly AnimationCurve kneeCurve = GaitCurve(new[]{0f,.12f,.34f,.58f,.72f,.88f,1f}, new[]{.09f,.23f,.07f,.35f,.91f,.44f,.09f});
    static readonly AnimationCurve ankleCurve = GaitCurve(new[]{0f,.12f,.34f,.58f,.72f,.88f,1f}, new[]{-9f,0f,0f,19f,5f,-6f,-9f});
    sealed class FootPose
    {
        public Transform[] parts;
        public Vector3[] positions;
        public Quaternion[] rotations;
        public Vector3 pivot;
    }
    static AnimationCurve GaitCurve(float[] times, float[] values)
    {
        var keys = new Keyframe[times.Length];
        for(int i=0;i<keys.Length;i++) {
            float slope=i==0||i==keys.Length-1?0:(values[i+1]-values[i-1])/(times[i+1]-times[i-1]);
            keys[i]=new Keyframe(times[i],values[i],slope,slope);
        }
        return new AnimationCurve(keys);
    }
    static void SampleStep(float radians,out float thigh,out float knee)
    {
        float t=Mathf.Repeat(radians/(2*Mathf.PI),1);
        thigh=thighCurve.Evaluate(t);knee=Mathf.Clamp01(kneeCurve.Evaluate(t));
    }
    static FootPose CacheFoot(Transform shin,string name)
    {
        if(!shin)return null;
        var parts=new System.Collections.Generic.List<Transform>();Transform foot=null;
        foreach(Transform child in shin) {
            if(child.name==name){foot=child;parts.Add(child);}
            else if(child.name.StartsWith("RootToe"))parts.Add(child);
        }
        if(!foot)return null;
        var mesh=foot.GetComponent<MeshFilter>();if(!mesh||!mesh.sharedMesh)return null;
        var bounds=mesh.sharedMesh.bounds;
        var pose=new FootPose {parts=parts.ToArray(),positions=new Vector3[parts.Count],rotations=new Quaternion[parts.Count]};
        pose.pivot=shin.InverseTransformPoint(foot.TransformPoint(new Vector3(bounds.center.x,bounds.max.y,bounds.min.z+bounds.size.z*.25f)));
        for(int i=0;i<parts.Count;i++){pose.positions[i]=parts[i].localPosition;pose.rotations[i]=parts[i].localRotation;}
        return pose;
    }
    static void SetFoot(FootPose foot,float angle)
    {
        if(foot==null)return;var rotation=Quaternion.Euler(angle,0,0);
        for(int i=0;i<foot.parts.Length;i++)if(foot.parts[i]){
            foot.parts[i].localPosition=foot.pivot+rotation*(foot.positions[i]-foot.pivot);
            foot.parts[i].localRotation=rotation*foot.rotations[i];
        }
    }
    bool attacking, released, useRight, nextRight = true;

    void OnEnable()
    {
        ExtincionInversa.Campaign.AlerionAscended.Ensure(transform);
        referenceSpeed=4.5f;
        armSwingDegrees=Mathf.Min(armSwingDegrees,44);
        legSwingDegrees=Mathf.Min(legSwingDegrees,45);
        kneeLiftDegrees=Mathf.Min(kneeLiftDegrees,68);
        if (!movementSource) movementSource = transform.parent;
        previous = movementSource ? movementSource.position : transform.position;
        restPosition = transform.localPosition;
        controller = movementSource ? movementSource.GetComponent<CharacterController>() : null;
        previousForward = movementSource ? movementSource.forward : transform.forward;
        turnAmount = airWeight = landing = previousVerticalSpeed = 0;
        wasGrounded = true;
        guardWeight = 0; guardUntil = -1;IsAlert=false;headLook=runBlend=0;previousVelocity=bodyAcceleration=Vector3.zero;
        smoothedTravel = Vector3.forward;
        pelvis=Find("Pelvis");if(pelvis){pelvisPosition=pelvis.localPosition;pelvisRotation=pelvis.localRotation;}
        leftLeg = Find("LLeg"); rightLeg = Find("RLeg");
        leftArm = Find("LArm"); rightArm = Find("RArm");
        leftShin = Find("LShin"); rightShin = Find("RShin"); head = Find("Head");
        leftForearm = Find("LForearm"); rightForearm = Find("RForearm");
        leftFootPose=CacheFoot(leftShin,"LFoot");rightFootPose=CacheFoot(rightShin,"RFoot");
        leftHand = FindBelow(leftForearm, "Hand"); rightHand = FindBelow(rightForearm, "Hand");
        joints = new[] { leftLeg, rightLeg, leftArm, rightArm, leftShin, rightShin, head, leftForearm, rightForearm };
        restRotations = new Quaternion[joints.Length];
        blendedRotations = new Quaternion[joints.Length];
        for (int i = 0; i < joints.Length; i++) restRotations[i] = joints[i] ? joints[i].localRotation : Quaternion.identity;
        for (int i=0;i<joints.Length;i++) blendedRotations[i]=restRotations[i];
        // The generated model has separate rigid pieces. Move its chest pieces together
        // around a virtual spine pivot, preserving every authored mesh and attachment.
        var upper = new System.Collections.Generic.List<Transform>();
        foreach (Transform child in transform)
            if (child.name != "LLeg" && child.name != "RLeg" && child.name != "Pelvis" && !child.name.StartsWith("HipLeaf"))
                upper.Add(child);
        upperBody = upper.ToArray();
        upperPositions = new Vector3[upperBody.Length]; upperRotations = new Quaternion[upperBody.Length];
        for (int i = 0; i < upperBody.Length; i++) { upperPositions[i] = upperBody[i].localPosition; upperRotations[i] = upperBody[i].localRotation; }
        phase = speed = elapsed = 0; attacking = released = false; nextAttackTime = 0; nextRight = true;
    }
    Transform Find(string n)
    {
        foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == n) return t;
        return null;
    }
    static Transform FindBelow(Transform parent, string prefix)
    {
        if (!parent) return null;
        foreach (var t in parent.GetComponentsInChildren<Transform>(true))
            if (t.name == prefix || t.name.StartsWith(prefix + "_")) return t;
        return null;
    }
    // Call from your existing combat controller, Input Action, or UI button.
    public void Attack() { TryAttack(); }
    public bool TryAttack()
    {
        if (!CanAttack) return false;
        if (!leftArm || !rightArm || !leftForearm || !rightForearm)
        {
            Debug.LogWarning("Alerion: faltan LArm, RArm, LForearm o RForearm. Usa el prefab generado de Alerion.", this);
            return false;
        }
        useRight = alternateArms ? nextRight : true;
        nextRight = !useRight;
        elapsed = 0; released = false; attacking = true;
        guardUntil = Time.time + combatStanceSeconds;
        currentDuration = Mathf.Max(.2f, attackDuration);
        return true;
    }
    void Pose(int i, float x, float z = 0)
    {
        if (joints[i]) joints[i].localRotation = restRotations[i] * Quaternion.Euler(x, 0, z);
    }
    void BlendPose(int i, Vector3 angles, float weight)
    {
        if (joints[i]) joints[i].localRotation = Quaternion.Slerp(joints[i].localRotation,
            restRotations[i] * Quaternion.Euler(angles), weight);
    }
    static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }

    void LateUpdate()
    {
        if (Time.deltaTime <= 0) return;
        Vector3 now = movementSource ? movementSource.position : transform.position;
        Vector3 delta = now - previous; previous = now;
        float verticalSpeed = delta.y / Time.deltaTime; delta.y = 0;
        bool grounded = !controller || controller.isGrounded;
        if (grounded && !wasGrounded) landing = Mathf.Clamp01(-previousVerticalSpeed / 6f);
        wasGrounded = grounded; previousVerticalSpeed = verticalSpeed;
        landing = Mathf.MoveTowards(landing, 0, Time.deltaTime * 4);
        airWeight = Mathf.MoveTowards(airWeight, grounded ? 0 : 1, Time.deltaTime * 7);
        Vector3 facing = movementSource ? movementSource.forward : transform.forward;
        float angular = Mathf.Clamp(Vector3.SignedAngle(previousForward, facing, Vector3.up) / Time.deltaTime / 140f, -1, 1);
        previousForward = facing;
        turnAmount = Mathf.Lerp(turnAmount, angular, 1 - Mathf.Exp(-8 * Time.deltaTime));
        for (int i = 0; i < upperBody.Length; i++) if (upperBody[i]) {
            upperBody[i].localPosition = upperPositions[i]; upperBody[i].localRotation = upperRotations[i];
        }
        Vector3 velocity=delta/Time.deltaTime;
        if(velocity.magnitude>20){velocity=Vector3.zero;previousVelocity=Vector3.zero;}
        Vector3 acceleration=Vector3.ClampMagnitude((velocity-previousVelocity)/Time.deltaTime,18);
        previousVelocity=velocity;
        bodyAcceleration=Vector3.Lerp(bodyAcceleration,acceleration,1-Mathf.Exp(-8*Time.deltaTime));
        float target = delta.magnitude / Time.deltaTime;
        if (target > 20) target = 0;
        speed = Mathf.Lerp(speed, target, 1 - Mathf.Exp(-10 * Time.deltaTime));
        float weight = Mathf.Clamp01(speed / Mathf.Max(.1f, referenceSpeed));
        runBlend=Mathf.Lerp(runBlend,Mathf.InverseLerp(4.8f,7.25f,speed),1-Mathf.Exp(-6*Time.deltaTime));
        Vector3 localThreat=movementSource?movementSource.InverseTransformDirection(threatDirection):threatDirection;
        float desiredLook=IsAlert?Mathf.Clamp(Mathf.Atan2(localThreat.x,localThreat.z)*Mathf.Rad2Deg,-28,28):Mathf.Sin(Time.time*.65f)*8;
        headLook=Mathf.Lerp(headLook,desiredLook,1-Mathf.Exp(-5*Time.deltaTime));
        float guardTarget = controller ? (attacking || IsAlert || Time.time < guardUntil ? 1f : .42f) : .2f;
        guardWeight = Mathf.Lerp(guardWeight, guardTarget, 1-Mathf.Exp(-5*Time.deltaTime));
        Vector3 localTravel = movementSource ? movementSource.InverseTransformDirection(delta) : delta;
        float direction = localTravel.sqrMagnitude > .000001f ? localTravel.normalized.z : travelDirection;
        travelDirection = Mathf.Lerp(travelDirection, direction, 1-Mathf.Exp(-10*Time.deltaTime));
        float cycleDistance = Mathf.Lerp(1.4f, 2.7f, weight)+runBlend*.2f;
        phase = Mathf.Repeat(phase + speed * Time.deltaTime * Mathf.PI * 2 / cycleDistance * (1-airWeight), Mathf.PI * 2);
        SampleStep(phase, out float leftThigh, out float leftKnee);
        SampleStep(phase + Mathf.PI, out float rightThigh, out float rightKnee);
        Vector3 wantedTravel = localTravel.sqrMagnitude > .000001f ? localTravel.normalized : smoothedTravel;
        smoothedTravel = Vector3.Lerp(smoothedTravel, wantedTravel, 1 - Mathf.Exp(-9 * Time.deltaTime));
        Vector3 travel = smoothedTravel;
        float lateral = travel.x * legSwingDegrees * .65f * weight;
        float legAmplitude = (Mathf.Lerp(28, legSwingDegrees, weight)+runBlend*12) * weight * stride;
        Pose(0, leftThigh * legAmplitude * travel.z, -lateral * leftThigh);
        Pose(1, rightThigh * legAmplitude * travel.z, -lateral * rightThigh);
        Pose(4, leftKnee * (kneeLiftDegrees+runBlend*14) * weight); Pose(5, rightKnee * (kneeLiftDegrees+runBlend*14) * weight);
        float breath = Mathf.Sin(Time.time * 1.65f);
        float idle = 1 - weight;
        SampleStep(phase-.20f,out float armLeft,out _);
        SampleStep(phase+Mathf.PI-.20f,out float armRight,out _);
        Pose(2, -armLeft * (armSwingDegrees+runBlend*14) * weight * travelDirection + breath * 5.5f * idle, -7 - weight * 3);
        Pose(3, -armRight * (armSwingDegrees+runBlend*14) * weight * travelDirection - breath * 5f * idle, 7 + weight * 3);
        Pose(7, -18 - Mathf.Max(0,armLeft*travelDirection) * 35 * weight + breath * 3 * idle);
        Pose(8, -18 - Mathf.Max(0,armRight*travelDirection) * 35 * weight - breath * 3 * idle);
        // Keep an elastic, asymmetrical guard after a cast. Running retains its full arm swing.
        float guard = guardWeight * (1-weight*.9f) * (1-airWeight);
        float shift = Mathf.Sin(Time.time * 2.8f);
        BlendPose(2, new Vector3(-38+breath*7+shift*5, -8, -12), guard);
        BlendPose(3, new Vector3(-47-breath*6-shift*5, 8, 12), guard);
        BlendPose(7, new Vector3(-65+shift*11, 0, 0), guard);
        BlendPose(8, new Vector3(-56-shift*10, 0, 0), guard);
        BlendPose(0, new Vector3(-13+shift*4, -5, -4), guard*idle);
        BlendPose(1, new Vector3(-9-shift*4, 5, 4), guard*idle);
        BlendPose(4, new Vector3(25-shift*5, 0, 0), guard*idle);
        BlendPose(5, new Vector3(20+shift*5, 0, 0), guard*idle);
        float settleCycle=Mathf.Repeat(Time.time/3.6f,1);
        float settle=IsAlert&&settleCycle<.28f?Mathf.Sin(settleCycle/.28f*Mathf.PI):0;
        settle*=idle*(1-airWeight)*(attacking?0:1);
        bool leftSupport=((int)(Time.time/3.6f)&1)==0;
        BlendPose(leftSupport?1:0,new Vector3(-18,0,leftSupport?7:-7),settle*.7f);
        BlendPose(leftSupport?5:4,new Vector3(34,0,0),settle*.7f);
        if(head) head.localRotation = restRotations[6] * Quaternion.Euler(
            breath * 2.2f * idle - 2 * weight, turnAmount * 10 + headLook,
            -Mathf.Sin(phase) * 1.4f * weight);
        float rise = (.5f - .5f * Mathf.Cos((phase-.4f) * 2)) * .035f * weight;
        transform.localPosition = restPosition + Vector3.up *
            (Mathf.Sin(Time.time * 1.7f) * .02f * (1 - weight) + rise)
            + Vector3.right * (Mathf.Sin(phase) * .04f * weight + Mathf.Sin(Time.time*1.1f)*.028f*idle + shift*.018f*guard*idle);
        transform.localPosition += Vector3.down * landing * .11f;
        if (airWeight > 0)
        {
            BlendPose(0, new Vector3(-18,0,0), airWeight); BlendPose(1, new Vector3(12,0,0), airWeight);
            BlendPose(4, new Vector3(38,0,0), airWeight); BlendPose(5, new Vector3(25,0,0), airWeight);
            BlendPose(2, new Vector3(-15,0,-12), airWeight * .7f); BlendPose(3, new Vector3(-15,0,12), airWeight * .7f);
        }
        if (!attacking) { ApplyUpperBody(weight, 0, 0); return; }
        elapsed += Time.deltaTime;
        float t = elapsed / currentDuration;
        float blend = t < .28f ? Smooth(t / .28f) : 1 - Smooth((t - .68f) / .32f);
        float thrust = Smooth((t - .34f) / .16f);
        float retract = Smooth((t-.57f)/.30f);
        float sign = StrikeStyle==5?1:useRight ? 1 : -1;
        // Negative X lifts a downward-pointing arm toward local +Z.
        Vector3 charge = new Vector3(4, -sign * 14, sign * 12);
        Vector3 extend = new Vector3(-92, sign*3, sign*3);
        if(StrikeStyle>0) {
            // Each link has its own anticipation, contact and follow-through.
            if(StrikeStyle==5) { charge=new Vector3(-130,-30,12);extend=new Vector3(-78,10,2); }
            else if(StrikeStyle==6) { charge=new Vector3(-65,-95,35);extend=new Vector3(-85,85,-20); }
            else if(StrikeStyle==8) { charge=new Vector3(-115,-15,20);extend=new Vector3(-35,15,-8); }
            else if(StrikeStyle==1) { charge=new Vector3(-48,-75,32);extend=new Vector3(-80,62,-15); }
            else if(StrikeStyle==2) { charge=new Vector3(-65,72,-25);extend=new Vector3(-88,-65,24); }
            else { charge=new Vector3(-158,-12,12);extend=new Vector3(-28,12,-6); }
        }
        Vector3 strike = Vector3.Lerp(charge, extend, thrust);
        strike = Vector3.Lerp(strike, new Vector3(-42, sign*6, sign*10), retract);
        BlendPose(StrikeStyle>0?(StrikeStyle==2?2:3):useRight ? 3 : 2, strike, blend);
        float elbow = Mathf.Lerp(Mathf.Lerp(-112, -6, thrust), -72, retract);
        BlendPose(StrikeStyle>0?(StrikeStyle==2?7:8):useRight ? 8 : 7, new Vector3(elbow, 0, 0), blend);
        if((StrikeStyle==3||StrikeStyle==4||StrikeStyle==8)) {
            BlendPose(2,new Vector3(Mathf.Lerp(-150,-35,thrust),-10,-15),blend);
            BlendPose(7,new Vector3(Mathf.Lerp(-70,-15,thrust),0,0),blend);
        }
        // Off hand counterbalances the cut.
        if(StrikeStyle<3||StrikeStyle==5||StrikeStyle==6) BlendPose(StrikeStyle>0?(StrikeStyle==2?3:2):useRight ? 2 : 3, new Vector3(-38, -sign*8, -sign*12), blend);
        if(StrikeStyle<3||StrikeStyle==5||StrikeStyle==6) BlendPose(StrikeStyle>0?(StrikeStyle==2?8:7):useRight ? 7 : 8, new Vector3(-76, 0, 0), blend);
        float plant = blend * (1-weight*.4f) * (1-airWeight);
        float drive=Smooth((t-.16f)/.32f)*(1-Smooth((t-.65f)/.35f));
        transform.localPosition+=Vector3.forward*drive*(StrikeStyle==5?.09f:.16f);
        if(StrikeStyle==6){
            BlendPose(0,new Vector3(-28,-12,-8),plant);
            BlendPose(1,new Vector3(10,8,6),plant);
            BlendPose(4,new Vector3(44,0,0),plant);
            BlendPose(5,new Vector3(22,0,0),plant);
        }
        BlendPose(useRight ? 0 : 1, new Vector3(-18, 0, -sign*5), plant);
        BlendPose(useRight ? 4 : 5, new Vector3(32, 0, 0), plant);
        BlendPose(useRight ? 1 : 0, new Vector3(6, 0, sign*5), plant);
        BlendPose(useRight ? 5 : 4, new Vector3(18, 0, 0), plant);
        BlendPose(6, new Vector3(-3, -sign * 5, 0), blend);
        float load=Mathf.Sin(Mathf.Clamp01(t/.5f)*Mathf.PI*.5f)*(1-Smooth((t-.48f)/.35f));
        transform.localPosition+=Vector3.down*load*((StrikeStyle==3||StrikeStyle==4||StrikeStyle==8)?.09f:.035f);
        if((StrikeStyle==3||StrikeStyle==4||StrikeStyle==8)) {
            BlendPose(0,new Vector3(-22,0,-8),load);
            BlendPose(1,new Vector3(-17,0,8),load);
            BlendPose(4,new Vector3(42,0,0),load);
            BlendPose(5,new Vector3(35,0,0),load);
        }
        if(StrikeStyle==2)sign=-1;
        float twist = Mathf.Lerp(Mathf.Lerp(StrikeStyle==6?-58:StrikeStyle>0?-40:-16,StrikeStyle==6?65:StrikeStyle>0?43:13,thrust),-3,retract);
        if((StrikeStyle==3||StrikeStyle==4||StrikeStyle==8))twist*=.25f;
        ApplyUpperBody(weight, sign * twist * blend, Mathf.Lerp((StrikeStyle==3||StrikeStyle==4||StrikeStyle==8)?-18:-3,(StrikeStyle==3||StrikeStyle==4||StrikeStyle==8)?24:5,thrust)*(1-retract)*blend);
        // Set state before invoking external callbacks (which may disable this component).
        bool fire = !released && t >= .5f;
        if (fire) released = true;
        if (t >= 1)
        {
            attacking = false;
            nextAttackTime = Time.time + Mathf.Max(0, attackCooldown);
        }
        if (fire) onAttackRelease.Invoke();
    }
    void ApplyUpperBody(float weight, float attackTwist, float attackLean)
    {
        if(DefenseWeight>0){
            BlendPose(2,new Vector3(-78,-15,-32),DefenseWeight);
            BlendPose(7,new Vector3(-98,0,0),DefenseWeight);
            BlendPose(3,new Vector3(-42,18,10),DefenseWeight);
            BlendPose(8,new Vector3(-65,0,0),DefenseWeight);
            BlendPose(0,new Vector3(-16,0,-7),DefenseWeight);
            BlendPose(1,new Vector3(8,0,7),DefenseWeight);
            BlendPose(4,new Vector3(33,0,0),DefenseWeight);
            transform.localPosition+=Vector3.down*.045f*DefenseWeight-Vector3.forward*.05f*DefenseImpact;
            attackLean-=DefenseImpact*7;
        }
        float dodge=EvadeWeight;
        float dodgeTime=1-dodge;
        dodge=Smooth(dodgeTime/.16f)*(1-Smooth((dodgeTime-.45f)/.55f));
        Vector3 acceleration=movementSource?movementSource.InverseTransformDirection(bodyAcceleration):bodyAcceleration;
        float startLean=Mathf.Clamp(acceleration.z*.65f,-10,10)*(1-airWeight);
        float sideLean=Mathf.Clamp(-acceleration.x*.55f,-8,8)*(1-airWeight);
        float recoil=RecoilWeight;
        if(dodge>0) {
            BlendPose(0,new Vector3(-45,0,-evadeLocal.x*18),dodge);
            BlendPose(1,new Vector3(18,0,-evadeLocal.x*18),dodge);
            BlendPose(4,new Vector3(80,0,0),dodge);
            BlendPose(5,new Vector3(60,0,0),dodge);
            BlendPose(2,new Vector3(-55,0,-25),dodge);
            BlendPose(3,new Vector3(-55,0,25),dodge);
            transform.localPosition+=Vector3.down*.22f*dodge;
        }
        if(recoil>0) {
            BlendPose(2,new Vector3(-35,0,-35),recoil);
            BlendPose(3,new Vector3(-30,0,35),recoil);
            BlendPose(6,new Vector3(-16,10,0),recoil);
        }
        // Blend the finished pose, including attack and guard, before applying the spine.
        // Cache without spine rotation so no rotation accumulates across frames.
        float response = attacking ? 32f : 20f;
        float blend = 1f-Mathf.Exp(-response*Time.deltaTime);
        for(int i=0;i<joints.Length;i++) if(joints[i]) {
            blendedRotations[i]=Quaternion.Slerp(blendedRotations[i],joints[i].localRotation,blend);
            joints[i].localRotation=blendedRotations[i];
        }
        float footWeight=Mathf.Max(Smooth(weight),attacking?.8f:0)*(1-airWeight);
        if(leftLeg&&leftShin)SetFoot(leftFootPose,footWeight*(-Mathf.DeltaAngle(restRotations[0].eulerAngles.x,leftLeg.localEulerAngles.x)-Mathf.DeltaAngle(restRotations[4].eulerAngles.x,leftShin.localEulerAngles.x)+ankleCurve.Evaluate(Mathf.Repeat(phase/(2*Mathf.PI),1))*travelDirection));
        if(rightLeg&&rightShin)SetFoot(rightFootPose,footWeight*(-Mathf.DeltaAngle(restRotations[1].eulerAngles.x,rightLeg.localEulerAngles.x)-Mathf.DeltaAngle(restRotations[5].eulerAngles.x,rightShin.localEulerAngles.x)+ankleCurve.Evaluate(Mathf.Repeat((phase+Mathf.PI)/(2*Mathf.PI),1))*travelDirection));
        Vector3 pivot = new Vector3(0, 1.15f, 0);
        Quaternion twist = Quaternion.Euler(attackLean + startLean + landing * 8 + Mathf.InverseLerp(3.5f,7.5f,speed)*11 + dodge*evadeLocal.z*38 - recoil*18,
            Mathf.Sin(phase - .2f) * 7 * weight + turnAmount * 5 + smoothedTravel.x*weight*6 + attackTwist + headLook*.12f + Mathf.Sin(Time.time*2.8f)*5*guardWeight*(1-weight),
            sideLean -Mathf.Sin(phase) * 2.6f * weight - dodge*evadeLocal.x*36 - turnAmount*weight*7);
        Vector3 breathLift = Vector3.up * Mathf.Sin(Time.time * 1.65f) * .012f * (1-weight);
        if(pelvis) {
            Quaternion hips=Quaternion.Euler(smoothedTravel.z*weight*-2+attackLean*.25f,Mathf.Sin(phase)*4*weight+attackTwist*.4f,Mathf.Sin(Time.time*1.1f)*2*(1-weight));
            Vector3 hipPivot=new Vector3(0,.95f,0);
            pelvis.localPosition=hipPivot+hips*(pelvisPosition-hipPivot);
            pelvis.localRotation=hips*pelvisRotation;
        }
        for (int i = 0; i < upperBody.Length; i++) if (upperBody[i]) {
            upperBody[i].localPosition = pivot + twist * (upperPositions[i] - pivot) + breathLift;
            upperBody[i].localRotation = twist * upperBody[i].localRotation;
        }
    }
    void OnDisable()
    {
        SetFoot(leftFootPose,0);SetFoot(rightFootPose,0);if(pelvis){pelvis.localPosition=pelvisPosition;pelvis.localRotation=pelvisRotation;}
        transform.localPosition = restPosition;
        if (upperBody != null) for (int i = 0; i < upperBody.Length; i++) if (upperBody[i]) {
            upperBody[i].localPosition = upperPositions[i]; upperBody[i].localRotation = upperRotations[i];
        }
        if (joints != null)
            for (int i = 0; i < joints.Length; i++) if (joints[i]) joints[i].localRotation = restRotations[i];
        attacking = false;
    }
}

