using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class SpiritWolfBuilder
{
    [Serializable] public class Mat { public string name;public Color color;public bool emission; }
    [Serializable] public class Part { public string name;public int material;public Vector3[] vertices;public int[] triangles;public Vector3 pivot;public string parent; }
    [Serializable] public class Data { public Mat[] materials;public Part[] parts; }
    [MenuItem("Tools/Lobo espiritual/Crear Azhur")]
    public static void Build()
    {
        string source="Assets/LoboEspiritual/LoboEspiritual.json";
        if(!File.Exists(source)){Debug.LogError("Falta "+source);return;}
        Shader shader=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline==null?Shader.Find("Standard"):Shader.Find("Universal Render Pipeline/Lit");
        if(!shader)shader=Shader.Find("HDRP/Lit");
        if(!shader){Debug.LogError("No se encontro shader Lit compatible.");return;}
        Data data=JsonUtility.FromJson<Data>(File.ReadAllText(source));
        string folder=AssetDatabase.GenerateUniqueAssetPath("Assets/LoboEspiritual/Generated");
        AssetDatabase.CreateFolder("Assets/LoboEspiritual",Path.GetFileName(folder));
        var materials=new Material[data.materials.Length];
        for(int i=0;i<materials.Length;i++)
        {
            var spec=data.materials[i];var mat=new Material(shader){name=spec.name};
            if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",spec.color);
            if(mat.HasProperty("_Color"))mat.SetColor("_Color",spec.color);
            if(mat.HasProperty("_Smoothness"))mat.SetFloat("_Smoothness",.4f);
            if(mat.HasProperty("_Glossiness"))mat.SetFloat("_Glossiness",.4f);
            if(spec.emission)
            {
                mat.EnableKeyword("_EMISSION");
                if(mat.HasProperty("_EmissionColor"))mat.SetColor("_EmissionColor",spec.color*2.5f);
                if(mat.HasProperty("_EmissiveColor"))mat.SetColor("_EmissiveColor",spec.color*2.5f);
            }
            AssetDatabase.CreateAsset(mat,folder+"/"+spec.name+".mat");materials[i]=mat;
        }
        var root=new GameObject("Azhur_Visual");
        try
        {
            var nodes=new Dictionary<string,Transform>{{"Root",root.transform}};
            foreach(var part in data.parts)
            {
                var go=new GameObject(part.name);nodes.Add(part.name,go.transform);
                go.transform.SetParent(nodes[part.parent],false);go.transform.position=part.pivot;
                var vertices=new Vector3[part.triangles.Length];var triangles=new int[vertices.Length];
                for(int j=0;j<vertices.Length;j++){vertices[j]=part.vertices[part.triangles[j]]-part.pivot;triangles[j]=j;}
                var mesh=new Mesh{name=part.name};mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh,folder+"/"+part.name+".asset");
                go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=materials[part.material];
            }
            root.AddComponent<SpiritWolfMotion>();
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,folder+"/Azhur.prefab");AssetDatabase.SaveAssets();Selection.activeObject=prefab;
        }
        finally{UnityEngine.Object.DestroyImmediate(root);}
    }
}
