using UnityEngine;
using UnityEngine.AI;

[DisallowMultipleComponent]
public class FaunaRescateVisual : MonoBehaviour
{
    [Header("Objeto principal del animal")]
    public Transform animalRoot;
    public NavMeshAgent agent;

    [Header("Huida después del rescate")]
    public bool iniciarHuida = true;
    public float velocidadHuida = 4f;
    public float distanciaHuida = 7f;

    [Header("Animación")]
    public float longitudPaso = 2f;

    [Range(0f, 40f)]
    public float amplitudPatas = 18f;

    public bool saltosDeConejo;

    [Header("Articulaciones")]
    [Range(0f, 65f)]
    public float flexionRodillas = 35f;

    [Range(0f, 1f)]
    public float estabilizarPies = 0.85f;

    private readonly string[] nombresPatas =
    {
        "FrontL", "FrontR", "HindL", "HindR"
    };

    private Transform[] patas;
    private Transform[] rodillas;
    private Transform[] pies;

    private Quaternion[] rotacionPata;
    private Quaternion[] rotacionRodilla;
    private Quaternion[] rotacionPie;
    private Quaternion[] orientacionPieEnModelo;

    private Vector3 posicionAnterior;
    private Transform origenAnterior;

    public float LocomotionPhase => fase;
    public float LocomotionWeight => intensidad;
    Transform cabeza, cola;
    Quaternion cabezaBase, colaBase;
    private bool liberado;
    private float fase;
    private float intensidad;
    private float relojReposo;
    private float pesoReposo;
    private float ritmoReposo;
    private float desfaseReposo;

    private void Awake()
    {
        // Local clocks avoid identical poses without consuming the gameplay random stream.
        uint seed = unchecked((uint)GetInstanceID() * 2654435761u);
        desfaseReposo = (seed % 1009u) / 1009f * 14f;
        relojReposo = desfaseReposo;
        ritmoReposo = .85f + ((seed >> 12) % 101u) / 100f * .3f;
        if (animalRoot == null)
            animalRoot = transform.parent;

        if (animalRoot != null && agent == null)
            agent = animalRoot.GetComponent<NavMeshAgent>();

        patas = new Transform[4];
        rodillas = new Transform[4];
        pies = new Transform[4];

        rotacionPata = new Quaternion[4];
        rotacionRodilla = new Quaternion[4];
        rotacionPie = new Quaternion[4];
        orientacionPieEnModelo = new Quaternion[4];

        Transform[] hijos =
            GetComponentsInChildren<Transform>(true);

        for (int i = 0; i < nombresPatas.Length; i++)
        {
            patas[i] = Buscar(hijos, nombresPatas[i]);

            rodillas[i] = Buscar(
                hijos, nombresPatas[i] + "Lower"
            );

            pies[i] = Buscar(
                hijos, nombresPatas[i] + "Paw"
            );

            rotacionPata[i] = patas[i] != null
                ? patas[i].localRotation
                : Quaternion.identity;

            rotacionRodilla[i] = rodillas[i] != null
                ? rodillas[i].localRotation
                : Quaternion.identity;

            rotacionPie[i] = pies[i] != null
                ? pies[i].localRotation
                : Quaternion.identity;

            orientacionPieEnModelo[i] = pies[i] != null
                ? Quaternion.Inverse(transform.rotation) *
                  pies[i].rotation
                : Quaternion.identity;
        }

        cabeza = Buscar(hijos, "Head"); cola = Buscar(hijos, "Tail");
        cabezaBase = cabeza ? cabeza.localRotation : Quaternion.identity;
        colaBase = cola ? cola.localRotation : Quaternion.identity;
        origenAnterior = animalRoot;

        posicionAnterior = animalRoot != null
            ? animalRoot.position
            : transform.position;
    }

    private static Transform Buscar(
        Transform[] elementos, string nombre)
    {
        foreach (Transform elemento in elementos)
        {
            if (elemento.name == nombre)
                return elemento;
        }

        return null;
    }

