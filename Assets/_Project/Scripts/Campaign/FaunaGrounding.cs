using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
namespace ExtincionInversa.Campaign
{
    [DefaultExecutionOrder(600),DisallowMultipleComponent]
    public sealed class FaunaGrounding:MonoBehaviour
    {
        public Transform VisualRoot {get;private set;}
        Transform model;NavMeshAgent agent;readonly List<MeshFilter> feet=new List<MeshFilter>();
        void Awake(){
            var fauna=GetComponentInChildren<FaunaRescateVisual>();agent=GetComponent<NavMeshAgent>();if(!fauna||!agent){enabled=false;return;}foreach(var legacy in GetComponentsInChildren<CharacterMotionPresence>())legacy.enabled=false;
            model=FindVisualRoot(transform);VisualRoot=model;
            foreach(var mesh in model.GetComponentsInChildren<MeshFilter>()){
                bool foot=false;for(var owner=mesh.transform;owner&&owner!=model;owner=owner.parent)if(owner.name.EndsWith("Paw")){foot=true;break;}
                if(foot&&mesh.sharedMesh)feet.Add(mesh);
            }
            if(feet.Count==0)foreach(var mesh in model.GetComponentsInChildren<MeshFilter>())if(mesh.sharedMesh)feet.Add(mesh);Snap();
        }
        public static Transform FindVisualRoot(Transform animal){
            foreach(var mesh in animal.GetComponentsInChildren<MeshFilter>())if(mesh.name=="Cuerpo"&&mesh.GetComponent<Renderer>()&&mesh.GetComponent<Renderer>().enabled)return mesh.transform.parent;
            var fauna=animal.GetComponentInChildren<FaunaRescateVisual>();return fauna?fauna.transform:animal;
        }
        static readonly Dictionary<Mesh,Bounds> vertexBounds=new Dictionary<Mesh,Bounds>();
        public static Bounds TrueBounds(Mesh mesh){if(vertexBounds.TryGetValue(mesh,out var cached))return cached;var b=mesh.bounds;if(mesh.isReadable){var vertices=mesh.vertices;if(vertices.Length>0){b=new Bounds(vertices[0],Vector3.zero);foreach(var vertex in vertices)b.Encapsulate(vertex);}}vertexBounds[mesh]=b;return b;}
        public static float MeshBottom(MeshFilter mesh){
            var bounds=TrueBounds(mesh.sharedMesh);var min=bounds.min;var max=bounds.max;float result=float.PositiveInfinity;
            for(int i=0;i<8;i++){Vector3 p=new Vector3((i&1)==0?min.x:max.x,(i&2)==0?min.y:max.y,(i&4)==0?min.z:max.z);result=Mathf.Min(result,mesh.transform.TransformPoint(p).y);}return result;
        }
        public void Snap(){
            if(!model||!agent||feet.Count==0)return;var filter=new NavMeshQueryFilter{agentTypeID=agent.agentTypeID,areaMask=agent.areaMask};
            if(!NavMesh.SamplePosition(transform.position,out var ground,4,filter))return;
            float lowest=float.PositiveInfinity;foreach(var mesh in feet)if(mesh&&mesh.sharedMesh)lowest=Mathf.Min(lowest,MeshBottom(mesh));
            if(float.IsInfinity(lowest))return;model.position+=Vector3.up*(ground.position.y+.025f-lowest);
        }
        void LateUpdate(){if(Time.timeScale<=0)return;Snap();}
    }
}