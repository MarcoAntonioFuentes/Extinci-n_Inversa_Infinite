using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ExtincionInversa.Ecosystem;

namespace ExtincionInversa.Visuals
{
    // Scene-specific art direction. Asset materials and profiles remain unchanged in Play.
    public sealed class BosqueRenacerVisual : MonoBehaviour
    {
        [SerializeField] private Transform forestRoot;
        [SerializeField] private Volume atmosphere;
        [SerializeField] private Light sun;
        [SerializeField] private Light fill;
        [SerializeField] private Material sky;
        [SerializeField, Range(.1f, 1f)] private float fullRestoration = .8f;
        public float VisualRestoration { get; private set; }
        private EcosystemManager ecosystem;
        private Material runtimeSky, previousSky, moteMaterial;
        private Texture2D moteTexture;
        private VolumeProfile runtimeProfile;
        private ColorAdjustments grading;
        private Bloom bloom;
        private Vignette vignette;
        private WhiteBalance whiteBalance;
        private ParticleSystem motes, pulse;
        private float tick;
        private readonly Light[] restorationLights = new Light[2];
        private readonly float[] restorationFlash = new float[2];
        private int nextRestorationLight;
        private float RestorationGoal => Mathf.Max(.01f, ecosystem != null ? ecosystem.VictoryThreshold : fullRestoration);
        private bool initialized;
        private readonly List<Plant> plants = new List<Plant>();
        private MaterialPropertyBlock block;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int Cutoff = Shader.PropertyToID("_Cutoff");
        private sealed class Surface
        {
            public Renderer renderer;
            public int slot;
            public Color healthy;
            public bool leaves;
        }
        private sealed class Plant
        {
            public Transform root;
            public Vector3 scale;
            public float delay, life;
            public bool lowPlant;
            public readonly List<Surface> surfaces = new List<Surface>();
        }
        private void Start()
        {
            block = new MaterialPropertyBlock();
            if (forestRoot == null || atmosphere == null || sky == null || sun == null)
            {
                Debug.LogError("[BosqueRenacerVisual] Faltan referencias del bosque.", this);
                enabled = false;
                return;
            }
            previousSky = RenderSettings.skybox;
            runtimeSky = new Material(sky);
            RenderSettings.skybox = runtimeSky;
            runtimeProfile = atmosphere.profile;
            runtimeProfile.TryGet(out grading);
            runtimeProfile.TryGet(out bloom);
            runtimeProfile.TryGet(out vignette);
            runtimeProfile.TryGet(out whiteBalance);
            foreach (Transform child in forestRoot)
            {
                if (!(child.name.StartsWith("Arbol_") || child.name.StartsWith("Arbusto_") || child.name.StartsWith("Hierba_") || child.name.StartsWith("Roca_"))) continue;
                var plant = new Plant { root = child, scale = child.localScale,
                    lowPlant = child.name.StartsWith("Arbusto_") || child.name.StartsWith("Hierba_"),
                    delay = Mathf.Repeat(Mathf.Abs(child.position.x * .037f + child.position.z * .013f), .22f) };
                foreach (var r in child.GetComponentsInChildren<Renderer>(true))
                {
                    var materials = r.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        var m = materials[i];
                        if (m == null || !m.HasProperty(BaseColor)) continue;
                        plant.surfaces.Add(new Surface { renderer = r, slot = i,
                            healthy = m.GetColor(BaseColor), leaves = m.name.StartsWith("Follaje_") });
                    }
                }
                plants.Add(plant);
            }
            CreateParticles();
            initialized = true;
            Connect();
            VisualRestoration = ecosystem != null ? Mathf.Clamp01(ecosystem.RestorationLevel / RestorationGoal) : 0f;
            Apply(0f, true);
        }
        private void Connect()
        {
            if (ecosystem != null || EcosystemManager.Instance == null) return;
            ecosystem = EcosystemManager.Instance;
            ecosystem.OnZoneRestored += ZoneRestored;
        }
        private void OnEnable() { if (initialized) Connect(); }
        private void OnDisable()
        {
            if (ecosystem != null) ecosystem.OnZoneRestored -= ZoneRestored;
            ecosystem = null;
        }
        private void LateUpdate()
        {
            if (!initialized) return;
            Connect();
            for (int i=0; i<restorationLights.Length; i++)
            {
                if (!restorationLights[i]) continue;
                restorationFlash[i]=Mathf.Max(0f,restorationFlash[i]-Time.unscaledDeltaTime);
                float fade=restorationFlash[i]/1.25f;
                restorationLights[i].intensity=2.4f*fade*fade;
                restorationLights[i].enabled=fade>0f;
            }
            float target = ecosystem != null ? Mathf.Clamp01(ecosystem.RestorationLevel / RestorationGoal) : 0f;
            VisualRestoration = Mathf.Lerp(VisualRestoration, target, 1f - Mathf.Exp(-2.5f * Time.unscaledDeltaTime));
            if (motes != null && Camera.main != null) motes.transform.position = Camera.main.transform.position + Camera.main.transform.forward * 8f;
            tick += Time.unscaledDeltaTime;
            if (tick < .05f) return;
            Apply(tick, false);
            tick = 0f;
        }
        private void Apply(float delta, bool immediate)
        {
            if (block == null) block = new MaterialPropertyBlock();
            float t = Mathf.SmoothStep(0f, 1f, VisualRestoration);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(.25f,.30f,.36f), new Color(.50f,.60f,.70f), t);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(.21f,.25f,.27f), new Color(.37f,.42f,.32f), t);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(.115f,.135f,.15f), new Color(.22f,.27f,.16f), t);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Color.Lerp(new Color(.25f,.28f,.31f), new Color(.60f,.72f,.69f), t);
            RenderSettings.fogDensity = Mathf.Lerp(.025f,.0065f,t);
            sun.color = Color.Lerp(new Color(.67f,.75f,.83f),new Color(1f,.90f,.72f),t);
            sun.intensity = Mathf.Lerp(.85f,1.4f,t);
            if (fill != null) { fill.intensity = Mathf.Lerp(.88f,.82f,t); fill.color = Color.Lerp(new Color(.72f,.79f,.88f),new Color(.83f,.91f,1f),t); }
            runtimeSky.SetColor("_SkyTint",Color.Lerp(new Color(.34f,.35f,.37f),new Color(.50f,.61f,.72f),t));
            runtimeSky.SetColor("_GroundColor",Color.Lerp(new Color(.17f,.18f,.19f),new Color(.36f,.40f,.28f),t));
            runtimeSky.SetFloat("_Exposure",Mathf.Lerp(.55f,1.15f,t));
            runtimeSky.SetFloat("_AtmosphereThickness",Mathf.Lerp(1.7f,.95f,t));
            if (grading != null) { grading.saturation.Override(Mathf.Lerp(-52f,0f,t)); grading.postExposure.Override(Mathf.Lerp(.3f,.25f,t)); grading.contrast.Override(Mathf.Lerp(10f,12f,t)); }
            if (bloom != null) { bloom.intensity.Override(Mathf.Lerp(.18f,.32f,t)); bloom.threshold.Override(1.05f); bloom.scatter.Override(.55f); }
            if (vignette != null) vignette.intensity.Override(Mathf.Lerp(.18f,.12f,t));
            if (whiteBalance != null) whiteBalance.temperature.Override(Mathf.Lerp(-12f,3f,t));
            foreach (var plant in plants)
            {
                if (plant.root == null) continue;
                float life = Mathf.SmoothStep(0f,1f,Mathf.Clamp01((VisualRestoration-.04f-plant.delay)*1.5f));
                if (ecosystem != null)
                    foreach (var zone in ecosystem.RestoredZones)
                    {
                        var d = plant.root.position-zone.Position; d.y=0f;
                        float local = Mathf.Clamp01(1f-d.magnitude/Mathf.Max(1f,zone.Radius*2.8f));
                        life = Mathf.Max(life,local*.95f);
                    }
                plant.life = immediate ? life : Mathf.Lerp(plant.life,life,1f-Mathf.Exp(-delta*1.4f));
                if (plant.lowPlant) plant.root.localScale=plant.scale*Mathf.Lerp(.38f,1f,plant.life);
                foreach (var surface in plant.surfaces)
                {
                    if (surface.renderer == null) continue;
                    surface.renderer.GetPropertyBlock(block,surface.slot);
                    block.SetColor(BaseColor,Color.Lerp(new Color(.29f,.30f,.31f,1f),surface.healthy,plant.life));
                    if(surface.leaves) block.SetFloat(Cutoff,Mathf.Lerp(1.05f,.18f,Mathf.SmoothStep(0f,1f,plant.life)));
                    surface.renderer.SetPropertyBlock(block,surface.slot);
                    block.Clear();
                }
            }
            if(motes != null) {
                var main=motes.main;
                main.startColor=Color.Lerp(new Color(.44f,.49f,.53f,.22f),new Color(1f,.86f,.46f,.65f),t);
                var emission=motes.emission;emission.rateOverTime=Mathf.Lerp(3f,8f,t);
            }
        }
        private void CreateParticles()
        {
            var shader=Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if(shader==null)return;
            moteTexture=new Texture2D(32,32,TextureFormat.RGBA32,false);
            var pixels=new Color[1024];
            for(int y=0;y<32;y++)for(int x=0;x<32;x++) {
                float d=Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(16,16))/16f;
                pixels[y*32+x]=new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1f-d),3f));
            }
            moteTexture.SetPixels(pixels);moteTexture.Apply();
            moteMaterial=new Material(shader);moteMaterial.SetTexture("_BaseMap",moteTexture);
            moteMaterial.SetFloat("_Surface",1);moteMaterial.SetFloat("_Blend",0);
            moteMaterial.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);moteMaterial.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            moteMaterial.SetFloat("_ZWrite",0);moteMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");moteMaterial.renderQueue=3000;
            motes=MakeParticles("Polvo_y_Polen",120,true);
            var main=motes.main;main.startLifetime=new ParticleSystem.MinMaxCurve(6f,10f);main.startSpeed=.12f;main.startSize=new ParticleSystem.MinMaxCurve(.025f,.065f);
            var shape=motes.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(20,6,16);
            var velocity=motes.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;velocity.x=.12f;velocity.y=.08f;
            var emission=motes.emission;emission.rateOverTime=3f;motes.Play();
            pulse=MakeParticles("Destello_Restauracion",160,false);
            main=pulse.main;main.startLifetime=new ParticleSystem.MinMaxCurve(1.5f,3.2f);main.startSpeed=new ParticleSystem.MinMaxCurve(.6f,1.8f);main.startSize=new ParticleSystem.MinMaxCurve(.045f,.12f);main.startColor=new Color(.7f,1f,.38f,.85f);main.gravityModifier=-.04f;
            shape=pulse.shape;shape.shapeType=ParticleSystemShapeType.Hemisphere;shape.radius=1.5f;
            emission=pulse.emission;emission.enabled=false;
            for(int i=0;i<restorationLights.Length;i++)
            {
                var g=new GameObject("Luz_Renacer_"+i);g.transform.SetParent(transform,false);
                var light=g.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(.38f,1f,.5f);
                light.range=7f;light.shadows=LightShadows.None;light.enabled=false;restorationLights[i]=light;
            }
        }
        private ParticleSystem MakeParticles(string name,int limit,bool loop)
        {
            var g=new GameObject(name);g.transform.SetParent(transform,false);
            var ps=g.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;main.loop=loop;main.playOnAwake=false;main.maxParticles=limit;main.simulationSpace=ParticleSystemSimulationSpace.World;
            var colors=ps.colorOverLifetime;colors.enabled=true;
            var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0f),new GradientColorKey(Color.white,1f)},new[]{new GradientAlphaKey(0f,0f),new GradientAlphaKey(1f,.15f),new GradientAlphaKey(0f,1f)});colors.color=gradient;
            var r=g.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=moteMaterial;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            return ps;
        }
        private void ZoneRestored(Vector3 position,float radius)
        {
            if(pulse==null)return;
            pulse.transform.position=position+Vector3.up*.4f;
            var shape=pulse.shape;shape.radius=Mathf.Clamp(radius*.35f,.8f,2.2f);
            pulse.Emit(60);
            int index=nextRestorationLight++%restorationLights.Length;
            if(restorationLights[index])
            {
                restorationLights[index].transform.position=position+Vector3.up*1.2f;
                restorationFlash[index]=1.25f;
                restorationLights[index].intensity=2.4f;restorationLights[index].enabled=true;
            }
        }
        private void OnDestroy()
        {
            if(runtimeSky!=null){if(RenderSettings.skybox==runtimeSky)RenderSettings.skybox=previousSky;Destroy(runtimeSky);}
            if(runtimeProfile!=null){foreach(var c in runtimeProfile.components)if(c!=null)Destroy(c);Destroy(runtimeProfile);}
            if(moteMaterial!=null)Destroy(moteMaterial);
            if(moteTexture!=null)Destroy(moteTexture);
        }
    }
}