    // Conserva la conexión con el sistema de rescate.
    public void Liberar()
    {
        if (liberado)
            return;

        liberado = true;

        if (animalRoot != null)
            posicionAnterior = animalRoot.position;

        if (iniciarHuida)
            IniciarHuida();
    }

    private void IniciarHuida()
    {
        if (agent == null && animalRoot != null)
            agent = animalRoot.GetComponent<NavMeshAgent>();

        if (agent == null ||
            !agent.enabled ||
            !agent.isOnNavMesh)
        {
            Debug.LogWarning(
                "[Fauna] La huida necesita un NavMeshAgent " +
                "activo y colocado sobre el NavMesh.",
                this
            );
            return;
        }

        Vector3 direccion = animalRoot != null
            ? animalRoot.forward
            : transform.forward;

        GameObject jugador =
            GameObject.FindGameObjectWithTag("Player");

        if (jugador != null)
        {
            direccion = agent.transform.position -
                        jugador.transform.position;
        }

        direccion.y = 0f;

        if (direccion.sqrMagnitude < 0.01f)
            direccion = Vector3.forward;

        direccion.Normalize();

        for (int intento = 0; intento < 6; intento++)
        {
            float angulo = intento == 0
                ? 0f
                : (intento % 2 == 0 ? 1f : -1f) *
                  Mathf.Ceil(intento / 2f) * 35f;

            Vector3 salida =
                Quaternion.Euler(0f, angulo, 0f) *
                direccion;

            Vector3 destino = agent.transform.position +
                              salida * distanciaHuida;

            NavMeshHit hit;

            if (!NavMesh.SamplePosition(
                    destino, out hit, 2f, agent.areaMask))
            {
                continue;
            }

            NavMeshPath ruta = new NavMeshPath();

            if (!agent.CalculatePath(hit.position, ruta) ||
                ruta.status != NavMeshPathStatus.PathComplete)
            {
                continue;
            }

            agent.speed = Mathf.Max(0.1f, velocidadHuida);
            agent.isStopped = false;
            agent.SetPath(ruta);
            return;
        }

        Debug.LogWarning(
            "[Fauna] No se encontró una ruta de salida.",
            this
        );
    }

    private void LateUpdate()
    {
        if (animalRoot == null || Time.timeScale <= 0f || Time.deltaTime <= 0f)
            return;

        if (origenAnterior != animalRoot)
        {
            origenAnterior = animalRoot;
            posicionAnterior = animalRoot.position;
            intensidad = 0f;
        }

        Vector3 posicion = animalRoot.position;
        Vector3 movimiento = posicion - posicionAnterior;
        posicionAnterior = posicion;
        movimiento.y = 0f;

        float velocidad =
            liberado ? movimiento.magnitude / Time.deltaTime : 0f;

        // Ignora saltos de posición por aparición o teletransporte.
        if (velocidad > 25f)
        {
            velocidad = 0f;
            intensidad = 0f;
        }

        if (velocidad < 0.04f)
            velocidad = 0f;

        float objetivo = Mathf.Clamp01(
            velocidad / Mathf.Max(0.1f, velocidadHuida)
        );

        intensidad = Mathf.Lerp(
            intensidad,
            objetivo,
            1f - Mathf.Exp(-12f * Time.deltaTime)
        );

        if (velocidad == 0f && intensidad < 0.001f)
            intensidad = 0f;

        fase = Mathf.Repeat(
            fase +
            velocidad * Time.deltaTime * Mathf.PI * 2f /
            Mathf.Max(0.2f, longitudPaso),
            Mathf.PI * 2f
        );

        for (int i = 0; i < patas.Length; i++)
        {
            AnimarPata(i);
        }
        AnimarReposo(velocidad);
    }

