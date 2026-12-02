using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class BroteDelBosqueBuilder
{
    [Serializable] public class Mat { public string name; public Color color; }
    [Serializable] public class Part { public string name; public int material; public Vector3[] vertices; public int[] triangles; }
    [Serializable] public class Data { public Mat[] materials; public Part[] parts; }
    [MenuItem("Tools/Bosque/Crear plantas de reemplazo")]
    public static void Build()
    {
        string source="Assets/BroteDelBosque/BroteDelBosque.json";
        if(!File.Exists(source)){Debug.LogError("Falta "+source);return;}
        Shader shader=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline==null?Shader.Find("Standard"):Shader.Find("Universal Render Pipeline/Lit");
        if(!shader)shader=Shader.Find("HDRP/Lit");
        if(!shader){Debug.LogError("No hay shader Lit compatible.");return;}
        Data data=JsonUtility.FromJson<Data>(File.ReadAllText(source));
        string folder=AssetDatabase.GenerateUniqueAssetPath("Assets/BroteDelBosque/Generated");
        AssetDatabase.CreateFolder("Assets/BroteDelBosque",Path.GetFileName(folder));
        var root=new GameObject("BroteDelBosque");
        try
        {
            var visual=new GameObject("Plantas_Visual");visual.transform.SetParent(root.transform,false);
            for(int i=0;i<data.materials.Length;i++)
            {
                var spec=data.materials[i];var mat=new Material(shader){name=spec.name};
                if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",spec.color);
                if(mat.HasProperty("_Color"))mat.SetColor("_Color",spec.color);
                if(mat.HasProperty("_Smoothness"))mat.SetFloat("_Smoothness",.12f);
                if(mat.HasProperty("_Glossiness"))mat.SetFloat("_Glossiness",.12f);
                AssetDatabase.CreateAsset(mat,folder+"/"+spec.name+".mat");
                var vertices=new List<Vector3>();var indices=new List<int>();
                foreach(var part in data.parts)
                {
                    if(part.material!=i)continue;
                    foreach(int index in part.triangles){indices.Add(vertices.Count);vertices.Add(part.vertices[index]);}
                }
                var mesh=new Mesh{name=spec.name};mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh,folder+"/"+spec.name+".asset");
                var go=new GameObject(spec.name);go.transform.SetParent(visual.transform,false);
                go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=mat;
            }
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,folder+"/BroteDelBosque.prefab");
            AssetDatabase.SaveAssets();Selection.activeObject=prefab;
            Debug.Log("Plantas creadas. Asigna BroteDelBosque.prefab a Vegetation Placeholder Prefab de PurificationSystem.");
        }
        finally{UnityEngine.Object.DestroyImmediate(root);}
    }
}
