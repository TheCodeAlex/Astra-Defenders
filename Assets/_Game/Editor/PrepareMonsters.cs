using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

public static class PrepareMonsters
{
    const string Root="Assets/ThirdParty/Monsters/";
    const string Output=Root+"Resources/Bestiary/";
    public static void Generate()
    {
        Directory.CreateDirectory(Output);
        AssetDatabase.Refresh();
        Make("Spore","Run Forward In Place","Attack",1.55f);
        Make("Scorpling","Run Forward In Place","Sting Attack",1.65f);
        Make("Golem Earth","Fly Forward In Place","Right Punch Attack",2.5f);
        Make("Gloom","Fly Forward In Place","Projectile Attack",1.85f);
        Make("Grim Reaper","Fly Forward In Place","Slash Attack 01",2.6f);
        Make("Scorpion King","Walk Forward In Place","Left Strike Attack",5f,"Stomp Attack");
        MotionLibrary.Generate();
        AssetDatabase.SaveAssets();
    }

    static void Make(string name,string move,string hit,float size,string slam=null)
    {
        var path=Root+name+"/";
        var src=AssetDatabase.LoadAssetAtPath<GameObject>(path+"Prefabs/"+name+".prefab");
        if(!src) throw new Exception("Missing "+name);
        var root=new GameObject(name);
        var model=(GameObject)PrefabUtility.InstantiatePrefab(src,root.transform);
        model.transform.localPosition=Vector3.zero;
        var anim=model.GetComponentInChildren<Animator>(true);
        var controllerPath=Output+name+".controller";
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if(!controller) controller=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        var sm=controller.layers[0].stateMachine;
        AnimatorState Clip(string key,string file)
        {
            var clip=AssetDatabase.LoadAllAssetsAtPath(path+"FBX/"+name+"@"+file+".FBX")
                .OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));
            var state=sm.states.Select(s=>s.state).FirstOrDefault(s=>s.name==key);
            if(!state) state=sm.AddState(key);
            state.motion=clip;
            if(key=="Hit") state.speed=Mathf.Max(.4f,clip.length/.72f);
            if(key=="Slam") state.speed=clip.length/1.35f;
            if(key=="Die") state.speed=clip.length/.8f;
            return state;
        }
        var walk=Clip("Move",move);
        sm.defaultState=walk;
        Clip("Hit",hit); Clip("Idle","Idle"); Clip("Die","Die");
        if(slam!=null) Clip("Slam",slam);
        anim.runtimeAnimatorController=controller;
        anim.applyRootMotion=false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(anim);
        var mat=AssetDatabase.LoadAssetAtPath<Material>(Output+name+".mat");
        if(!mat)
        {
            mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat,Output+name+".mat");
        }
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path+"Textures/"+name+".psd");
        if(!texture) throw new Exception("Missing albedo "+name);
        mat.SetTexture("_BaseMap",texture);
        mat.SetFloat("_Smoothness",.19f);
        var glow=AssetDatabase.LoadAssetAtPath<Texture2D>(path+"Textures/"+name+(name=="Gloom"?" Glow":" Emission")+".psd");
        if(glow)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetTexture("_EmissionMap",glow);
            mat.SetColor("_EmissionColor",Color.white*1.35f);
        }
        EditorUtility.SetDirty(mat);
        foreach(var c in model.GetComponentsInChildren<Collider>()) {c.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(c);}
        var sample=Object.Instantiate(model);
        ((AnimationClip)walk.motion).SampleAnimation(sample,0);
        var bounds=new Bounds();
        bool first=true;
        foreach(var r in sample.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var mesh=new Mesh();
            r.BakeMesh(mesh);
            foreach(var v in mesh.vertices)
            {
                var point=r.transform.TransformPoint(v);
                if(first){bounds=new Bounds(point,Vector3.zero);first=false;}
                else bounds.Encapsulate(point);
            }
            Object.DestroyImmediate(mesh);
        }
        Object.DestroyImmediate(sample);
        if(first || bounds.size.magnitude<.001f) throw new Exception("Empty rig "+name);
        float scale=size/Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z);
        model.transform.localScale*=scale;
        float lift=move.StartsWith("Fly")?.4f:0;
        model.transform.localPosition=new Vector3(-bounds.center.x*scale,lift-bounds.min.y*scale,-bounds.center.z*scale);
        PrefabUtility.RecordPrefabInstancePropertyModifications(model.transform);
        foreach(var r in model.GetComponentsInChildren<Renderer>(true))
        {
            r.sharedMaterials=r.sharedMaterials.Select(_=>mat).ToArray();
            PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        }
        Debug.Log($"BESTIARY {name} bounds={bounds} scale={scale} avatar={anim.avatar}");
        PrefabUtility.SaveAsPrefabAsset(root,Output+name+".prefab");
        Object.DestroyImmediate(root);
    }
}
