#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

public static class ZarzaAncestralBuilder
{
    class Geometry
    {
        public readonly List<Vector3> vertices = new List<Vector3>();
        public readonly List<int> triangles = new List<int>();

        public void Triangle(Vector3 a, Vector3 b, Vector3 c)
        {
            int i = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            triangles.Add(i);
            triangles.Add(i + 1);
            triangles.Add(i + 2);
        }
    }

    static Geometry[] geometry;

    [MenuItem("Tools/Bosque/Crear Zarza Ancestral")]
    public static void Build()
    {
        Shader shader =
            UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null
            ? Shader.Find("Standard")
            : Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
        {
            Debug.LogError(
                "Este generador necesita Standard o URP/Lit."
            );
            return;
        }

        geometry = new Geometry[4];

        for (int i = 0; i < geometry.Length; i++)
            geometry[i] = new Geometry();

        // Siete raíces principales: gruesas abajo y afiladas arriba.
        for (int i = 0; i < 7; i++)
        {
            float x = (i - 3) * 0.43f;
            float height = 2.25f - Mathf.Abs(i - 3) * 0.13f;
            float bend = Mathf.Sin(i * 1.7f) * 0.17f;

            Vector3[] stem =
            {
                new Vector3(x, 0.02f, 0),
                new Vector3(x + bend, 0.42f, 0.08f),
                new Vector3(x - bend, 0.95f, -0.06f),
                new Vector3(x + bend, 1.48f, 0.06f),
                new Vector3(x + bend * 2, height, -0.02f)
            };

            Tube(0, stem, new[] { 0.16f, 0.14f, 0.11f, 0.07f, 0.002f });

            // Raíces que se extienden por la base.
            for (int side = -1; side <= 1; side += 2)
            {
                Tube(0, new[]
                {
                    stem[0],
                    new Vector3(x + side * 0.12f, 0.06f, side * 0.25f),
                    new Vector3(x + side * 0.22f, 0.015f, side * 0.45f)
                }, new[] { 0.11f, 0.06f, 0.002f });
            }

            // Espinas curvas, orientadas alternativamente hacia ambos lados.
            for (int j = 0; j < 5; j++)
            {
                float side = j % 2 == 0 ? 1 : -1;
                Vector3 start = new Vector3(
                    x, 0.38f + j * 0.29f, side * 0.07f
                );

                Vector3 middle = start +
                    new Vector3(side * 0.12f, 0.09f, side * 0.16f);

                Vector3 tip = start +
                    new Vector3(side * 0.22f, 0.32f, side * 0.30f);

                Tube(2, new[] { start, middle, tip },
                    new[] { 0.065f, 0.037f, 0.001f });

                Leaf(
                    new Vector3(x, start.y + 0.10f, 0.09f),
                    new Vector3(x + side * 0.24f, start.y + 0.26f, 0.14f),
                    0.055f
                );
            }

            // Veta luminosa sobre cada raíz.
            Tube(3, new[]
            {
                new Vector3(x + bend, 0.45f, 0.205f),
                new Vector3(x - bend, 0.95f, 0.055f),
                new Vector3(x + bend, 1.45f, 0.135f)
            }, new[] { 0.012f, 0.018f, 0.004f });
        }

        // Ramas horizontales trenzadas: forman el cuerpo de la barrera.
        for (int row = 0; row < 3; row++)
        {
            for (int braid = 0; braid < 2; braid++)
            {
                Vector3[] points = new Vector3[19];
                float[] radii = new float[19];

                for (int i = 0; i < points.Length; i++)
                {
                    float t = i / 18f;
                    float angle = t * Mathf.PI * 4 + braid * Mathf.PI;

                    points[i] = new Vector3(
                        Mathf.Lerp(-1.55f, 1.55f, t),
                        0.40f + row * 0.51f + Mathf.Sin(angle) * 0.12f,
                        Mathf.Cos(angle) * 0.17f
                    );

                    radii[i] = (i == 0 || i == 18) ? 0.015f : 0.075f;
                }

                Tube(braid == 0 ? 0 : 1, points, radii);
            }
        }

        SavePrefab(shader);
    }

