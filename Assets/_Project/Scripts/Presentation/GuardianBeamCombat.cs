using System;
using UnityEngine;
using UnityEngine.InputSystem;
using ExtincionInversa.Enemies;

// One input owner, one release callback and one damage application per cast.
[DisallowMultipleComponent, DefaultExecutionOrder(400)]
public sealed class GuardianBeamCombat : MonoBehaviour
{
    public AlerionMotion motion;
    public Material energyMaterial;
    public float range = 11f;
    public float damage = 20f;
    public float cooldown = .78f;
    public float beamDuration = .25f;
    public int ShotsFired { get; private set; }
    public EnemyHealth LastHit { get; private set; }
    public Vector3 LastEnd { get; private set; }
    public float LastDamageDealt { get; private set; }
    public bool LastImpactPurified { get; private set; }
    bool hitSurface;
    Material impactMaterial;
    PlayerControls controls;
    [SerializeField, HideInInspector] LineRenderer core, halo, ribbon, ring;
    [SerializeField, HideInInspector] Transform charge;
    [SerializeField, HideInInspector] Light glow;
    [SerializeField, HideInInspector] Material runtimeMaterial;
    float nextCast, remaining, chargeSize;
    bool pending;
    readonly LineRenderer[] sparks = new LineRenderer[8];
    readonly Vector3[] sparkDirections = new Vector3[8];
    Vector3 sparkOrigin;
    float sparkRemaining;
    Vector3 impact;
    void Awake()
    {
        if (!motion) motion = GetComponentInChildren<AlerionMotion>();
        controls = new PlayerControls();
        runtimeMaterial = energyMaterial ? new Material(energyMaterial) : null;
        if (!runtimeMaterial) { enabled = false; return; }
        impactMaterial = new Material(runtimeMaterial);
        if(impactMaterial.HasProperty("_BaseColor"))impactMaterial.SetColor("_BaseColor",Color.white*2f);
        core = MakeLine("Rayo_Nucleo", new Color(.72f,1f,.48f), .065f, 2);
        halo = MakeLine("Rayo_Verde", new Color(.06f,.9f,.22f), .19f, 2);
        ribbon = MakeLine("Espiral_Vital", new Color(.25f,1f,.12f), .035f, 28);
        ring = MakeLine("Impacto_Vital", new Color(.45f,1f,.24f), .035f, 40); ring.loop = true; ring.sharedMaterial = impactMaterial;
        var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere); orb.name = "Carga_Vital";
        Destroy(orb.GetComponent<Collider>()); charge = orb.transform; charge.SetParent(transform, false);
        orb.GetComponent<Renderer>().sharedMaterial = runtimeMaterial;
        glow = orb.AddComponent<Light>(); glow.color = new Color(.18f,1f,.25f); glow.range = 2.5f; glow.shadows = LightShadows.None;
        orb.SetActive(false);
        for (int i=0;i<sparks.Length;i++)
        {
            sparks[i]=MakeLine("Chispa_Vital_"+i,new Color(.6f,1f,.32f),.028f,2);
            sparks[i].sharedMaterial=impactMaterial;
        }
    }
    LineRenderer MakeLine(string name, Color color, float width, int count)
    {
        var g = new GameObject(name); g.transform.SetParent(transform, false);
        var line = g.AddComponent<LineRenderer>(); line.sharedMaterial = runtimeMaterial;
        line.useWorldSpace = true; line.positionCount = count; line.startColor = line.endColor = color;
        line.widthMultiplier = width; line.numCapVertices = 4; line.enabled = false;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; line.receiveShadows = false;
        return line;
    }
    void OnEnable()
    {
        if (controls == null) controls = new PlayerControls();
        if (!motion) motion = GetComponentInChildren<AlerionMotion>();
        if (!motion) return;
        controls.Player.Attack.performed -= OnAttack;
        controls.Player.Attack.performed += OnAttack; controls.Player.Enable();
        motion.onAttackRelease.RemoveListener(Release);
        motion.onAttackRelease.AddListener(Release);
    }
    void OnAttack(InputAction.CallbackContext _) { if(!GetComponent<ExtincionInversa.Campaign.GuardianMelee>())TryCast(); }
    public bool TryCast()
    {
        if (!isActiveAndEnabled || !motion || Time.timeScale <= 0 || Time.time < nextCast || !motion.TryAttack()) return false;
        pending = true; nextCast = Time.time + Mathf.Max(cooldown, motion.attackDuration + motion.attackCooldown);
        ForestSfx.Play("beam_charge",transform.position,.38f,55);
        chargeSize = 0; return true;
    }
    Vector3 HandPosition => motion && motion.ActiveHand ? motion.ActiveHand.position : transform.position + Vector3.up * .4f + transform.forward * .5f;
    void Update()
    {
        // F remains a convenient alternative to the existing Attack action.
        if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame) TryCast();
    }
    bool FirstObstacle(Vector3 origin, Vector3 direction, float distance, out RaycastHit nearest)
    {
        var hits = Physics.SphereCastAll(origin, .10f, direction, distance, ~0, QueryTriggerInteraction.Ignore);
        Array.Sort(hits, (a,b) => a.distance.CompareTo(b.distance));
        foreach (var h in hits)
        {
            if (h.collider.transform.IsChildOf(transform)) continue;
            nearest = h; return true;
        }
        nearest = default; return false;
    }
    void Release()
    {
        if (!pending || !isActiveAndEnabled || Time.timeScale <= 0) return;
        pending = false;
        ForestSfx.Play("beam_release",transform.position,.52f,45);
        Vector3 origin = HandPosition, direction = transform.forward;
        // Gentle aim assistance only in front, and only with an unobstructed path.
        float best = .94f; EnemyHealth chosen = null; Vector3 aim = origin + direction * range;
        foreach (var c in Physics.OverlapSphere(origin, range, ~0, QueryTriggerInteraction.Ignore))
        {
            var enemy = c.GetComponentInParent<EnemyHealth>(); if (!enemy || enemy.IsPurified) continue;
            Vector3 point = c.bounds.center, delta = point - origin;
            float score = Vector3.Dot(transform.forward, delta.normalized);
            if (delta.magnitude > range || score <= best) continue;
            if (FirstObstacle(origin, delta.normalized, delta.magnitude + .15f, out var h) && h.collider.GetComponentInParent<EnemyHealth>() == enemy)
            { best = score; chosen = enemy; aim = point; }
        }
        if (chosen) direction = (aim-origin).normalized;
        LastHit = null; LastDamageDealt=0f; LastImpactPurified=false; hitSurface=false; impact = origin + direction * range;
        if (FirstObstacle(origin, direction, range, out var hit))
        {
            ForestSfx.Play("impact",hit.point,.32f,90);
            hitSurface=true; impact = hit.point;
            sparkOrigin=hit.point+hit.normal*.08f;sparkRemaining=.32f;
            for(int i=0;i<sparkDirections.Length;i++)
            {
                Vector3 directionOut=UnityEngine.Random.onUnitSphere;
                if(Vector3.Dot(directionOut,hit.normal)<0) directionOut=-directionOut;
                sparkDirections[i]=(directionOut+hit.normal*.45f).normalized;
            }
            LastHit = hit.collider.GetComponentInParent<EnemyHealth>();
            if (LastHit && !LastHit.IsPurified)
            {
                float before=LastHit.CurrentContamination;
                LastHit.TakeDamage(damage);
                LastDamageDealt=Mathf.Max(0f,before-LastHit.CurrentContamination);
                LastImpactPurified=LastHit.IsPurified;
                if(LastDamageDealt>0){var melee=GetComponent<ExtincionInversa.Campaign.GuardianMelee>();if(melee)melee.AddFury(LastDamageDealt*.0012f);ExtincionInversa.Campaign.CinematicCombatFeedback.Impact(.2f,hit.point,new Color(.4f,1,.65f));}
            }
            Color impactColor=LastHit&&LastDamageDealt<=0f ? new Color(1f,.48f,.08f) :
                LastImpactPurified ? new Color(.88f,1f,.55f) : new Color(.35f,1f,.42f);
            ring.startColor=ring.endColor=impactColor;
            foreach(var spark in sparks)if(spark)spark.startColor=spark.endColor=impactColor;
        }
        LastEnd = impact; ShotsFired++; remaining = beamDuration;
    }
    void LateUpdate()
    {
        if (!core || Time.deltaTime <= 0) return;
        sparkRemaining=Mathf.Max(0f,sparkRemaining-Time.deltaTime);
        float sparkAge=.32f-sparkRemaining;
        for(int i=0;i<sparks.Length;i++)
        {
            if(!sparks[i])continue;
            sparks[i].enabled=sparkRemaining>0f;
            if(sparkRemaining<=0f)continue;
            float speed=1.8f+i*.15f;
            Vector3 head=sparkOrigin+sparkDirections[i]*sparkAge*speed+Vector3.down*sparkAge*sparkAge;
            sparks[i].SetPosition(0,head);
            sparks[i].SetPosition(1,head-sparkDirections[i]*.14f*(sparkRemaining/.32f));
            sparks[i].widthMultiplier=.028f*(sparkRemaining/.32f);
        }
        if (pending && (!motion || !motion.IsAttacking)) pending = false;
        remaining = Mathf.Max(0, remaining - Time.deltaTime);
        bool visible = remaining > 0;
        core.enabled = halo.enabled = ribbon.enabled = visible; ring.enabled = visible && hitSurface;
        charge.gameObject.SetActive(pending || visible);
        if (pending || visible)
        {
            chargeSize = Mathf.MoveTowards(chargeSize, pending ? .19f : .10f, Time.deltaTime);
            charge.position = HandPosition; charge.localScale = Vector3.one * chargeSize;
            glow.intensity = pending ? 1.4f : 2.5f;
        }
        if (!visible) return;
        Vector3 from = HandPosition, axis = (impact-from).normalized;
        var side = Vector3.Cross(axis, Vector3.up).normalized; if (side.sqrMagnitude < .1f) side = Vector3.right;
        var up = Vector3.Cross(side, axis).normalized;
        float fade = Mathf.Clamp01(remaining / Mathf.Max(.01f,beamDuration));
        core.widthMultiplier = .07f * fade; halo.widthMultiplier = .20f * fade; ribbon.widthMultiplier = .035f * fade; ring.widthMultiplier = .04f * fade;
        core.SetPosition(0, from); core.SetPosition(1, impact); halo.SetPosition(0, from); halo.SetPosition(1, impact);
        for (int i=0;i<28;i++) { float t=i/27f, a=t*25-Time.time*22; ribbon.SetPosition(i,Vector3.Lerp(from,impact,t)+(side*Mathf.Cos(a)+up*Mathf.Sin(a))*.12f*Mathf.Sin(t*Mathf.PI)); }
        for (int i=0;i<40;i++) { float a=i*Mathf.PI*2/40; ring.SetPosition(i,impact-axis*.03f+(side*Mathf.Cos(a)+up*Mathf.Sin(a))*Mathf.Lerp(LastImpactPurified?.85f:.55f,.12f,fade)); }
    }
    void OnDisable()
    {
        pending = false; remaining = 0; sparkRemaining=0;
        foreach(var spark in sparks)if(spark)spark.enabled=false;
        if (controls != null) { controls.Player.Attack.performed -= OnAttack; controls.Player.Disable(); }
        if (motion) motion.onAttackRelease.RemoveListener(Release);
        if(core)core.enabled=false;if(halo)halo.enabled=false;if(ribbon)ribbon.enabled=false;if(ring)ring.enabled=false;
        if(charge)charge.gameObject.SetActive(false);
    }
    void OnDestroy() { controls?.Dispose(); if(runtimeMaterial)Destroy(runtimeMaterial); if(impactMaterial)Destroy(impactMaterial); }
}
