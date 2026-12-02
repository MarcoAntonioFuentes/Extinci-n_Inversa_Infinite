using UnityEngine;

// Align the visual body to its lowest foot during grounded locomotion.
// The controller, collisions and airborne trajectory remain untouched.
[DisallowMultipleComponent, DefaultExecutionOrder(300)]
public sealed class FootContactBody : MonoBehaviour
{
    public Transform source;
    Renderer[] feet;
    readonly RaycastHit[] hits = new RaycastHit[20];
    CharacterController controller;
    ExtincionInversa.Enemies.EnemyHealth health;
    Vector3 rest;
    void OnEnable()
    {
        if(!source)source=transform.parent;
        controller=source?source.GetComponent<CharacterController>():null;
        health=source?source.GetComponent<ExtincionInversa.Enemies.EnemyHealth>():null;
        rest=transform.localPosition;
        var list=new System.Collections.Generic.List<Renderer>();
        foreach(var r in GetComponentsInChildren<Renderer>(true))if(r.name.Contains("Foot"))list.Add(r);
        feet=list.ToArray();
    }
    void LateUpdate()
    {
        if(health&&health.IsPurified){enabled=false;return;}
        if(Time.deltaTime<=0||!source||feet.Length==0||(controller&&!controller.isGrounded))return;
        float bottom=float.PositiveInfinity;
        foreach(var f in feet)if(f&&f.enabled)bottom=Mathf.Min(bottom,f.bounds.min.y);
        int count=Physics.RaycastNonAlloc(source.position+Vector3.up,Vector3.down,hits,5,~0,QueryTriggerInteraction.Ignore);
        float closest=float.PositiveInfinity,ground=0;bool found=false;
        for(int i=0;i<count;i++){
            var h=hits[i];
            if(h.normal.y<.55f||h.collider.transform.IsChildOf(source)||h.collider.GetComponentInParent<UnityEngine.AI.NavMeshAgent>()||h.collider.GetComponentInParent<CharacterController>())continue;
            if(h.distance<closest){closest=h.distance;ground=h.point.y;found=true;}
        }
        if(found&&!float.IsInfinity(bottom))transform.position+=Vector3.up*Mathf.Clamp(ground+.015f-bottom,-.22f,.12f);
    }
    void OnDisable(){transform.localPosition=rest;}
}