    static void Tube(int material, Vector3[] points, float[] radii)
    {
        const int sides = 7;
        Vector3[,] rings = new Vector3[points.Length, sides];

        for (int i = 0; i < points.Length; i++)
        {
            Vector3 direction = (
                points[Mathf.Min(i + 1, points.Length - 1)] -
                points[Mathf.Max(0, i - 1)]
            ).normalized;

            Vector3 reference =
                Mathf.Abs(Vector3.Dot(direction, Vector3.forward)) > 0.9f
                ? Vector3.up : Vector3.forward;

            Vector3 u = Vector3.Cross(direction, reference).normalized;
            Vector3 v = Vector3.Cross(direction, u).normalized;

            for (int j = 0; j < sides; j++)
            {
                float angle = j * Mathf.PI * 2 / sides;
                rings[i, j] = points[i] + radii[i] *
                    (u * Mathf.Cos(angle) + v * Mathf.Sin(angle));
            }
        }

        Geometry mesh = geometry[material];

        for (int i = 0; i < points.Length - 1; i++)
        {
            for (int j = 0; j < sides; j++)
            {
                int next = (j + 1) % sides;

                mesh.Triangle(rings[i, j], rings[i, next], rings[i + 1, next]);
                mesh.Triangle(rings[i, j], rings[i + 1, next], rings[i + 1, j]);
            }
        }

        int last = points.Length - 1;

        for (int j = 0; j < sides; j++)
        {
            int next = (j + 1) % sides;
            mesh.Triangle(points[0], rings[0, next], rings[0, j]);
            mesh.Triangle(points[last], rings[last, j], rings[last, next]);
        }
    }

    static void Leaf(Vector3 start, Vector3 end, float width)
    {
        Vector3 middle = Vector3.Lerp(start, end, 0.45f);
        Vector3 sideways =
            Vector3.Cross(end - start, Vector3.forward).normalized * width;

        Vector3 left = middle + sideways;
        Vector3 right = middle - sideways;
        Vector3 ridge = middle + Vector3.forward * 0.035f;

        geometry[1].Triangle(start, left, ridge);
        geometry[1].Triangle(left, end, ridge);
        geometry[1].Triangle(end, right, ridge);
        geometry[1].Triangle(right, start, ridge);

        geometry[1].Triangle(start, end, left);
        geometry[1].Triangle(start, right, end);
    }

    static void SavePrefab(Shader shader)
    {
        string folder =
            AssetDatabase.GenerateUniqueAssetPath("Assets/ZarzaAncestral");

        AssetDatabase.CreateFolder("Assets", folder.Substring("Assets/".Length));

        string[] names = { "Corteza", "Musgo", "Espinas", "SaviaLuminosa" };

        Color[] colors =
        {
            new Color(0.19f, 0.095f, 0.045f),
            new Color(0.19f, 0.38f, 0.055f),
            new Color(0.62f, 0.69f, 0.25f),
            new Color(0.40f, 1f, 0.16f)
        };

        GameObject root = new GameObject("ZarzaAncestral_Visual");

        try
        {
            for (int i = 0; i < geometry.Length; i++)
            {
                Material material = new Material(shader);
                material.name = names[i];

                if (material.HasProperty("_BaseColor"))
                    material.SetColor("_BaseColor", colors[i]);

                if (material.HasProperty("_Color"))
                    material.SetColor("_Color", colors[i]);

                if (material.HasProperty("_Smoothness"))
                    material.SetFloat("_Smoothness", 0.18f);

                if (material.HasProperty("_Glossiness"))
                    material.SetFloat("_Glossiness", 0.18f);

                if (i == 3 && material.HasProperty("_EmissionColor"))
                {
                    material.EnableKeyword("_EMISSION");
                    material.SetColor("_EmissionColor", colors[i] * 2f);
                }

                AssetDatabase.CreateAsset(
                    material, folder + "/" + names[i] + ".mat"
                );

                Mesh mesh = new Mesh();
                mesh.name = names[i];
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(geometry[i].vertices);
                mesh.SetTriangles(geometry[i].triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();

                AssetDatabase.CreateAsset(
                    mesh, folder + "/" + names[i] + ".asset"
                );

                GameObject part = new GameObject(names[i]);
                part.transform.SetParent(root.transform, false);
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                part.AddComponent<MeshRenderer>().sharedMaterial = material;
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(
                root, folder + "/ZarzaAncestral.prefab"
            );

            AssetDatabase.SaveAssets();
            Selection.activeObject = prefab;

            Debug.Log("Zarza creada en " + folder);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }
}
#endif