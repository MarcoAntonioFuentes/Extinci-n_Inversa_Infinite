using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class CazadoresBuilder
{
    [Serializable] public class MatData { public string name; public Color color; public bool emission; }
    [Serializable] public class Part { public string name; public int material; public Vector3[] vertices; public int[] triangles; public Vector3 pivot; public string parent; }
    [Serializable] public class Model { public MatData[] materials; public Part[] parts; }
    [MenuItem("Tools/Cazadores/Crear Rastreador")]
    public static void Scout() { Build("Rastreador"); }
    [MenuItem("Tools/Cazadores/Crear Quebrantador")]
    public static void Chief() { Build("Quebrantador"); }
    static void Build(string name)
    {
        string source="Assets/Cazadores/"+name+".json";
        if(!File.Exists(source)) { Debug.LogError("Falta "+source+". Copia la carpeta Cazadores dentro de Assets."); return; }
        Shader shader=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null ? Shader.Find("Standard") : Shader.Find("Universal Render Pipeline/Lit");
        if(!shader) shader=Shader.Find("HDRP/Lit");
        if(!shader) { Debug.LogError("No se encontró shader Standard/URP/HDRP Lit compatible."); return; }
        Model data=JsonUtility.FromJson<Model>(File.ReadAllText(source));
        string folder=AssetDatabase.GenerateUniqueAssetPath("Assets/Cazadores/"+name+"_Generated");
        AssetDatabase.CreateFolder("Assets/Cazadores",Path.GetFileName(folder));
        var materials=new Material[data.materials.Length];
        for(int i=0;i<materials.Length;i++)
        {
            var spec=data.materials[i];var mat=new Material(shader);mat.name=spec.name;
            if(mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor",spec.color);
            if(mat.HasProperty("_Color")) mat.SetColor("_Color",spec.color);
            if(mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness",.25f);
            if(mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness",.25f);
            if(mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic",spec.name=="Steel"?.5f:0);
            if(spec.emission)
            {
                mat.EnableKeyword("_EMISSION");
                if(mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor",spec.color*1.8f);
                if(mat.HasProperty("_EmissiveColor")) mat.SetColor("_EmissiveColor",spec.color*1.8f);
            }
            AssetDatabase.CreateAsset(mat,folder+"/"+spec.name+".mat");materials[i]=mat;
        }
        var root=new GameObject(name+"_Visual");
        try
        {
            var objects=new Dictionary<string,Transform>{{"Root",root.transform}};
            foreach(var part in data.parts)
            {
                var go=new GameObject(part.name);objects.Add(part.name,go.transform);
                go.transform.SetParent(objects[part.parent],false);go.transform.position=part.pivot;
                var vertices=new Vector3[part.triangles.Length];var triangles=new int[vertices.Length];
                for(int j=0;j<vertices.Length;j++) { vertices[j]=part.vertices[part.triangles[j]]-part.pivot;triangles[j]=j; }
                var mesh=new Mesh{name=part.name};mesh.vertices=vertices;mesh.triangles=triangles;
                mesh.RecalculateNormals();mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh,folder+"/"+part.name+".asset");
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial=materials[part.material];
            }
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,folder+"/"+name+".prefab");
            AssetDatabase.SaveAssets();Selection.activeObject=prefab;
            Debug.Log("Modelo visual creado: "+folder+". Añádelo como hijo de tu cápsula enemiga.");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }
}
