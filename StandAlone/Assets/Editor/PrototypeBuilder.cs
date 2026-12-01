using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using Nightfall;
using SceneView = Nightfall.SceneView;

public static class PrototypeBuilder
{
    static readonly Color Charcoal = new Color(.17f,.17f,.17f);

    static Material Mat(string name,Color color)
    {
        string path="Assets/Generated/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        m.color=color;m.SetFloat("_Smoothness",.2f);EditorUtility.SetDirty(m);return m;
    }
    static GameObject Box(string name,Vector3 position,Vector3 scale,Material material)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.position=position;go.transform.localScale=scale;
        go.GetComponent<Renderer>().sharedMaterial=material;return go;
    }
    static void LightScene()
    {
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.76f,.79f,.82f);
        RenderSettings.ambientEquatorColor=new Color(.59f,.59f,.58f);
        RenderSettings.ambientGroundColor=new Color(.38f,.36f,.34f);
        RenderSettings.skybox=null;RenderSettings.fog=false;
        var go=new GameObject("Soft daylight");var l=go.AddComponent<Light>();l.type=LightType.Directional;l.intensity=1.5f;l.shadows=LightShadows.Soft;
        go.transform.rotation=Quaternion.Euler(40,-30,0);
    }
    static Camera Camera(string name,Vector3 position,Vector3 target)
    {
        var go=new GameObject(name);var c=go.AddComponent<Camera>();c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=Charcoal;
        go.tag="MainCamera";go.AddComponent<AudioListener>();go.transform.position=position;go.transform.LookAt(target);c.nearClipPlane=.05f;c.farClipPlane=150;c.fieldOfView=52;return c;
    }
    static FirstPersonMotor Player(Vector3 position)
    {
        var go=new GameObject("Player");go.layer=2;go.transform.position=position;
        var cc=go.AddComponent<CharacterController>();cc.height=1.7f;cc.radius=.28f;cc.center=new Vector3(0,.85f,0);cc.stepOffset=.25f;
        var motor=go.AddComponent<FirstPersonMotor>();var c=Camera("First Person",position+Vector3.up*1.55f,position+Vector3.up*1.55f+Vector3.forward);
        c.transform.SetParent(go.transform,true);c.fieldOfView=70;motor.view=c;go.AddComponent<FirstPersonLean>().motor=motor;return motor;
    }
    static SceneView NewScene(SceneCatalog scene, bool daylight = true)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        if (daylight) LightScene();
        var v=new GameObject("Scene Interface").AddComponent<SceneView>();v.sceneKind=scene.Id;
        v.inventory=v.gameObject.AddComponent<LootInteraction>();v.inventory.view=v;return v;
    }
    static void Save(SceneCatalog scene)
    {
        if (!EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), scene.AssetPath))
            throw new IOException("Could not save scene " + scene.AssetPath);
    }
    [MenuItem("StandAlone/Build Prototype Scenes")]
    public static void BuildAll()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before rebuilding scenes.");
        Directory.CreateDirectory("Assets/Generated");Directory.CreateDirectory("Assets/Scenes");AssetDatabase.Refresh();
        if(!AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Character/Shino.glb"))throw new Exception("Character has not imported");
        CharacterSetup.EnsureDefault();BuildMenu();BuildHideout();BuildMap();BuildRange();
        EditorBuildSettings.scenes=SceneCatalog.All.Select(scene => new EditorBuildSettingsScene(scene.AssetPath, true)).ToArray();
        PlayerSettings.productName="StandAlone";PlayerSettings.companyName="Nightfall Prototype";
        PlayerSettings.defaultScreenWidth=1600;PlayerSettings.defaultScreenHeight=900;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.runInBackground=true;
        AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(SceneCatalog.MainMenu.AssetPath);Debug.Log("NIGHTFALL_SCENES_READY");
    }
    internal static void BuildMenu()
    {
        NewScene(SceneCatalog.MainMenu);
        Box("Studio floor",new Vector3(0,-.1f,0),new Vector3(20,.2f,15),Mat("Studio",new Color(.34f,.34f,.34f)));
        var backdrop = Mat("Backdrop",new Color(.42f,.42f,.42f));
        for (int i=-2;i<=2;i++)
            Box("Backdrop panel",new Vector3(i*2.2f,3,4),new Vector3(2.19f,6,.2f),backdrop);
        var platform=GameObject.CreatePrimitive(PrimitiveType.Cylinder);platform.name="Display plinth";platform.transform.localScale=new Vector3(2,.04f,2);platform.GetComponent<Renderer>().sharedMaterial=Mat("Platform",Charcoal);
        var display=new GameObject("Operator display");
        display.transform.position=Vector3.up*.05f;
        display.transform.rotation=Quaternion.Euler(0,184,0);
        var character=display.AddComponent<CharacterPresentation>();
        character.menuIdlePose=true;
        character.menuMaterials = SakiMenuMaterials();
        var camera=Camera("Menu Camera",new Vector3(-.62f,1.12f,-3.6f),new Vector3(-.62f,.98f,0));camera.fieldOfView=36;
        Save(SceneCatalog.MainMenu);
    }
    static CharacterPresentation.MenuMaterialOverride[] SakiMenuMaterials()
    {
        const string folder = "Assets/Art/Character/Saki/";
        var rules = new List<CharacterPresentation.MenuMaterialOverride>();
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "Saki.fbx");
        if (!model) return rules.ToArray();

        void AddRule(string sourceFile, string replacementFile, Mesh onlyMesh = null)
        {
            var source = AssetDatabase.LoadAssetAtPath<Material>(folder + sourceFile);
            var replacement = AssetDatabase.LoadAssetAtPath<Material>(folder + replacementFile);
            if (source && replacement)
                rules.Add(new CharacterPresentation.MenuMaterialOverride { source = source, replacement = replacement, onlyMesh = onlyMesh });
        }

        AddRule("HAIR.mat", "MenuHair.mat");
        var face = model.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.name == "face");
        if (face && face.sharedMesh) AddRule("saki_body.mat", "MenuSkin.mat", face.sharedMesh);
        return rules.ToArray();
    }
    static Bounds BoundsOf(GameObject go)
    {
        var rr=go.GetComponentsInChildren<Renderer>();if(rr.Length==0)throw new Exception("No renderer in "+go.name);
        var b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);return b;
    }
    public static void PoseArm(Transform upper,Transform lower,Transform hand,Vector3 target,Vector3 pole)
    {
        if(!upper||!lower||!hand)throw new Exception("Expected arm bones missing");
        Vector3 root=upper.position;float a=Vector3.Distance(root,lower.position),b=Vector3.Distance(lower.position,hand.position);
        var axis=(target-root).normalized;float d=Mathf.Clamp(Vector3.Distance(root,target),.01f,a+b-.001f);
        float x=(a*a-b*b+d*d)/(2*d),h=Mathf.Sqrt(Mathf.Max(0,a*a-x*x));
        var bend=Vector3.ProjectOnPlane(pole-root,axis).normalized;var elbow=root+axis*x+bend*h;
        upper.rotation=Quaternion.FromToRotation(lower.position-root,elbow-root)*upper.rotation;
        lower.rotation=Quaternion.FromToRotation(hand.position-lower.position,target-lower.position)*lower.rotation;
    }
    public static void AlignForearm(Transform lower,Transform hand,Vector3 palmNormal)
    {
        // Roll the forearm with the hand instead of leaving all pronation at the wrist.
        var rotation=hand.rotation;var axis=(hand.position-lower.position).normalized;
        var from=Vector3.ProjectOnPlane(lower.TransformDirection(Vector3.down),axis);
        var to=Vector3.ProjectOnPlane(palmNormal,axis);
        if(from.sqrMagnitude>.0001f && to.sqrMagnitude>.0001f)
            lower.rotation=Quaternion.AngleAxis(Vector3.SignedAngle(from,to,axis),axis)*lower.rotation;
        hand.rotation=rotation;
    }
    [MenuItem("StandAlone/Build Hideout Scene")]
    static void BuildHideoutFromMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            BuildHideout();
    }

    public static void BuildHideout()
    {
        var view = NewScene(SceneCatalog.Hideout, daylight: false);
        var layout = new HideoutLayoutBuilder();
        var cutaway = layout.Build();

        var player = Player(new Vector3(0f, .05f, -5.8f));
        var character = player.gameObject.AddComponent<CharacterPresentation>();
        character.motor = player;
        character.inventory = view.inventory;
        view.player = player;

        var orbit = Camera("Overview", new Vector3(-6f, 16f, -15f), Vector3.zero);
        var cameras = new GameObject("View Controller").AddComponent<HideoutCamera>();
        cameras.player = player;
        cameras.orbitCamera = orbit;
        cameras.cutawayWalls = cutaway;
        view.hideout = cameras;
        player.view.gameObject.SetActive(false);
        Save(SceneCatalog.Hideout);
        AssetDatabase.SaveAssets();
    }

    [MenuItem("StandAlone/Build Old Port Scene")]
    public static void BuildMap()
    {
        var v = NewScene(SceneCatalog.TestMap);
        var terminal = new PortTerminal();
        terminal.Build();
        v.returnPoint = new GameObject("Return Point").transform;
        v.returnPoint.position = PortTerminal.Exit;
        v.player = Player(PortTerminal.Spawn);
        v.player.transform.rotation = Quaternion.Euler(0, -20, 0);
        terminal.Daylight(v.player.view);
        terminal.PlaceGuards(v);

        EquipPlayer(v);
        Save(SceneCatalog.TestMap);
        AssetDatabase.SaveAssets();
    }

    [MenuItem("StandAlone/Build Shooting Range Scene")]
    public static void BuildRange()
    {
        var v = NewScene(SceneCatalog.Range);
        var concrete = Mat("Range concrete", new Color(.53f, .58f, .56f));
        var steel = Mat("Range steel", new Color(.23f, .29f, .30f));
        var stripe = Mat("Range stripe", new Color(.94f, .58f, .21f));
        var face = Mat("Range target", Color.white);
        face.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Generated/RangeTargetFace.png");
        Box("Floor", new Vector3(0, -.15f, 9), new Vector3(16, .3f, 28), concrete);
        Box("Backstop", new Vector3(0, 2.3f, 23), new Vector3(16, 4.6f, .5f), steel);
        Box("Rear wall", new Vector3(0, 1.6f, -5), new Vector3(16, 3.2f, .4f), concrete);
        foreach (float x in new[] { -8f, 8f })
            Box("Side wall", new Vector3(x, 1.6f, 9), new Vector3(.4f, 3.2f, 28), concrete);
        var line = Box("Floor stripe", new Vector3(0, .008f, .8f), new Vector3(15.5f, .012f, .12f), stripe);
        UnityEngine.Object.DestroyImmediate(line.GetComponent<Collider>());
        foreach (var center in new[] { new Vector3(-3.3f, 1.55f, 7), new Vector3(0, 1.55f, 12), new Vector3(3.8f, 1.55f, 17) })
        {
            Box("Target stand", new Vector3(center.x, .8f, center.z + .12f), new Vector3(.12f, 1.6f, .14f), steel);
            Box("Target face", center, new Vector3(1.35f, 1.35f, .06f), face).AddComponent<RangeTarget>();
        }
        v.player = Player(new Vector3(0, .05f, -2));
        v.player.view.backgroundColor = new Color(.57f, .69f, .74f);
        EquipPlayer(v);
        PlaceSupplyCrates(new Vector3(-1.65f, .45f, -1), new Vector3(1.45f, .297f, -1));
        Save(SceneCatalog.Range);
        EditorBuildSettings.scenes = SceneCatalog.All.Select(scene => new EditorBuildSettingsScene(scene.AssetPath, true)).ToArray();
        AssetDatabase.SaveAssets();
    }

    internal static void PlaceSupplyCrates(Vector3 ammunitionPosition, Vector3 weaponPosition, System.Action<LootContainer> configure = null)
    {
        PlaceCrate("Assets/Art/AmmunitionCrate.prefab", ammunitionPosition, configure);
        PlaceCrate("Assets/Art/WeaponCrate.prefab", weaponPosition, configure);
    }

    static void PlaceCrate(string prefabPath, Vector3 position, System.Action<LootContainer> configure)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        var crate = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        crate.transform.position = position;
        configure?.Invoke(crate.GetComponent<LootContainer>());
    }

    static void EquipPlayer(SceneView v)
    {
        var weapon = v.player.gameObject.AddComponent<PlayerWeapon>();
        weapon.motor = v.player;
        var character = v.player.gameObject.AddComponent<CharacterPresentation>();
        character.motor = v.player;
        character.inventory = v.inventory;
        var rifle = RifleArt.Create();
        character.weapon = rifle.transform;
        rifle.transform.SetParent(v.player.view.transform, false);
        rifle.transform.localPosition = new Vector3(.22f, -.24f, .35f);
        weapon.weaponRoot = rifle.transform;
        weapon.muzzle = rifle.GetComponentsInChildren<Transform>().First(t => t.name == "Muzzle");
        GcrRifle.Attach(weapon);
        var feedback = v.player.gameObject.AddComponent<RangeHitFeedback>();
        feedback.hitClick = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Weapons/RangeHit.wav");
    }
}
