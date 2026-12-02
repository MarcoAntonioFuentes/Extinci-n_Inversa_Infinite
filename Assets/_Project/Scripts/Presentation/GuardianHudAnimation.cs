using UnityEngine;
using UnityEngine.UI;

// Reads the existing HUD values, so gameplay remains the source of truth.
public sealed class GuardianHudAnimation : MonoBehaviour
{
    public Image heart, leaf, leafGlow, healthFill, restorationFill;
    Vector3 heartScale;
    float phase, growth, shimmer;
    bool initialized;
    UnityEngine.UI.Image damageTrail;
    float previousHealth=1f, trailAmount=1f, trailHold, impactGlow;
    void InitializeDamageTrail()
    {
        if(!healthFill)return;
        if(!damageTrail)
        {
            var go=new GameObject("Vida_Perdida_Rastro",typeof(RectTransform),typeof(UnityEngine.UI.Image));
            var rect=(RectTransform)go.transform;var source=healthFill.rectTransform;
            rect.SetParent(source.parent,false);rect.anchorMin=source.anchorMin;rect.anchorMax=source.anchorMax;
            rect.pivot=source.pivot;rect.sizeDelta=source.sizeDelta;rect.anchoredPosition=source.anchoredPosition;
            rect.localRotation=source.localRotation;rect.localScale=source.localScale;
            rect.SetSiblingIndex(source.GetSiblingIndex());
            damageTrail=go.GetComponent<UnityEngine.UI.Image>();damageTrail.sprite=healthFill.sprite;
            damageTrail.type=healthFill.type;damageTrail.fillMethod=healthFill.fillMethod;
            damageTrail.fillOrigin=healthFill.fillOrigin;damageTrail.fillClockwise=healthFill.fillClockwise;
            damageTrail.color=new Color(1f,.63f,.34f,.9f);damageTrail.raycastTarget=false;
        }
        previousHealth=trailAmount=Mathf.Clamp01(healthFill.fillAmount);
        damageTrail.fillAmount=trailAmount;trailHold=impactGlow=0;
    }
    void UpdateDamageTrail(float health,float dt)
    {
        if(health<previousHealth-.0001f){trailHold=.24f;impactGlow=.35f;}
        else if(health>previousHealth+.0001f)trailAmount=health;
        previousHealth=health;
        trailHold=Mathf.Max(0f,trailHold-dt);impactGlow=Mathf.Max(0f,impactGlow-dt);
        if(trailHold<=0f)trailAmount=Mathf.MoveTowards(trailAmount,health,dt*.6f);
        trailAmount=Mathf.Max(health,trailAmount);
        if(damageTrail)damageTrail.fillAmount=trailAmount;
    }
    void OnEnable()
    {
        InitializeDamageTrail();
        if (!heart) return;
        heartScale = heart.rectTransform.localScale;
        phase = shimmer = 0;
        growth = restorationFill ? Mathf.Clamp01(restorationFill.fillAmount) : 0;
        initialized = true;
        PaintLeaf();
    }
    void LateUpdate()
    {
        float dt = Time.deltaTime;
        float health = healthFill ? Mathf.Clamp01(healthFill.fillAmount) : 1;
        UpdateDamageTrail(health,dt);
        phase = Mathf.Repeat(phase + dt * Mathf.Lerp(1.85f, 1.05f, health), 1);
        float beat = Mathf.Exp(-Mathf.Pow((phase - .13f) / .055f, 2))
                   + .55f * Mathf.Exp(-Mathf.Pow((phase - .32f) / .075f, 2));
        if (heart && initialized)
        {
            float strength = health > 0 ? Mathf.Lerp(.13f, .065f, health) : 0;
            heart.rectTransform.localScale = heartScale * (1 + beat * strength);
            var baseColor=Color.Lerp(new Color(.89f,.16f,.24f),new Color(1,.39f,.43f),beat*.7f);
            heart.color=Color.Lerp(baseColor,new Color(1f,.76f,.61f),Mathf.Clamp01(impactGlow/.35f)*.75f);
        }
        float target = restorationFill ? Mathf.Clamp01(restorationFill.fillAmount) : 0;
        growth = Mathf.MoveTowards(growth, target, dt * .65f);
        shimmer += dt;
        PaintLeaf();
    }
    void PaintLeaf()
    {
        if (leaf) leaf.color = Color.Lerp(new Color(.46f,.48f,.47f), new Color(.42f,1,.55f), growth);
        if (leafGlow)
        {
            leafGlow.color = new Color(.25f,1,.45f, growth * (.22f + .06f * Mathf.Sin(shimmer * 1.8f)));
            leafGlow.rectTransform.localScale = Vector3.one * (1 + growth * .07f * Mathf.Sin(shimmer * 1.8f));
        }
    }
    void OnDestroy() { if(damageTrail)Destroy(damageTrail.gameObject); }
    void OnDisable()
    {
        if (heart && initialized) heart.rectTransform.localScale = heartScale;
        if(damageTrail && healthFill)damageTrail.fillAmount=healthFill.fillAmount;
        initialized = false;
    }
}
