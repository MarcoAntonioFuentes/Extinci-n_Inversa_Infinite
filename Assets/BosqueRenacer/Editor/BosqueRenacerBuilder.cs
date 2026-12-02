using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

public static class BosqueRenacerBuilder
{
    private static Material bark;
    private static Material darkLeaf;
    private static Material lightLeaf;
    private static Material petal;
    private static Material pollen;
    private static string folder;

    [MenuItem("Tools/Bosque/Crear vegetacion Renacer")]
    private static void CreateForest()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("Sal de Play antes de crear los modelos.");
            return;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
        {
            Debug.LogError("No se encontro el shader URP Lit.");
            return;
        }

        folder = AssetDatabase.GenerateUniqueAssetPath(
            "Assets/VegetacionRenacer");

        AssetDatabase.CreateFolder(
            "Assets", System.IO.Path.GetFileName(folder));

        bark = CreateMaterial(shader, "Corteza",
            new Color(0.23f, 0.15f, 0.09f));

        darkLeaf = CreateMaterial(shader, "HojaSombra",
            new Color(0.10f, 0.24f, 0.12f));

        lightLeaf = CreateMaterial(shader, "HojaLuz",
            new Color(0.30f, 0.44f, 0.14f));

        petal = CreateMaterial(shader, "Petalos",
            new Color(0.65f, 0.35f, 0.68f));

        pollen = CreateMaterial(shader, "Polen",
            new Color(0.95f, 0.69f, 0.16f));

        CreateTree("Arbol_Roble", 1f);
        CreateTree("Arbol_Joven", 0.65f);
        CreateFern();
        CreateFlowers();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject =
            AssetDatabase.LoadAssetAtPath<Object>(folder);

