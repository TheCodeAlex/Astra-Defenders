using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        const float DodgeTime=.26f;
        Vector3 dodgeDirection;
        float dodgeLeft,actionEnd,lastCut=-5,hitReady;
        string stride;
        bool diagonal;
        float bowStart=-1;

        // The socket's Z axis points sideways in the KayKit firing pose.
        // Keep the animated grip, align the rail with the actual shot after the animator runs.
        void AimCrossbow()
        {
            if(menu || !hero || !hp.Alive) return;
            if(ally && allyWeapon) ReleaseAllyAttack();
            if(owner==3) AlignBow(hero,forge.Crossbow,Time.time-bowStart);
        }

        static void AlignBow(Transform actor,Transform weapon,float t)
        {
            float aim=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.09f))*
                (1-Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.26f)/.13f)));
            float kick=12*Mathf.Sin(Mathf.PI*Mathf.Clamp01((t-.115f)/.15f));
            weapon.rotation=actor.rotation*Quaternion.Euler(22*(1-aim)-kick,19*(1-aim),-25*(1-aim));
        }

        static string Heading(Vector3 input)
        {
            if(Mathf.Abs(input.x)>Mathf.Abs(input.z)) return input.x>0?"Right":"Left";
            return input.z<0?"Backward":"Forward";
        }

        void Locomotion(Vector3 input)
        {
            if(Time.time<actionEnd || !hp.Alive || windingUp) return;
            string next=input==zero?(match.phase==Phase.Fighting?"Guard":"Idle"):
                Heading(input) switch {"Forward"=>"Run","Backward"=>"Back",var side=>side};
            if(stride==next) return;
            stride=next;
            animator.SetBool("Move",next=="Run");
            animator.CrossFadeInFixedTime(next,.095f,0,0);
        }

        void PlaceHero(Vector3 p)
        {
            p.x=Mathf.Clamp(p.x,-48,48);p.z=Mathf.Clamp(p.z,-48,48);
            if(p.sqrMagnitude<2.6f*2.6f) p=(p==zero?right:p.normalized)*2.6f;
            hero.position=p;
        }

        void StartDodge(Vector3 input)
        {
            dodgeDirection=hero.rotation*(input==zero?forward:input.normalized);
            dodgeLeft=DodgeTime;
            dash=rules.dashDelay;
            actionEnd=Time.time+.31f;
            stride=null;
            sound.Play(Cue.Dash);
            animator.CrossFadeInFixedTime("Dodge"+Heading(input),.025f,0,0);
            Sparks(hero.position,1,10,2.4f);
        }

        void StepDodge(float dt)
        {
            // Integrate an easing curve so a dropped frame cannot shorten the dash.
            float t=dodgeLeft/DodgeTime;
            dodgeLeft=Mathf.Max(0,dodgeLeft-dt);
            float next=dodgeLeft/DodgeTime;
            PlaceHero(hero.position+dodgeDirection*(rules.dash*(t*t-next*next)));
            if(t>.55f && next<=.55f)
                Trail(new[]{hero.position-dodgeDirection*2.7f+up*.4f,hero.position+up*.74f},5);
            if(dodgeLeft==0)
            {
                var side=Cross(up,dodgeDirection)*.34f;
                for(int i=-1;i<=1;i++)
                {
                    var tip=hero.position+up*(i==0?.97f:.52f)+side*i;
                    Trail(new[]{tip-dodgeDirection*2.7f,tip-dodgeDirection*1.35f+up*.16f,tip},i==0?1:5);
                }
            }
        }

        void Flinch()
        {
            if(windingUp || dodgeLeft>0 || Time.time<hitReady || Time.time<actionEnd) return;
            actionEnd=Time.time+.20f; hitReady=Time.time+.65f;
            stride=null;
            animator.CrossFadeInFixedTime("Flinch",.04f,0,0);
        }

        bool portraitCheck;
        int menuHover=-1;
        void PreviewPose(int index)
        {
            if(menuHover==index) return;
            if(menuHover==1) champions[1].GetComponentInChildren<StaffGrip>(true).raised=false;
            if(menuHover>=0)
                champions[menuHover].GetComponentInChildren<Animator>(true).CrossFadeInFixedTime("Idle",.18f,0,0);
            menuHover=index;
            if(index==1) champions[1].GetComponentInChildren<StaffGrip>(true).raised=true;
            else if(index>=0)
                champions[index].GetComponentInChildren<Animator>(true).CrossFadeInFixedTime("Guard",.15f,0,0);
        }
    }
}
