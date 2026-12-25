using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class MotionLibrary
{
    const string Beasts="Assets/ThirdParty/Monsters/";
    static void Add(AnimatorController controller,string key,AnimationClip clip,float duration)
    {
        if(!clip || !controller) throw new System.InvalidOperationException("Missing animation or controller for "+key);
        var machine=controller.layers[0].stateMachine;
        var state=machine.states.Select(s=>s.state).FirstOrDefault(s=>s.name==key);
        if(!state) state=machine.AddState(key);
        state.motion=clip;
        state.speed=duration>0?clip.length/duration:1;
        EditorUtility.SetDirty(state);
        EditorUtility.SetDirty(controller);
    }

    [MenuItem("Astra/Refresh combat motions")]
    public static void Generate()
    {
        var hero=AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/_Game/Art/Defender.controller");
        void Kay(string key,string file,float duration=0)
        {
            Add(hero,key,AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/ThirdParty/KayKit/"+file+".anim"),duration);
        }
        Kay("Left","Running_Strafe_Left");
        Kay("Right","Running_Strafe_Right");
        Kay("Back","Walking_Backwards",.58f);
        Kay("Guard","Idle_Combat");
        Kay("Salute","Spellcast_Raise",1.3f);
        Kay("Flinch","Hit_A",.29f);
        Kay("Diagonal","1H_Melee_Attack_Slice_Diagonal",.47f);
        Kay("Cleave","2H_Melee_Attack_Chop",.65f);
        Kay("Spin","2H_Melee_Attack_Spin",.8f);
        Kay("Shoot","1H_Ranged_Shooting",.39f);
        foreach(string dir in new[]{"Forward","Backward","Right","Left"})
            Kay("Dodge"+dir,"Dodge_"+dir,.32f);
        foreach(var name in new[]{"Spore","Scorpling","Golem Earth","Gloom","Grim Reaper","Scorpion King"})
        {
            var ac=AssetDatabase.LoadAssetAtPath<AnimatorController>(Beasts+"Resources/Bestiary/"+name+".controller");
            var path=Beasts+name+"/FBX/"+name+"@Take Damage.FBX";
            var clip=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));
            Add(ac,"Recoil",clip,.32f);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("ASTRA_MOTIONS_OK");
    }
}
