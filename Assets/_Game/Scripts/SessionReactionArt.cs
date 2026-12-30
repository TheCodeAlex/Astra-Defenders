using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        const int ReactionLimit=10;
        sealed class ReactionPulse
        {
            public MeshRenderer field;
            public Transform[] pieces=new Transform[6];
            public int kind;
            public float start,span,radius;
        }

        readonly ReactionPulse[] pulsesFX=new ReactionPulse[ReactionLimit];
        readonly Material[] reactionSkins=new Material[4];
        float nextReactionSound;
        void DisposeReactions()
        {
            foreach(var skin in reactionSkins) if(skin) Destroy(skin);
        }

        ReactionPulse NewReaction()
        {
            var tr=Symbol(transform,zero,1,1,1);
            tr.name="Elemental reaction";
            var pulse=new ReactionPulse{field=tr.GetComponent<MeshRenderer>()};
            for(int i=0;i<6;i++)
            {
                var shard=new GameObject("Facet",typeof(MeshFilter),typeof(MeshRenderer));
                shard.transform.SetParent(tr,false);
                shard.GetComponent<MeshFilter>().sharedMesh=iceCrystal;
                var render=shard.GetComponent<MeshRenderer>();
                render.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                render.receiveShadows=false;
                pulse.pieces[i]=shard.transform;
            }
            return pulse;
        }

        bool PulseAt(Vector3 center,int kind,float radius,float span)
        {
            if((center-hero.position).sqrMagnitude>28*28 || planning) return false;
            for(int i=0;i<pulsesFX.Length;i++)
            {
                var fx=pulsesFX[i]??=NewReaction();
                if(fx.span>0) continue;
                fx.start=Time.time;fx.span=span;fx.kind=kind;fx.radius=radius;
                if(!reactionSkins[kind-1])
                {
                    var mat=new Material(Resources.Load<Shader>("Confluence"));
                    mat.SetFloat("_Kind",kind);
                    reactionSkins[kind-1]=mat;
                }
                fx.field.sharedMaterial=reactionSkins[kind-1];
                var tr=fx.field.transform;
                tr.position=center+up*.27f;
                tr.gameObject.SetActive(true);
                for(int j=0;j<6;j++)
                {
                    int color=kind==4?1:kind==3?1+j%2:kind==2?2*(j%2):j%2;
                    fx.pieces[j].GetComponent<MeshRenderer>().sharedMaterial=elements[color];
                }
                AnimatePulse(fx,0);
                return true;
            }
            return false;
        }

        void AnimatePulse(ReactionPulse fx,float t)
        {
            var tr=fx.field.transform;
            if(t>=1)
            {
                fx.span=0;
                tr.gameObject.SetActive(false);
                return;
            }
            markTint??=new MaterialPropertyBlock();
            markTint.SetFloat(MarkLife,1-t);
            fx.field.SetPropertyBlock(markTint);
            float outwards=1-(1-t)*(1-t)*(1-t);
            bool ice=fx.kind==4;
            float radius=fx.radius*(.32f+.68f*outwards);
            tr.localScale=one*radius;
            tr.rotation=Quaternion.Euler(90,fx.kind==1?90*t:0,0);
            for(int i=0;i<6;i++)
            {
                float angle=60*i+(fx.kind==1?180*t:fx.kind==2?26*t:0);
                var axis=Quaternion.Euler(0,angle,0)*forward;
                float reach=ice?.64f:fx.kind==2?.91f:.67f;
                float height=ice?.48f:fx.kind==1?1.95f*t:.23f+.62f*Mathf.Sin(t*Mathf.PI);
                var piece=fx.pieces[i];
                piece.position=tr.position+axis*(reach*radius)+up*height;
                piece.rotation=Quaternion.LookRotation(axis*(ice?.24f:fx.kind==2?2:.62f)+up);
                float stretch=i%2==0?1:.74f;
                float size=ice?1.56f:fx.kind==3?1.14f:.82f;
                float fade=ice?Mathf.Clamp01((1-t)*5):1-t*t;
                piece.localScale=new Vector3(.28f,.28f,size*stretch)*(fade*Mathf.Min(1,.34f+6*t)/radius);
            }
        }

        void AnimateReactions()
        {
            foreach(var fx in pulsesFX)
                if(fx!=null && fx.span>0) AnimatePulse(fx,(Time.time-fx.start)/fx.span);
        }

        void FreezeCrown(Foe f)
        {
            if(PulseAt(f.Pos,4,1.25f,f.status.Frozen.remaining)) Sparks(f.Pos,1,10,2.4f);
        }

        void ShowReaction(Foe f,Reaction kind)
        {
            if(planning || (hero.position-f.Pos).sqrMagnitude>28*28) return;
            NoteReaction(f,kind);
            bool thermal=kind==Reaction.ThermalShock, blast=kind==Reaction.Overload;
            if(!PulseAt(f.Pos,(int)kind,thermal?1.78f:blast?ElementalReactionResolver.Radius:1.55f,.76f)) return;
            var point=f.Pos;
            Sparks(point+up*.6f,thermal?0:blast?2:1,12,blast?4.7f:3.2f);
            Sparks(point,thermal?1:blast?0:2,8,2.4f);
            if(thermal)
            {
                for(int side=0;side<2;side++)
                {
                    var path=new Vector3[14];
                    for(int i=0;i<path.Length;i++)
                    {
                        float t=i/13f;
                        path[i]=point+up*(.3f+2.1f*t)+Quaternion.Euler(0,180*side+235*t,0)*forward*(1.15f-.72f*t);
                    }
                    Trail(path,side,.39f,.66f);
                }
            }
            else for(int i=0;i<6;i++)
            {
                var ray=Quaternion.Euler(0,60*i,0)*forward;
                var tip=point+ray*(blast?2.85f:1.38f)+up*(blast?.4f:1.75f);
                var middle=Lerp(point,tip,.5f)+Cross(up,ray)*.27f+up*.31f;
                Trail(new[]{point+up*.55f,middle,tip},i%2==0?2:blast?0:1,.34f,.48f);
            }
            if(Time.time>=nextReactionSound)
            {
                nextReactionSound=Time.time+.35f;
                sound.Play(thermal?Cue.Fire:blast?Cue.Bolt:Cue.Ice,Distance(hero.position,point)+5);
            }
        }
    }
}