using System.Collections.Generic;
using UnityEngine;
using ExtincionInversa.Enemies;

namespace ExtincionInversa.Abilities
{
    public class ThornBarrierZone : MonoBehaviour
    {
        [Header("Duración")]
        [SerializeField] private float lifetime = 8f;

        private readonly Dictionary<EnemyAI, HashSet<Collider>> _contacts = new Dictionary<EnemyAI, HashSet<Collider>>();
        private readonly List<EnemyAI> _released = new List<EnemyAI>();
        private float _nextCleanup;
        private float _nextBlockSound;
        private ThornBarrierPresence presence;

        private void Start()
        {
            presence = gameObject.AddComponent<ThornBarrierPresence>();
            presence.Initialize(lifetime);
            Destroy(gameObject, lifetime);
            StartCoroutine(FadeSound());
        }

        private System.Collections.IEnumerator FadeSound()
        {
            yield return new WaitForSeconds(Mathf.Max(0,lifetime-.65f));
            ForestSfx.Play("thorn_fade",transform.position,.25f,110);
        }

        private void OnTriggerEnter(Collider other) { TrackContact(other); }
        private void OnTriggerStay(Collider other) { TrackContact(other); }

        private void TrackContact(Collider other)
        {
            if (!isActiveAndEnabled || !other || !other.enabled) return;
            var enemy = other.GetComponentInParent<EnemyAI>();
            if (!enemy) return;
            if (_contacts.TryGetValue(enemy, out var contacts)) { contacts.Add(other); return; }
            _contacts.Add(enemy, new HashSet<Collider> { other });
            enemy.SetBlockedByBarrier(this, true);
            if (presence) presence.BlockImpact(other.ClosestPoint(transform.position));
            if (Time.time >= _nextBlockSound)
            {
                _nextBlockSound = Time.time + .2f;
                ForestSfx.Play("thorn_block", other.bounds.center, .32f, 100);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            // Use recorded ownership even if the collider was reparented.
            _released.Clear();
            foreach (var entry in _contacts)
                if (entry.Value.Remove(other) && entry.Value.Count == 0) _released.Add(entry.Key);
            foreach (var enemy in _released) ReleaseEnemy(enemy);
        }

        private void Update()
        {
            if (Time.timeScale <= 0f || Time.time < _nextCleanup) return;
            _nextCleanup = Time.time + .25f;
            _released.Clear();
            foreach (var entry in _contacts)
            {
                entry.Value.RemoveWhere(c => !c || !c.enabled || !c.gameObject.activeInHierarchy);
                if (!entry.Key || entry.Value.Count == 0) _released.Add(entry.Key);
            }
            foreach (var enemy in _released) ReleaseEnemy(enemy);
        }

        private void ReleaseEnemy(EnemyAI enemy)
        {
            if (_contacts.Remove(enemy) && enemy) enemy.SetBlockedByBarrier(this, false);
        }

        private void OnDisable()
        {
            foreach (var enemy in _contacts.Keys)
                if (enemy) enemy.SetBlockedByBarrier(this, false);
            _contacts.Clear();
        }
    }
}
