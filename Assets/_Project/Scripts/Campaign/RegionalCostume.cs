using UnityEngine;
using ExtincionInversa.Enemies;

namespace ExtincionInversa.Campaign
{
    public sealed class RegionalCostume:MonoBehaviour
    {
        RegionalEnemy enemy;EnemyHealth health;Transform costume,cape,orb;
        float phase,purifiedAt=-1;
        void Start()
        {
            enemy=GetComponent<RegionalEnemy>();health=GetComponent<EnemyHealth>();if(!enemy||enemy.boss&&enemy.region>0)return;
            BattleArt.Refine(transform,false,enemy.region);
            if(GetComponent<ExcavatorEnemy>())return;
            var renderers=GetComponentsInChildren<MeshRenderer>();if(renderers.Length==0)return;
            Bounds bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
            float bottom=transform.InverseTransformPoint(new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)).y;
            float height=Mathf.Clamp(bounds.size.y/Mathf.Max(.01f,transform.lossyScale.y),1.3f,3.2f);
            costume=BattleArt.Group(transform,"Vestidura regional");costume.localPosition=Vector3.up*bottom;costume.localScale=Vector3.one*height/2;
            Color accent=CampaignProgress.Colors[enemy.region];
            var cloth=BattleArt.Material(enemy.region==0?new Color(.12f,.22f,.16f):enemy.region==1?new Color(.5f,.32f,.17f):new Color(.1f,.09f,.16f),0,.18f);
            var armor=BattleArt.Material(enemy.region==0?new Color(.3f,.35f,.2f):enemy.region==1?new Color(.65f,.5f,.28f):new Color(.14f,.16f,.23f),.45f,.4f);
            var trim=BattleArt.Material(enemy.region==1?new Color(.75f,.64f,.34f):new Color(.33f,.41f,.4f),.7f,.55f);
            var energy=BattleArt.Material(accent,0,.6f,true);
            phase=Mathf.Abs(transform.position.x+transform.position.z);
            if(enemy.region==1){
                BattleArt.Part(costume,"Turbante del Siroco",PrimitiveType.Sphere,new Vector3(0,1.85f,0),new Vector3(.54f,.3f,.5f),cloth);
                BattleArt.Part(costume,"Velo",PrimitiveType.Cube,new Vector3(0,1.68f,.19f),new Vector3(.4f,.29f,.1f),cloth);
                BattleArt.Part(costume,"Visor turquesa",PrimitiveType.Cube,new Vector3(0,1.8f,.25f),new Vector3(.32f,.045f,.045f),energy);
            }else if(enemy.region==2){
                for(int side=-1;side<=1;side+=2){
                    var shoulder=BattleArt.Part(costume,"Hombrera de basalto",PrimitiveType.Cube,new Vector3(side*.47f,1.47f,0),new Vector3(.48f,.43f,.58f),armor);shoulder.localRotation=Quaternion.Euler(0,25,side*24);
                    BattleArt.Limb(costume,"Grieta ardiente",new Vector3(side*.3f,1.6f,.29f),new Vector3(side*.58f,1.35f,.3f),.025f,energy);
                }
                var crest=BattleArt.Part(costume,"Corona de ceniza",PrimitiveType.Cube,new Vector3(0,2.02f,0),new Vector3(.16f,.45f,.35f),armor);crest.localRotation=Quaternion.Euler(0,0,15);
            }else{
                for(int side=-1;side<=1;side+=2){
                    BattleArt.Part(costume,"Corteza protectora",PrimitiveType.Sphere,new Vector3(side*.45f,1.45f,0),new Vector3(.45f,.34f,.5f),armor);
                    BattleArt.Limb(costume,"Rama quebrada",new Vector3(side*.35f,1.6f,-.1f),new Vector3(side*.65f,1.99f,-.2f),.045f,armor);
                }
            }
            BattleArt.Part(costume,"Broche",PrimitiveType.Sphere,new Vector3(0,1.4f,.29f),new Vector3(.18f,.2f,.08f),trim);
            cape=BuildCape(costume,cloth,enemy.ranged?1.1f:.6f);
            if(enemy.ranged){
                orb=BattleArt.Group(costume,"Foco arcano");orb.localPosition=new Vector3(.65f,1.45f,.1f);
                BattleArt.Part(orb,"Núcleo",PrimitiveType.Sphere,Vector3.zero,Vector3.one*.2f,energy);
                for(int i=0;i<3;i++){float a=i*Mathf.PI*2/3;BattleArt.Part(orb,"Fragmento orbital",PrimitiveType.Cube,new Vector3(Mathf.Cos(a)*.24f,0,Mathf.Sin(a)*.24f),new Vector3(.09f,.18f,.09f),trim);}
            }else{
                for(int side=-1;side<=1;side+=2){var blade=BattleArt.Part(costume,"Hoja de guerra",PrimitiveType.Cube,new Vector3(side*.4f,1.2f,-.34f),new Vector3(.09f,.9f,.18f),trim);blade.localRotation=Quaternion.Euler(0,0,side*30);}
            }
            health.OnFullyPurified+=Purified;
        }
        static Transform BuildCape(Transform parent,Material material,float length)
        {
            var o=new GameObject("Manto al viento");o.transform.SetParent(parent,false);o.transform.localPosition=new Vector3(0,1.5f,-.29f);
            var mesh=new Mesh();mesh.vertices=new[]{new Vector3(-.34f,0,0),new Vector3(.34f,0,0),new Vector3(-.52f,-length,.2f),new Vector3(.52f,-length,.2f)};
            mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one};mesh.triangles=new[]{0,2,1,1,2,3,1,2,0,3,2,1};mesh.RecalculateNormals();o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterial=material;return o.transform;
        }
        void Purified(){purifiedAt=Time.time;}
        void LateUpdate(){if(!costume)return;if(cape)cape.localRotation=Quaternion.Euler(Mathf.Sin(Time.time*3+phase)*7,Mathf.Sin(Time.time*1.7f+phase)*4,0);if(orb)orb.Rotate(0,Time.deltaTime*70,0);if(purifiedAt>=0)costume.localScale=Vector3.one*Mathf.Max(0,1-(Time.time-purifiedAt)/1.7f);}
        void OnDestroy(){if(health)health.OnFullyPurified-=Purified;if(cape){var mesh=cape.GetComponent<MeshFilter>().sharedMesh;if(mesh)Destroy(mesh);}}
    }
}
