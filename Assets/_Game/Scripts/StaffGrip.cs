using UnityEngine;

namespace Astra
{
    // Keep the pivot on the animated palm. The staff leans away from the head
    // during the preview gesture and when a longer staff is equipped.
    public sealed class StaffGrip : MonoBehaviour
    {
        public Transform actor,head;
        public bool preview;
        [System.NonSerialized] public bool raised;
        float lift;
        Quaternion socketPose;
        void Start()=>socketPose=transform.localRotation;
        void LateUpdate()
        {
            if(!actor || !head) return;
            Vector3 offset=Vector3.ProjectOnPlane(transform.position-head.position,actor.up);
            var outward=offset.sqrMagnitude>.015f?offset.normalized:actor.right;
            var grip=transform.parent.rotation*socketPose;
            var shaft=grip*Vector3.up;
            if(preview)
            {
                lift=Mathf.MoveTowards(lift,raised?1:0,Time.unscaledDeltaTime*3.6f);
                float t=Mathf.SmoothStep(0,1,lift);
                // Sweep past the outer edge, well below the brim. The palm stays animated.
                var rest=actor.up*.89f+actor.right*.45f+actor.forward*.32f;
                var ready=actor.up*.58f+actor.right*.58f+actor.forward*.94f;
                shaft=Vector3.Slerp(rest,ready,t).normalized;
            }
            else
            {
                float dot=Vector3.Dot(shaft,outward);
                if(dot<.22f && Vector3.Dot(shaft,actor.up)>.05f)
                    shaft=(shaft+outward*(.22f-dot)).normalized;
            }
            transform.rotation=Quaternion.FromToRotation(grip*Vector3.up,shaft)*grip;
        }
    }
}