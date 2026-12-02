using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public static class FaunaBosqueBuilder
{
    private static string folder;
    private static Mesh roundedMesh;
    private static Mesh pointedMesh;

    private static Material fur;
    private static Material cream;
    private static Material dark;
    private static Material antler;

    [MenuItem("Tools/Bosque/Crear ciervo articulado")]
    public static void CreateDeer()
    {
        Build(0);
    }

    [MenuItem("Tools/Bosque/Crear conejo articulado")]
    public static void CreateRabbit()
    {
        Build(1);
    }

    [MenuItem("Tools/Bosque/Crear zorro articulado")]
    public static void CreateFox()
    {
        Build(2);
    }

    private static void Build(int species)
    {
        Shader shader =
            UnityEngine.Rendering.GraphicsSettings
                .currentRenderPipeline == null
            ? Shader.Find("Standard")
            : Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
        {
            Debug.LogError(
                "No se encontró Standard o URP/Lit."
            );
            return;
        }

        string animalName = species == 0
            ? "Ciervo"
            : species == 1 ? "Conejo" : "Zorro";

        folder = AssetDatabase.GenerateUniqueAssetPath(
            "Assets/" + animalName + "_Articulado"
        );

        AssetDatabase.CreateFolder(
            "Assets",
            folder.Substring("Assets/".Length)
        );

        roundedMesh = CreateRoundedMesh();
        pointedMesh = CreatePointedMesh();

        AssetDatabase.CreateAsset(
            roundedMesh,
            folder + "/FormaRedonda.asset"
        );

        AssetDatabase.CreateAsset(
            pointedMesh,
            folder + "/FormaPunta.asset"
        );

        Color furColor = species == 0
            ? new Color(0.48f, 0.25f, 0.10f)
            : species == 1
                ? new Color(0.61f, 0.58f, 0.49f)
                : new Color(0.80f, 0.29f, 0.065f);

        fur = CreateMaterial(shader, "Pelaje", furColor);

        cream = CreateMaterial(
            shader, "Crema",
            new Color(0.90f, 0.83f, 0.65f)
        );

        dark = CreateMaterial(
            shader, "Oscuro",
            new Color(0.045f, 0.035f, 0.025f)
        );

        antler = CreateMaterial(
            shader, "Astas",
            new Color(0.52f, 0.37f, 0.19f)
        );

        GameObject root = new GameObject(
            animalName + "_Articulado_Visual"
        );

        try
        {
            Transform body = NewTransform(
                root.transform,
                "BodyVisual",
                Vector3.zero
            );

            float bodyHeight = species == 0 ? 0.95f :
                               species == 1 ? 0.28f : 0.48f;

            float bodyLength = species == 0 ? 0.55f :
                               species == 1 ? 0.28f : 0.41f;

            float bodyWidth = species == 0 ? 0.23f :
                              species == 1 ? 0.19f : 0.17f;

            Ball(
                body, "Cuerpo",
                new Vector3(0, bodyHeight, 0),
                new Vector3(
                    bodyWidth,
                    bodyWidth * 1.2f,
                    bodyLength
                ),
                fur
            );

            Ball(
                body, "Pecho",
                new Vector3(
                    0, bodyHeight - 0.02f,
                    bodyLength * 0.65f
                ),
                new Vector3(
                    bodyWidth * 0.8f,
                    bodyWidth,
                    bodyLength * 0.36f
                ),
                cream
            );

            CreateHead(
                body, species,
                bodyHeight, bodyLength, bodyWidth
            );

            // Articulaciones reales en la jerarquía:
            // FrontL -> FrontLLower -> FrontLPaw
            // FrontR -> FrontRLower -> FrontRPaw
            // HindL  -> HindLLower  -> HindLPaw
            // HindR  -> HindRLower  -> HindRPaw

            for (int side = -1; side <= 1; side += 2)
            {
                CreateLeg(
                    body, species, side, true,
                    bodyLength, bodyWidth
                );

                CreateLeg(
                    body, species, side, false,
                    bodyLength, bodyWidth
                );
            }

            Transform tail = NewTransform(
                body,
                "Tail",
                new Vector3(0, bodyHeight, -bodyLength * 0.8f)
            );

            if (species == 2)
            {
                Point(
                    tail, "Cola",
                    Vector3.zero,
                    new Vector3(0.10f, -0.16f, -0.55f),
                    0.16f, fur
                );

                Point(
                    tail, "PuntaBlanca",
                    new Vector3(0.07f, -0.12f, -0.38f),
                    new Vector3(0.14f, -0.20f, -0.76f),
                    0.095f, cream
                );
            }
            else
            {
                Ball(
                    tail, "Cola",
                    new Vector3(0, 0, -0.07f),
                    new Vector3(0.075f, 0.085f, 0.10f),
                    cream
                );
            }

            if (species == 0)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int j = 0; j < 5; j++)
                    {
                        Ball(
                            body, "Mota",
                            new Vector3(
                                side * 0.218f,
                                bodyHeight + 0.06f,
                                -0.30f + j * 0.13f
                            ),
                            new Vector3(0.013f, 0.024f, 0.032f),
                            cream
                        );
                    }
                }
            }

            // Conserva el componente anterior.
            // En el siguiente paso actualizaremos su animación.
            FaunaRescateVisual motion =
                root.AddComponent<FaunaRescateVisual>();

            motion.saltosDeConejo = species == 1;
            motion.longitudPaso = species == 0 ? 2f :
                                   species == 1 ? 0.7f : 1.2f;

            motion.amplitudPatas = 18f;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(
                root,
                folder + "/" + animalName + "_Articulado.prefab"
            );

            AssetDatabase.SaveAssets();
            Selection.activeObject = prefab;

            Debug.Log(
                "Animal articulado creado en " + folder
            );
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void CreateLeg(
        Transform body,
        int species,
        int side,
        bool front,
        float bodyLength,
        float bodyWidth)
    {
        string name =
            (front ? "Front" : "Hind") +
            (side < 0 ? "L" : "R");

        float hipHeight = species == 0 ? 0.84f :
                          species == 1 ? 0.24f : 0.40f;

        float x = side * bodyWidth * 0.72f;
        float z = bodyLength * (front ? 0.65f : -0.65f);

        Vector3 hipPosition = new Vector3(
            x, hipHeight, z
        );

        Vector3 kneePosition = new Vector3(
            x,
            hipHeight * 0.53f,
            z + (front ? 0.025f : bodyLength * 0.22f)
        );

        Vector3 anklePosition = new Vector3(
            x,
            0.065f,
            z + (front ? 0.07f : -0.035f)
        );

        Transform upper = NewTransform(
            body,
            name,
            hipPosition
        );

        Transform lower = NewTransform(
            upper,
            name + "Lower",
            kneePosition - hipPosition
        );

        Transform paw = NewTransform(
            lower,
            name + "Paw",
            anklePosition - kneePosition
        );

        float thickness = species == 0 ? 0.047f :
                          species == 1 ? 0.05f : 0.035f;

        if (!front)
            thickness *= 1.25f;

        Limb(
            upper,
            "Muslo",
            Vector3.zero,
            kneePosition - hipPosition,
            thickness,
            fur
        );

        Ball(
            lower,
            "Rodilla",
            Vector3.zero,
            Vector3.one * thickness * 0.85f,
            fur
        );

        Limb(
            lower,
            "PiernaInferior",
            Vector3.zero,
            anklePosition - kneePosition,
            thickness * 0.66f,
            fur
        );

        Ball(
            paw,
            "Pie",
            new Vector3(0, -0.025f, 0.025f),
            new Vector3(
                species == 0 ? 0.045f : 0.055f,
                0.04f,
                species == 1 ? 0.105f : 0.075f
            ),
            species == 0 ? dark : cream
        );
    }

    private static void CreateHead(
        Transform body,
        int species,
        float bodyHeight,
        float bodyLength,
        float bodyWidth)
    {
        float headHeight = species == 0 ? 1.42f :
                           species == 1 ? 0.46f : 0.71f;

        float headZ = bodyLength * 0.9f;
        float size = species == 0 ? 0.17f : 0.14f;

        if (species != 1)
        {
            Limb(
                body,
                "Cuello",
                new Vector3(0, bodyHeight, bodyLength * 0.6f),
                new Vector3(0, headHeight, headZ),
                bodyWidth * 0.65f,
                fur
            );
        }

        Transform head = NewTransform(
            body, "Head",
            new Vector3(0, headHeight, headZ)
        );

        Ball(
            head, "Craneo", Vector3.zero,
            new Vector3(size, size, size * 1.25f),
            fur
        );

        float muzzleLength = species == 1 ? 0.10f : 0.19f;

        Ball(
            head, "Hocico",
            new Vector3(0, -0.045f, size),
            new Vector3(size * 0.65f, 0.06f, muzzleLength),
            cream
        );

        Ball(
            head, "Nariz",
            new Vector3(
                0, -0.025f,
                size + muzzleLength * 0.85f
            ),
            new Vector3(0.04f, 0.03f, 0.025f),
            dark
        );

        for (int side = -1; side <= 1; side += 2)
        {
            Ball(
                head, "Ojo",
                new Vector3(
                    side * size * 0.85f,
                    0.025f,
                    size * 0.65f
                ),
                new Vector3(0.023f, 0.03f, 0.025f),
                dark
            );

            Ball(
                head, "BrilloOjo",
                new Vector3(
                    side * size * 0.89f,
                    0.036f,
                    size * 0.73f
                ),
                new Vector3(0.007f, 0.009f, 0.009f),
                cream
            );

            if (species == 1)
            {
                Transform ear = NewTransform(
                    head,
                    "Oreja",
                    new Vector3(side * 0.07f, 0.08f, -0.025f)
                );

                ear.localRotation =
                    Quaternion.Euler(0, 0, -side * 12f);

                Ball(
                    ear, "Exterior",
                    new Vector3(0, 0.18f, 0),
                    new Vector3(0.055f, 0.22f, 0.045f),
                    fur
                );

                Ball(
                    ear, "Interior",
                    new Vector3(0, 0.18f, 0.037f),
                    new Vector3(0.025f, 0.16f, 0.012f),
                    cream
                );
            }
            else
            {
                Point(
                    head, "Oreja",
                    new Vector3(side * 0.10f, 0.09f, -0.025f),
                    new Vector3(side * 0.19f, 0.29f, -0.04f),
                    0.085f,
                    fur
                );
            }

            if (species == 0)
            {
                Vector3 a = new Vector3(
                    side * 0.10f, 0.12f, -0.06f
                );

                Vector3 b = new Vector3(
                    side * 0.25f, 0.39f, -0.10f
                );

                Vector3 c = new Vector3(
                    side * 0.38f, 0.72f, -0.11f
                );

                Limb(head, "AstaBase", a, b, 0.035f, antler);
                Point(head, "AstaAlta", b, c, 0.038f, antler);

                for (int j = 0; j < 3; j++)
                {
                    Vector3 start = Vector3.Lerp(b, c, j / 3f);

                    Point(
                        head, "PuntaAsta",
                        start,
                        start + new Vector3(
                            side * 0.17f, 0.21f, 0.06f
                        ),
                        0.026f,
                        antler
                    );
                }
            }
        }
    }

    private static Transform NewTransform(
        Transform parent, string name, Vector3 position)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        return go.transform;
    }

    private static Transform Ball(
        Transform parent,
        string name,
        Vector3 position,
        Vector3 scale,
        Material material)
    {
        Transform t = NewTransform(parent, name, position);
        t.localScale = scale;

        t.gameObject.AddComponent<MeshFilter>().sharedMesh =
            roundedMesh;

        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial =
            material;

        return t;
    }

    private static void Limb(
        Transform parent,
        string name,
        Vector3 start,
        Vector3 end,
        float radius,
        Material material)
    {
        Vector3 direction = end - start;

        Transform t = Ball(
            parent,
            name,
            (start + end) * 0.5f,
            new Vector3(
                radius,
                direction.magnitude * 0.5f + radius * 0.3f,
                radius
            ),
            material
        );

        t.localRotation =
            Quaternion.FromToRotation(Vector3.up, direction);
    }

    private static void Point(
        Transform parent,
        string name,
        Vector3 start,
        Vector3 end,
        float radius,
        Material material)
    {
        Transform t = NewTransform(parent, name, start);
        Vector3 direction = end - start;

        t.localRotation =
            Quaternion.FromToRotation(Vector3.up, direction);

        t.localScale = new Vector3(
            radius, direction.magnitude, radius
        );

        t.gameObject.AddComponent<MeshFilter>().sharedMesh =
            pointedMesh;

        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial =
            material;
    }

    private static Material CreateMaterial(
        Shader shader, string name, Color color)
    {
        Material material = new Material(shader);
        material.name = name;

        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);

        if (material.HasProperty("_Color"))
            material.SetColor("_Color", color);

        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", 0.15f);

        if (material.HasProperty("_Glossiness"))
            material.SetFloat("_Glossiness", 0.15f);

        AssetDatabase.CreateAsset(
            material, folder + "/" + name + ".mat"
        );

        return material;
    }

    private static Mesh CreateRoundedMesh()
    {
        const int sides = 10;
        const int rings = 6;

        var vertices = new List<Vector3>();
        var triangles = new List<int>();

        for (int y = 0; y <= rings; y++)
        {
            float latitude = Mathf.PI * y / rings;

            for (int x = 0; x < sides; x++)
            {
                float angle = Mathf.PI * 2f * x / sides;

                vertices.Add(new Vector3(
                    Mathf.Sin(latitude) * Mathf.Cos(angle),
                    Mathf.Cos(latitude),
                    Mathf.Sin(latitude) * Mathf.Sin(angle)
                ));
            }
        }

        for (int y = 0; y < rings; y++)
        {
            for (int x = 0; x < sides; x++)
            {
                int a = y * sides + x;
                int b = y * sides + (x + 1) % sides;
                int c = a + sides;
                int d = b + sides;

                triangles.Add(a);
                triangles.Add(b);
                triangles.Add(d);

                triangles.Add(a);
                triangles.Add(d);
                triangles.Add(c);
            }
        }

        return CreateFlatMesh(vertices, triangles);
    }

    private static Mesh CreatePointedMesh()
    {
        const int sides = 8;

        var vertices = new List<Vector3>
        {
            Vector3.up,
            Vector3.zero
        };

        var triangles = new List<int>();

        for (int i = 0; i < sides; i++)
        {
            float angle = i * Mathf.PI * 2f / sides;

            vertices.Add(new Vector3(
                Mathf.Cos(angle), 0, Mathf.Sin(angle)
            ));
        }

        for (int i = 0; i < sides; i++)
        {
            int a = 2 + i;
            int b = 2 + (i + 1) % sides;

            triangles.Add(a);
            triangles.Add(0);
            triangles.Add(b);

            triangles.Add(1);
            triangles.Add(a);
            triangles.Add(b);
        }

        return CreateFlatMesh(vertices, triangles);
    }

    private static Mesh CreateFlatMesh(
        List<Vector3> source,
        List<int> sourceTriangles)
    {
        Vector3[] vertices =
            new Vector3[sourceTriangles.Count];

        int[] triangles =
            new int[sourceTriangles.Count];

        for (int i = 0; i < triangles.Length; i++)
        {
            vertices[i] = source[sourceTriangles[i]];
            triangles[i] = i;
        }

        Mesh mesh = new Mesh();
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        return mesh;
    }
}