    private void AnimarReposo(float velocidad)
    {
        if (Time.timeScale <= 0f || Time.deltaTime <= 0f) return;
        relojReposo += Time.deltaTime * ritmoReposo;
        float objetivoReposo = liberado && velocidad < .08f ? 1f - intensidad : 0f;
        pesoReposo = Mathf.Lerp(pesoReposo, objetivoReposo, 1f - Mathf.Exp(-5f * Time.deltaTime));
        float ciclo = Mathf.Repeat(relojReposo, 14f);
        float olfateo = ciclo > 3f && ciclo < 6.5f ? Mathf.Pow(Mathf.Sin((ciclo - 3f) / 3.5f * Mathf.PI), 2f) : 0f;
        float reposo = 1f - intensidad;
        float inclinacion = (saltosDeConejo ? 9f : 15f) * olfateo * pesoReposo;
        float mirada = Mathf.Sin(relojReposo * .65f) * 7f * reposo * (1f - olfateo * pesoReposo * .7f);
        if (cabeza)
        {
            Quaternion pose = cabezaBase * Quaternion.Euler(
                Mathf.Sin(relojReposo * 1.6f) * 2f * reposo - Mathf.Sin(fase) * 3f * intensidad + inclinacion,
                mirada, Mathf.Sin(relojReposo * .43f) * 1.5f * reposo);
            cabeza.localRotation = Quaternion.Slerp(cabeza.localRotation, pose, 1f - Mathf.Exp(-10f * Time.deltaTime));
        }
        if (cola) cola.localRotation = colaBase * Quaternion.Euler(
            Mathf.Sin(fase) * 8f * intensidad, Mathf.Sin(relojReposo * 2.1f) * 5f, 0f);
    }

    private void AnimarPata(int i)
    {
        if (patas[i] == null)
            return;

        bool delantera = i < 2;
        float desfase;

        if (saltosDeConejo)
        {
            // Delanteras juntas y traseras en fase opuesta.
            desfase = delantera ? 0f : Mathf.PI;
        }
        else
        {
            // Trote diagonal con pequeño desfase trasero.
            switch (i)
            {
                case 0:
                    desfase = 0f;
                    break;

                case 1:
                    desfase = Mathf.PI;
                    break;

                case 2:
                    desfase = Mathf.PI + 0.30f;
                    break;

                default:
                    desfase = 0.30f;
                    break;
            }
        }

        float ciclo = fase + desfase;
        LocomotionCycle.Sample(ciclo, out float paso, out float flexion);
        float oscilacion = -paso;

        // La pata avanza y retrocede desde la cadera.
        float anguloSuperior =
            -oscilacion * amplitudPatas * intensidad;

        patas[i].localRotation =
            rotacionPata[i] *
            Quaternion.Euler(anguloSuperior, 0f, 0f);

        // Flexiona durante la mitad de recuperación del paso.
        // La flexión alcanza su máximo cerca del centro,
        // en lugar de mantener la pata rígida.
        float elevacion = flexion;

        float anguloRodilla =
            elevacion *
            flexionRodillas *
            intensidad *
            (delantera ? 1f : 0.8f);

        if (rodillas[i] != null)
        {
            rodillas[i].localRotation =
                rotacionRodilla[i] *
                Quaternion.Euler(anguloRodilla, 0f, 0f);
        }

        if (pies[i] != null)
        {
            // Primero calcula la orientación natural de la cadena.
            pies[i].localRotation = rotacionPie[i];

            Quaternion orientacionNatural =
                pies[i].rotation;

            // Después reduce la inclinación excesiva de la pezuña.
            Quaternion orientacionEstable =
                transform.rotation *
                orientacionPieEnModelo[i];

            pies[i].rotation = Quaternion.Slerp(
                orientacionNatural,
                orientacionEstable,
                estabilizarPies * intensidad
            );
        }
    }

    private void OnDisable()
    {
        pesoReposo = 0f;
        if(cabeza)cabeza.localRotation=cabezaBase;
        if(cola)cola.localRotation=colaBase;
        if (patas == null)
            return;

        for (int i = 0; i < patas.Length; i++)
        {
            if (patas[i] != null)
                patas[i].localRotation = rotacionPata[i];

            if (rodillas[i] != null)
                rodillas[i].localRotation = rotacionRodilla[i];

            if (pies[i] != null)
                pies[i].localRotation = rotacionPie[i];
        }
    }

    [ContextMenu("Probar liberación — solo en Play")]
    private void ProbarLiberacion()
    {
        if (Application.isPlaying)
            Liberar();
    }
}
