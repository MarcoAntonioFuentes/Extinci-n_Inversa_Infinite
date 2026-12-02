using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class AlerionBuilder
{
    [Serializable] public class MaterialData { public string name; public Color color; public bool emission; }
    [Serializable] public class Part { public string name; public int material; public Vector3[] vertices; public int[] triangles; public Vector3 pivot; public string parent; }
    [Serializable] public class Model { public MaterialData[] materials; public Part[] parts; }
    [MenuItem("Tools/Alerion/1 - Crear prefab")]
    public static void Build()
    {
        const string source = "Assets/Alerion/guardian.json";
        if (!File.Exists(source)) { EditorUtility.DisplayDialog("Alerion", "Copia la carpeta Alerion dentro de Assets.", "OK"); return; }
        Model data = JsonUtility.FromJson<Model>(File.ReadAllText(source));
        string folder = AssetDatabase.GenerateUniqueAssetPath("Assets/Alerion/Generated");
        AssetDatabase.CreateFolder("Assets/Alerion", Path.GetFileName(folder));
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null) shader = Shader.Find("Standard");
        if (!shader) shader = Shader.Find("HDRP/Lit");
        if (!shader) { Debug.LogError("No se encontró un shader Lit compatible."); return; }
        var materials = new Material[data.materials.Length];
        for(int i=0;i<materials.Length;i++)
        {
            var spec=data.materials[i]; var mat=new Material(shader); mat.name=spec.name;
            if(mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor",spec.color);
            if(mat.HasProperty("_Color")) mat.SetColor("_Color",spec.color);
            if(mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness",.18f);
            if(mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness",.18f);
            if(spec.emission)
            {
                mat.EnableKeyword("_EMISSION");
                if(mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor",spec.color*2.5f);
                if(mat.HasProperty("_EmissiveColor")) mat.SetColor("_EmissiveColor",spec.color*2.5f);
            }
            AssetDatabase.CreateAsset(mat,folder+"/"+spec.name+".mat");materials[i]=mat;
        }
        var root=new GameObject("Alerion_Visual"); var objects=new Dictionary<string,Transform>{{"Root",root.transform}};
        foreach(var part in data.parts)
        {
            var go=new GameObject(part.name);objects[part.name]=go.transform;
            go.transform.SetParent(objects[part.parent],false);
            go.transform.position=part.pivot;
            // Faceted flat shading, independent triangles.
            Vector3[] vertices=new Vector3[part.triangles.Length];int[] triangles=new int[vertices.Length];
            for(int j=0;j<vertices.Length;j++){vertices[j]=part.vertices[part.triangles[j]]-part.pivot;triangles[j]=j;}
            var mesh=new Mesh{name=part.name};mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh,folder+"/"+part.name+".asset");
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=materials[part.material];
        }
        root.AddComponent<AlerionMotion>();
        var prefab=PrefabUtility.SaveAsPrefabAsset(root,folder+"/Alerion.prefab");
        UnityEngine.Object.DestroyImmediate(root);AssetDatabase.SaveAssets();Selection.activeObject=prefab;
        Debug.Log("Alerion creado en "+folder+". Arrastra el prefab como hijo de tu Player; consulta LEEME.");
    }
}
