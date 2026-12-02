using System.Collections.Generic;
using UnityEngine;

namespace ExtincionInversa.Combat
{
    // Temporary low-poly vegetation, attached to original mesh vertices.
    public class CazadorPurificationGrowth : MonoBehaviour
    {
        class Growth { public Transform transform; public Vector3 size; public int phase; }
        readonly List<Growth> pieces = new List<Growth>();
        readonly List<Material> materials = new List<Material>();
        Mesh sphere;
        Material rootMat, mossMat, petalMat, centerMat;
        bool built;

        public void Build()
        {
            if (built) return;
            built = true;
            // Snapshot before adding vegetation; no recursive decoration of new meshes.
            MeshFilter[] targets = GetComponentsInChildren<MeshFilter>(true);
            Material template = null;
            foreach (MeshFilter f in targets)
            {
                var r = f.GetComponent<Renderer>();
                if (r && r.sharedMaterial) { template = r.sharedMaterial; break; }
            }
            if (!template) return;
            rootMat = MakeMaterial(template, "PurificationRoots", new Color(.24f,.12f,.045f));
            mossMat = MakeMaterial(template, "PurificationMoss", new Color(.12f,.37f,.055f));
            petalMat = MakeMaterial(template, "PurificationPetals", new Color(.98f,.49f,.64f));
            centerMat = MakeMaterial(template, "PurificationPollen", new Color(1,.81f,.12f));
            // Borrow Unity's built-in sphere mesh; the temporary primitive never renders
            // or participates in physics. All decorative instances have no colliders.
            GameObject source = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            source.SetActive(false);
            sphere = source.GetComponent<MeshFilter>().sharedMesh;
            Destroy(source);
            int count = 0;
            foreach (MeshFilter f in targets)
            {
                if (!f.sharedMesh || !f.sharedMesh.isReadable || !f.gameObject.activeInHierarchy) continue;
                string n = f.name;
                if (!(n == "Torso" || n == "ChestPlate" || n == "LLeg" || n == "RLeg" ||
                    n == "LForearm" || n == "RForearm" || n.StartsWith("Shoulder") || n == "Helmet" || n == "HoodTop")) continue;
                Vector3[] vertices = f.sharedMesh.vertices;
                Vector3[] normals = f.sharedMesh.normals;
                if (vertices.Length == 0) continue;
                var anchor = new GameObject("PurificationGrowth").transform;
                anchor.SetParent(f.transform, false);
                Bounds bounds = f.sharedMesh.bounds;
                // Two roots on opposite visible faces, slightly above the surface bounds.
                for (int side = -1; side <= 1; side += 2)
                {
                    var vine = new GameObject("RootVine"); vine.transform.SetParent(anchor, false);
                    var line = vine.AddComponent<LineRenderer>();
                    line.useWorldSpace = false; line.sharedMaterial = rootMat;
                    line.widthMultiplier = .017f; line.numCornerVertices = 2; line.numCapVertices = 2;
                    line.positionCount = 6;
                    for (int j = 0; j < 6; j++)
                    {
                        float t = j / 5f;
                        line.SetPosition(j, new Vector3(bounds.center.x + Mathf.Sin(t * 8 + count) * bounds.extents.x * .65f,
                            Mathf.Lerp(bounds.min.y, bounds.max.y, t), bounds.center.z + side * (bounds.extents.z + .009f)));
                    }
                    // Width animates separately to avoid shifting the vine away from its anchor.
                    line.widthMultiplier = 0;
                    vines.Add(line);
                }
                // Deterministic selection across the mesh surface, favoring outward front faces.
                var candidates = new List<int>();
                for (int i = 0; i < vertices.Length; i++)
                    if (normals.Length == vertices.Length && normals[i].z > .25f) candidates.Add(i);
                if (candidates.Count == 0) continue;
                for (int j = 0; j < 3; j++)
                {
                    int k = candidates[((j + 1) * 37 + count * 19) % candidates.Count];
                    Vector3 normal = normals[k].normalized;
                    Vector3 pos = vertices[k] + normal * .014f;
                    Quaternion rotation = Quaternion.FromToRotation(Vector3.forward, normal);
                    Ball("Moss", anchor, pos, rotation, new Vector3(.08f,.065f,.036f), mossMat, 1);
                    if (j == 1)
                    {
                        var flower = new GameObject("Flower").transform;
                        flower.SetParent(anchor, false);flower.localPosition = pos + normal * .035f;flower.localRotation = rotation;
                        for (int petal = 0; petal < 5; petal++)
                        {
                            float a = petal * Mathf.PI * 2 / 5;
                            Ball("Petal", flower, new Vector3(Mathf.Cos(a)*.024f,Mathf.Sin(a)*.024f,0),
                                Quaternion.Euler(0,0,a*Mathf.Rad2Deg), new Vector3(.043f,.025f,.012f), petalMat, 2);
                        }
                        Ball("Pollen",flower,new Vector3(0,0,.009f),Quaternion.identity,new Vector3(.023f,.023f,.015f),centerMat,2);
                    }
                }
                count++;
                if (count >= 9) break;
            }
        }
        readonly List<LineRenderer> vines = new List<LineRenderer>();
        Material MakeMaterial(Material template, string n, Color color)
        {
            var m = new Material(template); m.name = n;
            if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",color);
            if(m.HasProperty("_Color"))m.SetColor("_Color",color);
            if(m.HasProperty("_BaseMap"))m.SetTexture("_BaseMap",null);
            if(m.HasProperty("_MainTex"))m.SetTexture("_MainTex",null);
            if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",0);
            if(m.HasProperty("_EmissionColor"))m.SetColor("_EmissionColor",Color.black);
            if(m.HasProperty("_EmissiveColor"))m.SetColor("_EmissiveColor",Color.black);
            m.DisableKeyword("_EMISSION");materials.Add(m);return m;
        }
        void Ball(string n, Transform parent, Vector3 pos, Quaternion rotation, Vector3 size, Material material, int phase)
        {
            var go = new GameObject(n);go.transform.SetParent(parent,false);go.transform.localPosition=pos;
            go.transform.localRotation=rotation;go.transform.localScale=Vector3.zero;
            go.AddComponent<MeshFilter>().sharedMesh=sphere;go.AddComponent<MeshRenderer>().sharedMaterial=material;
            pieces.Add(new Growth{transform=go.transform,size=size,phase=phase});
        }
        public void SetPhase(int phase, float progress)
        {
            float t = Mathf.SmoothStep(0,1,Mathf.Clamp01(progress));
            foreach(var line in vines)if(line)line.widthMultiplier=.017f*(phase>0?1:t);
            foreach(var p in pieces)
                if(p.transform)p.transform.localScale=p.size*(p.phase<phase?1:p.phase==phase?t:0);
        }
        void OnDestroy() { foreach(var m in materials)if(m)Destroy(m); }
    }
}
