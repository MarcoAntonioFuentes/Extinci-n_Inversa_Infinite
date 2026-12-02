using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using ExtincionInversa.Visuals;

namespace ExtincionInversa.EditorTools
{
    public static class ExcavadoraAceroBuilder
    {
        private const string Folder = "Assets/ExcavadoraAcero/Generated";
        private static Material yellow, steel, dark, glass, chrome, amber;

        [MenuItem("Tools/Extincion Inversa/Crear excavadora en objeto seleccionado")]
        private static void Create()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Excavadora", "Deten Play antes de generar el modelo.", "Aceptar");
                return;
            }
            GameObject target = Selection.activeGameObject;
            if (target == null || !target.scene.IsValid())
            {
                EditorUtility.DisplayDialog("Excavadora", "Selecciona Enemy_Excavator_TEMP en la Hierarchy.", "Aceptar");
                return;
            }
            if (target.GetComponentInChildren<ExcavadoraMovimientoVisual>(true) != null)
            {
                EditorUtility.DisplayDialog("Excavadora", "Este objeto ya tiene el modelo. No se creara un duplicado.", "Aceptar");
                return;
            }
            EnsureFolder("Assets/ExcavadoraAcero");
            EnsureFolder(Folder);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null)
            {
                Debug.LogError("No se encontro un shader Lit compatible.");
                return;
            }
            yellow = Mat("OcreIndustrial", new Color(0.76f, 0.40f, 0.065f), 0.5f, shader);
            steel = Mat("AceroOscuro", new Color(0.19f, 0.23f, 0.25f), 0.75f, shader);
            dark = Mat("Orugas", new Color(0.045f, 0.055f, 0.063f), 0.25f, shader);
            glass = Mat("CristalPetroleo", new Color(0.025f, 0.18f, 0.21f), 0.6f, shader);
            chrome = Mat("Pistones", new Color(0.60f, 0.67f, 0.69f), 0.95f, shader);
            amber = Mat("LucesAmbar", new Color(1f, 0.38f, 0.035f), 0.1f, shader, true);

            GameObject root = new GameObject("ExcavatorVisual");
            try
            {
                var motion = root.AddComponent<ExcavadoraMovimientoVisual>();
                Build(root.transform, motion);
                string path = AssetDatabase.GenerateUniqueAssetPath(Folder + "/Excavadora_Acero.prefab");
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
                if (prefab == null) throw new System.InvalidOperationException("No se pudo guardar el prefab.");
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, target.scene);
                Undo.RegisterCreatedObjectUndo(instance, "Crear excavadora visual");
                Undo.SetTransformParent(instance.transform, target.transform, "Montar excavadora");
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;
                // Compensar la escala de la antigua capsula sin modificar su raiz.
                Vector3 scale = target.transform.lossyScale;
                instance.transform.localScale = new Vector3(
                    1f / Mathf.Max(0.01f, Mathf.Abs(scale.x)),
                    1f / Mathf.Max(0.01f, Mathf.Abs(scale.y)),
                    1f / Mathf.Max(0.01f, Mathf.Abs(scale.z)));
                Collider body = target.GetComponent<Collider>();
                if (body != null && !body.isTrigger)
                {
                    Vector3 at = target.transform.position;
                    at.y = body.bounds.min.y;
                    instance.transform.position = at;
                }
                var mounted = instance.GetComponent<ExcavadoraMovimientoVisual>();
                mounted.movementRoot = target.transform;
                PrefabUtility.RecordPrefabInstancePropertyModifications(mounted);
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                // Solo ocultar la malla provisional de la raiz. Conservar su collider y scripts.
                MeshRenderer oldRenderer = target.GetComponent<MeshRenderer>();
                if (oldRenderer != null)
                {
                    Undo.RecordObject(oldRenderer, "Ocultar forma provisional");
                    oldRenderer.enabled = false;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(oldRenderer);
                }
                AssetDatabase.SaveAssets();
                Selection.activeGameObject = instance;
                if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();
                Debug.Log("Excavadora creada. Guarda la escena. IA, dano y colliders originales conservados.", instance);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void Build(Transform root, ExcavadoraMovimientoVisual m)
        {
            Box(root, "Chasis", V(0, .70f, 0), V(1.55f, .28f, 2.35f), steel);
            Box(root, "ProtectorFrontal", V(0, .72f, 1.13f), V(1.65f, .32f, .18f), yellow);
            m.orugaIzquierda = Track(root, -1);
            m.orugaDerecha = Track(root, 1);
            m.ruedasIzquierdas = Wheels(root, -1);
            m.ruedasDerechas = Wheels(root, 1);
            Cylinder(root, "CoronaDeGiro", V(0, .91f, -.1f), V(1.25f, .10f, 1.25f), steel);
            m.torreta = Pivot(root, "Torreta", V(0, 1.02f, -.12f));
            Transform t = m.torreta;
            Box(t, "Plataforma", V(0, 0, 0), V(1.9f, .22f, 1.9f), yellow);
            Box(t, "Motor", V(.40f, .36f, -.42f), V(.96f, .65f, 1.15f), yellow);
            Box(t, "Contrapeso", V(0, .25f, -.91f), V(1.9f, .50f, .38f), steel);
            Box(t, "Parachoques", V(0, .03f, -1.15f), V(2.0f, .15f, .12f), dark);
            for (int i = 0; i < 7; i++)
            {
                Box(t, "RejillaMotor", V(.892f, .38f, -.85f + i * .14f), V(.04f, .37f, .055f), dark);
                Box(t, "RejillaSuperior", V(.1f + i * .1f, .695f, -.48f), V(.04f, .025f, .65f), dark);
            }
            // Cabina cerrada: cristales opacos para evitar problemas de transparencias en WebGL.
            Box(t, "CabinaBase", V(-.48f, .21f, .14f), V(.84f, .32f, 1.1f), steel);
            Box(t, "Cristales", V(-.48f, .86f, .14f), V(.75f, .97f, 1.02f), glass);
            Box(t, "TechoBlindado", V(-.48f, 1.41f, .12f), V(1.0f, .15f, 1.23f), yellow);
            for (int side = -1; side <= 1; side += 2)
                for (int end = -1; end <= 1; end += 2)
                    Box(t, "PilarCabina", V(-.48f + side * .39f, .87f, .14f + end * .52f), V(.09f, 1.08f, .09f), steel);
            for (int i = 0; i < 3; i++)
                Box(t, "RejaParabrisas", V(-.72f + i * .24f, .89f, .675f), V(.035f, .9f, .035f), dark);
            Box(t, "Travesano", V(-.48f, .78f, .69f), V(.82f, .045f, .035f), steel);
            Box(t, "Manija", V(-.91f, .68f, .22f), V(.055f, .06f, .24f), chrome);
            for (int i = 0; i < 2; i++)
                Box(t, "Escalon", V(-1.01f, -.18f + i * .20f, .1f), V(.32f, .08f, .55f), steel);
            for (int side = -1; side <= 1; side += 2)
            {
                Box(t, "FaroCarcasa", V(side * .77f, .17f, .93f), V(.25f, .20f, .13f), dark);
                Box(t, "FaroAmbar", V(side * .77f, .17f, 1.003f), V(.18f, .12f, .03f), amber);
                Box(t, "LuzPosterior", V(side * .73f, .34f, -1.115f), V(.23f, .1f, .025f), amber);
            }
            Cylinder(t, "Escape", V(.70f, .98f, -.77f), V(.12f, .42f, .12f), steel);
            Cylinder(t, "SombreroEscape", V(.70f, 1.42f, -.77f), V(.23f, .03f, .23f), dark);
            m.baliza = Pivot(t, "BalizaGiratoria", V(-.46f, 1.60f, -.13f));
            Cylinder(m.baliza, "BaseBaliza", Vector3.zero, V(.27f, .035f, .27f), steel);
            Cylinder(m.baliza, "CristalAmbar", V(0, .10f, 0), V(.20f, .09f, .20f), amber);
            Box(m.baliza, "Reflector", V(0, .10f, .103f), V(.13f, .12f, .02f), chrome);
            // Bandas de advertencia sobre el contrapeso.
            for (int i = 0; i < 7; i++)
            {
                Transform band = Box(t, "BandaAdvertencia", V(-.73f + i * .24f, .28f, -1.108f), V(.11f, .36f, .025f), yellow);
                band.localRotation = Quaternion.Euler(0, 0, -25);
            }
            m.brazo = Pivot(t, "BrazoPrincipal", V(.37f, .36f, .47f));
            m.brazo.localRotation = Quaternion.Euler(-43, 0, 0);
            Box(m.brazo, "VigaPrincipal", V(0, 0, .77f), V(.38f, .38f, 1.62f), yellow);
            Box(m.brazo, "RefuerzoPrincipal", V(0, -.21f, .72f), V(.27f, .06f, 1.25f), steel);
            Pin(m.brazo, Vector3.zero, .51f);
            Pin(m.brazo, V(0, 0, 1.55f), .50f);
            m.antebrazo = Pivot(m.brazo, "Antebrazo", V(0, 0, 1.55f));
            m.antebrazo.localRotation = Quaternion.Euler(93, 0, 0);
            Box(m.antebrazo, "VigaSecundaria", V(0, 0, .60f), V(.28f, .29f, 1.27f), yellow);
            Box(m.antebrazo, "Nervio", V(.16f, 0, .63f), V(.045f, .19f, .92f), steel);
            m.pala = Pivot(m.antebrazo, "Pala", V(0, 0, 1.2f));
            m.pala.localRotation = Quaternion.Euler(-35, 0, 0);
            Pin(m.pala, Vector3.zero, .50f);
            Box(m.pala, "FondoPala", V(0, -.18f, .25f), V(.94f, .12f, .73f), steel);
            Box(m.pala, "EspaldaPala", V(0, .04f, -.07f), V(.94f, .48f, .13f), steel);
            Box(m.pala, "LateralPalaI", V(-.45f, .03f, .25f), V(.10f, .43f, .73f), yellow);
            Box(m.pala, "LateralPalaD", V(.45f, .03f, .25f), V(.10f, .43f, .73f), yellow);
            for (int i = 0; i < 5; i++)
                Box(m.pala, "Diente", V(-.36f + i * .18f, -.19f, .70f), V(.12f, .10f, .31f), chrome);
            m.pistonBase = Pivot(t, "AnclajePiston", V(.62f, .10f, .23f));
            m.pistonExtremo = Pivot(m.brazo, "ExtremoPiston", V(.25f, -.20f, 1.03f));
            m.camisaPiston = Cylinder(t, "CamisaHidraulica", Vector3.zero, Vector3.one, dark);
            m.varillaPiston = Cylinder(t, "VarillaHidraulica", Vector3.zero, Vector3.one, chrome);
            m.UpdatePiston();
        }

        private static Transform[] Track(Transform root, int side)
        {
            var result = new Transform[28];
            for (int i = 0; i < result.Length; i++)
                result[i] = Box(root, "Eslabon_" + side + "_" + i, Vector3.zero, V(.48f, .085f, .18f), dark);
            ExcavadoraMovimientoVisual.PlaceTrack(result, side * ExcavadoraMovimientoVisual.TrackX, 0);
            return result;
        }

        private static Transform[] Wheels(Transform root, int side)
        {
            var list = new List<Transform>();
            for (int i = 0; i < 5; i++)
            {
                Transform pivot = Pivot(root, "Rueda_" + side + "_" + i, V(side * .94f, .42f, -.9f + i * .45f));
                Transform wheel = Cylinder(pivot, "RuedaAcero", Vector3.zero, V(.56f, .18f, .56f), steel);
                wheel.localRotation = Quaternion.Euler(0, 0, 90);
                Transform hub = Cylinder(pivot, "Buje", V(side * .20f, 0, 0), V(.20f, .025f, .20f), yellow);
                hub.localRotation = Quaternion.Euler(0, 0, 90);
                Box(pivot, "RadioVisible", V(side * .23f, 0, 0), V(.035f, .35f, .06f), chrome);
                list.Add(pivot);
            }
            return list.ToArray();
        }
        private static void Pin(Transform parent, Vector3 position, float width)
        {
            Transform pin = Cylinder(parent, "Pasador", position, V(.25f, width * .5f, .25f), steel);
            pin.localRotation = Quaternion.Euler(0, 0, 90);
        }
        private static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
        private static Transform Pivot(Transform parent, string name, Vector3 position)
        {
            var o = new GameObject(name);
            o.transform.SetParent(parent, false);
            o.transform.localPosition = position;
            return o.transform;
        }
        private static Transform Box(Transform p, string n, Vector3 pos, Vector3 size, Material mat)
        { return Part(p, n, pos, size, mat, PrimitiveType.Cube); }
        private static Transform Cylinder(Transform p, string n, Vector3 pos, Vector3 size, Material mat)
        { return Part(p, n, pos, size, mat, PrimitiveType.Cylinder); }
        private static Transform Part(Transform p, string n, Vector3 pos, Vector3 size, Material mat, PrimitiveType kind)
        {
            GameObject o = GameObject.CreatePrimitive(kind);
            o.name = n;
            Object.DestroyImmediate(o.GetComponent<Collider>());
            o.transform.SetParent(p, false);
            o.transform.localPosition = pos;
            o.transform.localScale = size;
            o.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return o.transform;
        }
        private static Material Mat(string name, Color color, float metal, Shader shader, bool glow = false)
        {
            string path = Folder + "/" + name + ".mat";
            Material found = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (found != null) return found;
            Material m = new Material(shader) { name = name, enableInstancing = true };
            m.color = color;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", .38f);
            if (glow && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", color * 2f);
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
    }
}
