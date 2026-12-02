using UnityEngine;
using TMPro;
using ExtincionInversa.Animals;

[DisallowMultipleComponent]
public sealed class RescueCelebrationHUD : MonoBehaviour
{
    AnimalRescue rescue;
    struct Notice { public string title, detail; }
    readonly System.Collections.Generic.Queue<Notice> pending=new System.Collections.Generic.Queue<Notice>();
    RectTransform panel;
    CanvasGroup group;
    TextMeshProUGUI title, detail;
    float remaining;
    void Start()
    {
        var owner=GetComponent<GuardianJourneyHUD>();if(!owner||!owner.objectiveHint){enabled=false;return;}
        var g=new GameObject("Rescate_Celebracion",typeof(RectTransform),typeof(UnityEngine.UI.Image),typeof(CanvasGroup));g.transform.SetParent(transform,false);
        panel=(RectTransform)g.transform;panel.anchorMin=panel.anchorMax=new Vector2(.5f,0);panel.pivot=new Vector2(.5f,0);panel.sizeDelta=new Vector2(470,82);panel.anchoredPosition=new Vector2(0,140);
        var bg=g.GetComponent<UnityEngine.UI.Image>();bg.color=new Color(.018f,.055f,.035f,.92f);bg.raycastTarget=false;
        group=g.GetComponent<CanvasGroup>();group.alpha=0;group.blocksRaycasts=false;group.interactable=false;
        title=Label("Nombre",26,new Vector2(0,-10),owner.objectiveHint.font,new Color(.64f,1,.74f));
        detail=Label("Detalle",16,new Vector2(0,-44),owner.objectiveHint.font,new Color(.91f,.94f,.8f));
        rescue=AnimalRescue.Instance;if(rescue)rescue.OnRescueReward+=Freed;
    }
    TextMeshProUGUI Label(string name,float size,Vector2 position,TMP_FontAsset font,Color color)
    {
        var g=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI));g.transform.SetParent(panel,false);var r=(RectTransform)g.transform;r.anchorMin=r.anchorMax=new Vector2(.5f,1);r.pivot=new Vector2(.5f,1);r.sizeDelta=new Vector2(444,30);r.anchoredPosition=position;
        var text=g.GetComponent<TextMeshProUGUI>();text.font=font;text.fontSize=size;text.color=color;text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;text.overflowMode=TextOverflowModes.Ellipsis;return text;
    }
    void Freed(TrappedAnimal animal, float healed)
    {
        string n=animal.name.ToLowerInvariant();string species=n.Contains("oso")?"OSO":n.Contains("lince")?"LINCE":n.Contains("zorro")?"ZORRO":n.Contains("jabali")?"JABALÍ":animal.GetComponentInChildren<FaunaRescateVisual>()?.saltosDeConejo==true?"CONEJO":"CIERVO";
        pending.Enqueue(new Notice { title=species+" LIBERADO", detail=healed>0 ? $"Gratitud del bosque · +{healed:0.#} de vida" : "La vida vuelve al bosque." });
    }
    void Update()
    {
        if(!group)return;
        if(Time.timeScale<=0){group.alpha=0;return;}
        if(remaining<=0&&pending.Count>0){var notice=pending.Dequeue();title.text=notice.title;detail.text=notice.detail;remaining=3f;}
        if(remaining<=0){group.alpha=0;return;}
        remaining=Mathf.Max(0,remaining-Time.deltaTime);
        float fadeIn=Mathf.Clamp01((3-remaining)/.2f),fadeOut=Mathf.Clamp01(remaining/.4f);
        group.alpha=Mathf.Min(fadeIn,fadeOut);panel.anchoredPosition=new Vector2(0,140+(1-fadeIn)*12);
    }
    void OnDisable(){if(group)group.alpha=0;}
    void OnDestroy(){if(rescue)rescue.OnRescueReward-=Freed;if(panel)Destroy(panel.gameObject);}
}
