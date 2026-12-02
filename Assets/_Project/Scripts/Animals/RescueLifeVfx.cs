using UnityEngine;
using ExtincionInversa.Player;

namespace ExtincionInversa.Animals
{
    [DisallowMultipleComponent]
    public sealed class RescueLifeVfx : MonoBehaviour
    {
        const float Duration = 1.15f;
        const int Points = 28;
        readonly LineRenderer[] trails = new LineRenderer[2];
        Material material;
        PlayerHealth health;
        CharacterController body;
        float remaining;
        public bool IsShowing => remaining > 0f;

        void Awake()
        {
            health = GetComponent<PlayerHealth>();
            body = GetComponent<CharacterController>();
        }

        public void PlayRecovery(float recovered)
        {
            if (recovered <= 0f || !health || health.IsDead) return;
            if (!material)
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (!shader) return;
                material = new Material(shader) { name = "Gratitud_Savia_Runtime" };
                material.SetColor("_BaseColor", new Color(.45f, 2.6f, .7f, 1));
                for (int i = 0; i < trails.Length; i++)
                {
                    var child = new GameObject("Gratitud_Espiral_" + i);
                    child.transform.SetParent(transform, false);
                    var line = child.AddComponent<LineRenderer>();
                    trails[i] = line;
                    line.sharedMaterial = material;
                    line.useWorldSpace = true;
                    line.positionCount = Points;
                    line.numCapVertices = 3;
                    line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    line.receiveShadows = false;
                    line.widthCurve = new AnimationCurve(new Keyframe(0, 0), new Keyframe(.25f, 1), new Keyframe(.75f, 1), new Keyframe(1, 0));
                }
            }
            remaining = Duration;
            Draw();
        }

        void Update()
        {
            if (!health || health.IsDead) remaining = 0f;
            if (Time.timeScale > 0f) remaining = Mathf.Max(0f, remaining - Time.deltaTime);
            Draw();
        }

        void Draw()
        {
            bool visible = remaining > 0f && Time.timeScale > 0f && isActiveAndEnabled;
            float phase = 1f - remaining / Duration;
            float envelope = Mathf.Sin(Mathf.Clamp01(phase) * Mathf.PI);
            Vector3 feet = body ? new Vector3(body.bounds.center.x, body.bounds.min.y + .08f, body.bounds.center.z) : transform.position;
            float height = body ? Mathf.Clamp(body.bounds.size.y, 1.3f, 2.8f) : 1.8f;
            for (int ribbon = 0; ribbon < trails.Length; ribbon++)
            {
                var line = trails[ribbon];
                if (!line) continue;
                line.enabled = visible;
                if (!visible) continue;
                line.widthMultiplier = .035f * envelope;
                for (int j = 0; j < Points; j++)
                {
                    float t = j / (float)(Points - 1);
                    float angle = (phase * 1.5f + t * .65f) * Mathf.PI * 2f + ribbon * Mathf.PI;
                    float radius = .48f + .14f * Mathf.Sin(t * Mathf.PI);
                    float y = (phase * .55f + t * .45f) * height;
                    line.SetPosition(j, feet + new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius));
                }
            }
        }

        void OnDisable() { remaining = 0f; foreach (var line in trails) if (line) line.enabled = false; }
        void OnDestroy()
        {
            foreach (var line in trails) if (line) Destroy(line.gameObject);
            if (material) Destroy(material);
        }
    }
}
