using UnityEngine;
using UnityEngine.AI;
using ExtincionInversa.Enemies;

// Shows the existing attack cone during wind-up; never changes the damage or the camera.
[DisallowMultipleComponent]
public sealed class EnemyAttackCue : MonoBehaviour
{
    EnemyAI ai;
    NavMeshAgent agent;
    LineRenderer outline;
    Material material;
    Camera view;
    bool previous;
    const int Segments=24;
    void Awake(){ai=GetComponent<EnemyAI>();agent=GetComponent<NavMeshAgent>();}
    void Build()
    {
        if(outline)return;
        var shader=Shader.Find("Universal Render Pipeline/Unlit");
        if(!shader)return;
        material=new Material(shader);material.name="AvisoAtaque_Runtime";
        var g=new GameObject("Aviso_Ataque_Suelo");g.transform.SetParent(transform,false);
        outline=g.AddComponent<LineRenderer>();outline.sharedMaterial=material;
        outline.useWorldSpace=true;outline.loop=false;outline.positionCount=Segments+3;
        outline.numCornerVertices=3;outline.numCapVertices=3;
        outline.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;outline.receiveShadows=false;
        outline.alignment=LineAlignment.View;outline.enabled=false;
    }
    Vector3 Ground(Vector3 p)
    {
        if(NavMesh.SamplePosition(p,out NavMeshHit h,.7f,agent?agent.areaMask:NavMesh.AllAreas))p.y=h.position.y;
        p.y+=.065f;return p;
    }
    void Place()
    {
        Vector3 origin=transform.position-Vector3.up*(agent?agent.baseOffset:1f);
        outline.SetPosition(0,Ground(origin));
        for(int i=0;i<=Segments;i++){
            float angle=Mathf.Lerp(-ai.StrikeConeDegrees*.5f,ai.StrikeConeDegrees*.5f,i/(float)Segments);
            Vector3 direction=Quaternion.AngleAxis(angle,Vector3.up)*transform.forward;
            outline.SetPosition(i+1,Ground(origin+direction*ai.StrikeRange));
        }
        outline.SetPosition(Segments+2,Ground(origin));
    }
    void LateUpdate()
    {
        bool active=ai&&ai.IsPreparingStrike;
        if(active&&!previous){Build();if(outline)Place();}
        previous=active;
        if(!outline)return;
        if(!view)view=Camera.main;
        outline.enabled=active&&Time.timeScale>0&&view&&(view.transform.position-transform.position).sqrMagnitude<900;
        if(!outline.enabled)return;
        float progress=ai.StrikeWindupProgress;
        material.SetColor("_BaseColor",Color.Lerp(new Color(1,.72f,.16f),new Color(1,.25f,.055f),progress));
        outline.widthMultiplier=Mathf.Lerp(.035f,.085f,progress);
    }
    void OnDisable(){previous=false;if(outline)outline.enabled=false;}
    void OnDestroy(){if(outline)Destroy(outline.gameObject);if(material)Destroy(material);}
}
