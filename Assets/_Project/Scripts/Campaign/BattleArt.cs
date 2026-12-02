using System.Collections.Generic;
using UnityEngine;

namespace ExtincionInversa.Campaign
{
    public static class BattleArt
    {
        static readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
        static Texture2D grain,normal;
        static Mesh sculptedStone;
        public static Mesh SculptedStone
        {
            get{
                if(sculptedStone)return sculptedStone;
                const int longitude=16,latitude=10;var vertices=new Vector3[(longitude+1)*(latitude+1)];var uv=new Vector2[vertices.Length];var triangles=new int[longitude*latitude*6];
                for(int y=0;y<=latitude;y++)for(int x=0;x<=longitude;x++){
                    float a=x/(float)longitude*Mathf.PI*2,b=(y/(float)latitude-.5f)*Mathf.PI;
                    Vector3 p=new Vector3(Mathf.Cos(a)*Mathf.Cos(b),Mathf.Sin(b),Mathf.Sin(a)*Mathf.Cos(b));
                    float rough=1+(Mathf.PerlinNoise(p.x*3+7,p.y*3+7)-.5f)*.12f;
                    p=new Vector3(Mathf.Sign(p.x)*Mathf.Pow(Mathf.Abs(p.x),.46f),Mathf.Sign(p.y)*Mathf.Pow(Mathf.Abs(p.y),.46f),Mathf.Sign(p.z)*Mathf.Pow(Mathf.Abs(p.z),.46f))*.5f*rough;
                    int index=y*(longitude+1)+x;vertices[index]=p;uv[index]=new Vector2(x/(float)longitude,y/(float)latitude);
                }
                for(int y=0;y<latitude;y++)for(int x=0;x<longitude;x++){
                    int v=y*(longitude+1)+x,n=(y*longitude+x)*6;triangles[n]=v;triangles[n+1]=v+longitude+1;triangles[n+2]=v+1;triangles[n+3]=v+1;triangles[n+4]=v+longitude+1;triangles[n+5]=v+longitude+2;
                }
                sculptedStone=new Mesh();sculptedStone.name="Obsidiana esculpida";sculptedStone.vertices=vertices;sculptedStone.uv=uv;sculptedStone.triangles=triangles;sculptedStone.RecalculateNormals();sculptedStone.RecalculateTangents();sculptedStone.RecalculateBounds();return sculptedStone;
            }
        }
        public static Material Material(Color color,float metal=0,float smooth=.35f,bool emissive=false)
        {
            string key=color.ToString()+metal+smooth+emissive;
            if(materials.TryGetValue(key,out var material)&&material)return material;
            EnsureTextures();material=new Material(Shader.Find("Universal Render Pipeline/Lit"));material.name="Superficie artesanal";
            material.SetColor("_BaseColor",color);material.SetFloat("_Metallic",metal);material.SetFloat("_Smoothness",smooth);
            if(emissive){material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",color*1.8f);}
            else{material.SetTexture("_BaseMap",grain);material.SetTextureScale("_BaseMap",Vector2.one*3);material.SetTexture("_BumpMap",normal);material.SetFloat("_BumpScale",.22f);material.EnableKeyword("_NORMALMAP");}
            material.enableInstancing=true;materials[key]=material;return material;
        }
        public static void EnsureTextures()
        {
            if(grain&&normal)return;const int size=128;
            grain=new Texture2D(size,size,TextureFormat.RGBA32,true);normal=new Texture2D(size,size,TextureFormat.RGBA32,true,true);
            grain.name="Fibra y desgaste";normal.name="Microrrelieve";grain.wrapMode=normal.wrapMode=TextureWrapMode.Repeat;
            var colors=new Color[size*size];var normals=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float a=Mathf.PerlinNoise(x*.13f,y*.13f),b=Mathf.PerlinNoise(x*.14f,y*.14f+4);
                float value=.83f+.17f*a+.025f*Mathf.Sin(x*.7f+Mathf.Sin(y*.12f)*2);
                colors[y*size+x]=new Color(value,value,value,1);normals[y*size+x]=new Color(.5f+(a-.5f)*.24f,.5f+(b-.5f)*.24f,1,1);
            }
            grain.SetPixels(colors);grain.Apply();normal.SetPixels(normals);normal.Apply();
        }
        public static Transform Group(Transform parent,string name){var g=new GameObject(name).transform;g.SetParent(parent,false);return g;}
        public static Transform Part(Transform parent,string name,PrimitiveType primitive,Vector3 position,Vector3 scale,Material material)
        {
            var o=GameObject.CreatePrimitive(primitive);o.name=name;o.transform.SetParent(parent,false);o.transform.localPosition=position;o.transform.localScale=scale;
            var collider=o.GetComponent<Collider>();collider.enabled=false;Object.Destroy(collider);o.GetComponent<Renderer>().sharedMaterial=material;return o.transform;
        }
        public static Transform Limb(Transform parent,string name,Vector3 from,Vector3 to,float radius,Material material)
        {
            Vector3 d=to-from;var o=Part(parent,name,PrimitiveType.Cylinder,(from+to)*.5f,new Vector3(radius*2,d.magnitude*.5f,radius*2),material);o.localRotation=Quaternion.FromToRotation(Vector3.up,d.normalized);return o;
        }
        public static void Refine(Transform root,bool hero,int region)
        {
            EnsureTextures();var cache=new Dictionary<Material,Material>();
            foreach(var renderer in root.GetComponentsInChildren<Renderer>()){
                if(!(renderer is MeshRenderer)&&!(renderer is SkinnedMeshRenderer))continue;
                var slots=renderer.sharedMaterials;
                for(int i=0;i<slots.Length;i++){
                    var source=slots[i];if(!source||!source.HasProperty("_BaseColor")||!source.shader.name.Contains("Lit"))continue;
                    if(!cache.TryGetValue(source,out var upgraded)){
                        Color c=source.GetColor("_BaseColor");string n=source.name.ToLowerInvariant();
                        bool glow=c.maxColorComponent>1||n.Contains("energy")||n.Contains("luz")||n.Contains("ojo")||n.Contains("lens");
                        float metallic=n.Contains("metal")||n.Contains("bronce")||n.Contains("gold")||n.Contains("acero")?.62f:.16f;
                        if(!hero){Color tint=region==0?new Color(.26f,.38f,.22f):region==1?new Color(.7f,.53f,.3f):new Color(.2f,.22f,.29f);c=Color.Lerp(c,tint,.35f);}
                        upgraded=new Material(source);upgraded.name=source.name+" · Detalle";upgraded.SetColor("_BaseColor",c);
                        if(upgraded.HasProperty("_Metallic"))upgraded.SetFloat("_Metallic",metallic);
                        if(upgraded.HasProperty("_Smoothness"))upgraded.SetFloat("_Smoothness",glow?.65f:hero?.39f:.27f);
                        if(!glow){var texture=source.GetTexture("_BaseMap");if(!texture||texture.name.ToLowerInvariant().Contains("white")){upgraded.SetTexture("_BaseMap",grain);upgraded.SetTextureScale("_BaseMap",Vector2.one*3);}
                            upgraded.SetTexture("_BumpMap",normal);upgraded.SetFloat("_BumpScale",.18f);upgraded.EnableKeyword("_NORMALMAP");}
                        cache[source]=upgraded;
                    }slots[i]=upgraded;
                }renderer.sharedMaterials=slots;
            }
            var keeper=root.gameObject.AddComponent<BattleMaterialLifetime>();keeper.Materials=new List<Material>(cache.Values);
        }
    }
    public sealed class BattleMaterialLifetime:MonoBehaviour
    {
        public List<Material> Materials;
        void OnDestroy(){if(Materials!=null)foreach(var material in Materials)if(material)Destroy(material);}
    }
}
