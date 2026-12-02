using UnityEngine;

// Called by the existing enemy AI. No input, target search, damage, or navigation.
[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
public class CazadorAttackVisual : MonoBehaviour
{
    public enum AttackStyle { Auto, Crossbow, Axe }
    public AttackStyle style = AttackStyle.Auto;
    [Min(.2f)] public float duration = .85f;
    public CazadorWalk walk;
    public bool IsAttacking { get { return playing; } }
    readonly string[] names = { "RArm", "RForearm", "LArm", "LForearm" };
    Transform[] joints;
    Quaternion[] rest, start;
    Transform weaponGrip;
    Quaternion gripRest;
    bool ready, playing, oldAnimateArms, ownsArms, axe;
    float elapsed, clipDuration;

    void Awake() { Initialize(); }
    bool Initialize()
    {
        if (ready) return true;
        if (!walk) walk = GetComponent<CazadorWalk>();
        joints = new Transform[4]; rest = new Quaternion[4]; start = new Quaternion[4];
        var children = GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < 4; i++)
        {
            foreach (var child in children) if (child.name == names[i]) { joints[i] = child; break; }
            if (!joints[i])
            {
                Debug.LogWarning("CazadorAttackVisual: falta " + names[i] + ". Anade el componente al hijo visual completo del prefab generado.", this);
                return false;
            }
            rest[i] = joints[i].localRotation;
        }
        // The original crossbow faces +Z with the arm down. Give the prop a grip
        // at the palm so raising the arm does not point the crossbow at the sky.
        bool hasCrossbow = false;
        foreach (Transform child in joints[1]) if (child.name.StartsWith("Crossbow")) hasCrossbow = true;
        weaponGrip = joints[1].Find("AttackWeaponGrip");
        if (!weaponGrip && hasCrossbow)
        {
            weaponGrip = new GameObject("AttackWeaponGrip").transform;
            weaponGrip.SetParent(joints[1], false);
            weaponGrip.localPosition = new Vector3(.04f, -.29f, .05f);
            var props = new System.Collections.Generic.List<Transform>();
            foreach (Transform child in joints[1])
                if (child.name.StartsWith("Crossbow") || child.name == "BowString" || child.name == "Bolt") props.Add(child);
            foreach (var prop in props) prop.SetParent(weaponGrip, true);
        }
        if (weaponGrip) gripRest = weaponGrip.localRotation;
        ready = true; return true;
    }

    // Connect this method to the AI's actual attack-start event, once per attack.
    public void PlayAttack() { TryPlayAttack(); }
    public bool TryPlayAttack()
    {
        if (!isActiveAndEnabled || !Application.isPlaying || Time.timeScale <= 0 || playing || !Initialize()) return false;
        axe = style == AttackStyle.Axe || (style == AttackStyle.Auto && name.ToLowerInvariant().Contains("quebrantador"));
        for (int i = 0; i < 4; i++) start[i] = joints[i].localRotation;
        if (walk)
        {
            oldAnimateArms = walk.animateArms;
            walk.animateArms = false;
            ownsArms = true;
        }
        elapsed = 0; clipDuration = Mathf.Max(.2f, duration); playing = true;
        return true;
    }
    [ContextMenu("Probar ataque (solo en Play)")]
    void TestAttack() { PlayAttack(); }

    static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
    void LateUpdate()
    {
        if (!playing || Time.deltaTime <= 0) return;
        elapsed += Time.deltaTime;
        float t = elapsed / clipDuration;
        float wind = Smooth(t / .38f);
        float strike = Smooth((t - .38f) / .18f);
        float recover = Smooth((t - .68f) / .32f);
        Vector3 rArm, rElbow, lArm, lElbow;
        if (axe)
        {
            rArm = Vector3.Lerp(new Vector3(-155, 0, 8), new Vector3(-48, 0, 2), strike);
            rElbow = new Vector3(Mathf.Lerp(-32, 0, strike), 0, 0);
            lArm = new Vector3(-22, 0, -6); lElbow = new Vector3(-22, 0, 0);
        }
        else
        {
            // Ready -> small firing recoil -> recovery. Both arms support aiming.
            rArm = new Vector3(Mathf.Lerp(-80, -73, strike), 0, 0);
            rElbow = new Vector3(Mathf.Lerp(-10, -20, strike), 0, 0);
            lArm = new Vector3(-58, 24, -12); lElbow = new Vector3(-38, 0, 0);
        }
        SetPose(0, rArm, wind, recover); SetPose(1, rElbow, wind, recover);
        SetPose(2, lArm, wind, recover); SetPose(3, lElbow, wind, recover);
        if (weaponGrip && !axe)
        {
            Quaternion ordinary = joints[1].rotation * gripRest;
            float aim = wind * (1 - recover);
            weaponGrip.rotation = Quaternion.Slerp(ordinary, transform.rotation, aim);
        }
        if (t >= 1) CancelAttack();
    }
    void SetPose(int i, Vector3 angles, float wind, float recover)
    {
        Quaternion target = rest[i] * Quaternion.Euler(angles);
        joints[i].localRotation = Quaternion.Slerp(Quaternion.Slerp(start[i], target, wind), rest[i], recover);
    }
    public void CancelAttack()
    {
        if (playing && ready)
        {
            for (int i = 0; i < 4; i++) if (joints[i]) joints[i].localRotation = rest[i];
            if (weaponGrip) weaponGrip.localRotation = gripRest;
        }
        playing = false;
        if (ownsArms && walk) walk.animateArms = oldAnimateArms;
        ownsArms = false;
    }
    void OnDisable() { CancelAttack(); }
}
