using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

public static class RedRescateBuilder
{
    private static readonly List<Vector3> vertices =
        new List<Vector3>();

    private static readonly List<int> triangles =
        new List<int>();

    [MenuItem("Tools/Bosque/Crear red de rescate")]
    public static void CreateNet()
    {
        Shader shader =
            UnityEngine.Rendering.GraphicsSettings
                .currentRenderPipeline == null
            ? Shader.Find("Standard")
            : Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
        {
            Debug.LogError(
                "No se encontró un shader Standard o URP/Lit."
            );
            return;
        }

        vertices.Clear();
        triangles.Clear();

        // Tamaño local similar al cubo original:
        // desde -0.5 hasta 0.5 en cada eje.
        // Conservaremos la escala de CageVisual.

        // Frente.
        Panel(
            new Vector3(-0.5f, -0.5f, 0.5f),
            Vector3.right,
            Vector3.up,
            Vector3.forward
        );

        // Parte posterior.
        Panel(
            new Vector3(0.5f, -0.5f, -0.5f),
            Vector3.left,
            Vector3.up,
            Vector3.back
        );

        // Lateral derecho.
        Panel(
            new Vector3(0.5f, -0.5f, 0.5f),
            Vector3.back,
            Vector3.up,
            Vector3.right
        );

        // Lateral izquierdo.
        Panel(
            new Vector3(-0.5f, -0.5f, -0.5f),
            Vector3.forward,
            Vector3.up,
            Vector3.left
        );

        // Parte superior.
        Panel(
            new Vector3(-0.5f, 0.5f, -0.5f),
            Vector3.right,
            Vector3.forward,
            Vector3.up
        );

        // Cuerdas gruesas en los bordes superior e inferior.
        for (int level = 0; level < 2; level++)
        {
            float y = level == 0 ? -0.5f : 0.5f;

            Vector3[] corners =
            {
                new Vector3(-0.5f, y, -0.5f),
                new Vector3( 0.5f, y, -0.5f),
                new Vector3( 0.5f, y,  0.5f),
                new Vector3(-0.5f, y,  0.5f),
                new Vector3(-0.5f, y, -0.5f)
            };

            Tube(corners, 0.015f);
        }

        // Refuerzos verticales.
        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                Tube(new[]
                {
                    new Vector3(x * 0.5f, -0.5f, z * 0.5f),
                    new Vector3(x * 0.5f,  0.5f, z * 0.5f)
                }, 0.013f);
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = "RedDeCuerdas";
        mesh.indexFormat =
            UnityEngine.Rendering.IndexFormat.UInt32;

        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        Material material = new Material(shader);
        material.name = "CuerdaNatural";

        Color ropeColor = new Color(0.40f, 0.26f, 0.12f);

        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", ropeColor);

        if (material.HasProperty("_Color"))
            material.SetColor("_Color", ropeColor);

        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", 0.1f);

        if (material.HasProperty("_Glossiness"))
            material.SetFloat("_Glossiness", 0.1f);

        string folder = AssetDatabase.GenerateUniqueAssetPath(
            "Assets/RedRescate"
        );

        AssetDatabase.CreateFolder(
            "Assets",
            folder.Substring("Assets/".Length)
        );

        AssetDatabase.CreateAsset(
            mesh, folder + "/RedDeCuerdas.asset"
        );

        AssetDatabase.CreateAsset(
            material, folder + "/CuerdaNatural.mat"
        );

        AssetDatabase.SaveAssets();
        Selection.activeObject = mesh;

        Debug.Log(
            "Red creada en " + folder +
            ". Todavía no se modificó CageVisual."
        );
    }

    private static void Panel(
        Vector3 origin,
        Vector3 horizontal,
        Vector3 vertical,
        Vector3 outward)
    {
        // Dos familias de diagonales forman los rombos.
        for (int family = -1; family <= 1; family += 2)
        {
            for (int step = -5; step <= 10; step++)
            {
                float k = step * 0.2f;

                var intersections = new List<Vector2>();

                // Ecuación: u + family * v = k.
                AddPoint(intersections,
                    new Vector2(0f, k / family));

                AddPoint(intersections,
                    new Vector2(1f, (k - 1f) / family));

                AddPoint(intersections,
                    new Vector2(k, 0f));

                AddPoint(intersections,
                    new Vector2(k - family, 1f));

                if (intersections.Count != 2)
                    continue;

                Vector3[] points = new Vector3[9];

                for (int i = 0; i < points.Length; i++)
                {
                    float t = i / (float)(points.Length - 1);

                    Vector2 uv = Vector2.Lerp(
                        intersections[0],
                        intersections[1],
                        t
                    );

                    // Ligera curvatura para que no parezca una reja rígida.
                    float curve =
                        Mathf.Sin(uv.x * Mathf.PI) *
                        Mathf.Sin(uv.y * Mathf.PI) * 0.025f;

                    points[i] =
                        origin +
                        horizontal * uv.x +
                        vertical * uv.y +
                        outward * curve;
                }

                Tube(points, 0.0065f);
            }
        }
    }

    private static void AddPoint(
        List<Vector2> points, Vector2 point)
    {
        const float tolerance = 0.0001f;

        if (point.x < -tolerance ||
            point.x > 1f + tolerance ||
            point.y < -tolerance ||
            point.y > 1f + tolerance)
        {
            return;
        }

        point.x = Mathf.Clamp01(point.x);
        point.y = Mathf.Clamp01(point.y);

        foreach (Vector2 existing in points)
        {
            if ((existing - point).sqrMagnitude < 0.000001f)
                return;
        }

        points.Add(point);
    }

    private static void Tube(Vector3[] points, float radius)
    {
        const int sides = 6;

        Vector3[,] rings =
            new Vector3[points.Length, sides];

        for (int i = 0; i < points.Length; i++)
        {
            Vector3 direction = (
                points[Mathf.Min(i + 1, points.Length - 1)] -
                points[Mathf.Max(0, i - 1)]
            ).normalized;

            Vector3 reference =
                Mathf.Abs(Vector3.Dot(direction, Vector3.up)) > 0.9f
                ? Vector3.right
                : Vector3.up;

            Vector3 u =
                Vector3.Cross(direction, reference).normalized;

            Vector3 v =
                Vector3.Cross(direction, u).normalized;

            for (int j = 0; j < sides; j++)
            {
                float angle = j * Mathf.PI * 2f / sides;

                rings[i, j] = points[i] + radius *
                    (u * Mathf.Cos(angle) + v * Mathf.Sin(angle));
            }
        }

        for (int i = 0; i < points.Length - 1; i++)
        {
            for (int j = 0; j < sides; j++)
            {
                int next = (j + 1) % sides;

                Triangle(
                    rings[i, j],
                    rings[i, next],
                    rings[i + 1, next]
                );

                Triangle(
                    rings[i, j],
                    rings[i + 1, next],
                    rings[i + 1, j]
                );
            }
        }

        int last = points.Length - 1;

        for (int j = 0; j < sides; j++)
        {
            int next = (j + 1) % sides;

            Triangle(points[0], rings[0, next], rings[0, j]);
            Triangle(points[last], rings[last, j], rings[last, next]);
        }
    }

    private static void Triangle(Vector3 a, Vector3 b, Vector3 c)
    {
        int index = vertices.Count;

        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);

        triangles.Add(index);
        triangles.Add(index + 1);
        triangles.Add(index + 2);
    }
}