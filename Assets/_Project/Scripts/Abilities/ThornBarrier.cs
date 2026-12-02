using UnityEngine;

namespace ExtincionInversa.Abilities
{
    public class ThornBarrier : MonoBehaviour
    {
        [Header("Barrera")]
        [SerializeField] private GameObject barrierPrefab;
        [SerializeField] private Transform spawnPoint;

        public bool Activate()
        {
            if (barrierPrefab == null)
            {
                Debug.LogWarning($"[ThornBarrier] No se asignó 'Barrier Prefab' en {gameObject.name}.");
                return false;
            }

            Vector3 spawnPosition = spawnPoint != null ? spawnPoint.position : transform.position;
            Instantiate(barrierPrefab, spawnPosition, transform.rotation);
            ForestSfx.Play("thorn_grow",spawnPosition,.48f,45);

            Debug.Log("[ThornBarrier] Barrera de espinas invocada.");
            return true;
        }
    }
}
