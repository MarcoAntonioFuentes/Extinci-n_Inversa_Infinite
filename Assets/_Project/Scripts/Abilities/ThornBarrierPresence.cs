using UnityEngine;

namespace ExtincionInversa.Abilities
{
    [DisallowMultipleComponent]
    public sealed class ThornBarrierPresence : MonoBehaviour
    {
        Transform roots;
        Vector3 originalScale;
        Renderer sap;
        MaterialPropertyBlock properties;
        Color emission;
        ParticleSystem sparks;
        Material sparkMaterial;
        float born, duration, impact;
        public void Initialize(float lifetime)
        {
            born = Time.time;
            duration = Mathf.Max(.1f, lifetime);
            roots = transform.Find("ZarzaAncestral");
            if (roots)
            {
                originalScale = roots.localScale;
                var branch = roots.Find("SaviaLuminosa");
                if (branch) sap = branch.GetComponent<Renderer>();
            }
            properties = new MaterialPropertyBlock();
            if (sap && sap.sharedMaterial && sap.sharedMaterial.HasProperty("_EmissionColor"))
                emission = sap.sharedMaterial.GetColor("_EmissionColor");
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader)
            {
                sparkMaterial = new Material(shader);
                sparkMaterial.SetColor("_BaseColor", new Color(.45f, 2.4f, .6f, 1));
                var child = new GameObject("Savia_Impactos");
                child.transform.SetParent(transform, false);
                sparks = child.AddComponent<ParticleSystem>();
                sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = sparks.main;
                main.playOnAwake = false; main.loop = false; main.duration = 1f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(.25f, .6f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(.6f, 1.8f);
                main.startSize = new ParticleSystem.MinMaxCurve(.025f, .07f);
                main.maxParticles = 96; main.gravityModifier = .25f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.scalingMode = ParticleSystemScalingMode.Shape;
                var em = sparks.emission; em.enabled = false;
                var shape = sparks.shape; shape.enabled = false;
                sparks.GetComponent<ParticleSystemRenderer>().sharedMaterial = sparkMaterial;
            }
            ApplyVisual();
        }
        public void BlockImpact(Vector3 position)
        {
            impact = 1f;
            if (!sparks) return;
            // Reuse a single particle system for every hit on this barrier.
            for (int i = 0; i < 18; i++)
            {
                var velocity = Random.insideUnitSphere * 1.5f;
                velocity.y = Mathf.Abs(velocity.y) + .5f;
                var emit = new ParticleSystem.EmitParams { position = position, velocity = velocity };
                sparks.Emit(emit, 1);
            }
            if (!sparks.isPlaying) sparks.Play();
        }
        void Update()
        {
            if (Time.timeScale <= 0f) return;
            impact = Mathf.MoveTowards(impact, 0f, Time.deltaTime * 3f);
            ApplyVisual();
        }
        void ApplyVisual()
        {
            float age = Time.time - born;
            float growth = Mathf.SmoothStep(.015f, 1f, Mathf.Clamp01(age / .4f));
            float exit = Mathf.SmoothStep(.015f, 1f, Mathf.Clamp01((duration - age) / .6f));
            if (roots) roots.localScale = new Vector3(originalScale.x, originalScale.y * Mathf.Min(growth, exit), originalScale.z);
            if (sap)
            {
                sap.GetPropertyBlock(properties);
                properties.SetColor("_EmissionColor", emission * (.85f + .15f * Mathf.Sin(age * 4f) + impact * 1.8f));
                sap.SetPropertyBlock(properties);
            }
        }
        void OnDestroy() { if (sparkMaterial) Destroy(sparkMaterial); }
    }
}
