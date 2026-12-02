using UnityEngine;

namespace ExtincionInversa.Campaign
{
    // Original ancestral weapons, attached to the authored hand hierarchy.
    [DisallowMultipleComponent]
    public sealed class GuardianBlades : MonoBehaviour
    {
        AlerionMotion motion;
        TrailRenderer[] trails;
        Material trailMaterial;
        public int BladeCount {get;private set;}
        void Start()
        {
            motion=GetComponentInChildren<AlerionMotion>();
            if(!motion){enabled=false;return;}
            var list=new System.Collections.Generic.List<TrailRenderer>();
            foreach(var bone in motion.GetComponentsInChildren<Transform>())
                if(bone.name=="LForearm"||bone.name=="RForearm") {
                    var weapon=BattleArt.Group(bone,"Hoja del Renacer");
                    weapon.localPosition=new Vector3(0,-.25f,.09f);
                    var metal=BattleArt.Material(new Color(.19f,.28f,.23f),.8f,.6f);
                    var gold=BattleArt.Material(new Color(.72f,.48f,.17f),.7f,.45f);
                    var light=BattleArt.Material(new Color(.15f,1,.65f),.25f,.7f,true);
                    BattleArt.Part(weapon,"Brazal ancestral",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.19f,.16f,.19f),gold);
                    var blade=new GameObject("Filo curvo").transform;blade.SetParent(weapon,false);
                    var mesh=new Mesh {name="Hoja ancestral original"};
                    // Curved double-sided blade with a thick central ridge.
                    mesh.vertices=new[]{
                        new Vector3(-.1f,0,0),new Vector3(.1f,0,0),
                        new Vector3(-.17f,-.38f,.1f),new Vector3(.17f,-.38f,.1f),
                        new Vector3(-.1f,-.7f,.28f),new Vector3(.1f,-.7f,.28f),
                        new Vector3(0,-.98f,.5f),new Vector3(0,-.4f,.18f)};
                    mesh.triangles=new[]{0,7,1,0,2,7,1,7,3,2,4,7,3,7,5,4,6,7,5,7,6,
                        1,7,0,7,2,0,3,7,1,7,4,2,5,7,3,7,6,4,6,7,5};
                    mesh.RecalculateNormals();mesh.RecalculateBounds();
                    blade.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                    blade.gameObject.AddComponent<MeshRenderer>().sharedMaterial=metal;
                    BattleArt.Limb(weapon,"Nervadura viva",new Vector3(0,0,.055f),new Vector3(0,-.67f,.3f),.025f,light);
                    var tip=BattleArt.Group(weapon,"Estela del filo");tip.localPosition=new Vector3(0,-.95f,.48f);
                    var trail=tip.gameObject.AddComponent<TrailRenderer>();
                    if(!trailMaterial) {
                        trailMaterial=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                        trailMaterial.SetColor("_BaseColor",new Color(.3f,1,.7f,.6f));
                    }
                    trail.sharedMaterial=trailMaterial;trail.time=.13f;trail.minVertexDistance=.06f;
                    trail.startWidth=.12f;trail.endWidth=0;trail.startColor=new Color(.3f,1,.7f,.65f);
                    trail.endColor=new Color(.1f,.7f,.4f,0);trail.emitting=false;list.Add(trail);BladeCount++;
                }
            trails=list.ToArray();
        }
        void LateUpdate()
        {
            if(!motion||trails==null)return;
            bool emit=motion.IsAttacking&&motion.StrikeStyle!=5&&motion.AttackProgress>.25f&&motion.AttackProgress<.7f;
            foreach(var trail in trails)if(trail)trail.emitting=emit;
        }
        void OnDestroy(){if(trailMaterial)Destroy(trailMaterial);}
    }
}