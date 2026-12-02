using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ExtincionInversa.Combat
{
    [RequireComponent(typeof(Enemies.EnemyHealth))]
    public class PurificationSystem : MonoBehaviour
    {
        [Header("Prefab de reemplazo (placeholder)")]
        [SerializeField] private GameObject vegetationPlaceholderPrefab;
        [Header("Modelo visible del cazador")]
        [Tooltip("Arrastra Rastreador_Visual o Quebrantador_Visual, NO la capsula.")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private bool growVegetation = true;
        [Header("Tiempos de cada fase (segundos)")]
        [SerializeField] private float rootsPhaseDuration = .5f;
        [SerializeField] private float mossPhaseDuration = .5f;
        [SerializeField] private float flowersPhaseDuration = .4f;
        [SerializeField] private float absorptionPhaseDuration = .5f;
        [Header("Radio de restauración notificado al Ecosistema")]
        [SerializeField] private float restorationRadius = 5f;

        public static event Action<Vector3, float> OnPurificationComplete;
        static readonly Color RootsColor = new Color(.36f, .25f, .1f);
        static readonly Color MossColor = new Color(.2f, .5f, .2f);
        static readonly Color FlowersColor = new Color(.9f, .85f, .3f);
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly int HdrEmissionId = Shader.PropertyToID("_EmissiveColor");
        Enemies.EnemyHealth _enemyHealth;
        bool _sequenceStarted;
        Coroutine _sequence;
        CazadorPurificationGrowth _growth;
        Vector3 _completionPosition;
        readonly List<Surface> _surfaces = new List<Surface>();
        class Surface
        {
            public Renderer renderer;
            public int slot, colorProperty;
            public bool emission, hdrEmission;
            public Color color, startColor;
            public MaterialPropertyBlock block;
        }

        void Awake() { _enemyHealth = GetComponent<Enemies.EnemyHealth>(); }
        void OnEnable() { _enemyHealth.OnFullyPurified += HandleFullyPurified; }
        void OnDisable()
        {
            if (_enemyHealth != null) _enemyHealth.OnFullyPurified -= HandleFullyPurified;
            // Stop explicitly if just this component is disabled (coroutines otherwise continue).
            if (_sequence != null) { StopCoroutine(_sequence); _sequence = null; }
        }
        void ResolveVisual()
        {
            if (visualRoot != null) return;
            foreach (Transform candidate in GetComponentsInChildren<Transform>(true))
            {
                string n = candidate.name.ToLowerInvariant();
                if ((n.Contains("rastreador") || n.Contains("quebrantador")) && n.Contains("visual"))
                { visualRoot = candidate; break; }
            }
            // Fallback supports the original capsule, but explicit assignment is preferred.
            if (visualRoot == null)
            {
                visualRoot = transform;
                Debug.LogWarning("[PurificationSystem] Asigna Visual Root al hijo del cazador para limitar los efectos a su modelo.", this);
            }
        }
        void CacheSurfaces()
        {
            _surfaces.Clear();
            foreach (Renderer r in visualRoot.GetComponentsInChildren<Renderer>(true))
            {
                if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                Material[] materials = r.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material m = materials[i];
                    if (!m) continue;
                    int id = m.HasProperty(BaseColorId) ? BaseColorId : ColorId;
                    if (!m.HasProperty(id)) continue;
                    var block = new MaterialPropertyBlock();
                    r.GetPropertyBlock(block, i);
                    if (block.isEmpty) r.GetPropertyBlock(block);
                    Color c = block.HasProperty(id) ? block.GetColor(id) : m.GetColor(id);
                    _surfaces.Add(new Surface
                    {
                        renderer = r,
                        slot = i,
                        colorProperty = id,
                        color = c,
                        block = block,
                        emission = m.HasProperty(EmissionId),
                        hdrEmission = m.HasProperty(HdrEmissionId)
                    });
                }
            }
        }
        void StopVisualAnimations()
        {
            // No assembly dependency on the optional attack/walk scripts.
            foreach (MonoBehaviour behaviour in visualRoot.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!behaviour || behaviour == this) continue;
                if (behaviour.GetType().Name == "CazadorAttackVisual") behaviour.enabled = false;
            }
            foreach (MonoBehaviour behaviour in visualRoot.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!behaviour || behaviour == this) continue;
                if (behaviour.GetType().Name == "CazadorWalk" || behaviour.GetType().Name == "CharacterMotionPresence" || behaviour.GetType().Name == "FootContactBody") behaviour.enabled = false;
            }
        }
        void HandleFullyPurified()
        {
            if (_sequenceStarted) return;
            _sequenceStarted = true;
            _completionPosition = FindGroundPosition(transform.position);
            ResolveVisual();
            StopVisualAnimations();
            CacheSurfaces();
            if (growVegetation)
            {
                _growth = visualRoot.GetComponent<CazadorPurificationGrowth>();
                if (!_growth) _growth = visualRoot.gameObject.AddComponent<CazadorPurificationGrowth>();
                _growth.Build();
            }
            _sequence = StartCoroutine(PurificationSequence());
        }
        IEnumerator PurificationSequence()
        {
            Vector3 originalScale = visualRoot.localScale;
            yield return Phase(RootsColor, originalScale, rootsPhaseDuration, 0);
            yield return Phase(MossColor, originalScale * 1.1f, mossPhaseDuration, 1);
            yield return Phase(FlowersColor, visualRoot.localScale, flowersPhaseDuration, 2);
            yield return Absorb(absorptionPhaseDuration);
            if (vegetationPlaceholderPrefab)
            {
                var tree = Instantiate(vegetationPlaceholderPrefab, _completionPosition, Quaternion.identity);
                // Imported trees can have an offset pivot. Align actual geometry, including LODs.
                float bottom = float.PositiveInfinity;
                foreach(var renderer in tree.GetComponentsInChildren<Renderer>(true))
                    if(renderer is MeshRenderer || renderer is SkinnedMeshRenderer)
                        bottom = Mathf.Min(bottom,renderer.bounds.min.y);
                if(!float.IsInfinity(bottom))tree.transform.position += Vector3.up*(_completionPosition.y-.025f-bottom);
            }
            else
                Debug.LogWarning("[PurificationSystem] Falta Vegetation Placeholder Prefab: no aparecera la bolita verde.", this);

            Debug.Log($"[PurificationSystem] Secuencia completa en {gameObject.name}. Notificando restauración en radio {restorationRadius}.");
            _sequence = null;
            ForestSfx.Play("purified",_completionPosition,.62f,35);
            // Cleanup still happens if an external ecosystem listener throws.
            try { OnPurificationComplete?.Invoke(_completionPosition, restorationRadius); }
            finally { Destroy(gameObject); }
        }
        Vector3 FindGroundPosition(Vector3 position)
        {
            var hits=Physics.RaycastAll(position+Vector3.up*3,Vector3.down,100,~0,QueryTriggerInteraction.Ignore);
            Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
            RaycastHit? fallback=null;
            foreach(var hit in hits)
            {
                var c=hit.collider;
                if(hit.normal.y<.5f||c.transform.IsChildOf(transform)||c.GetComponentInParent<Enemies.EnemyHealth>()||c.GetComponentInParent<CharacterController>()||c.GetComponentInParent<UnityEngine.AI.NavMeshAgent>())continue;
                if(c is TerrainCollider || c.name.StartsWith("Ground",StringComparison.OrdinalIgnoreCase))return hit.point;
                if(!fallback.HasValue)fallback=hit;
            }
            return fallback.HasValue?fallback.Value.point:position;
        }
        IEnumerator Phase(Color targetColor, Vector3 targetScale, float duration, int phase)
        {
            foreach (Surface s in _surfaces) s.startColor = s.color;
            Vector3 initialScale = visualRoot.localScale;
            if (duration <= 0)
            { ApplyPhase(targetColor, targetScale, initialScale, 1, phase); yield break; }
            float elapsed = 0;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                ApplyPhase(targetColor, targetScale, initialScale, t, phase);
                yield return null;
            }
            ApplyPhase(targetColor, targetScale, initialScale, 1, phase);
        }
        void ApplyPhase(Color target, Vector3 targetScale, Vector3 initialScale, float t, int phase)
        {
            foreach (Surface s in _surfaces)
            {
                if (!s.renderer) continue;
                s.color = Color.Lerp(s.startColor, target, t);
                s.block.SetColor(s.colorProperty, s.color);
                // Remove the amber lens glow so the vegetation color is visible.
                if (s.emission) s.block.SetColor(EmissionId, Color.black);
                if (s.hdrEmission) s.block.SetColor(HdrEmissionId, Color.black);
                s.renderer.SetPropertyBlock(s.block, s.slot);
            }
            visualRoot.localScale = Vector3.Lerp(initialScale, targetScale, t);
            if (_growth) _growth.SetPhase(phase, t);
        }
        IEnumerator Absorb(float duration)
        {
            Vector3 start = visualRoot.localScale;
            float elapsed = 0;
            while (duration > 0 && elapsed < duration)
            {
                elapsed += Time.deltaTime;
                visualRoot.localScale = Vector3.Lerp(start, Vector3.zero, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }
            visualRoot.localScale = Vector3.zero;
        }
    }
}
