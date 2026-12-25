using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using Astra;
using static UnityEngine.Vector3;
using Object=UnityEngine.Object;

public static class FirstMap
{
    const string Root="Assets/_Game/", Kit="Assets/ThirdParty/KayKit/";
    static Material grass, stone, slate, sand, gold, teal, pine, bark, red, violet, light;
    static GameObject knight, mage;
    static Rules rules;
    static T Asset<T>(string path) where T:Object =>
        AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new Exception(path);
    static Material Paint(string key,string hex,bool glow=false)
    {
        string path=Root+"Materials/"+key+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m) return m;
        ColorUtility.TryParseHtmlString("#"+hex,out var c);
        m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.color=c;
        m.SetFloat("_Smoothness",.12f);
        if(glow){m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",c*1.3f);}
        AssetDatabase.CreateAsset(m,path);
        return m;
    }

    static Transform Shape(string name,Vector3 p,Vector3 size,Material mat,Transform parent=null,
                            PrimitiveType type=PrimitiveType.Cube,bool solid=false)
    {
        var o=GameObject.CreatePrimitive(type);
        o.name=name;
        o.transform.SetParent(parent,false);
        o.transform.localPosition=p;
        o.transform.localScale=size;
        o.GetComponent<Renderer>().sharedMaterial=mat;
        if(!solid) Object.DestroyImmediate(o.GetComponent<Collider>());
        return o.transform;
    }

    static Transform Disc(string name,Vector3 basePos,float diameter,float height,Material m,Transform parent=null,bool solid=false)
        =>Shape(name,basePos+up*height/2,new Vector3(diameter,height/2,diameter),m,parent,PrimitiveType.Cylinder,solid);

    static GameObject Save(GameObject obj,string name)
    {
        var saved=PrefabUtility.SaveAsPrefabAsset(obj,Root+"Prefabs/"+name+".prefab");
        Object.DestroyImmediate(obj);
        return saved;
    }

    static RuntimeAnimatorController Controller()
    {
        string path=Root+"Art/Defender.controller";
        var existing=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if(existing) {AddSpell(existing); return existing;}
        var ac=AnimatorController.CreateAnimatorControllerAtPath(path);
        ac.AddParameter("Move",AnimatorControllerParameterType.Bool);
        var sm=ac.layers[0].stateMachine;
        AnimatorState State(string name,string clip)
        {
            var s=sm.AddState(name); s.motion=Asset<AnimationClip>(Kit+clip+".anim"); return s;
        }
        var idle=State("Idle","Idle"); var run=State("Run","Running_A");
        var attack=State("Attack","1H_Melee_Attack_Slice_Horizontal");
        attack.speed=2;
        sm.defaultState=idle;
        var a=idle.AddTransition(run); a.duration=.08f; a.AddCondition(AnimatorConditionMode.If,0,"Move");
        var b=run.AddTransition(idle); b.duration=.08f; b.AddCondition(AnimatorConditionMode.IfNot,0,"Move");
        var c=attack.AddTransition(idle); c.hasExitTime=true; c.exitTime=.88f; c.duration=.1f;
        AddSpell(ac);
        return ac;
    }

    public static void PrepareSpell()
    {
        AddSpell(Asset<AnimatorController>(Root+"Art/Defender.controller"));
        AssetDatabase.SaveAssets();
    }

    static void AddSpell(AnimatorController controller)
    {
        var machine=controller.layers[0].stateMachine;
        if(machine.states.Any(item=>item.state.name=="Cast")) return;
        var cast=machine.AddState("Cast",new Vector3(305,195,0));
        cast.motion=Asset<AnimationClip>(Kit+"Spellcast_Shoot.anim");
        cast.speed=2;
        var exit=cast.AddTransition(machine.defaultState);
        exit.hasExitTime=true;
        exit.exitTime=.90f;
        exit.duration=.055f;
        EditorUtility.SetDirty(controller);
    }

    [MenuItem("Astra/Refresh additional heroes")]
    public static void ExtraHeroes()
    {
        const string folder=Root+"Resources/Champions";
        if(!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Root+"Resources","Champions");
        Hero("barbarian","axe_2handed","barbarian");
        Hero("rogue_hooded","crossbow_1handed","rogue");
        MotionLibrary.Generate();
        Debug.Log("ASTRA_HEROES_OK");
    }

