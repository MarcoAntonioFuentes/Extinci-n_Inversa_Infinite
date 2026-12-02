using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ExtincionInversa.Ecosystem;

namespace ExtincionInversa.Campaign
{
    public sealed class RegionalAtmosphere : MonoBehaviour
    {
        public int region=1;
        public Light sun;
        public Volume atmosphere;
        Material sky,previousSky;
        VolumeProfile profile;
        ColorAdjustments grade;
        float life;
        void Start()
        {
            if(!CampaignVfx.Energy){var library=Resources.Load<CampaignLibrary>("CampaignLibrary");if(library)CampaignVfx.Energy=library.energy;}
            previousSky=RenderSettings.skybox;
            if(previousSky){sky=new Material(previousSky);RenderSettings.skybox=sky;}
            if(atmosphere&&atmosphere.sharedProfile){profile=Instantiate(atmosphere.sharedProfile);atmosphere.profile=profile;profile.TryGet(out grade);}
            var camera=Camera.main;if(camera){camera.farClipPlane=Mathf.Max(220,camera.farClipPlane);camera.nearClipPlane=.12f;}
            if(region==2&&camera){camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.09f,.12f,.2f);}
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;
            CreateMotes();Apply();
        }
        void Update()
        {
            float goal=EcosystemManager.Instance?EcosystemManager.Instance.RestorationLevel:0;
            life=Mathf.MoveTowards(life,goal,Time.deltaTime*.15f);Apply();
        }
        void Apply()
        {
            Color dark=region==1?new Color(.58f,.43f,.27f):new Color(.19f,.13f,.23f);
            RenderSettings.fogColor=Color.Lerp(dark,new Color(.49f,.66f,.68f),life*.7f);
            RenderSettings.fogDensity=Mathf.Lerp(region==1?.009f:.012f,.004f,life);
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=Color.Lerp(region==1?new Color(.58f,.64f,.65f):new Color(.35f,.36f,.5f),new Color(.62f,.78f,.82f),life);
            RenderSettings.ambientEquatorColor=region==1?new Color(.53f,.42f,.29f):new Color(.23f,.19f,.26f);
            RenderSettings.ambientGroundColor=new Color(.16f,.14f,.14f);
            if(sun){sun.intensity=Mathf.Lerp(region==1?1.9f:1.3f,2.1f,life);sun.color=Color.Lerp(region==1?new Color(1,.79f,.52f):new Color(.8f,.72f,1),new Color(1,.92f,.77f),life);}
            if(sky){
                if(sky.HasProperty("_SkyTint"))sky.SetColor("_SkyTint",Color.Lerp(region==1?new Color(.52f,.62f,.7f):new Color(.17f,.22f,.38f),new Color(.42f,.64f,.8f),life));
                if(sky.HasProperty("_GroundColor"))sky.SetColor("_GroundColor",dark);
                if(sky.HasProperty("_Exposure"))sky.SetFloat("_Exposure",region==1?1.1f:.8f+life*.3f);
            }
            if(grade){grade.saturation.Override(Mathf.Lerp(region==1?-5:-12,12,life));grade.postExposure.Override(region==1?.1f:.3f);}
            if(region==2&&Camera.main)Camera.main.backgroundColor=Color.Lerp(new Color(.09f,.12f,.2f),new Color(.18f,.3f,.4f),life);
        }
        void CreateMotes()
        {
            var g=new GameObject(region==1?"Polvo del desierto":"Cenizas del renacer");g.transform.SetParent(transform);g.transform.position=new Vector3(0,4,15);
            var particles=g.AddComponent<ParticleSystem>();var main=particles.main;main.maxParticles=150;main.startLifetime=10;main.startSpeed=.3f;main.startSize=region==1?.035f:.055f;
            main.startColor=region==1?new Color(1,.86f,.57f,.5f):new Color(1,.5f,.22f,.7f);main.simulationSpace=ParticleSystemSimulationSpace.World;
            var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(70,7,65);
            var emission=particles.emission;emission.rateOverTime=12;
            var velocity=particles.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;velocity.x=.15f;velocity.y=.08f;velocity.z=.03f;
            var renderer=particles.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=CampaignVfx.Energy;
        }
        void OnDestroy(){if(sky){if(RenderSettings.skybox==sky)RenderSettings.skybox=previousSky;Destroy(sky);}if(profile)Destroy(profile);}
    }
}
