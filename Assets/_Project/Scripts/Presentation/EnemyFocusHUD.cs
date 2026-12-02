using UnityEngine;
using TMPro;
using ExtincionInversa.Enemies;

// Read-only combat presentation. Does not select targets for weapons or change damage.
[DisallowMultipleComponent]
public sealed class EnemyFocusHUD : MonoBehaviour
{
    public EnemyHealth Target => target;
    public float DisplayedFraction => shown;
    EnemyHealth[] enemies;
    EnemyHealth target;
    Camera view;
    GuardianJourneyHUD owner;
    CanvasGroup group;
    RectTransform panel, fill, trail;
    TextMeshProUGUI title, status;
    UnityEngine.UI.Image stateAccent;
    readonly RaycastHit[] hits = new RaycastHit[32];
    float refreshAt, shown=1, delayed=1, holdUntil;

    void Start()
    {
        owner=GetComponent<GuardianJourneyHUD>();
        if(!owner||!owner.objectiveHint||!GetComponentInParent<Canvas>()){enabled=false;return;}
        enemies=Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None);
        panel=Box(transform,"Enemigo_Enfoque",new Vector2(390,86),new Color(.018f,.04f,.033f,.94f));
        panel.anchorMin=panel.anchorMax=new Vector2(.5f,1);panel.pivot=new Vector2(.5f,1);panel.anchoredPosition=new Vector2(0,-22);
        group=panel.gameObject.AddComponent<CanvasGroup>();group.alpha=0;group.blocksRaycasts=false;group.interactable=false;
        var accent=Box(panel,"Estado_Lateral",new Vector2(3,62),new Color(.34f,.85f,.64f));
        accent.anchorMin=accent.anchorMax=new Vector2(0,.5f);accent.anchoredPosition=new Vector2(4,0);
        stateAccent=accent.GetComponent<UnityEngine.UI.Image>();
        title=Text("Nombre",new Vector2(364,26),new Vector2(0,-7),22,new Color(.95f,.9f,.72f));
        status=Text("Contaminacion",new Vector2(364,22),new Vector2(0,-37),15,new Color(.72f,.84f,.77f));
        var track=Box(panel,"Pista",new Vector2(352,7),new Color(.09f,.14f,.12f));track.anchoredPosition=new Vector2(0,-71);track.anchorMin=track.anchorMax=new Vector2(.5f,1);
        trail=Bar(track,"Rastro",new Color(.96f,.72f,.32f));fill=Bar(track,"Restante",new Color(.34f,.85f,.64f));
    }
    RectTransform Box(Transform parent,string n,Vector2 size,Color color)
    {
        var g=new GameObject(n,typeof(RectTransform),typeof(UnityEngine.UI.Image));g.transform.SetParent(parent,false);
        var r=(RectTransform)g.transform;r.sizeDelta=size;var image=g.GetComponent<UnityEngine.UI.Image>();image.color=color;image.raycastTarget=false;return r;
    }
    RectTransform Bar(Transform parent,string n,Color color)
    {
        var r=Box(parent,n,Vector2.zero,color);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;return r;
    }
    TextMeshProUGUI Text(string n,Vector2 size,Vector2 pos,float fontSize,Color color)
    {
        var g=new GameObject(n,typeof(RectTransform),typeof(TextMeshProUGUI));g.transform.SetParent(panel,false);
        var r=(RectTransform)g.transform;r.anchorMin=r.anchorMax=new Vector2(.5f,1);r.pivot=new Vector2(.5f,1);r.sizeDelta=size;r.anchoredPosition=pos;
        var t=g.GetComponent<TextMeshProUGUI>();t.font=owner.objectiveHint.font;t.fontSize=fontSize;t.alignment=TextAlignmentOptions.Center;t.color=color;t.raycastTarget=false;t.overflowMode=TextOverflowModes.Ellipsis;return t;
    }
    bool Visible(EnemyHealth enemy)
    {
        var c=enemy.GetComponent<Collider>();Vector3 point=c?c.bounds.center:enemy.transform.position;
        Vector3 delta=point-view.transform.position;float distance=delta.magnitude;
        int count=Physics.RaycastNonAlloc(view.transform.position,delta.normalized,hits,distance,~0,QueryTriggerInteraction.Ignore);
        if(count==hits.Length)return false;
        for(int i=0;i<count;i++){
            var t=hits[i].transform;
            if(t.IsChildOf(enemy.transform))continue;
            if(owner.health&&t.IsChildOf(owner.health.transform))continue;
            return false;
        }
        return true;
    }
    void SelectTarget()
    {
        if(!view)view=Camera.main;
        EnemyHealth best=null;float bestScore=float.MaxValue;
        if(view)foreach(var enemy in enemies){
            if(!enemy||!enemy.isActiveAndEnabled||enemy.IsPurified)continue;
            var bodyCollider=enemy.GetComponent<Collider>();
            Vector3 screen=view.WorldToViewportPoint(bodyCollider?bodyCollider.bounds.center:enemy.transform.position+Vector3.up*.35f);
            float offset=new Vector2(screen.x-.5f,screen.y-.5f).sqrMagnitude;
            if(screen.z<=0||screen.z>24||offset>.10f)continue;
            float score=offset+screen.z*.0007f;
            if(score>=bestScore||!Visible(enemy))continue;
            best=enemy;bestScore=score;
        }
        if(target==best)return;
        target=best;
        if(!target)return;
        shown=delayed=Mathf.Clamp01(target.CurrentContamination/Mathf.Max(1,target.MaxContamination));
        holdUntil=0;
        title.text=DisplayName(target);
    }
    static string DisplayName(EnemyHealth enemy)
    {
        var regional=enemy.GetComponent<ExtincionInversa.Campaign.RegionalEnemy>();
        if(regional)return regional.DisplayName;
        string n=enemy.name;
        if(n.StartsWith("Coloso"))return "ÉLITE · COLOSO DE RAÍCES";
        if(n.StartsWith("Centinela"))return "CENTINELA DE OBSIDIANA";
        if(n.StartsWith("Acechador"))return "ACECHADOR CARMESÍ";
        if(enemy.GetComponent<ExcavatorEnemy>())return "MAQUINARIA CONTAMINANTE";
        var body=enemy.GetComponentInChildren<CharacterMotionPresence>();
        return body&&body.kind==CharacterMotionPresence.Kind.Heavy?"QUEBRANTADOR":"RASTREADOR";
    }
    void LateUpdate()
    {
        if(!group)return;
        bool blocked=Time.timeScale<=0||(owner.health&&owner.health.IsDead);
        if(blocked){group.alpha=0;return;}
        if(Time.time>=refreshAt){refreshAt=Time.time+.12f;SelectTarget();}
        bool valid=target&&!target.IsPurified;
        group.alpha=Mathf.MoveTowards(group.alpha,valid?1:0,Time.deltaTime*8);
        if(!valid)return;
        float fraction=Mathf.Clamp01(target.CurrentContamination/Mathf.Max(1,target.MaxContamination));
        if(fraction<shown-.001f)holdUntil=Time.time+.22f;
        shown=fraction;
        if(delayed<shown)delayed=shown;
        if(Time.time>holdUntil)delayed=Mathf.MoveTowards(delayed,shown,Time.deltaTime*.7f);
        fill.anchorMax=new Vector2(shown,1);trail.anchorMax=new Vector2(delayed,1);
        var enemyAI=target.GetComponent<EnemyAI>();
        bool preparing=enemyAI&&enemyAI.IsPreparingStrike;
        bool trapped=enemyAI&&enemyAI.IsBlocked;
        var machine=target.GetComponent<ExcavatorEnemy>();
        bool protectedMachine=machine&&machine.isActiveAndEnabled&&!trapped;
        Color color=new Color(.72f,.84f,.77f);
        string caption="CONTAMINACIÓN  "+Mathf.CeilToInt(fraction*100)+"%";
        if(trapped){color=new Color(.55f,1f,.72f);caption="ATRAPADO · ATACA AHORA";}
        else if(preparing){color=new Color(1,.74f,.32f);caption="APÁRTATE · ATAQUE EN PREPARACIÓN";}
        else if(protectedMachine){color=new Color(.72f,.83f,1f);caption="PROTEGIDO · USA ESPINAS";}
        status.color=color;
        if(stateAccent)stateAccent.color=color;
        if(status.text!=caption)status.text=caption;
    }
    void OnDisable(){if(group)group.alpha=0;target=null;}
    void OnDestroy(){if(panel)Destroy(panel.gameObject);}
}