        EditorUtility.DisplayDialog(
            "Vegetacion creada",
            "Los cuatro prefabs estan en:\n" + folder,
            "Aceptar");
    }

    private static Material CreateMaterial(
        Shader shader, string name, Color color)
    {
        Material material = new Material(shader);
        material.name = name;
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", 0.12f);
        material.enableInstancing = true;

        AssetDatabase.CreateAsset(
            material, folder + "/" + name + ".mat");

        return material;
    }

    private static void CreateTree(string name, float size)
    {
        GameObject root = new GameObject(name);

        try
        {
            Transform t = root.transform;

            // Tronco inclinado y segmentado.
            Branch(t, Vector3.zero,
                new Vector3(0.06f, 1.5f, 0), 0.19f, bark);

            Branch(t, new Vector3(0.06f, 1.4f, 0),
                new Vector3(-0.10f, 3.1f, 0.08f), 0.13f, bark);

            // Raices al nivel del suelo.
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI / 3f;
                Vector3 end = new Vector3(
                    Mathf.Cos(angle) * 0.75f,
                    0.05f,
                    Mathf.Sin(angle) * 0.75f);

                Branch(t, new Vector3(0, 0.25f, 0),
                    end, 0.065f, bark);
            }

            // Ramas con grupos de hojas de diferente volumen.
            for (int i = 0; i < 9; i++)
            {
                float angle = i * 2.39996f;
                float height = 1.55f + i * 0.18f;
                float reach = 1.05f - i * 0.055f;

                Vector3 start = new Vector3(0, height, 0);
                Vector3 end = new Vector3(
                    Mathf.Cos(angle) * reach,
                    height + 0.65f,
                    Mathf.Sin(angle) * reach);

                Branch(t, start, end, 0.055f, bark);

                Part(t, "Copa", end,
                    new Vector3(1.3f, 0.85f, 1.15f),
                    Quaternion.Euler(0, i * 47f, 0), darkLeaf);

                Part(t, "HojasIluminadas",
                    end + new Vector3(0.10f, 0.28f, 0.04f),
                    new Vector3(1.05f, 0.65f, 0.95f),
                    Quaternion.Euler(0, i * 31f, 12f),
                    lightLeaf);
            }

            Part(t, "CopaSuperior", new Vector3(-0.1f, 3.7f, 0),
                new Vector3(1.25f, 0.9f, 1.15f),
                Quaternion.identity, lightLeaf);

            // Escala incorporada a las piezas: el prefab queda a escala 1.
            foreach (Transform child in t)
            {
                child.localPosition *= size;
                child.localScale *= size;
            }

            SaveCombined(root);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void CreateFern()
    {
        GameObject root = new GameObject("Helecho");

        try
        {
            for (int i = 0; i < 9; i++)
            {
                Quaternion rotation = Quaternion.Euler(0, i * 40f, 0);

                Vector3 previous = Vector3.zero;

                for (int j = 1; j <= 7; j++)
                {
                    float u = j / 7f;

                    Vector3 point = rotation * new Vector3(
                        0, Mathf.Sin(u * Mathf.PI * 0.85f) * 0.48f,
                        u * 0.72f);

                    Branch(root.transform, previous, point,
                        0.009f, lightLeaf);

                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 offset = rotation * new Vector3(
                            side * (1f - u) * 0.16f, 0, -0.025f);

                        Part(root.transform, "Hojuela",
                            point + offset,
                            new Vector3(
                                0.08f + (1f - u) * 0.23f,
                                0.018f, 0.085f),
                            rotation * Quaternion.Euler(0, side * 25f, 0),
                            j % 2 == 0 ? lightLeaf : darkLeaf);
                    }

                    previous = point;
                }
            }

            SaveCombined(root);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void CreateFlowers()
    {
        GameObject root = new GameObject("Flores_Silvestres");

        try
        {
            for (int i = 0; i < 7; i++)
            {
                float angle = i * 2.39996f;
                Vector3 bottom = new Vector3(
                    Mathf.Cos(angle) * 0.27f, 0,
                    Mathf.Sin(angle) * 0.27f);

                Vector3 top = bottom +
                    new Vector3(0.03f, 0.25f + (i % 3) * 0.09f, 0);

                Branch(root.transform, bottom, top, 0.009f, darkLeaf);

                Part(root.transform, "Hoja",
                    bottom + new Vector3(0.05f, 0.12f, 0),
                    new Vector3(0.18f, 0.025f, 0.065f),
                    Quaternion.Euler(0, i * 40f, 25), lightLeaf);

                for (int p = 0; p < 5; p++)
                {
                    float a = p * Mathf.PI * 2f / 5f;

                    Part(root.transform, "Petalo",
                        top + new Vector3(
                            Mathf.Cos(a) * 0.055f, 0,
                            Mathf.Sin(a) * 0.055f),
                        new Vector3(0.09f, 0.025f, 0.055f),
                        Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0),
                        petal);
                }

                Part(root.transform, "Centro", top + Vector3.up * 0.012f,
                    new Vector3(0.045f, 0.025f, 0.045f),
                    Quaternion.identity, pollen);
            }

            SaveCombined(root);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void Branch(
        Transform parent, Vector3 from, Vector3 to,
        float radius, Material material)
    {
        Vector3 direction = to - from;

        GameObject branch = GameObject.CreatePrimitive(
            PrimitiveType.Cylinder);

        Object.DestroyImmediate(branch.GetComponent<Collider>());

        branch.name = "Rama";
        branch.transform.SetParent(parent, false);
        branch.transform.localPosition = (from + to) * 0.5f;
        branch.transform.localRotation =
            Quaternion.FromToRotation(Vector3.up, direction);

        branch.transform.localScale = new Vector3(
            radius * 2f, direction.magnitude * 0.5f, radius * 2f);

        branch.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    private static void Part(
        Transform parent, string name, Vector3 position,
        Vector3 scale, Quaternion rotation, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Sphere);

        Object.DestroyImmediate(part.GetComponent<Collider>());

        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localRotation = rotation;
        part.transform.localScale = scale;
        part.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    private static void SaveCombined(GameObject root)
    {
        // Combina por material para evitar un Renderer por hoja.
        MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>();

        var groups = new Dictionary<Material, List<CombineInstance>>();

        foreach (MeshFilter filter in filters)
        {
            Material material =
                filter.GetComponent<MeshRenderer>().sharedMaterial;

            if (!groups.ContainsKey(material))
                groups[material] = new List<CombineInstance>();

            groups[material].Add(new CombineInstance
            {
                mesh = filter.sharedMesh,
                transform = root.transform.worldToLocalMatrix *
                            filter.transform.localToWorldMatrix
            });
        }

        foreach (var group in groups)
        {
            Mesh mesh = new Mesh();
            mesh.name = root.name + "_" + group.Key.name;
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.CombineMeshes(group.Value.ToArray(), true, true);
            mesh.RecalculateBounds();

            AssetDatabase.CreateAsset(
                mesh, folder + "/" + mesh.name + ".asset");

            GameObject combined = new GameObject(group.Key.name);
            combined.transform.SetParent(root.transform, false);
            combined.AddComponent<MeshFilter>().sharedMesh = mesh;
            combined.AddComponent<MeshRenderer>().sharedMaterial = group.Key;
        }

        foreach (MeshFilter filter in filters)
            Object.DestroyImmediate(filter.gameObject);

        PrefabUtility.SaveAsPrefabAsset(
            root, folder + "/" + root.name + ".prefab");
    }
}