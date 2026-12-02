using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ExtincionInversa.Campaign;
using ExtincionInversa.Enemies;
using ExtincionInversa.Animals;
using ExtincionInversa.Ecosystem;

public static class CampaignExpansionBuilder
{
    const string Folder="Assets/_Project/CampaignExpansion";
    const string Source="Assets/_Project/Scenes/Prueba_Alerion_Bosque.unity";
    static Material sand,stone,dark,lava,glow;
    static Transform world;
    static int currentRegion;
    static readonly Vector3[] Positions={new Vector3(-18,0,-8),new Vector3(18,0,-3),new Vector3(-23,0,12),new Vector3(21,0,17),new Vector3(-17,0,29),new Vector3(17,0,36),new Vector3(-8,0,42),new Vector3(6,0,26),new Vector3(-30,0,28),new Vector3(30,0,4),new Vector3(-8,0,6),new Vector3(27,0,40)};

    [MenuItem("Extinción Inversa/Crear expansión de tres regiones")]
    public static void Prepare()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Detén Play antes de generar la expansión.");
        Directory.CreateDirectory(Folder+"/Materials");Directory.CreateDirectory("Assets/Resources");
        var originalSetup=EditorSceneManager.GetSceneManagerSetup();
        if(originalSetup.Any(s=>s.isLoaded && EditorSceneManager.GetSceneByPath(s.path).isDirty))throw new InvalidOperationException("Guarda las escenas abiertas antes de generar mapas.");
        try {
            var scene=EditorSceneManager.OpenScene(Source);
            CreateLibrary();
            BuildDefinitiveForest();
            for(int region=1;region<=2;region++) {
                EditorSceneManager.OpenScene(Source);
                string path="Assets/_Project/Scenes/"+CampaignProgress.Scenes[region]+".unity";
                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),path,true);
                scene=EditorSceneManager.OpenScene(path);currentRegion=region;
                BuildRegion();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            EditorBuildSettings.scenes=new[]{
                new EditorBuildSettingsScene("Assets/_Project/Scenes/MainMenu.unity",true),
                new EditorBuildSettingsScene("Assets/_Project/Scenes/"+CampaignProgress.Scenes[0]+".unity",true),
                new EditorBuildSettingsScene("Assets/_Project/Scenes/"+CampaignProgress.Scenes[1]+".unity",true),
                new EditorBuildSettingsScene("Assets/_Project/Scenes/"+CampaignProgress.Scenes[2]+".unity",true),
                new EditorBuildSettingsScene("Assets/_Project/Scenes/Results.unity",true)};
            PlayerSettings.productName="Extinción Inversa — Alerion Renacer";
            PlayerSettings.defaultScreenWidth=1600;PlayerSettings.defaultScreenHeight=900;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.resizableWindow=true;PlayerSettings.runInBackground=true;
            AssetDatabase.SaveAssets();Debug.Log("CAMPAIGN_PREPARE_PASS");
        } finally {if(originalSetup.Length>0)EditorSceneManager.RestoreSceneManagerSetup(originalSetup);}
    }
    static void BuildDefinitiveForest()
    {
        string path="Assets/_Project/Scenes/"+CampaignProgress.Scenes[0]+".unity";
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),path,true);var scene=EditorSceneManager.OpenScene(path);
        foreach(var old in UnityEngine.Object.FindObjectsByType<NavMeshSurface>(FindObjectsSortMode.None)){old.RemoveData();UnityEngine.Object.DestroyImmediate(old);}
        var navigation=new GameObject("Navegación completa del bosque").AddComponent<NavMeshSurface>();navigation.collectObjects=CollectObjects.All;navigation.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
        var player=GameObject.FindGameObjectWithTag("Player");if(player){var modifier=player.GetComponent<NavMeshModifier>();if(!modifier)modifier=player.AddComponent<NavMeshModifier>();modifier.ignoreFromBuild=true;}
        NavMesh.RemoveAllNavMeshData();navigation.BuildNavMesh();if(navigation.navMeshData)AssetDatabase.CreateAsset(navigation.navMeshData,Folder+"/Navigation_Forest_Final.asset");
        SpreadActors(UnityEngine.Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None),false);
        var vegetation=UnityEngine.Object.FindFirstObjectByType<VegetationController>();if(vegetation){var data=new SerializedObject(vegetation);data.FindProperty("poolSizePerPrefab").intValue=80;data.ApplyModifiedPropertiesWithoutUndo();}
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
    }
    static void SpreadActors(EnemyHealth[] enemies,bool redistribute)
    {
        var occupied=new System.Collections.Generic.List<Vector3>();
        for(int i=0;i<enemies.Length;i++){
            var actor=enemies[i];var agent=actor.GetComponent<NavMeshAgent>();if(!agent)continue;agent.enabled=false;
            Vector3 desired=redistribute?Positions[i%Positions.Length]+new Vector3((i/Positions.Length)*3,0,(i/Positions.Length)*2):actor.transform.position;
            for(int attempt=0;attempt<18;attempt++){
                float a=(i*2.4f+attempt*1.3f);Vector3 candidate=desired+new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*attempt*.7f;
                if(!NavMesh.SamplePosition(candidate,out var hit,6,agent.areaMask))continue;
                if(occupied.Any(p=>Vector3.Distance(p,hit.position)<2.3f))continue;
                actor.transform.position=hit.position;occupied.Add(hit.position);break;
            }agent.enabled=true;
        }
    }
    static void CreateLibrary()
    {
        string path="Assets/Resources/CampaignLibrary.asset";
        var library=AssetDatabase.LoadAssetAtPath<CampaignLibrary>(path);
        if(!library){library=ScriptableObject.CreateInstance<CampaignLibrary>();AssetDatabase.CreateAsset(library,path);}
        var enemies=UnityEngine.Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None);
        EnemyHealth hunter=enemies.FirstOrDefault(e=>e.name.Contains("Rastreador"))??enemies.First(e=>!e.GetComponent<ExcavatorEnemy>());
        EnemyHealth heavy=enemies.FirstOrDefault(e=>e.name.Contains("Quebrantador"))??hunter;
        EnemyHealth machine=enemies.FirstOrDefault(e=>e.GetComponent<ExcavatorEnemy>())??heavy;
        library.hunter=SaveTemplate(hunter,"Rastreador_Campaña");library.heavy=SaveTemplate(heavy,"Quebrantador_Campaña");library.machine=SaveTemplate(machine,"Guardián_Campaña");
        var beam=UnityEngine.Object.FindFirstObjectByType<GuardianBeamCombat>();library.energy=beam?beam.energyMaterial:null;
        if(!library.energy)library.energy=MakeMaterial("Energía",new Color(.2f,.9f,.6f),true);
        string prismPath=Folder+"/Materials/PrismaEnergia.mat";
        var prism=AssetDatabase.LoadAssetAtPath<Material>(prismPath);
        if(!prism){prism=new Material(library.energy);AssetDatabase.CreateAsset(prism,prismPath);}
        if(prism.HasProperty("_BaseColor"))prism.SetColor("_BaseColor",Color.white);
        if(prism.HasProperty("_Color"))prism.SetColor("_Color",Color.white);
        EditorUtility.SetDirty(prism);library.energy=prism;
        library.interfaceFont=AssetDatabase.LoadAssetAtPath<Font>("Assets/SharedAssets/TextMeshPro/Fonts/LiberationSans.ttf");
        if(!library.interfaceFont){var fonts=AssetDatabase.FindAssets("t:Font");if(fonts.Length>0)library.interfaceFont=AssetDatabase.LoadAssetAtPath<Font>(AssetDatabase.GUIDToAssetPath(fonts[0]));}
        EditorUtility.SetDirty(library);
    }
    static GameObject SaveTemplate(EnemyHealth source,string name)
    {
        var copy=UnityEngine.Object.Instantiate(source.gameObject);copy.name=name;copy.transform.SetParent(null);copy.transform.position=Vector3.zero;
        var ai=copy.GetComponent<EnemyAI>();if(ai){var data=new SerializedObject(ai);data.FindProperty("patrolPoints").arraySize=0;data.FindProperty("detectionRadius").floatValue=24;data.ApplyModifiedPropertiesWithoutUndo();}
        string path=Folder+"/"+name+".prefab";var prefab=PrefabUtility.SaveAsPrefabAsset(copy,path);UnityEngine.Object.DestroyImmediate(copy);return prefab;
    }
    static Material MakeMaterial(string name,Color color,bool emissive=false)
    {
        string path=Folder+"/Materials/"+name+".mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);if(!material){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,path);}
        material.SetColor("_BaseColor",color);material.SetFloat("_Smoothness",emissive?.65f:.18f);material.enableInstancing=true;
        if(emissive){material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",color*2);}
        EditorUtility.SetDirty(material);return material;
    }
    static void BuildRegion()
    {
        var enemies=UnityEngine.Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None).OrderBy(e=>e.name).ToArray();
        var animals=UnityEngine.Object.FindObjectsByType<TrappedAnimal>(FindObjectsSortMode.None).ToArray();
        var actors=new GameObject("Actores de la región").transform;
        foreach(var e in enemies)e.transform.SetParent(actors,true);
        foreach(var a in animals){
            var data=new SerializedObject(a);var cage=data.FindProperty("cageVisual").objectReferenceValue as GameObject;
            if(cage&&!cage.transform.IsChildOf(a.transform))cage.transform.SetParent(a.transform,true);
            a.transform.SetParent(actors,true);
        }
        foreach(var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            if(new[]{"Ground_Terrain","Navegacion_Arena","LimitesMapa","Bosque_DireccionArtistica","Guardianes_Antiguos","ControladorCielo","Encuentros_Bosque_Expansion","ReflectionProbe_Level"}.Contains(root.name))UnityEngine.Object.DestroyImmediate(root);
        foreach(var b in UnityEngine.Object.FindObjectsByType<ExtincionInversa.Visuals.BosqueRenacerVisual>(FindObjectsSortMode.None))UnityEngine.Object.DestroyImmediate(b);
        foreach(var a in UnityEngine.Object.FindObjectsByType<EnvironmentAtmosphere>(FindObjectsSortMode.None))UnityEngine.Object.DestroyImmediate(a);
        foreach(var c in UnityEngine.Object.FindObjectsByType<ExtincionInversa.Visuals.CieloRestauracion>(FindObjectsSortMode.None))UnityEngine.Object.DestroyImmediate(c);
        world=new GameObject(currentRegion==1?"Dunas del Eco — escenario":"Caldera del Renacer — escenario").transform;
        sand=MakeMaterial("Arenisca",new Color(.64f,.45f,.25f));stone=MakeMaterial("Piedra ancestral",new Color(.53f,.5f,.39f));dark=MakeMaterial("Obsidiana",new Color(.075f,.065f,.1f));
        var stoneTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Scenes/Garden/Art/Terrain/Textures/Gravel_01_T_A.png");stone.SetTexture("_BaseMap",stoneTexture);stone.SetTextureScale("_BaseMap",Vector2.one*1.5f);stone.SetFloat("_Smoothness",.3f);EditorUtility.SetDirty(stone);
        lava=MakeMaterial("Magma",new Color(1,.21f,.035f),true);glow=MakeMaterial(currentRegion==1?"Agua ancestral":"Cristal ígneo",CampaignProgress.Colors[currentRegion],true);
        Terrain terrain=BuildTerrain();
        var vegetation=UnityEngine.Object.FindFirstObjectByType<VegetationController>();if(vegetation){var data=new SerializedObject(vegetation);data.FindProperty("groundTerrain").objectReferenceValue=terrain;data.FindProperty("groundMaterial").objectReferenceValue=null;data.FindProperty("poolSizePerPrefab").intValue=80;data.ApplyModifiedPropertiesWithoutUndo();}
        var ecosystem=UnityEngine.Object.FindFirstObjectByType<EcosystemManager>();var eco=new SerializedObject(ecosystem);eco.FindProperty("victoryThreshold").floatValue=.75f;eco.FindProperty("restorationPerPurification").floatValue=.10f;eco.ApplyModifiedPropertiesWithoutUndo();
        var rng=new System.Random(6150+currentRegion);
        for(int i=0;i<17;i++) {
            float a=i*Mathf.PI*2/17;Vector3 p=new Vector3(Mathf.Cos(a)*69,-.2f,17+Mathf.Sin(a)*72);
            var mountain=PlaceAsset("Assets/Scenes/Oasis/Art/Environment/Prefabs/Mountain_0"+(i%2+1)+"_Prefab.prefab",p,19+i%3*3);
            if(mountain){foreach(var collider in mountain.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(collider);if(currentRegion==2)foreach(var renderer in mountain.GetComponentsInChildren<Renderer>())renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>dark).ToArray();}
        }
        for(int i=0;i<24;i++) {
            Vector3 p=new Vector3((float)(rng.NextDouble()*68-34),0,(float)(rng.NextDouble()*66-20));
            if(Positions.Any(v=>Vector3.Distance(v,p)<5)||p.x*p.x<40)continue;
            PlaceRock(p,1.5f+(float)rng.NextDouble()*3,i%6+1,false);
        }
        BuildLandmarks();
        for(int side=-1;side<=1;side+=2) {
            Part("Límite de roca",PrimitiveType.Cube,new Vector3(side*41,2,16),new Vector3(2,4,96),currentRegion==1?sand:dark,true).GetComponent<Renderer>().enabled=false;
            Part("Límite exterior",PrimitiveType.Cube,new Vector3(0,2,side<0?-31:63),new Vector3(84,4,2),currentRegion==1?sand:dark,true).GetComponent<Renderer>().enabled=false;
        }
        var surface=world.gameObject.AddComponent<NavMeshSurface>();surface.collectObjects=CollectObjects.Children;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
        surface.agentTypeID=0;NavMesh.RemoveAllNavMeshData();surface.BuildNavMesh();
        if(surface.navMeshData)AssetDatabase.CreateAsset(surface.navMeshData,Folder+"/Navigation_"+currentRegion+".asset");
        for(int i=0;i<enemies.Length;i++) {
            var enemy=enemies[i];Vector3 p=Positions[i%Positions.Length]+Vector3.right*(i/Positions.Length)*3;
            PositionAgent(enemy.gameObject,p);
            if(!enemy.GetComponent<ExcavatorEnemy>() || i%3!=0) {
                var regional=enemy.gameObject.AddComponent<RegionalEnemy>();regional.region=currentRegion;regional.ranged=i%2==0;
                enemy.name=currentRegion==1?(regional.ranged?"Vigía del Siroco ":"Acechador de Arena ")+i:(regional.ranged?"Artillero de Ceniza ":"Ariete de Obsidiana ")+i;
                var machine=enemy.GetComponent<ExcavatorEnemy>();if(machine)machine.enabled=false;
            }
            else {var data=new SerializedObject(enemy.GetComponent<EnemyAI>());data.FindProperty("detectionRadius").floatValue=16;data.ApplyModifiedPropertiesWithoutUndo();}
            var routes=enemy.GetComponent<EnemyAI>();if(routes){var data=new SerializedObject(routes);var points=data.FindProperty("patrolPoints");points.arraySize=2;for(int j=0;j<2;j++){var waypoint=new GameObject("Patrulla").transform;waypoint.position=p+new Vector3(j==0?-2:2,0,0);points.GetArrayElementAtIndex(j).objectReferenceValue=waypoint;}data.ApplyModifiedPropertiesWithoutUndo();}
        }
        for(int i=0;i<animals.Length;i++)PositionAgent(animals[i].gameObject,new Vector3((i%2==0?-1:1)*(10+(i%3)*6),0,-10+(i/2)*16));
        var library=AssetDatabase.LoadAssetAtPath<CampaignLibrary>("Assets/Resources/CampaignLibrary.asset");
        for(int i=0;i<4;i++) {
            var extra=PrefabUtility.InstantiatePrefab(i%2==0?library.hunter:library.heavy) as GameObject;extra.transform.SetParent(actors);
            extra.name=currentRegion==1?(i%2==0?"Vigía del Siroco ":"Acechador de Arena ")+"Extra_"+i:(i%2==0?"Artillero de Ceniza ":"Ariete de Obsidiana ")+"Extra_"+i;
            PositionAgent(extra,Positions[(i+5)%Positions.Length]);var regional=extra.AddComponent<RegionalEnemy>();regional.region=currentRegion;regional.ranged=i%2==0;
            var extraHealth=new SerializedObject(extra.GetComponent<EnemyHealth>());extraHealth.FindProperty("maxContamination").floatValue=i%2==0?80:120;extraHealth.ApplyModifiedPropertiesWithoutUndo();
        }
        SpreadActors(UnityEngine.Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None),true);
        var player=GameObject.FindGameObjectWithTag("Player");if(player){player.transform.position=new Vector3(0,1,-24);player.transform.rotation=Quaternion.identity;}
        var sun=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l=>l.type==LightType.Directional);
        if(sun){sun.transform.rotation=Quaternion.Euler(currentRegion==1?32:46,-40,0);sun.shadows=LightShadows.Soft;}
        var atmosphere=world.gameObject.AddComponent<RegionalAtmosphere>();atmosphere.region=currentRegion;atmosphere.sun=sun;atmosphere.atmosphere=UnityEngine.Object.FindFirstObjectByType<UnityEngine.Rendering.Volume>();
        Lightmapping.Clear();
    }
    static Terrain BuildTerrain()
    {
        var data=new TerrainData();data.heightmapResolution=129;data.size=new Vector3(110,12,110);
        var heights=new float[129,129];for(int z=0;z<129;z++)for(int x=0;x<129;x++){
            float edge=Mathf.Max(Mathf.Abs(x/128f-.5f)*2,Mathf.Abs(z/128f-.5f)*2);
            heights[z,x]=edge<.78f?0:Mathf.Pow((edge-.78f)/.22f,2)*(.12f+Mathf.PerlinNoise(x*.09f,z*.09f)*.3f);
        }
        data.SetHeights(0,0,heights);
        string layerPath=Folder+"/"+(currentRegion==1?"Arena":"Ceniza")+".terrainlayer";
        var layer=AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
        if(!layer){layer=new TerrainLayer();AssetDatabase.CreateAsset(layer,layerPath);}
        var texturePath=currentRegion==1?"Assets/Scenes/Oasis/Art/Environment/Textures/SandFootsteps_01_T_A.png":"Assets/Scenes/Garden/Art/Terrain/Textures/Gravel_01_T_A.png";
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        layer.diffuseTexture=texture;layer.tileSize=new Vector2(7,7);layer.diffuseRemapMin=new Vector4(0,0,0,0);layer.diffuseRemapMax=currentRegion==1?new Vector4(1,.78f,.5f,1):new Vector4(.2f,.18f,.25f,1);EditorUtility.SetDirty(layer);
        data.terrainLayers=new[]{layer};string path=Folder+"/Terrain_"+currentRegion+".asset";AssetDatabase.CreateAsset(data,path);
        var terrainObject=Terrain.CreateTerrainGameObject(data);terrainObject.name="Ground_Región_"+currentRegion;terrainObject.transform.SetParent(world);terrainObject.transform.position=new Vector3(-55,0,-35);
        var terrain=terrainObject.GetComponent<Terrain>();terrain.materialTemplate=new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit"));AssetDatabase.CreateAsset(terrain.materialTemplate,Folder+"/Materials/Terreno_"+currentRegion+".mat");
        terrain.drawInstanced=true;terrain.heightmapPixelError=4;terrain.drawHeightmap=false;
        var visibleGround=MakeMaterial(currentRegion==1?"Suelo del oasis":"Suelo de ceniza",currentRegion==1?new Color(.72f,.57f,.34f):new Color(.17f,.15f,.18f));
        visibleGround.SetTexture("_BaseMap",texture);visibleGround.SetTextureScale("_BaseMap",new Vector2(16,16));EditorUtility.SetDirty(visibleGround);
        Part("Suelo de la región",PrimitiveType.Plane,new Vector3(0,.008f,20),new Vector3(18,1,18),visibleGround);
        return terrain;
    }
    static GameObject Part(string name,PrimitiveType type,Vector3 p,Vector3 scale,Material material,bool collision=false)
    {
        var o=GameObject.CreatePrimitive(type);o.name=name;o.transform.SetParent(world);o.transform.position=p;o.transform.localScale=scale;o.GetComponent<Renderer>().sharedMaterial=material;
        if(!collision)UnityEngine.Object.DestroyImmediate(o.GetComponent<Collider>());return o;
    }
    static void PositionAgent(GameObject actor,Vector3 p)
    {
        var agent=actor.GetComponent<NavMeshAgent>();if(agent)agent.enabled=false;
        if(NavMesh.SamplePosition(p,out var hit,12,NavMesh.AllAreas))p=hit.position;
        actor.transform.position=p;if(agent)agent.enabled=true;
    }
    static GameObject PlaceAsset(string path,Vector3 p,float height)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(!prefab)return null;
        var o=PrefabUtility.InstantiatePrefab(prefab) as GameObject;o.transform.SetParent(world);o.transform.position=Vector3.zero;
        Bounds b=BoundsOf(o);float factor=Mathf.Min(height/Mathf.Max(.1f,b.size.y),height*1.5f/Mathf.Max(.1f,Mathf.Max(b.size.x,b.size.z)));o.transform.localScale*=factor;b=BoundsOf(o);o.transform.position+=p-new Vector3(b.center.x,b.min.y,b.center.z);return o;
    }
    static Bounds BoundsOf(GameObject o){var renderers=o.GetComponentsInChildren<Renderer>();var b=new Bounds(o.transform.position,Vector3.zero);bool first=true;foreach(var r in renderers){if(first){b=r.bounds;first=false;}else b.Encapsulate(r.bounds);}return b;}
    static void PlaceRock(Vector3 p,float height,int kind,bool horizon)
    {
        var o=PlaceAsset("Assets/Scenes/Oasis/Art/Environment/Prefabs/Rock_0"+kind+"_Prefab.prefab",p,height);
        if(!o){Part("Estrato",PrimitiveType.Cube,p+Vector3.up*height*.5f,new Vector3(height*.7f,height,height*.7f),currentRegion==1?stone:dark,!horizon);return;}
        o.transform.Rotate(0,kind*59,0);
        if(horizon){Bounds shape=BoundsOf(o);Vector3 scale=o.transform.localScale;scale.y*=height/Mathf.Max(.1f,shape.size.y);o.transform.localScale=scale;}
        Bounds placed=BoundsOf(o);o.transform.position+=p-new Vector3(placed.center.x,placed.min.y,placed.center.z);
        if(currentRegion==2)foreach(var renderer in o.GetComponentsInChildren<Renderer>())renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>dark).ToArray();
        foreach(var collider in o.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(collider);
        if(!horizon){Bounds b=BoundsOf(o);Part("Colisión de roca",PrimitiveType.Cube,b.center,new Vector3(b.size.x*.65f,b.size.y,b.size.z*.65f),dark,true).GetComponent<Renderer>().enabled=false;}
    }
    static void BuildLandmarks()
    {
        var mat=currentRegion==1?stone:dark;
        // Three monumental gates give the player a readable route and a distant destination.
        for(int i=0;i<3;i++) {
            float z=-12+i*25;float width=i==2?8:6;float h=i==2?10:7;
            for(int side=-1;side<=1;side+=2) {
                Part("Pilar del santuario",PrimitiveType.Cube,new Vector3(side*width,h/2,z),new Vector3(1.4f,h,1.8f),mat,true);
                Part("Inscripción luminosa",PrimitiveType.Cube,new Vector3(side*(width-.73f),h/2,z-.2f),new Vector3(.06f,h*.7f,.28f),glow);
            }
            Part("Dintel ancestral",PrimitiveType.Cube,new Vector3(0,h,z),new Vector3(width*2+2,1.3f,2.1f),mat,true);
            Part("Cornisa superior",PrimitiveType.Cube,new Vector3(0,h+.78f,z),new Vector3(width*2+2.5f,.3f,2.5f),mat);
            for(int side=-1;side<=1;side+=2){
                Part("Capitel",PrimitiveType.Cube,new Vector3(side*width,h-.65f,z),new Vector3(2.1f,.5f,2.5f),mat);
                Part("Basamento",PrimitiveType.Cube,new Vector3(side*width,.22f,z),new Vector3(2,.44f,2.4f),mat);
                for(int mark=0;mark<4;mark++)Part("Runa del umbral",PrimitiveType.Cube,new Vector3(side*width,1.5f+mark*.6f,z- .92f),new Vector3(.35f,.055f,.035f),glow).transform.rotation=Quaternion.Euler(0,0,mark%2==0?25:-25);
            }
            Part("Semilla suspendida",PrimitiveType.Sphere,new Vector3(0,h-.4f,z),Vector3.one*.65f,glow);
        }
        if(currentRegion==1) {
            var water=MakeMaterial("Agua del oasis",new Color(.035f,.28f,.34f));water.SetFloat("_Smoothness",.94f);water.SetFloat("_Metallic",.4f);water.DisableKeyword("_EMISSION");water.SetColor("_EmissionColor",Color.black);EditorUtility.SetDirty(water);
            Part("Espejo de agua ancestral",PrimitiveType.Cylinder,new Vector3(-9,.025f,16),new Vector3(12,.02f,18),water);
            for(int i=0;i<11;i++) {
                float a=i*Mathf.PI*2/11;Vector3 p=new Vector3(-9+Mathf.Cos(a)*8,0,16+Mathf.Sin(a)*11);
                PlaceAsset("Assets/Scenes/Oasis/Art/Vegetation/Prefabs/Palms/DatePalm_01_Prefab.prefab",p,7+i%3);
            }
            for(int i=0;i<4;i++)PlaceAsset("Assets/Scenes/Oasis/Art/Architecture/Prefabs/Tent_0"+(i+1)+"_Prefab.prefab",new Vector3(i%2==0?-28:28,0,i<2?8:34),4);
        } else {
            Vector3[] pools={new Vector3(-15,0,7),new Vector3(15,0,20),new Vector3(-13,0,37)};
            foreach(var p in pools){Part("Cuenca de obsidiana",PrimitiveType.Cylinder,p,new Vector3(10,.09f,12),dark);var vent=Part("Magma vivo",PrimitiveType.Cylinder,p+Vector3.up*.1f,new Vector3(7,.04f,9),lava).AddComponent<CalderaVent>();vent.radius=3.8f;
                for(int i=0;i<6;i++){float a=i*Mathf.PI/3;var crystal=Part("Cristal ígneo",PrimitiveType.Cube,p+new Vector3(Mathf.Cos(a)*5,1,Mathf.Sin(a)*6),new Vector3(.45f,2.3f,.45f),glow);crystal.transform.Rotate(15,i*45,25);}
            }
            for(int side=-1;side<=1;side+=2)Part("Aguja del volcán",PrimitiveType.Cube,new Vector3(side*15,8,50),new Vector3(4,16,5),dark,true).transform.Rotate(0,0,side*12);
        }
    }
    [MenuItem("Extinción Inversa/Compilar campaña Windows")]
    public static void BuildWindows()
    {
        ConfigureDesktopGraphics();
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
        PlayerSettings.SetApiCompatibilityLevel(UnityEditor.Build.NamedBuildTarget.Standalone,ApiCompatibilityLevel.NET_Standard);
        Directory.CreateDirectory("Builds/VinculoVital");
        var paths=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();
        if(paths.Length<5)throw new InvalidOperationException("Primero genera la expansión.");
        var report=BuildPipeline.BuildPlayer(paths,"Builds/VinculoVital/ExtincionInversa.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        File.WriteAllText("Builds/build-vinculo-result.txt",report.summary.result+"\n"+report.summary.totalSize+" bytes\n"+report.summary.totalTime);
        if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Falló la compilación de campaña");Debug.Log("CAMPAIGN_BUILD_PASS");
    }
    static void ConfigureDesktopGraphics()
    {
        var source=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC/PC_High.asset");
        if(!source)throw new InvalidOperationException("Falta el perfil gráfico PC del proyecto.");
        string pipelinePath=Folder+"/Campaign_URP.asset",rendererPath=Folder+"/Campaign_Renderer.asset";
        var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
        if(!pipeline){pipeline=UnityEngine.Object.Instantiate(source);AssetDatabase.CreateAsset(pipeline,pipelinePath);}
        pipeline.name="Campaign_URP";
        var sourceData=new SerializedObject(source);var rendererSource=sourceData.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue;
        var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
        if(!renderer){renderer=UnityEngine.Object.Instantiate(rendererSource) as UniversalRendererData;AssetDatabase.CreateAsset(renderer,rendererPath);}
        renderer.name="Campaign_Renderer";
        var rendererData=new SerializedObject(renderer);rendererData.FindProperty("m_RenderingMode").intValue=0;rendererData.FindProperty("m_RendererFeatures").arraySize=0;rendererData.ApplyModifiedPropertiesWithoutUndo();
        var aoSource=(rendererSource as UniversalRendererData).rendererFeatures.FirstOrDefault(f=>f&&f.GetType().Name.Contains("ScreenSpaceAmbientOcclusion"));
        if(aoSource){
            var ao=AssetDatabase.LoadAllAssetsAtPath(rendererPath).OfType<ScriptableRendererFeature>().FirstOrDefault(f=>f.GetType().Name.Contains("ScreenSpaceAmbientOcclusion"));
            if(!ao){ao=UnityEngine.Object.Instantiate(aoSource);AssetDatabase.AddObjectToAsset(ao,renderer);}
            ao.name="Sombras de contacto";ao.SetActive(true);renderer.rendererFeatures.Add(ao);
            var settings=new SerializedObject(ao);var configuration=settings.FindProperty("m_Settings");if(configuration!=null){configuration.FindPropertyRelative("Intensity").floatValue=.48f;configuration.FindPropertyRelative("Radius").floatValue=.4f;configuration.FindPropertyRelative("Downsample").boolValue=true;}settings.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(ao);
        }
        var pipelineData=new SerializedObject(pipeline);var renderers=pipelineData.FindProperty("m_RendererDataList");renderers.arraySize=1;renderers.GetArrayElementAtIndex(0).objectReferenceValue=renderer;pipelineData.FindProperty("m_DefaultRendererIndex").intValue=0;
        foreach(string property in new[]{"m_SupportsLightLayers","m_SupportsLightCookies","m_RequireOpaqueTexture"}){var p=pipelineData.FindProperty(property);if(p!=null)p.boolValue=false;}
        pipelineData.FindProperty("m_AdditionalLightsRenderingMode").intValue=(int)LightRenderingMode.PerVertex;
        pipelineData.FindProperty("m_AdditionalLightShadowsSupported").boolValue=false;
        pipelineData.ApplyModifiedPropertiesWithoutUndo();
        pipeline.supportsHDR=true;pipeline.msaaSampleCount=4;pipeline.shadowDistance=70;pipeline.shadowCascadeCount=2;
        var qualityAsset=AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0];var quality=new SerializedObject(qualityAsset);var levels=quality.FindProperty("m_QualitySettings");
        for(int i=0;i<levels.arraySize;i++)levels.GetArrayElementAtIndex(i).FindPropertyRelative("customRenderPipeline").objectReferenceValue=pipeline;quality.ApplyModifiedPropertiesWithoutUndo();
        GraphicsSettings.defaultRenderPipeline=pipeline;EditorUtility.SetDirty(pipeline);EditorUtility.SetDirty(renderer);AssetDatabase.SaveAssets();
    }
    public static void PrepareAndBuild(){Prepare();BuildWindows();}
}