    static GameObject Hero(string name,string item,string texture=null)
    {
        var root=new GameObject(name);
        var body=(GameObject)PrefabUtility.InstantiatePrefab(Asset<GameObject>(Kit+name+".prefab"),root.transform);
        var anim=body.GetComponentInChildren<Animator>();
        anim.runtimeAnimatorController=Controller();
        anim.applyRootMotion=false;
        var hand=body.GetComponentsInChildren<Transform>(true).First(t=>t.name=="handslot.r");
        PrefabUtility.InstantiatePrefab(Asset<GameObject>(Kit+item+".prefab"),hand);
        foreach(var r in root.GetComponentsInChildren<Renderer>(true))
            r.sharedMaterials=r.sharedMaterials.Select(_=>Asset<Material>(Kit+(texture??name)+"_texture.mat")).ToArray();
        foreach(var component in root.GetComponentsInChildren<Component>(true))
            if(component is Animator || component is Renderer) PrefabUtility.RecordPrefabInstancePropertyModifications(component);
        if(texture==null) return Save(root,name);
        var saved=PrefabUtility.SaveAsPrefabAsset(root,Root+"Resources/Champions/"+name+".prefab");
        Object.DestroyImmediate(root);
        return saved;
    }

    static GameObject Enemy()
    {
        var t=new GameObject("Goblin").transform;
        Shape("Tunic",up*.55f,new(.65f,.85f,.48f),red,t);
        Shape("Head",up*1.24f,new(.85f,.64f,.68f),pine,t);
        foreach(int i in new[]{-1,1})
        {
            Shape("Ear",new(.48f*i,1.3f,0),new(.32f,.22f,.28f),pine,t).localEulerAngles=forward*i*24;
            Shape("Eye",new(.19f*i,1.28f,.35f),new(.13f,.09f,.05f),light,t);
            Shape("Foot",new(.19f*i,.12f,0),new(.23f,.25f,.53f),slate,t);
        }
        return Save(t.gameObject,"Goblin");
    }

    static GameObject Tower()
    {
        var t=new GameObject("Spire").transform;
        Disc("Foot",zero,2,.4f,slate,t);
        Disc("Column",up*.4f,1.2f,1.9f,stone,t);
        Disc("Crown",up*2.3f,1.7f,.28f,gold,t);
        Shape("Crystal",up*3.35f,one*.94f,teal,t).localEulerAngles=new(35,0,45);
        return Save(t.gameObject,"Spire");
    }

