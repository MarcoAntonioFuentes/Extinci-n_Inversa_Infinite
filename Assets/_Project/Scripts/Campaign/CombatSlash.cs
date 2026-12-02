using UnityEngine;
using TMPro;
namespace ExtincionInversa.Campaign
{
    public sealed class CombatSlash:MonoBehaviour
    {
        Mesh mesh;float until;Vector3 initial;
        public static void Create(Vector3 position,Quaternion rotation,float radius,Color color,bool heavy)
        {
            var o=new GameObject("Estela del golpe");o.transform.SetPositionAndRotation(position,rotation);var slash=o.AddComponent<CombatSlash>();slash.until=Time.time+.23f;slash.initial=Vector3.one;
            const int count=24;var vertices=new Vector3[(count+1)*2];var uv=new Vector2[vertices.Length];var indices=new int[count*12];
            for(int i=0;i<=count;i++){float a=Mathf.Lerp(-80,80,i/(float)count)*Mathf.Deg2Rad;for(int side=0;side<2;side++){float r=radius-(side==0?.12f:.4f);vertices[i*2+side]=new Vector3(Mathf.Sin(a)*r,heavy?Mathf.Sin(a)*.25f:0,Mathf.Cos(a)*r);uv[i*2+side]=new Vector2(i/(float)count,side);}}
            for(int i=0;i<count;i++){int v=i*2,n=i*12;int[] face={v,v+2,v+1,v+1,v+2,v+3,v+1,v+2,v,v+3,v+2,v+1};for(int j=0;j<12;j++)indices[n+j]=face[j];}
            slash.mesh=new Mesh();slash.mesh.vertices=vertices;slash.mesh.uv=uv;slash.mesh.triangles=indices;slash.mesh.RecalculateNormals();o.AddComponent<MeshFilter>().sharedMesh=slash.mesh;o.AddComponent<MeshRenderer>().sharedMaterial=BattleArt.Material(color,0,.5f,true);
        }
        void Update(){if(Time.timeScale<=0)return;if(Time.time>until){Destroy(gameObject);return;}transform.localScale=initial*(1+(1-(until-Time.time)/.23f)*.18f);}
        void OnDestroy(){if(mesh)Destroy(mesh);}
    }
    public sealed class CombatNumbers:MonoBehaviour
    {
        static int active;float expires;TextMeshPro text;
        public static void Show(Vector3 point,string value,Color color)
        {
            if(active>20)return;var o=new GameObject("Impacto "+value);o.transform.position=point+Vector3.right*Random.Range(-.25f,.25f);
            var n=o.AddComponent<CombatNumbers>();n.expires=Time.time+.8f;n.text=o.AddComponent<TextMeshPro>();var hud=Object.FindFirstObjectByType<GuardianJourneyHUD>();if(hud&&hud.objectiveHint)n.text.font=hud.objectiveHint.font;
            n.text.text=value;n.text.fontSize=5;n.text.alignment=TextAlignmentOptions.Center;n.text.color=color;n.text.outlineWidth=.16f;n.text.outlineColor=Color.black;o.transform.localScale=Vector3.one*.17f;active++;
        }
        void Update(){if(Time.timeScale<=0)return;transform.position+=Vector3.up*Time.deltaTime*.7f;if(Camera.main)transform.rotation=Camera.main.transform.rotation;if(Time.time>expires)Destroy(gameObject);}
        void OnDestroy(){active=Mathf.Max(0,active-1);}
    }
}
