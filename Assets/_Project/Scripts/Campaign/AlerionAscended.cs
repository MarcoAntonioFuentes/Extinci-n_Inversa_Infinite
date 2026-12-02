using System.Collections.Generic;
using UnityEngine;

namespace ExtincionInversa.Campaign
{
    // Authored over the existing joints: original character, health and animation remain intact.
    [DefaultExecutionOrder(450),DisallowMultipleComponent]
    public sealed class AlerionAscended : MonoBehaviour
    {
        public bool IsBuilt {get;private set;}
        public int ArmorPieces {get;private set;}
        public float MantleMotion {get;private set;}
        AlerionMotion motion;
        Transform mantle;
        Mesh cloth;
        Vector3[] clothRest,clothVertices;
        readonly List<Mesh> owned=new List<Mesh>();
        Vector3 previous;
        float speed,turn;Vector3 previousForward;
        public static void Ensure(Transform visual)
        {
            var avatar=visual.GetComponent<AlerionAscended>();
            if(!avatar)avatar=visual.gameObject.AddComponent<AlerionAscended>();
            if(!avatar.IsBuilt)avatar.Build();
        }
        Transform Joint(string name) {
            foreach(var t in GetComponentsInChildren<Transform>(true))if(t.name==name)return t;
            return null;
        }
        Transform Shape(Transform parent,string name,Vector3 position,Vector3 scale,Material material)
        {
            var t=BattleArt.Part(parent,name,PrimitiveType.Sphere,position,scale,material);ArmorPieces++;return t;
        }
        Mesh Surface(string name,Vector3[] vertices,int[] triangles)
        {
            var mesh=new Mesh{name=name};mesh.vertices=vertices;mesh.triangles=triangles;
            var uv=new Vector2[vertices.Length];for(int i=0;i<vertices.Length;i++)uv[i]=new Vector2(vertices[i].x*2,vertices[i].y*2);
            mesh.uv=uv;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();owned.Add(mesh);return mesh;
        }
        Transform MeshPart(Transform parent,string name,Mesh mesh,Material material)
        {
            var t=BattleArt.Group(parent,name);t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;ArmorPieces++;return t;
        }
        Mesh Shell(float[] levels,float[] widths,float[] depths)
        {
            const int sides=24;var v=new Vector3[levels.Length*(sides+1)];
            var triangles=new List<int>();
            for(int y=0;y<levels.Length;y++)for(int x=0;x<=sides;x++) {
                float a=x/(float)sides*Mathf.PI*2;
                v[y*(sides+1)+x]=new Vector3(Mathf.Sin(a)*widths[y],levels[y],Mathf.Cos(a)*depths[y]);
                if(y==levels.Length-1||x==sides)continue;
                int n=y*(sides+1)+x;
                triangles.AddRange(new[]{n,n+1,n+sides+1,n+1,n+sides+2,n+sides+1});
            }
            return Surface("Coraza tallada",v,triangles.ToArray());
        }
        Transform Plate(Transform parent,string name,Vector3 center,Vector2 size,Material material)
        {
            var profile=new[]{new Vector2(-.9f,-.45f),new Vector2(-.8f,.65f),new Vector2(.5f,.85f),new Vector2(1,.15f),new Vector2(.7f,-.7f),new Vector2(-.5f,-.85f)};
            var vertices=new Vector3[profile.Length+1];vertices[0]=center+Vector3.forward*.045f;
            var triangles=new List<int>();
            for(int i=0;i<profile.Length;i++) {
                vertices[i+1]=center+new Vector3(profile[i].x*size.x,profile[i].y*size.y,0);
                triangles.AddRange(new[]{0,(i+1)%profile.Length+1,i+1});
            }
            return MeshPart(parent,name,Surface(name,vertices,triangles.ToArray()),material);
        }
        Transform ArmorBlock(Transform parent,string name,Vector3 position,Vector3 scale,Material material)
        {
            var t=MeshPart(parent,name,BattleArt.SculptedStone,material);t.localPosition=position;t.localScale=scale;return t;
        }
        void SmoothBody(MeshFilter filter,float width)
        {
            var mesh=Instantiate(filter.sharedMesh);mesh.name=filter.name+" · Escultura";
            owned.Add(mesh);var v=mesh.vertices;
            for(int i=0;i<v.Length;i++)v[i]=new Vector3(v[i].x*width,v[i].y,v[i].z*1.07f);
            mesh.vertices=v;mesh.RecalculateNormals();
            // The old mesh used independent triangle vertices. Average coincident normals.
            var accumulated=new Dictionary<Vector3Int,Vector3>();var normals=mesh.normals;
            for(int i=0;i<v.Length;i++) {
                var k=Vector3Int.RoundToInt(v[i]*10000);
                accumulated.TryGetValue(k,out var n);accumulated[k]=n+normals[i];
            }
            for(int i=0;i<v.Length;i++)normals[i]=accumulated[Vector3Int.RoundToInt(v[i]*10000)].normalized;
            mesh.normals=normals;
            if(mesh.uv.Length!=v.Length){var uv=new Vector2[v.Length];for(int i=0;i<v.Length;i++)uv[i]=new Vector2(v[i].x*2,v[i].y*2);mesh.uv=uv;}
            mesh.RecalculateTangents();mesh.RecalculateBounds();filter.sharedMesh=mesh;
        }
        void Build()
        {
            if(IsBuilt)return;IsBuilt=true;motion=GetComponent<AlerionMotion>();
            var all=GetComponentsInChildren<Transform>(true);
            foreach(var t in all) {
                string n=t.name;
                if(n=="Head"||n.StartsWith("MaskCheek")||n.StartsWith("Brow")||n.StartsWith("Forehead")||n.StartsWith("Eye")||n.StartsWith("Crown")||n.StartsWith("MantleLeaf")||n.StartsWith("ShoulderThorn")||
                   n.StartsWith("Manto_del_Renacer")||n=="Corona_Hombrera"||n=="BackMoss"||
                   n=="Emblema_espalda"||n=="Runa_espalda"||n=="Resplandor_del_Emblema") {
                    var r=t.GetComponent<Renderer>();if(r)r.enabled=false;
                }
                var f=t.GetComponent<MeshFilter>();
                if(f&&f.sharedMesh&&(n=="Torso"||n=="LArm"||n=="RArm"||n=="LLeg"||n=="RLeg"||n=="LShin"||n=="RShin"||n=="Head"))
                    SmoothBody(f,n=="Torso"?1.16f:n.EndsWith("Arm")?1.1f:1.04f);
            }
            var bronze=BattleArt.Material(new Color(.43f,.27f,.1f),.78f,.42f);
            var edge=BattleArt.Material(new Color(.72f,.51f,.22f),.7f,.55f);
            var iron=BattleArt.Material(new Color(.055f,.095f,.085f),.72f,.43f);
            var leather=BattleArt.Material(new Color(.19f,.045f,.033f),.05f,.23f);
            leather.SetFloat("_Cull",0);
            var soul=BattleArt.Material(new Color(.15f,.7f,.48f),.25f,.5f,true);
            var chest=BattleArt.Group(transform,"Coraza del Primer Guardian");
            MeshPart(chest,"Peto de bronce envejecido",Shell(
                new[]{1.02f,1.13f,1.32f,1.52f,1.61f},
                new[]{.25f,.29f,.4f,.43f,.3f},new[]{.2f,.235f,.265f,.22f,.13f}),iron);
            for(int side=-1;side<=1;side+=2) {
                var plate=Plate(chest,"Pectoral de bronce cincelado",new Vector3(side*.205f,1.435f,.255f),new Vector2(.195f,.135f),bronze);
                BattleArt.Limb(chest,"Arista de peto",new Vector3(side*.03f,1.5f,.285f),new Vector3(side*.36f,1.4f,.25f),.018f,edge);
                BattleArt.Limb(chest,"Correa dorsal",new Vector3(side*.33f,1.55f,-.17f),new Vector3(-side*.23f,1.07f,-.22f),.035f,leather);
            }
            Shape(chest,"Semilla del juramento",new Vector3(0,1.33f,.29f),new Vector3(.095f,.16f,.055f),soul);
            for(int i=0;i<3;i++) {
                Shape(chest,"Lamina abdominal",new Vector3(0,1.22f-i*.075f,.2f),new Vector3(.43f-i*.035f,.09f,.11f),bronze);
                Shape(chest,"Vertebra dorsal",new Vector3(0,1.47f-i*.145f,-.235f),new Vector3(.12f,.13f,.08f),edge);
            }
            var waist=BattleArt.Group(transform,"Cinturon del juramento");
            MeshPart(waist,"Cinturon de cuero",Shell(new[]{.91f,1.04f},new[]{.31f,.29f},new[]{.22f,.22f}),leather);
            Shape(waist,"Hebilla de raiz",new Vector3(0,.985f,.24f),new Vector3(.18f,.12f,.065f),edge);
            for(int side=-1;side<=1;side+=2) {
                var arm=Joint(side<0?"LArm":"RArm");var shin=Joint(side<0?"LShin":"RShin");
                if(arm) {
                    int layers=side<0?3:2;
                    for(int i=0;i<layers;i++) {
                        var p=ArmorBlock(arm,side<0?"Hombrera de corteza forjada":"Protector de hombro",
                            new Vector3(side*(.035f+i*.035f),-.055f-i*.095f,0),
                            new Vector3(.42f-i*.055f,.22f,.43f-i*.04f),i==0?bronze:iron);
                        p.localRotation=Quaternion.Euler(0,0,side*(12+i*9));
                    }
                    for(int i=0;i<3;i++) {
                        var strap=BattleArt.Part(arm,"Vendaje de combate",PrimitiveType.Cylinder,
                            new Vector3(side*.08f,-.26f-i*.035f,.01f),new Vector3(.25f,.012f,.25f),leather);
                        strap.localRotation=Quaternion.Euler(0,0,side*-18);
                    }
                }
                if(shin) {
                    Shape(shin,"Greba de bronce",new Vector3(0,-.16f,.09f),new Vector3(.24f,.42f,.16f),bronze);
                    Shape(shin,"Rodillera de hierro",new Vector3(0,.005f,.115f),new Vector3(.27f,.2f,.15f),iron);
                    BattleArt.Limb(shin,"Runa de greba",new Vector3(0,-.06f,.19f),new Vector3(0,-.3f,.18f),.012f,soul);
                }
            }
            var head=Joint("Head");
            if(head) {
                MeshPart(head,"Mascara del Primer Guardian",Shell(new[]{-.08f,.015f,.23f,.34f},
                    new[]{.075f,.145f,.155f,.1f},new[]{.07f,.115f,.12f,.065f}),iron);
                for(int side=-1;side<=1;side+=2) {
                    var cheek=Plate(head,"Mejilla de bronce tallado",new Vector3(side*.095f,.08f,.12f),new Vector2(.045f,.075f),bronze);
                    
                    var eye=Shape(head,"Mirada esmeralda",new Vector3(side*.067f,.2f,.132f),new Vector3(.072f,.018f,.016f),soul);
                    eye.localRotation=Quaternion.Euler(0,0,side*12);
                    var from=new Vector3(side*.12f,.28f,-.035f);
                    for(int i=0;i<4;i++) {
                        var to=from+new Vector3(side*(.065f-i*.011f),.07f,-.025f);
                        BattleArt.Limb(head,"Cuerno de bronce",from,to,.045f-i*.009f,bronze);from=to;
                    }
                }
                Plate(head,"Menton del guardian",new Vector3(0,-.015f,.105f),new Vector2(.075f,.05f),bronze);
                BattleArt.Limb(head,"Sello frontal",new Vector3(0,.13f,.18f),new Vector3(0,.32f,.12f),.024f,edge);
            }
            // A split mantle leaves the arm silhouette and weapons visible.
            mantle=BattleArt.Group(chest,"Manto articulado");
            const int rows=12,cols=10;clothRest=new Vector3[(rows+1)*(cols+1)];var tris=new List<int>();
            for(int y=0;y<=rows;y++)for(int x=0;x<=cols;x++) {
                float u=x/(float)cols,v=y/(float)rows;
                float split=Mathf.Abs(u-.5f)<.12f?Mathf.Pow(v,5)*.17f:0;
                clothRest[y*(cols+1)+x]=new Vector3((u-.5f)*Mathf.Lerp(.62f,.82f,v),1.52f-v*.97f+split,-.27f-v*.06f);
                if(y==rows||x==cols)continue;int n=y*(cols+1)+x;
                tris.AddRange(new[]{n,n+1,n+cols+1,n+1,n+cols+2,n+cols+1});
            }
            cloth=Surface("Manto tejido dividido",clothRest,tris.ToArray());cloth.MarkDynamic();
            clothVertices=(Vector3[])clothRest.Clone();MeshPart(mantle,"Tejido carmesi",cloth,leather);
            previous=transform.position;previousForward=transform.forward;
        }
        void LateUpdate()
        {
            if(!cloth||(!CampaignCinematics.IsPlaying&&Time.deltaTime<=0))return;
            float dt=CampaignCinematics.IsPlaying?Time.unscaledDeltaTime:Time.deltaTime;
            Vector3 delta=transform.position-previous;previous=transform.position;
            float target=delta.magnitude/dt;if(target>25)target=0;
            speed=Mathf.Lerp(speed,target,1-Mathf.Exp(-8*dt));
            float angular=Vector3.SignedAngle(previousForward,transform.forward,Vector3.up)/Mathf.Max(.001f,dt);
            previousForward=transform.forward;turn=Mathf.Lerp(turn,Mathf.Clamp(angular/180,-1,1),1-Mathf.Exp(-7*dt));
            float strike=motion&&motion.IsAttacking?Mathf.Sin(motion.AttackProgress*Mathf.PI):0;
            MantleMotion=0;
            for(int i=0;i<clothRest.Length;i++) {
                var p=clothRest[i];float free=Mathf.Clamp01((1.52f-p.y)/.97f);
                float wave=Mathf.Sin(Time.unscaledTime*5.5f+p.x*8-free*4);
                Vector3 offset=new Vector3(turn*.14f*free,Mathf.Sin(Time.unscaledTime*4+p.x*10)*.018f*free,
                    -(speed*.024f+strike*.12f+wave*(.018f+speed*.004f))*free*free);
                clothVertices[i]=p+offset;MantleMotion=Mathf.Max(MantleMotion,offset.magnitude);
            }
            cloth.vertices=clothVertices;cloth.RecalculateNormals();cloth.RecalculateBounds();
        }
        void OnDestroy(){foreach(var mesh in owned)if(mesh)Destroy(mesh);}
    }
}