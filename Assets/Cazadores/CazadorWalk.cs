using UnityEngine;

// Visual-only gait for the Rastreador and Quebrantador generated prefabs.
// Does not write the enemy/model root position, rotation, physics, or AI state.
[DisallowMultipleComponent]
public class CazadorWalk : MonoBehaviour
{
    [Tooltip("La capsula enemiga que realmente mueve tu IA.")]
    public Transform movementSource;
    [Min(.1f)] public float referenceSpeed = 2.5f;
    [Min(.2f)] public float strideLength = 1.3f;
    [Range(0, 40)] public float legSwing = 22f;
    [Range(0, 30)] public float armSwing = 10f;
    [Range(0, 50)] public float kneeBend = 25f;
    [Range(0, 1)] public float animationWeight = 1f;
    [Tooltip("Desmarca si otro sistema anima los brazos al atacar.")]
    public bool animateArms = true;
    [Min(0)] public float minimumSpeed = .04f;
    [Min(1)] public float teleportSpeed = 20f;

    readonly string[] jointNames = { "LLeg", "RLeg", "LShin", "RShin", "LArm", "RArm" };
    Transform[] joints;
    Quaternion[] rest;
    Vector3 previous;
    float phase, amount;
    public float LocomotionPhase => phase;
    float direction = 1f;
    Transform sampledSource;

    void OnEnable()
    {
        if (!movementSource) movementSource = transform.parent;
        joints = new Transform[jointNames.Length];
        rest = new Quaternion[jointNames.Length];
        var children = GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < jointNames.Length; i++)
        {
            foreach (var child in children)
                if (child.name == jointNames[i]) { joints[i] = child; break; }
            rest[i] = joints[i] ? joints[i].localRotation : Quaternion.identity;
        }
        if (!joints[0] || !joints[1] || !joints[2] || !joints[3])
        {
            Debug.LogWarning("CazadorWalk: faltan LLeg/RLeg/LShin/RShin. Anade este componente a Rastreador_Visual o Quebrantador_Visual del prefab generado.", this);
            enabled = false;
            return;
        }
        sampledSource = movementSource;
        previous = movementSource ? movementSource.position : transform.position;
        phase = 0; amount = 0;
    }

    void LateUpdate()
    {
        if (Time.deltaTime <= 0 || !movementSource) return;
        Vector3 now = movementSource.position;
        if (sampledSource != movementSource)
        {
            sampledSource = movementSource; previous = now; amount = 0;
        }
        Vector3 displacement = now - previous;
        previous = now;
        displacement.y = 0;
        float measuredSpeed = displacement.magnitude / Time.deltaTime;
        if (measuredSpeed > Mathf.Max(1, teleportSpeed))
        {
            measuredSpeed = 0; amount = 0;
        }
        if (measuredSpeed < minimumSpeed) measuredSpeed = 0;
        float target = Mathf.Clamp01(measuredSpeed / Mathf.Max(.1f, referenceSpeed));
        amount = Mathf.Lerp(amount, target, 1 - Mathf.Exp(-12 * Time.deltaTime));
        if (target == 0 && amount < .001f) amount = 0;
        phase = Mathf.Repeat(phase + measuredSpeed * Time.deltaTime * Mathf.PI * 2 / Mathf.Max(.2f, strideLength), Mathf.PI * 2);
        float desiredDirection = movementSource.InverseTransformDirection(displacement).z < -.003f ? -1 : 1;
        direction = Mathf.Lerp(direction, desiredDirection, 1-Mathf.Exp(-10*Time.deltaTime));
        float weight = amount * animationWeight;
        LocomotionCycle.Sample(phase, out float leftThigh, out float leftKnee);
        LocomotionCycle.Sample(phase + Mathf.PI, out float rightThigh, out float rightKnee);
        Pose(0, leftThigh * legSwing * weight * direction);
        Pose(1, rightThigh * legSwing * weight * direction);
        Pose(2, leftKnee * kneeBend * weight);
        Pose(3, rightKnee * kneeBend * weight);
        if (animateArms)
        {
            Pose(4, -leftThigh * armSwing * weight * direction);
            Pose(5, -rightThigh * armSwing * weight * direction);
        }
    }

    void Pose(int index, float angle)
    {
        if (joints[index]) joints[index].localRotation = rest[index] * Quaternion.Euler(angle, 0, 0);
    }
    void OnDisable()
    {
        if (joints == null || rest == null) return;
        for (int i = 0; i < joints.Length; i++)
        {
            if (i >= 4 && !animateArms) continue;
            if (joints[i]) joints[i].localRotation = rest[i];
        }
    }
}

