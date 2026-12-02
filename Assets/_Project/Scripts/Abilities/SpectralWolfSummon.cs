using UnityEngine;

namespace ExtincionInversa.Abilities
{
    public class SpectralWolfSummon : MonoBehaviour
    {
        [Header("Invocación")]
        [SerializeField] private GameObject wolfPrefab;
        [SerializeField] private Transform spawnPoint;

        public bool Activate()
        {
            if (wolfPrefab == null)
            {
                Debug.LogWarning($"[SpectralWolfSummon] No se asignó 'Wolf Prefab' en {gameObject.name}.");
                return false;
            }

            Vector3 spawnPosition = spawnPoint != null ? spawnPoint.position : transform.position;
            var agent = wolfPrefab.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (agent == null) return false;
            var filter = new UnityEngine.AI.NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (!UnityEngine.AI.NavMesh.SamplePosition(spawnPosition, out var hit, 2f, filter)) return false;
            spawnPosition = hit.position;
            var wolf = Instantiate(wolfPrefab, spawnPosition, transform.rotation);
            ForestSfx.Attach(wolf);
            ForestSfx.Play("wolf_summon",spawnPosition,.48f,40);

            Debug.Log("[SpectralWolfSummon] Lobo espectral invocado.");
            return true;
        }
    }
}
