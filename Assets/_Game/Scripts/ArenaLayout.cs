using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public enum Battlefield { Forest, Pass, Caldera }

    public static class ArenaLayout
    {
        // All four lanes share the same local axes. Both ends are straight at the keep and gate.
        public static float Bend(Battlefield map,float z)
        {
            if(map==Battlefield.Forest || z<=9 || z>=43) return 0;
            float t=(z-9)*Mathf.PI/34;
            return map==Battlefield.Pass?3.7f*Mathf.Sin(2*t):7f*Mathf.Sin(t);
        }

        public static Vector3 Road(Battlefield map,Vector3 lane,float z,float offset=0)
            =>lane*z+Cross(up,lane)*(Bend(map,z)+offset);

        public static Vector3 Pad(Battlefield map,Vector3 lane,int index)
            =>Road(map,lane,10+12*index,index==1?-5:5);
    }

    public partial class Session
    {
        static Battlefield map;
        public Battlefield Terrain=>menu?Battlefield.Forest:map;
        static readonly string[] MapNames={"Лесной бастион","Ледяной перевал","Огненная кальдера"};
        static readonly string[] Paths={"Прямые дороги","Двойные повороты","Длинные дуги"};

    }
}