    static Session Scene(string name)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var game=new GameObject(name).AddComponent<Session>();
        game.rules=rules;
        var sun=new GameObject("Sun").AddComponent<Light>();
        sun.type=LightType.Directional; sun.intensity=1.55f; sun.color=new Color(1,.92f,.78f);
        sun.transform.rotation=Quaternion.Euler(48,-38,0);
        sun.shadows=LightShadows.Soft;
        RenderSettings.sun=sun;
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.68f,.78f,.94f);
        RenderSettings.ambientEquatorColor=new Color(.52f,.61f,.69f);
        RenderSettings.ambientGroundColor=new Color(.37f,.32f,.33f);
        RenderSettings.fog=true;
        RenderSettings.fogMode=FogMode.Linear;
        RenderSettings.fogColor=new Color(.59f,.78f,.84f);
        RenderSettings.fogStartDistance=33; RenderSettings.fogEndDistance=83;
        var cam=new GameObject("Main Camera",typeof(AudioListener)).AddComponent<Camera>();
        cam.tag="MainCamera"; cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=RenderSettings.fogColor; cam.nearClipPlane=.08f;
        cam.fieldOfView=53;
        game.view=cam;
        game.champions=new[]{(GameObject)PrefabUtility.InstantiatePrefab(knight),(GameObject)PrefabUtility.InstantiatePrefab(mage)};
        game.pads=Array.Empty<Transform>();
        return game;
    }

    static string Write(string name)
    {
        var path=Root+"Scenes/"+name+".unity";
        if(!EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),path)) throw new Exception(path);
        return path;
    }

    static void Forest(Transform parent,float radius,int count)
    {
        for(int i=0;i<count;i++)
        {
            var pos=Quaternion.Euler(0,360f*i/count,0)*forward;
            pos*=radius/Mathf.Max(Mathf.Abs(pos.x),Mathf.Abs(pos.z))+UnityEngine.Random.Range(0,5f);
            float h=UnityEngine.Random.Range(4f,10f);
            Shape("Trunk",pos+up*h*.25f,new(.68f,h*.5f,.68f),bark,parent);
            for(int j=0;j<3;j++)
            {
                float w=(.45f-.09f*j)*h;
                Shape("Needles",pos+up*(.44f+.2f*j)*h,new(w,h*.32f,w),j==2?grass:pine,parent)
                    .localEulerAngles=up*(j*24+i*8);
            }
        }
    }

    public static void Generate()
    {
        foreach(string dir in new[]{"Scenes","Prefabs","Data","Art","Materials"})
            System.IO.Directory.CreateDirectory(Root+dir);
        AssetDatabase.Refresh();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        rules=AssetDatabase.LoadAssetAtPath<Rules>(Root+"Data/Rules.asset");
        if(!rules){rules=ScriptableObject.CreateInstance<Rules>(); AssetDatabase.CreateAsset(rules,Root+"Data/Rules.asset");}
        grass=Paint("Meadow","74AD73"); pine=Paint("Pine","246359"); slate=Paint("Slate","34435E");
        stone=Paint("Stone","9AA8B7"); sand=Paint("Road","D9BB84"); bark=Paint("Cedar","624237");
        gold=Paint("Brass","F2AC49"); teal=Paint("Astra","24D3F2",true); red=Paint("Crimson","BD3648");
        light=Paint("Gold","FFCB45",true); violet=Paint("Storm","B977FF",true);
        knight=Hero("knight","sword_1handed"); mage=Hero("mage","staff");
        var goblin=Enemy(); var tower=Tower();
        var coin=Save(Shape("Reward",zero,one*.44f,light,null,PrimitiveType.Sphere).gameObject,"Reward");
        UnityEngine.Random.InitState(41);
        var m=Scene("Selection"); m.menu=true;
        m.view.fieldOfView=34;
        m.view.transform.SetPositionAndRotation(new(0,1.65f,-5.7f),Quaternion.Euler(7,0,0));
        Shape("Floor",down*.2f,new(40,.4f,40),slate);
        Forest(new GameObject("Grove").transform,10,42);
        for(int i=0;i<2;i++)
        {
            var pos=right*(i==0?-1.16f:1.16f);
            Disc("Pedestal",pos,2.1f,.14f,stone);
            Disc("Inlay",pos+up*.14f,1.94f,.035f,i==0?light:teal);
            Disc("Plinth",pos+up*.175f,1.79f,.06f,slate);
            m.champions[i].transform.SetPositionAndRotation(pos+up*.235f,Quaternion.Euler(0,i==0?157:203,0));
        }
        var menu=Write("MainMenu");
        var a=Scene("GameSession");
        a.goblin=goblin; a.turret=tower; a.coin=coin;
        a.elements=new[]{Paint("Fire","FF501B",true),teal,violet};
        a.view.transform.SetPositionAndRotation(new(5,4.3f,1.55f),Quaternion.Euler(23,0,0));
        foreach(var h in a.champions){h.transform.position=new(5,0,8);h.SetActive(false);}
        Shape("Clearing",down*.25f,new(100,.5f,100),grass);
        Forest(new GameObject("Forest").transform,50,112);
        var slots=new List<Transform>();
        foreach(var dir in new[]{forward,right,back,left})
        {
            var side=Cross(up,dir);
            var road=Shape("Road",dir*25,new(6,.05f,50),sand);
            road.rotation=Quaternion.LookRotation(dir);
            for(int i=0;i<3;i++)
            {
                var pos=dir*(10+i*12)+side*(i==1?-5:5);
                var pad=Disc("Plot "+(slots.Count+1),pos,3.8f,.14f,slate);
                Disc("Rune",pos+up*.14f,3.45f,.04f,light);
                Disc("Socket",pos+up*.18f,2.98f,.05f,stone);
                slots.Add(pad);
            }
            foreach(int i in new[]{-1,1})
            {
                var p=dir*45+side*4*i;
                Shape("Gate",p+up*3,new(2,6,2),stone,null,PrimitiveType.Cube,true);
                Shape("Cap",p+up*6,new(2.6f,.6f,2.6f),slate);
                Shape("Beacon",p+up*7,one,red).localEulerAngles=new(35,0,45);
            }
        }
        a.pads=slots.ToArray();
        Disc("Bastion",zero,5,.6f,slate,null,true);
        Disc("Keep",up*.6f,3.7f,3.2f,stone,null,true);
        Disc("Crown",up*3.8f,4.4f,.55f,gold);
        a.coreGem=Shape("Core",up*6.35f,one*2.2f,teal);
        a.coreGem.eulerAngles=new(35,0,45);
        var arena=Write("Arena_01");
        Write("Sandbox");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(menu,true),new EditorBuildSettingsScene(arena,true)};
        PlayerSettings.productName="Astra Defenders";
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth=1280; PlayerSettings.defaultScreenHeight=720;
        AssetDatabase.SaveAssets();
        Debug.Log("ASTRA_READY plots="+slots.Count);
    }
}
